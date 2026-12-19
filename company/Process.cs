namespace Coco {
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Text.RegularExpressions;
    using System.Runtime.InteropServices;

    internal sealed partial class Company {
        [StructLayout(LayoutKind.Sequential)]
        struct Memory {public uint size,load;public ulong total,free,page,available,space,left,extended;}
        [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref Memory info);
        [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
        public static int Capacity(){
            int busy,free;return Capacity(out busy,out free);
        }
        public static int Capacity(out int busy,out int free){
            busy=free=-1;
            var mem=new Memory();mem.size=(uint)Marshal.SizeOf(mem);
            long i,k,u,i2,k2,u2;
            if(!GlobalMemoryStatusEx(ref mem) || !GetSystemTimes(out i,out k,out u))return 0;
            Thread.Sleep(220);
            if(!GetSystemTimes(out i2,out k2,out u2))return 0;
            long elapsed=k2-k+u2-u;
            if(elapsed<=0)return 0;
            int cpu=(int)((i2-i)*Environment.ProcessorCount/elapsed);
            busy=UI.Limit(100-(int)((i2-i)*100/elapsed),0,100);
            free=(int)(mem.free/1048576);
            return Math.Max(0,Math.Min((cpu-2)/2,(free-2048)/1536));
        }
    }

    internal sealed partial class AgentRun {
        public static readonly string[] Engines={"Codex","Claude Code","Gemini CLI","自定义 Harness"};
        static readonly Encoding Utf8=new UTF8Encoding(false);
        readonly object gate=new object();
        Process process;
        volatile bool cancelled;
        public volatile string Step=L.T("准备工作");
        readonly Stopwatch elapsed=Stopwatch.StartNew();
        public int Seconds {get{return (int)elapsed.Elapsed.TotalSeconds;}}
        public static string Quote(string arg){
            Company.Require(arg.IndexOfAny(new[]{'"','\r','\n','\0'})<0,L.Pick("启动参数无效。","Invalid launch argument."));
            return "\""+arg+"\"";
        }
        static string Find(string name){
            foreach(string part in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
                string dir=part.Trim().Trim('"');
                if(dir.Length<3 || !Path.IsPathRooted(dir))continue;
                string exe=Path.Combine(dir,name+".exe");
                if(File.Exists(exe))return exe;
                if(name=="codex" && File.Exists(Path.Combine(dir,"codex.cmd"))){
                    string arch=Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE")=="ARM64"?"arm64":"x64";
                    string bin=Path.Combine(dir,@"node_modules\@openai\codex\node_modules\@openai\codex-win32-"+arch,"vendor",
                        (arch=="x64"?"x86_64":"aarch64")+@"-pc-windows-msvc\bin\codex.exe");
                    if(File.Exists(bin))return bin;
                    string js=Path.Combine(dir,@"node_modules\@openai\codex\bin\codex.js");
                    if(File.Exists(js))return js;
                }
                if(name=="claude" && File.Exists(Path.Combine(dir,"claude.cmd"))){
                    string bin=Path.Combine(dir,@"node_modules\@anthropic-ai\claude-code\bin\claude.exe");
                    if(File.Exists(bin))return bin;
                }
                if(name=="gemini" && File.Exists(Path.Combine(dir,"gemini.cmd"))){
                    foreach(string entry in new[]{@"bundle\gemini.js",@"dist\index.js"}){
                        string js=Path.Combine(dir,@"node_modules\@google\gemini-cli",entry);
                        if(File.Exists(js))return js;
                    }
                }
            }
            throw new InvalidOperationException(L.T("找不到可用的 ")+name+L.T("，请检查安装目录和 PATH。"));
        }
        const int OutputLimit=4000000;
        // Process.WaitForExit() with no timeout also waits for redirected
        // handles inherited by grandchildren. Read and bound each pipe ourselves.
        sealed class Lines {
            readonly StreamReader source;
            readonly char[] buffer=new char[4096];
            int start,count;
            public Lines(StreamReader reader){source=reader;}
            public async Task<string> Next(){
                StringBuilder line=null;
                for(;;){
                    if(start==count){
                        count=await source.ReadAsync(buffer,0,buffer.Length).ConfigureAwait(false);
                        start=0;
                        if(count==0)return line==null?null:line.ToString().TrimEnd('\r');
                    }
                    int end=Array.IndexOf(buffer,'\n',start,count-start);
                    int size=(end<0?count:end)-start;
                    if(line==null)line=new StringBuilder();
                    if(line.Length+size>=OutputLimit)throw new InvalidDataException(L.T("输出超出 4 MB，无法可靠保存。"));
                    line.Append(buffer,start,size);
                    start=end<0?count:end+1;
                    if(end>=0)return line.ToString().TrimEnd('\r');
                }
            }
            public async Task Drain(Action<string> consume){
                for(;;){
                    string line=await Next().ConfigureAwait(false);
                    if(line==null)return;
                    consume(line);
                }
            }
        }
        bool Wait(Task task,int milliseconds){
            var clock=Stopwatch.StartNew();
            while(!task.IsCompleted){
                if(cancelled)throw new OperationCanceledException();
                int remaining=milliseconds-(int)clock.ElapsedMilliseconds;
                if(remaining<=0)return false;
                try{task.Wait(Math.Min(100,remaining));}
                catch(AggregateException){break;} // Unwrap the original exception below.
            }
            if(cancelled)throw new OperationCanceledException();
            task.GetAwaiter().GetResult();
            return true;
        }
        static void Kill(Process p){
            if(p==null || p.HasExited)return;
            try{
                using(var child=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"taskkill.exe"),"/T /F /PID "+p.Id){
                    UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true
                })){child.WaitForExit(4000);}
            }catch(System.ComponentModel.Win32Exception e){Debug.WriteLine("taskkill: "+e.NativeErrorCode);}
            try{if(!p.HasExited)p.Kill();}
            catch(InvalidOperationException){if(!p.HasExited)throw;}
            catch(System.ComponentModel.Win32Exception){if(!p.HasExited)throw;}
        }
        public void Cancel(){cancelled=true;lock(gate)Kill(process);}
        void Begin(Process p){
            lock(gate){
                if(cancelled)throw new OperationCanceledException();
                Company.Require(process==null,L.Pick("执行器正忙。","This runner is busy."));
                p.Start();process=p;
            }
        }
        void End(Process p){
            lock(gate){try{Kill(p);}finally{process=null;}}
        }
        public string Run(string exe,string args,string dir,string input,int seconds){
            return Execute(exe,args,dir,input,seconds,false,false);
        }
        void ChannelNotice(string text){
            // Both exec streams can carry transient notices. Only surface a bounded counter.
            if(text.StartsWith("Reconnecting",StringComparison.Ordinal) || text.StartsWith("ERROR: Reconnecting",StringComparison.Ordinal)){
                var n=Regex.Match(text,@"^(?:ERROR: )?Reconnecting\.{0,3} +([0-9]{1,3}/[0-9]{1,3})(?![0-9])");
                Step=L.T("等待重连")+(n.Success?" "+n.Groups[1].Value:"");
            }else if(text.Contains("Falling back from WebSockets"))Step=L.T("思考中");
        }
        string Execute(string exe,string args,string dir,string input,int seconds,bool codex,bool events){
            Company.Require(Directory.Exists(dir),L.T("工作目录不存在。"));
            var start=new ProcessStartInfo(exe,args){
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
                StandardOutputEncoding=Utf8,StandardErrorEncoding=Utf8
            };
            start.EnvironmentVariables["NO_COLOR"]="1";
            start.EnvironmentVariables["GIT_TERMINAL_PROMPT"]="0";
            using(var p=new Process{StartInfo=start}){
                var output=new StringBuilder();var errors=new StringBuilder();
                var stream=events?new CliEvents(this,dir):null;
                Begin(p);
                try {
                    var stdout=new Lines(p.StandardOutput).Drain(line=>{
                        if(stream!=null){stream.Consume(line);return;}
                        if(output.Length+line.Length+2>=OutputLimit)
                            throw new InvalidDataException(L.T("输出超出 4 MB，无法可靠保存。"));
                        output.AppendLine(line);
                    });
                    var stderr=new Lines(p.StandardError).Drain(line=>{
                        if(!codex){
                            if(errors.Length>9000)errors.Remove(0,5000);
                            errors.AppendLine(Company.Cut(line,500));
                        }
                        if(codex)ChannelNotice(line);
                        if(line=="exec")Step=L.T("操作项目");
                    });
                    byte[] data=Utf8.GetBytes(input??"");
                    if(!Wait(p.StandardInput.BaseStream.WriteAsync(data,0,data.Length),15000))
                        throw new TimeoutException(L.T("输入超时。"));
                    p.StandardInput.Close();
                    var timer=Stopwatch.StartNew();
                    while(!p.WaitForExit(100)){
                        if(cancelled)throw new OperationCanceledException();
                        if(stdout.IsFaulted)stdout.GetAwaiter().GetResult();
                        if(stderr.IsFaulted)stderr.GetAwaiter().GetResult();
                        if(timer.ElapsedMilliseconds>=seconds*1000L)
                            throw new TimeoutException(L.T("超过运行时限。请检查网络、登录和工作目录。"));
                    }
                    if(!Wait(Task.WhenAll(stdout,stderr),3000))
                        throw new TimeoutException(L.Pick("子进程未关闭输出通道，已停止等待。","A child kept an output pipe open. Stopped waiting."));
                    if(p.ExitCode!=0){
                        string why=errors.ToString().Split('\n').LastOrDefault(x=>Regex.IsMatch(x,"^(ERROR:|fatal:|error:|Error:|.*[Uu]nauthorized)"))??L.T("请在终端核对该工具的登录、模型与权限。");
                        why=Regex.Replace(why,@"(https?://\S+|sk-\S+|Bearer\s+\S+)",L.T("[已隐藏]"));
                        throw new InvalidOperationException(Path.GetFileName(exe)+L.T(" 退出码 ")+p.ExitCode+" · "+Company.Cut(why,250));
                    }
                    return stream==null?output.ToString().Trim():stream.Reply();
                }finally{
                    try{End(p);}
                    finally{p.StandardOutput.Dispose();p.StandardError.Dispose();}
                }
            }
        }
        public string Git(string dir,string args){return Run(Find("git"),args,dir,"",90);}
        public string Call(Employee person,string dir,string prompt,bool write,bool roleplay=false,bool conversation=false){
            Company.Require(!roleplay || !write,L.T("酒馆不允许写入项目。"));
            Company.Require(ModelCatalog.Valid(person.Model),L.T("模型 ID 无效。"));
            string model=Quote(person.Model);
            string exe,args;
            bool codex=person.Engine=="Codex",events=codex && !roleplay && !conversation;
            switch(person.Engine){
                case "Codex":
                    if(!roleplay && !UseCli){
                        var reply=TryCodex(person.Model,dir,prompt,conversation?Access.Messages:write?Access.Write:Access.Read);
                        if(reply!=null)return reply;
                    }
                    exe=Find("codex");
                    args="exec --ephemeral --no-subagents --skip-git-repo-check --color never --model "+model+
                        (events?" --json":"")+(roleplay?" --ignore-user-config":"")+
                        (roleplay || conversation?" --disable shell_tool --disable unified_exec --disable apps --disable plugins":"")+
                        " --sandbox "+(write?"workspace-write":"read-only")+" -";
                    if(exe.EndsWith(".js")){args=Quote(exe)+" "+args;exe=Find("node");}
                    break;
                case "Claude Code":
                    exe=Find("claude");
                    args="-p --output-format text --model "+model+" --permission-mode "+(write?"acceptEdits":"plan");
                    break;
                case "Gemini CLI":
                    exe=Find("gemini");
                    args="--output-format text --model "+model+" --approval-mode "+(write?"auto_edit":"plan")+" -p \"Read the task from stdin.\"";
                    if(exe.EndsWith(".js")){args=Quote(exe)+" "+args;exe=Find("node");}
                    break;
                case "自定义 Harness":
                    exe=CustomExe();
                    args="--model "+model+" --sandbox "+(write?"workspace-write":"read-only");
                    break;
                default: throw new InvalidOperationException(L.T("执行器不可用。"));
            }
            Step=write?L.T("开发中"):L.T("思考中");
            string output=Execute(exe,args,dir,prompt,write?1800:360,codex,events);
            Company.Require(output.Length>0,L.T("模型没有返回内容。"));
            return output;
        }
        internal static string CustomExe(){
            string exe=Environment.GetEnvironmentVariable("COCO_HARNESS_EXE");
            Company.Require(!string.IsNullOrWhiteSpace(exe) && Path.IsPathRooted(exe) && exe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) && File.Exists(exe),L.T("请配置 COCO_HARNESS_EXE 绝对路径。"));
            return exe;
        }
    }
}
