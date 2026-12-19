namespace Coco {
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Map=System.Collections.Generic.Dictionary<string,object>;

    internal sealed partial class AgentRun {
        // The stream and the final turn can carry the same item. Keep the
        // identifiers in memory only, never the shell input, output or diff.
        const int MaxEvents=2048,MaxPaths=128,MaxRows=12,MaxPathDisplay=96;
        readonly object evidenceGate=new object();
        readonly HashSet<string> completedItems=new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly List<string> commandRows=new List<string>(),fileRows=new List<string>();
        volatile int commands,commandErrors;
        int unknownExit,declined,failedPatches;
        bool limited;
        // Polling the task pane must not wait for file metadata on a slow drive.
        volatile string status="",summary="",detail="";
        public int Commands {get{return commands;}}
        public int CommandErrors {get{return commandErrors;}}
        public string EvidenceStatus {get{return status;}}
        public string EvidenceSummary {get{return summary;}}
        public string EvidenceDetail {get{return detail;}}

        static readonly Regex SensitiveFile=new Regex(
            @"(?i)(?:^|/)\.(?:git|ssh|aws|azure|gnupg|kube|coco|codex|claude)(?:/|$)"+
            @"|(?:^|[/._ -])(?:env|npmrc|netrc|pypirc|id_rsa|id_ed25519|pem|key|pfx|p12|jks|auth|cookies?)(?:$|[/._ -])"+
            @"|password|passwd|credential|secret|token|private|keystore|keychain|session|api[_ -]?key|bearer|(?:^|[/._ -])sk-|gh[pousr]_|github_pat_|AKIA|AIza|[a-z0-9_-]{40,}|密钥|密码|令牌|凭据|凭证|私钥|机密|隐私",
            RegexOptions.CultureInvariant);
        internal static bool SensitivePath(string relative){
            return string.IsNullOrWhiteSpace(relative) || relative.Any(char.IsControl) ||
                SensitiveFile.IsMatch(relative.Replace('\\','/'));
        }
        static string SafeChangePath(string dir,string raw){
            if(string.IsNullOrWhiteSpace(raw) || raw.Length>1024 || raw.Any(char.IsControl))return "";
            try{
                string root=Path.GetFullPath(dir).TrimEnd('\\')+"\\";
                raw=raw.Replace('/','\\');
                if(raw.StartsWith(@"\\?\",StringComparison.Ordinal) || raw.StartsWith(@"\\.\",StringComparison.Ordinal)
                    || raw.Split('\\').Contains("..") || raw.Length>1 && raw[1]==':' && (raw.Length<3 || raw[2]!='\\'))return "";
                string full=Path.GetFullPath(Path.Combine(root,raw));
                if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase))return "";
                string relative=full.Substring(root.Length).Replace('\\','/');
                if(SensitivePath(relative) ||
                    relative.Any(ch=>!char.IsLetterOrDigit(ch) && " ._-+/()[]".IndexOf(ch)<0))return "";
                // Do not follow an in-project junction into a different directory.
                string current=root;
                foreach(string part in relative.Split('/')){
                    if(part=="" || part.EndsWith(".") || part!=part.Trim())return "";
                    current=Path.Combine(current,part);
                    try{if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)return "";}
                    catch(FileNotFoundException){break;}
                    catch(DirectoryNotFoundException){break;}
                }
                return relative;
            }catch(ArgumentException){return "";}
            catch(NotSupportedException){return "";}
            catch(UnauthorizedAccessException){return "";}
            catch(System.Security.SecurityException){return "";}
            catch(IOException){return "";}
        }
        static string ShortPath(string path){
            return path.Length<=MaxPathDisplay?path:path.Substring(0,30)+"…"+path.Substring(path.Length-MaxPathDisplay+31);
        }
        static string CommandKind(Map item){
            var actions=Get(item,"commandActions") as IList;
            if(actions!=null && actions.Count==1){
                switch(Value(actions[0] as Map,"type")){
                    case "read":return L.Pick("读取文件","Read file");
                    case "listFiles":return L.Pick("列出文件","List files");
                    case "search":return L.Pick("搜索","Search");
                }
            }
            return L.Pick("本地命令","Local command");
        }
        void CommandResult(Map item,string state){
            object code=Get(item,"exitCode")??Get(item,"exit_code");
            bool known=code is int;
            commands++;
            if(state=="failed" || known && (int)code!=0)commandErrors++;
            else if(!known)unknownExit++;
            if(commandRows.Count==MaxRows){limited=true;return;}
            commandRows.Add("#"+commands+"  "+CommandKind(item)+"  ·  "+
                (known?L.Pick("退出码 ","Exit ")+code:L.Pick("未提供退出码","No exit code"))+
                (state=="failed"?L.Pick("  失败","  Failed"):""));
        }
        void FileResults(string dir,Map item){
            var changes=Get(item,"changes") as IList;
            if(changes==null)return;
            int inspected=0;
            foreach(var change in changes.OfType<Map>()){
                if(++inspected>MaxPaths*2 || paths.Count>=MaxPaths){limited=true;break;}
                var kind=Get(change,"kind") as Map;
                string type=kind==null?Value(change,"kind"):Value(kind,"type");
                string move=Value(kind,"move_path"),label;
                switch(type){
                    case "add":label=L.Pick("新增","Added");break;
                    case "delete":label=L.Pick("删除","Deleted");break;
                    case "update":label=move==""?L.Pick("修改","Updated"):L.Pick("移动","Moved");break;
                    default:continue;
                }
                string path=SafeChangePath(dir,Value(change,"path"));
                if(path=="")continue;
                string target=move==""?"":SafeChangePath(dir,move);
                if(move!="" && target=="")continue;
                if(!paths.Add(type+"\n"+path+"\n"+target))continue;
                if(fileRows.Count<MaxRows)fileRows.Add(label+"  "+ShortPath(path)+(target==""?"":" → "+ShortPath(target)));
                else limited=true;
            }
        }

        void ObserveItem(string dir,Map item){
            string type=Value(item,"type"),id=Value(item,"id"),state=Value(item,"status");
            bool command=type=="commandExecution" || type=="command_execution";
            if(!command && type!="fileChange" && type!="file_change")return;
            if(string.IsNullOrWhiteSpace(id) || id.Length>256 || state!="completed" && state!="failed" && state!="declined")return;
            lock(evidenceGate){
                if(completedItems.Count==MaxEvents)limited=true;
                else if(!completedItems.Add(id))return;
                else if(state=="declined")declined++;
                else if(command)CommandResult(item,state);
                else if(state=="failed")failedPatches++;
                else FileResults(dir,item);
                var fields=new List<string>();
                if(commands!=0)fields.Add(L.Pick("命令 ","Commands ")+commands);
                if(paths.Count!=0)fields.Add(L.Pick("文件变更 ","File changes ")+paths.Count);
                status=string.Join(" · ",fields);
                if(commandErrors!=0)fields.Add(L.Pick("命令未成功 ","Unsuccessful commands ")+commandErrors);
                if(unknownExit!=0)fields.Add(L.Pick("退出码未知 ","Unknown exits ")+unknownExit);
                if(failedPatches!=0)fields.Add(L.Pick("文件操作失败 ","Failed patches ")+failedPatches);
                if(declined!=0)fields.Add(L.Pick("拒绝执行 ","Declined ")+declined);
                if(limited && fields.Count!=0)fields.Add(L.Pick("记录已截断","Truncated"));
                summary=string.Join(" · ",fields);
                detail=summary==""?"":string.Join("\r\n",new[]{summary}.Concat(commandRows).Concat(fileRows));
            }
        }
    }
}
