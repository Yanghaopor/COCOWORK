namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Text;

    // Directory navigation stays inside the current buffer. No file is executed.
    internal sealed class Browser {
        public string Folder="",Title;
        public string[] Entries;
        public int Index,Skip;
        public Action<string> Select;
        public bool Cards;
        public string Current {get{return Entries.Length==0?"":Entries[Index];}}
        public void Load(string target){
            var items=target==""?Directory.GetLogicalDrives():
                Directory.EnumerateDirectories(target).OrderBy(Path.GetFileName,StringComparer.OrdinalIgnoreCase)
                .Concat(Select==null || Cards?Directory.EnumerateFiles(target).Where(p=>!Cards || p.EndsWith(".png",StringComparison.OrdinalIgnoreCase) || p.EndsWith(".json",StringComparison.OrdinalIgnoreCase)).OrderBy(Path.GetFileName,StringComparer.OrdinalIgnoreCase).AsEnumerable():Enumerable.Empty<string>()).ToArray();
            Index=Math.Max(0,Array.IndexOf(items,Folder));Skip=0;
            Entries=items;Folder=target;
        }
    }
    internal sealed partial class Dashboard {
        void Browse(string folder,Action<string> select,bool cards=false){
            var list=new Browser{Select=select,Cards=cards,Title=cards?L.T("选择角色卡"):select==null?L.T("目录与交付物"):L.T("选择工作目录")};
            string dir=folder.Trim().Trim('"');
            list.Load(Directory.Exists(dir)?Path.GetFullPath(dir):c.Root);
            browser=list;
        }
        void BrowserKey(string k){
            var v=browser;
            if(k=="Esc" || k=="Q"){browser=null;return;}
            if(k=="Home")v.Index=0;
            if(k=="End")v.Index=v.Entries.Length-1;
            int delta=k=="Down"?1:k=="Up"?-1:k=="PgUp"?3-end+top:k=="PgDn"?end-top-3:0;
            v.Index=UI.Limit(v.Index+delta,0,v.Entries.Length-1);
            if(k=="Space" && v.Select!=null && v.Folder!="" && !v.Cards){v.Select(v.Folder);browser=null;return;}
            if(k=="Y"){Copy(v.Current==""?v.Folder:v.Current);return;}
            if(k=="Left" || k=="Backspace"){
                if(v.Folder=="")return;
                var parent=Directory.GetParent(v.Folder);
                v.Load(parent==null?"":parent.FullName);
            }else if((k=="Enter" || k=="Right") && v.Current!=""){
                string path=v.Current;
                if(Directory.Exists(path)){v.Load(path);return;}
                if(v.Cards && File.Exists(path)){v.Select(path);browser=null;return;}
                Company.Require(v.Select==null && File.Exists(path),L.T("目录已移动或无法访问。"));
                using(var stream=File.OpenRead(path)){
                    Company.Require(stream.Length<=1024*1024,L.T("文件超过 1 MiB，按 Y 可以复制路径。"));
                    using(var reader=new StreamReader(stream,new UTF8Encoding(false,true),true)){
                        string text=reader.ReadToEnd();
                        Company.Require(text.IndexOf('\0')<0,L.T("该文件不是可显示的文本。"));
                        Info(Path.GetFileName(path),text);
                    }
                }
            }
        }
        void ShowBrowser(){
            var v=browser;
            int w=width-4,h=end-top-2;
            b.Text(2,top,w,v.Folder==""?L.T("本机驱动器"):v.Folder,UI.Success);
            b.Fill(2,top+2,w,h,UI.Panel);
            v.Skip=UI.Limit(v.Skip,Math.Max(0,v.Index-h+1),Math.Min(v.Index,Math.Max(0,v.Entries.Length-h)));
            for(int i=0;i<h && v.Skip+i<v.Entries.Length;i++){
                int index=v.Skip+i,y=top+2+i;
                string path=v.Entries[index];bool folder=Directory.Exists(path);
                if(index==v.Index)b.Fill(2,y,w,1,UI.Selected);
                b.Text(4,y,4,folder?"DIR":"   ",UI.Success);
                b.Text(9,y,w-9,v.Folder==""?path:Path.GetFileName(path),index==v.Index?UI.Accent:UI.Text);
                b.Hot(2,y,w,1,()=>{v.Index=index;Input("Enter");});
            }
            if(v.Entries.Length==0)b.Text(4,top+2,w-5,v.Cards?L.T("没有子目录或角色卡。"):v.Select==null?L.T("此目录为空"):L.T("没有子目录，按空格选择当前目录。"),UI.Dim);
            b.Scroll(width-3,top+2,h,v.Entries.Length,v.Skip,index=>v.Index=index);
            if(v.Cards)Hints("Enter",L.T("选择"),"Left",L.T("上级"),"Esc",L.T("取消"));
            else if(v.Select!=null)Hints("Space",L.T("选当前目录"),"Enter",L.T("进入"),"Left",L.T("上级"),"Esc",L.T("取消"));
            else Hints("Enter",L.T("查看"),"Left",L.T("上级"),"Y",L.T("复制路径"),"Esc",L.T("返回"));
        }
    }
}
