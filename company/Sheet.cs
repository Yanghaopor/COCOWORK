namespace Coco {
    using System;
    using System.Linq;
    using System.Collections.Generic;

    internal sealed class Field {
        public string Label,Text,Note;
        public string[] Options;
        public int[] Ids;
        public int Index,Max;
        public bool Multi,Folder,Flag,File;
        public Action Changed;
        public Field Engine;
        public string Caption {get{return Options==null?Text:Option(Index);}}
        public string Option(int index){
            return Options==AgentRun.Engines || Options==Company.WorkKinds?L.T(Options[index]):Options[index];
        }
        public int Id {get{return Ids[Index];}}
        public bool On {get{return Index==1;}}
        public string Display {get{return Options==null?Text:Options[Index];}}
        public void Select(int index){
            Index=(index+Options.Length)%Options.Length;
            if(Changed!=null)Changed();
        }
    }
    internal sealed class Sheet {
        public string Title,Button,Note;
        public readonly List<Field> Fields=new List<Field>();
        public int At,Top;
        public bool Picking;
        public int Pick;
        public EditBuffer Edit;
        public Action Submit,Preview,CreateTask;
        public Sheet Parent;
        public Field Active {get{return Fields[At];}}
        public Sheet(string title,string button,string note=""){Title=title;Button=button;Note=note;}
        public Field Text(string label,string data,int max,bool multi=false,string note=""){
            var f=new Field{Label=label,Text=data,Max=max,Multi=multi,Note=note};Fields.Add(f);return f;
        }
        public Field Choice(string label,string[] options,int index=0,string note=""){
            Company.Require(options.Length>0,L.T("没有可选项。"));
            var f=new Field{Label=label,Options=options,Index=Math.Max(index,0),Note=note};Fields.Add(f);return f;
        }
        public Field Flag(string label,bool on,string note=""){
            var f=Choice(label,new[]{L.T("关闭"),L.T("开启")},on?1:0,note);f.Flag=true;return f;
        }
        public Field Person(string label,IEnumerable<Employee> choices,int initial){
            var list=choices.ToList();
            Company.Require(list.Count>0,L.T("请先招聘员工。"));
            var f=Choice(label,list.Select(p=>p.ToString()).ToArray(),list.FindIndex(p=>p.Id==initial));
            f.Ids=list.Select(p=>p.Id).ToArray();return f;
        }
    }

    internal sealed partial class Dashboard {
        static bool AcceptKey(string k){return k=="F2" || k=="Ctrl+S" || k=="Ctrl+Enter";}
        void EditField(){
            var f=form.Active;
            if(f.Engine!=null){LoadModels();return;}
            if(f.Flag){f.Select(f.Index+1);return;}
            if(f.Options!=null){form.Picking=true;form.Pick=f.Index;}
            else form.Edit=new EditBuffer(f.Text,f.Multi,f.Max);
        }
        void FormKey(string k,string text){
            var d=form;var f=d.Active;
            if(models!=null){ModelKey(k);return;}
            if(d.Edit!=null){
                if(k=="Esc"){d.Edit=null;return;}
                if(k=="F6" && d.CreateTask!=null){
                    f.Text=d.Edit.Value;d.CreateTask();return;
                }
                if(AcceptKey(k) || k=="Enter" && !d.Edit.Multi || k=="Tab"){
                    f.Text=d.Edit.Value;d.Edit=null;
                    if(k=="Tab")d.At=(d.At+1)%d.Fields.Count;
                    return;
                }
                d.Edit.Key(k,text);return;
            }
            if(k=="0"){AudioKey(k);return;}
            if(d.Picking){
                int count=f.Options.Length;
                if(k=="Esc")d.Picking=false;
                if(k=="Enter"){f.Select(d.Pick);d.Picking=false;return;}
                int n=k=="Up"?-1:k=="Down"?1:k=="PgDn"?end-top-3:k=="PgUp"?3-end+top:0;
                d.Pick=UI.Limit(d.Pick+n,0,count-1);
                if(k=="Home")d.Pick=0;
                if(k=="End")d.Pick=count-1;
                return;
            }
            if(k=="Esc"){form=d.Parent;return;}
            if(k=="F6" && d.CreateTask!=null){d.CreateTask();return;}
            if(k=="M" && f.Engine!=null){ModelKey(k);return;}
            if(k=="T" && d.Preview!=null){d.Preview();return;}
            if(AcceptKey(k)){
                d.Submit();
                if(form==d)form=null;
                return;
            }
            if((k=="B" || k=="Space") && (f.Folder || f.File)){Browse(f.Text,path=>f.Text=path,f.File);return;}
            if(k=="Enter" || k=="Space"){EditField();return;}
            if(k=="Left" || k=="Right"){
                if(f.Options!=null)f.Select(f.Index+(k=="Left"?-1:1));return;
            }
            if(k=="Up" || k=="Shift+Tab")d.At=(d.At+d.Fields.Count-1)%d.Fields.Count;
            if(k=="Down" || k=="Tab")d.At=(d.At+1)%d.Fields.Count;
            if(k=="Home")d.At=0;
            if(k=="End")d.At=d.Fields.Count-1;
            if(k=="Ctrl+V" && f.Options==null){d.Edit=new EditBuffer(f.Text,f.Multi,f.Max);d.Edit.Key("Ctrl+A","");d.Edit.Key(k,text);}
        }
        void ShowForm(){
            if(models!=null){ShowModels();return;}
            var d=form;var f=d.Active;
            int w=Math.Min(width-4,102),x=(width-w)/2;
            if(d.Picking){
                b.Heading(x+1,top,w-12,f.Label,UI.Accent);
                b.Right(x+w-11,top,10,(d.Pick+1)+"/"+f.Options.Length);
                int count=f.Options.Length,h=Math.Max(1,end-top-2);
                int start=UI.Limit(d.Pick-h/2,0,count-h);
                b.Fill(x,top+2,w,h,UI.Panel);
                for(int i=0;i<h && start+i<count;i++){
                    int j=start+i,y=top+2+i;
                    b.Option(x,y,w,j,f.Option(j),j==d.Pick,j==f.Index);
                    b.Hot(x,y,w,1,()=>{d.Pick=j;Input("Enter");});
                }
                b.Scroll(x+w-1,top+2,h,count,start,index=>d.Pick=index);
                Hints("Enter",L.T("选定"),"Esc",L.T("取消"),"PgDn",L.T("下页"),"PgUp",L.T("上页"));return;
            }
            if(d.Edit!=null){
                b.Heading(x+1,top,w-17,f.Label,UI.Accent);
                b.Right(x+w-16,top,15,d.Edit.Value.Length+" / "+f.Max);
                int h=d.Edit.Multi?Math.Max(2,end-top-4):3;
                d.Edit.Draw(b,x,top+2,w,h,L.T("在此输入")+f.Label);
                if(top+2+h<end)b.Text(x+1,top+2+h,w-2,f.Note!=""?f.Note:d.Edit.Multi?L.T("Enter 换行，F2 完成编辑后返回表单。"):L.T("Enter 完成当前字段，Tab 编辑下一项。"),UI.Dim);
                var controls=new List<string>{"F2",L.T("完成编辑")};
                if(d.CreateTask!=null)controls.AddRange(new[]{"F6",L.Pick("转为任务","Create task")});
                controls.AddRange(new[]{"Esc",L.T("取消"),"Ctrl+A",L.T("全选"),"Ctrl+V",L.T("粘贴"),"Ctrl+Y",L.T("复制")});
                Hints(controls.ToArray());return;
            }
            var note=UI.Wrap(f.Note!=""?f.Note:d.Note,w-4).Take(Math.Max(1,Math.Min(4,(end-top)/4))).ToArray();
            int countRows=end-top-note.Length-2;
            int step=countRows>=d.Fields.Count*2 && height>=22?2:1;
            int visible=Math.Max(1,countRows/step);
            d.Top=UI.Limit(d.Top,Math.Max(0,d.At-visible+1),Math.Min(d.At,Math.Max(0,d.Fields.Count-visible)));
            bool numbered=w>=60;
            int left=numbered?6:2;
            int col=UI.Limit(d.Fields.Max(a=>UI.Len(a.Label))+left+3,numbered?22:12,Math.Min(32,w/2));
            for(int i=0;i<visible && i+d.Top<d.Fields.Count;i++){
                int j=i+d.Top,y=top+i*step;
                var item=d.Fields[j];
                bool selected=j==d.At;
                if(selected)b.Fill(x,y,col-1,1,UI.Panel);
                b.Fill(x+col,y,w-col-1,1,selected?UI.Selected:UI.Panel);
                if(numbered)b.Tag(x,y,(j+1).ToString("00"),selected?UI.Red:UI.Field,selected?UI.On:UI.Dim);
                else if(selected)b.Fill(x,y,1,1,UI.Red);
                b.Text(x+left,y,col-left-1,item.Label,selected?UI.Accent:UI.Hint,-1,selected);
                string value=UI.One(item.Caption);
                bool picker=item.Options!=null || item.Engine!=null;
                string prefix=item.Flag?(item.On?"[x] ":"[ ] "):picker?"‹ ":"";
                string suffix=picker && !item.Flag?" ›":"";
                bool browse=item.Folder || item.File;
                b.Text(x+col+2,y,w-col-(browse?13:5),prefix+(value==""?L.T("未填写"):value)+suffix,value==""?UI.Dim:item.Flag && item.On?UI.Success:UI.Text);
                b.Hot(x,y,w,step,()=>{d.At=j;EditField();});
                if(browse){
                    b.Tag(x+w-10,y,L.Pick("浏览","Browse"),UI.Field,UI.Success);
                    b.Hot(x+w-10,y,9,1,()=>{d.At=j;Input("B");});
                }
            }
            b.Scroll(x+w-1,top,visible*step,d.Fields.Count*step,d.Top*step,index=>d.At=index/step);
            int noteY=Math.Min(top+Math.Min(visible,d.Fields.Count)*step+1,end-note.Length-1);
            if(step>1)b.Line(x,noteY-1,w-1);
            for(int i=0;i<note.Length;i++)b.Text(x+1,noteY+i,w-2,note[i],UI.Hint);
            bool folder=f.Folder || f.File;
            b.Text(x+1,end,w-2,(d.At+1)+" / "+d.Fields.Count+L.T("    上下选择    ")+(f.File?L.T("B 浏览文件"):folder?L.T("B 浏览目录"):f.Flag?L.T("空格切换"):f.Options!=null?L.T("左右切换"):f.Engine!=null?L.Pick("Enter 模型列表","Enter models"):L.T("Enter 编辑")),UI.Dim);
            if(f.Engine!=null)Hints("F2",d.Button,"Enter",L.Pick("模型列表","Models"),"M",L.Pick("手动输入","Enter ID"),"Esc",L.T("返回"));
            else if(folder)Hints("F2",d.Button,"B",L.T("浏览"),"Enter",L.T("输入"),"Esc",L.T("返回"));
            else Hints("F2",d.Button,"Enter",f.Options==null?L.T("编辑"):L.T("选择"),"Esc",L.T("返回"),"Tab",L.T("下一项"));
        }
    }
}
