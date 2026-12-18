namespace Coco {
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using System.IO;

    internal sealed class ToolRow {
        public string Key="",Name="",Current="",Latest="",Source="",State="";
        public bool Ready=false;
    }
    internal sealed partial class Dashboard {
        Task<string> scan;
        AgentRun checker;
        ToolRow[] inventory;
        string failed="";
        int toolIndex;
        public Action Review;
        internal static string PowerShell {get{return Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");}}
        internal static string VersionArgs(string root,string mode){
            return "-NoProfile -NoLogo -ExecutionPolicy RemoteSigned -File "+AgentRun.Quote(Path.Combine(root,"CliUpdates.ps1"))+" -Mode "+mode;
        }
        public void ScanVersions(){
            if(scan!=null)return;
            failed="";
            checker=new AgentRun();
            var run=checker;
            scan=Task.Run(()=>run.Run(PowerShell,VersionArgs(c.Root,"Inventory"),c.Root,"",70));
        }
        bool FinishScan(){
            if(scan==null || !scan.IsCompleted)return false;
            try{
                var rows=Company.Json().Deserialize<ToolRow[]>(scan.GetAwaiter().GetResult());
                Company.Require(rows!=null && rows.Length==c.Catalog.Count && rows.All(r=>r!=null && !string.IsNullOrEmpty(r.Name)),"工具清单不完整。");
                inventory=rows.OrderByDescending(r=>r.Ready).ThenBy(r=>r.State=="未安装").ToArray();
                toolIndex=0;
                if(page!=8 && !Modal && writing==null && inventory.Any(r=>r.Ready)){
                    var updates=inventory.Where(r=>r.Ready).Select(r=>r.Name+" "+r.Current+" → "+r.Latest);
                    Toast("8 查看更新   "+string.Join("   ",updates));
                }
            }catch(Exception ex){failed=ex.Message;inventory=null;}
            finally{scan=null;checker=null;}
            return true;
        }
        void StopScan(){
            if(scan==null)return;
            checker.Cancel();
            try{scan.GetAwaiter().GetResult();}
            catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.Message);}
        }
        string VersionStatus {get{
            if(scan!=null)return "CLI 检查中";
            if(failed!="")return "CLI 检查失败";
            if(inventory==null)return "8  CLI 版本";
            return "CLI 可更新 "+inventory.Count(r=>r.Ready);
        }}
        void VersionKey(string k){
            if(k=="R" || k=="F5"){ScanVersions();return;}
            if(inventory==null || scan!=null)return;
            if(k=="U" || k=="Enter"){
                Company.Require(inventory.Any(r=>r.Ready),"没有符合条件的更新。");
                Company.Require(!c.Busy,"请在没有员工运行时更新。");
                Review();ScanVersions();return;
            }
            toolIndex=UI.Limit(Scrolled(toolIndex,k),0,inventory.Length-1);
        }
        void VersionPage(){
            int w=width-4,h=end-top;
            b.Text(2,top,w-17,"开发工具  /  版本差异",UI.Text);
            b.Right(width-20,top,18,VersionStatus,UI.Peach);
            if(scan!=null){
                b.Center(2,top+h/2,w,"正在检查本机工具和发布版本 "+"|/-\\"[(frame/3)%4],UI.Mint);
            }else if(inventory==null){
                b.Center(2,top+h/2,w,failed==""?"按 R 检查安装情况":failed,UI.Hint);
            }else{
                bool compact=w<72;
                int step=compact?2:1;
                int y=top+3,rows=Math.Max(1,(end-y-1)/step),start=UI.Limit(toolIndex-rows/2,0,inventory.Length-rows);
                int name=Math.Min(w/4,26),size=(w-name-18)/2;
                b.Text(3,top+2,w-2,"名称",UI.Dim);
                if(!compact){
                    b.Text(2+name,top+2,size,"本机",UI.Dim);
                    b.Text(2+name+size,top+2,size,"最新",UI.Dim);
                }
                b.Text(width-19,top+2,16,"状态",UI.Dim);
                b.Fill(2,y,w,step*rows,UI.Side);
                for(int i=0;i<rows && start+i<inventory.Length;i++){
                    var r=inventory[start+i];
                    int a=y+i*step,index=start+i;
                    if(index==toolIndex)b.Fill(2,a,w,step,UI.Hover);
                    b.Text(3,a,(compact?w-18:name)-2,r.Name,r.State=="未安装"?UI.Dim:UI.Text);
                    string from=r.Current==""?"-":r.Current,to=r.Latest==""?"-":r.Latest;
                    if(compact)b.Text(3,a+1,w-2,from+"  →  "+to,UI.Dim);
                    else{
                        b.Text(2+name,a,size-1,from,UI.Hint);
                        b.Text(2+name+size,a,size-1,to,r.Ready?UI.Peach:UI.Hint);
                    }
                    b.Text(width-19,a,16,r.State,UI.State(r.State));
                    b.Hot(2,a,w,step,()=>toolIndex=index);
                }
                b.Scroll(width-3,y,step*rows,step*inventory.Length,step*start);
                var current=inventory[toolIndex];
                b.Text(2,end-1,w,current.Name+"   /   "+current.Source+"   "+current.Current+" → "+current.Latest,UI.Dim);
            }
            b.Text(2,end,w,"仅检查。按 U 重新核对清单，按 Y 确认后才会安装。",UI.Hint);
            Hints("R","重新检查","U","核对更新","Esc","返回");
        }
    }
}
