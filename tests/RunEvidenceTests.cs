namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    internal sealed partial class AgentRun {
        internal string AppFixture(string dir,string packets,bool messages,out bool handedOff,out string requests){
            using(var input=new MemoryStream())
            using(var output=new StreamReader(new MemoryStream(Utf8.GetBytes(packets)),Utf8)){
                var channel=new Channel(input,output,this);
                try{
                    channel.Initialize();
                    return channel.Reply("gpt-6-luna",dir,"fixture",messages?Access.Messages:Access.Write);
                }finally{
                    handedOff=channel.Sent;
                    requests=Utf8.GetString(input.ToArray());
                }
            }
        }
        internal string CliFixture(string dir,string packets){
            using(var output=new StreamReader(new MemoryStream(Utf8.GetBytes(packets)),Utf8)){
                var events=new CliEvents(this,dir);
                new Lines(output).Drain(events.Consume).GetAwaiter().GetResult();
                return events.Reply();
            }
        }
    }

    // Replay the documented wire protocol in memory. No model, login or real project.
    public static class RunEvidenceTests {
        static void Check(bool ok,string what){if(!ok)throw new InvalidOperationException(what);}
        static string Packet(object value){return Company.Json().Serialize(value)+"\r\n";}
        static string Setup(bool messages=false){
            return Packet(new{id=1,result=new{}})+Packet(new{id=2,result=new{config=new{model_provider="openai"}}})+
                Packet(new{id=3,result=new{thread=new{id="t"},model="gpt-6-luna",modelProvider="coco-https",
                    sandbox=new{type=messages?"readOnly":"workspaceWrite"}}});
        }
        static string Started(){return Packet(new{id=4,result=new{turn=new{id="a",status="inProgress"}}});}
        static string Item(object item,string thread="t",string turn="a",string method="item/completed"){
            return Packet(new{method=method,@params=new{threadId=thread,turnId=turn,item=item}});
        }
        static string Done(params object[] items){
            return Packet(new{method="turn/completed",@params=new{threadId="t",turn=new{id="a",items=items,status="completed"}}});
        }
        static object Shell(string id,string state,int? exit){
            return new{id=id,type="commandExecution",status=state,exitCode=exit,command="DO_NOT_LOG",
                aggregatedOutput="PRIVATE_OUTPUT",commandActions=new[]{new{type="search",query="PRIVATE_SEARCH"}}};
        }
        static void App(string dir){
            var run=new AgentRun();bool sent;string calls;
            Check(run.EvidenceStatus=="" && run.EvidenceSummary=="" && run.EvidenceDetail=="","invented evidence");
            var ok=Shell("ok","completed",0);
            var files=new{id="patch",type="fileChange",status="completed",changes=new object[]{
                new{kind=new{type="add"},path=Path.Combine(dir,"src","主页.cs"),diff="PRIVATE_DIFF"},
                new{kind=new{type="add"},path="src/主页.cs"},
                new{kind=new{type="delete"},path="old.txt"},
                new{kind=new{type="update"},path="README.md"},
                new{kind=new{type="update",move_path="new.cs"},path="old.cs"},
                new{kind=new{type="update",move_path="../elsewhere"},path="OUTSIDE.cs"}
            }};
            string feed=Setup()+Item(ok)+Started()+Item(ok)+
                Item(Shell("stale","completed",0),"other")+Item(Shell("wrong","completed",0),"t","other")+
                Item(Shell("missing","completed",0),"t","")+Item(Shell("pending","inProgress",null))+
                Item(Shell("started","completed",0),"t","a","item/started")+
                Packet(new{method="error",@params=new{threadId="t",turnId="a",willRetry=true,error=new{message="retry"}}})+
                Item(Shell("bad","failed",7))+Item(Shell("noexit","completed",null))+Item(Shell("refused","declined",null))+
                Item(files)+Item(new{id="notes",type="agentMessage",phase="commentary",text="ignore"})+
                Done(files,ok,new{id="final",type="agentMessage",phase="final_answer",text="received"});
            Check(run.AppFixture(dir,feed,false,out sent,out calls)=="received","final turn answer");
            Check(sent && calls.Split(new[]{"turn/start"},StringSplitOptions.None).Length==2,"replayed turn");
            Check(run.Commands==3 && run.CommandErrors==1,"command scope, deduplication or unknown exit");
            string details=run.EvidenceDetail;
            Check(details.StartsWith(run.EvidenceSummary) && run.EvidenceSummary.StartsWith(run.EvidenceStatus) &&
                run.EvidenceStatus.Contains("4"),"file count and summary");
            Check(new[]{"src/主页.cs","old.txt","README.md","old.cs → new.cs",L.Pick("退出码 7","Exit 7"),
                L.Pick("未提供退出码","No exit code"),L.Pick("搜索","Search")}.All(details.Contains),"missing receipt");
            Check(!new[]{"DO_NOT_LOG","PRIVATE_","OUTSIDE",dir}.Any(details.Contains),"receipt leaked payload");
            var quiet=new AgentRun();
            var reply=new{id="answer",type="agentMessage",text="message"};
            Check(quiet.AppFixture(dir,Setup(true)+Started()+Item(ok)+Item(files)+Item(reply)+Done(),true,out sent,out calls)=="message"
                && quiet.EvidenceDetail=="","conversation attributed tools");
        }
        static void Safety(string dir){
            string[] unsafePaths={".env",".env.local","src/app.SECRET.txt","config/private_key","id_rsa","a.pfx",
                "../elsewhere","A/../../elsewhere","auth.json","src/tokens.json",".git/config","a\nb","a\u001bb",
                "file.txt:other","sk-PRIVATE","密钥.txt","abc\u202ecs","https://invalid.local/test",dir+"-other\\file.txt"};
            Check(!AgentRun.SensitivePath("tasks/task-42.cs") && AgentRun.SensitivePath("config\\.env.local"),"credential path boundaries");
            var hidden=new{id="hidden",type="fileChange",status="completed",changes=unsafePaths.Select(
                path=>new{path=path,kind=new{type="add"}}).ToArray()};
            var run=new AgentRun();bool sent;string calls;
            run.AppFixture(dir,Setup()+Started()+Item(hidden)+Done(new{id="answer",type="agentMessage",text="ok"}),
                false,out sent,out calls);
            Check(run.EvidenceSummary=="" && run.EvidenceDetail=="","unsafe paths leaked");
            var failed=new AgentRun();
            try{
                failed.AppFixture(dir,Setup()+Started()+Item(Shell("ran","completed",0)),false,out sent,out calls);
                throw new Exception("connection drop accepted");
            }catch(IOException){
                Check(sent && failed.Commands==1 && calls.Contains("turn/start"),"lost handoff flag or receipt");
            }
            var before=new AgentRun();
            try{
                before.AppFixture(dir,"{unexpected PRIVATE_PAYLOAD",false,out sent,out calls);
                throw new Exception("malformed packet accepted");
            }catch(InvalidDataException ex){
                Check(!sent && !ex.Message.Contains("PRIVATE_PAYLOAD"),"parse exception leaked content");
            }
        }
        static void Cli(string dir){
            var run=new AgentRun();
            string begin=Packet(new{type="turn.started"});
            var changes=Enumerable.Range(0,40).Select(i=>new{kind="update",
                path="src/"+new string('测',100)+"/file"+i+".cs"}).ToArray();
            string feed=begin+Packet(new{type="item.completed",item=new{id="f",type="file_change",changes=changes,status="completed"}})+
                Packet(new{type="item.completed",item=new{id="failed",type="file_change",status="failed",changes=new[]{
                    new{kind="delete",path="DO_NOT_LOG.txt"}}}})+
                Packet(new{type="item.completed",item=new{id="c",type="command_execution",status="completed",exit_code=2,command="DO_NOT_LOG"}})+
                Packet(new{type="item.completed",item=new{id="answer",type="agent_message",text="done"}})+
                Packet(new{type="item.completed",item=new{id="comment",type="agent_message",phase="commentary",text="ignore"}})+
                Packet(new{type="turn.completed"}).Trim();
            Check(run.CliFixture(dir,feed)=="done" && run.Commands==1 && run.CommandErrors==1,"CLI final answer or exit code");
            string detail=run.EvidenceDetail;
            Check(detail.Contains("…") && detail.Contains("file0.cs") && !detail.Contains("file39.cs") &&
                detail.Contains(L.Pick("记录已截断","Truncated")) && !detail.Contains("DO_NOT_LOG") && detail.Length<2000,"unbounded receipt");
            try{
                run.CliFixture(dir,begin+Packet(new{type="error",message="Reconnecting... 2/5 DO_NOT_LOG"})+Packet(new{type="turn.failed"}));
                throw new Exception("failed turn accepted");
            }catch(InvalidDataException e){Check(e.Message.Length>0,"missing failure");}
            Check(run.Step==L.T("等待重连")+" 2/5","missing progress or leaked retry reason");
            try{
                new AgentRun().CliFixture(dir,new string('x',4000001));
                throw new Exception("unbounded output");
            }catch(InvalidDataException e){Check(e.Message.Contains("4 MB"),"wrong stream limit");}
        }
        static void Stop(string dir){
            string exe=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
            string args="-NoProfile -NonInteractive -Command \"[Console]::Error.WriteLine('exec'); [Threading.Thread]::Sleep(15000)\"";
            var runner=new AgentRun();
            var pending=Task.Run(()=>runner.Run(exe,args,dir,"",20));
            try{
                Check(SpinWait.SpinUntil(()=>runner.Step==L.T("操作项目"),8000),"child not started");
                try{
                    runner.Run(exe,"-NoProfile -NonInteractive -Command exit",dir,"",4);
                    throw new Exception("concurrent process replaced active child");
                }catch(InvalidOperationException ex){Check(ex.Message==L.Pick("执行器正忙。","This runner is busy."),"wrong process error");}
            }finally{runner.Cancel();}
            Check(SpinWait.SpinUntil(()=>pending.IsCompleted,6000),"cancelled runner still blocked");
            try{pending.GetAwaiter().GetResult();throw new Exception("cancel returned success");}
            catch(OperationCanceledException){Check(runner.EvidenceDetail=="","stderr counted as proof");}
        }
        public static void Run(string temp){
            string dir=Directory.CreateDirectory(Path.Combine(temp,"任务 receipts")).FullName;
            string old=Environment.GetEnvironmentVariable("OPENAI_BASE_URL");
            try{
                Environment.SetEnvironmentVariable("OPENAI_BASE_URL",null);
                App(dir);Safety(dir);Cli(dir);Stop(dir);
            }finally{Environment.SetEnvironmentVariable("OPENAI_BASE_URL",old);}
            Console.WriteLine("PASS: Codex receipts, privacy, reconnect ordering, output bounds and cancellation");
        }
    }
}
