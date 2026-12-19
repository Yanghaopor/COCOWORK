namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Map=System.Collections.Generic.Dictionary<string,object>;

    // One short-lived stdio session per request. The CLI owns credentials and
    // provider endpoints. Never replay a turn once its input was handed off.
    internal sealed partial class AgentRun {
        enum Access { Messages, Read, Write }
        public int Commands {get;private set;}
        public int CommandErrors {get;private set;}
        static bool UseCli {get{return string.Equals(Environment.GetEnvironmentVariable("COCO_CODEX_TRANSPORT"),"cli",StringComparison.OrdinalIgnoreCase);}}
        sealed class Channel {
            readonly Process child;
            readonly Stopwatch timer=Stopwatch.StartNew();
            readonly System.Web.Script.Serialization.JavaScriptSerializer json=Company.Json();
            readonly AgentRun owner;
            int deadline=12000,nextId;
            public bool Sent;
            public Channel(Process process,AgentRun run){child=process;owner=run;}
            int Remaining(){
                if(owner.cancelled)throw new OperationCanceledException();
                int left=deadline-(int)timer.ElapsedMilliseconds;
                if(left<=0)throw Timeout();
                return left;
            }
            static TimeoutException Timeout(){
                return new TimeoutException(L.Pick("Codex 响应超时，请检查连接后重试。","Codex timed out. Check your connection and retry."));
            }
            void Send(object message){
                byte[] bytes=Utf8.GetBytes(json.Serialize(message)+"\n");
                var stream=child.StandardInput.BaseStream;
                if(!stream.WriteAsync(bytes,0,bytes.Length).Wait(Remaining()))throw Timeout();
                stream.Flush();
            }
            Map Receive(){
                Task<string> read=child.StandardOutput.ReadLineAsync();
                if(!read.Wait(Remaining()))throw Timeout();
                string line=read.GetAwaiter().GetResult();
                if(line==null || line.Length>4000000)throw new IOException(L.Pick("Codex 通道已关闭或输出过长。","Codex disconnected or sent too much data."));
                var packet=json.Deserialize<Map>(line);
                if(packet==null || packet.ContainsKey("method") && packet.ContainsKey("id"))
                    throw new InvalidDataException(L.Pick("本次对话不能授权工具操作。","Tool requests are unavailable in this conversation."));
                return packet;
            }
            static InvalidDataException Failure(Map error){
                string code=Value(error,"codexErrorInfo");
                string hint=(code+" "+Value(error,"message")).ToLowerInvariant();
                string message=hint.Contains("unauthorized") || hint.Contains("401") || hint.Contains("log in")
                    ?L.Pick("请先在终端登录 Codex。","Sign in to Codex in your terminal.")
                    :hint.Contains("429") || hint.Contains("limit") || hint.Contains("quota")
                    ?L.Pick("Codex 限流或额度不足，稍后再试。","Codex rate or usage limit reached. Try later.")
                    :hint.Contains("model")?L.Pick("模型不可用，请刷新模型列表并重新选择。","Model unavailable. Refresh the model list and choose again.")
                    :L.Pick("Codex 未完成回复，请检查网络、登录和模型后重试。","No reply from Codex. Check your connection, sign-in and model, then retry.");
                return new InvalidDataException(message);
            }
            public Map Request(string method,object data){
                int id=++nextId;
                Send(new{id=id,method=method,@params=data});
                for(;;){
                    var packet=Receive();
                    if(!object.Equals(Get(packet,"id"),id))continue;
                    if(packet.ContainsKey("error"))throw Failure(Get(packet,"error") as Map);
                    var result=Get(packet,"result") as Map;
                    if(result==null)throw Failure(null);
                    return result;
                }
            }
            public void Initialize(){
                Request("initialize",new{clientInfo=new{name="coco",version="1.0.0"}});
                Send(new{method="initialized",@params=new{}});
            }
            public string Reply(string model,string dir,string prompt,Access access){
                var cfg=Get(Request("config/read",new{cwd=dir,includeLayers=false}),"config") as Map;
                string provider=Value(cfg,"model_provider");
                // Preserve user-selected providers and custom routing.
                if(cfg==null || (provider!="" && provider!="openai") || Value(cfg,"openai_base_url")!="" ||
                    !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OPENAI_BASE_URL")))return null;
                var servers=Get(cfg,"mcp_servers") as Map;
                var disabled=new Map();
                if(servers!=null)foreach(string name in servers.Keys)disabled[name]=new{enabled=false};
                const string route="coco-https";
                if(Get(Get(cfg,"model_providers") as Map,route)!=null)return null;
                var features=new Map{{"plugins",false},{"apps",false},{"multi_agent",false},{"multi_agent_v2",false}};
                if(access==Access.Messages){
                    features["shell_tool"]=false;features["unified_exec"]=false;
                }
                var options=new{
                    model_providers=new Map{{route,new{name="OpenAI",requires_openai_auth=true,wire_api="responses",
                        supports_websockets=false,request_max_retries=2,stream_max_retries=1}}},
                    features=features,
                    web_search="disabled",mcp_servers=disabled
                };
                var th=Request("thread/start",new{model=model,modelProvider=route,cwd=dir,approvalPolicy="never",
                    sandbox=access==Access.Write?"workspace-write":"read-only",ephemeral=true,config=options});
                string thread=Value(Get(th,"thread") as Map,"id");
                if(thread=="" || Value(th,"model")!=model || Value(th,"modelProvider")!=route)return null;
                string policy=Value(Get(th,"sandbox") as Map,"type");
                if(policy!=(access==Access.Write?"workspaceWrite":"readOnly"))return null;
                owner.Step=L.T("思考中");
                var parameters=new Map{{"threadId",thread},{"input",new[]{new{type="text",text=prompt}}}};
                if(access==Access.Messages && model=="gpt-6-luna")parameters["effort"]="low";
                deadline=access==Access.Messages?120000:access==Access.Read?360000:1800000;
                Sent=true;
                var turn=Get(Request("turn/start",parameters),"turn") as Map;
                string id=Value(turn,"id"),answer="";
                if(id=="")throw Failure(null);
                for(;;){
                    var note=Receive();
                    var data=Get(note,"params") as Map;
                    if(Value(data,"threadId")!=thread || Value(data,"turnId")!="" && Value(data,"turnId")!=id)continue;
                    var item=Get(data,"item") as Map;
                    switch(Value(note,"method")){
                        case "error":
                            if(object.Equals(Get(data,"willRetry"),true)){owner.Step=L.T("等待重连");break;}
                            throw Failure(Get(data,"error") as Map);
                        case "item/agentMessage/delta":owner.Step=L.T("正在回复");break;
                        case "item/started":
                            if(Value(item,"type")=="commandExecution")owner.Step=L.Pick("运行命令","Running a command");
                            if(Value(item,"type")=="fileChange")owner.Step=L.Pick("修改文件","Editing files");
                            break;
                        case "item/completed":
                            if(Value(item,"type")=="commandExecution"){
                                owner.Commands++;
                                if(Value(item,"status")!="completed" || !object.Equals(Get(item,"exitCode"),0))owner.CommandErrors++;
                                owner.Step=L.T("思考中");
                            }
                            if(Value(item,"type")=="agentMessage" && Value(item,"phase")!="commentary")
                                answer=Value(item,"text");
                            break;
                        case "turn/completed":
                            turn=Get(data,"turn") as Map;
                            if(Value(turn,"id")!=id)break;
                            if(Value(turn,"status")!="completed" || string.IsNullOrWhiteSpace(answer))throw Failure(Get(turn,"error") as Map);
                            return answer.Trim();
                    }
                }
            }
        }

        internal static object Get(Map map,string key){
            object value;return map!=null && map.TryGetValue(key,out value)?value:null;
        }
        internal static string Value(Map map,string key){return Get(map,key) as string??"";}

        T Connect<T>(string dir,Func<Channel,T> action,bool tools=false){
            string exe=Find("codex");
            string args="app-server --stdio --disable apps --disable plugins"+(tools?"":" --disable shell_tool --disable unified_exec");
            if(exe.EndsWith(".js")){args=Quote(exe)+" "+args;exe=Find("node");}
            var start=new ProcessStartInfo(exe,args){
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
                StandardOutputEncoding=Utf8,StandardErrorEncoding=Utf8
            };
            using(var p=new Process{StartInfo=start}){
                Begin(p);
                try{
                    p.BeginErrorReadLine();
                    var channel=new Channel(p,this);
                    channel.Initialize();
                    return action(channel);
                }finally{
                    try{p.StandardInput.Close();p.WaitForExit(500);}
                    finally{End(p);}
                }
            }
        }
        string TryCodex(string model,string dir,string prompt,Access access){
            Channel channel=null;
            Step=L.T("连接中");
            try{return Connect(dir,ch=>{channel=ch;return ch.Reply(model,dir,prompt,access);},access!=Access.Messages);}
            catch(Exception ex){
                if(cancelled)throw new OperationCanceledException();
                if(channel!=null && channel.Sent)throw;
                // Older CLI versions may not expose app-server. Only the
                // handshake has run, so starting exec cannot duplicate a turn.
                System.Diagnostics.Debug.WriteLine("Codex handshake: "+ex.GetType().Name);
                Step=L.T("切换到 CLI");return null;
            }
        }
        public string[] CodexModels(string dir){
            return Connect(dir,ch=>{
                var all=new List<string>();string cursor=null;
                for(int i=0;i<10;i++){
                    var page=ch.Request("model/list",new{limit=100,includeHidden=false,cursor=cursor});
                    all.AddRange(ModelCatalog.Ids(Get(page,"data")));
                    cursor=Value(page,"nextCursor");
                    if(cursor=="")break;
                }
                return all.Distinct().ToArray();
            });
        }
    }
}
