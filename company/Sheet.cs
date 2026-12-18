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
        public Action Submit,Preview;
        public Field Active {get{return Fields[At];}}
        public Sheet(string title,string button,string note=""){Title=title;Button=button;Note=note;}
        public Field Text(string label,string data,int max,bool multi=false,string note=""){
            var f=new Field{Label=label,Text=data,Max=max,Multi=multi,Note=note};Fields.Add(f);return f;
        }
        public Field Choice(string label,string[] options,int index=0,string note=""){
            Company.Require(options.Length>0,"没有可选项。");
            var f=new Field{Label=label,Options=options,Index=Math.Max(index,0),Note=note};Fields.Add(f);return f;
        }
        public Field Flag(string label,bool on,string note=""){
            var f=Choice(label,new[]{"关闭","开启"},on?1:0,note);f.Flag=true;return f;
        }
        public Field Person(string label,IEnumerable<Employee> choices,int initial){
            var list=choices.ToList();
            Company.Require(list.Count>0,"请先招聘员工。");
            var f=Choice(label,list.Select(p=>p.ToString()).ToArray(),list.FindIndex(p=>p.Id==initial));
            f.Ids=list.Select(p=>p.Id).ToArray();return f;
        }
    }

    internal sealed partial class Dashboard {
        static bool AcceptKey(string k){return k=="F2" || k=="Ctrl+S" || k=="Ctrl+Enter";}
        void EditField(){
            var f=form.Active;
            if(f.Flag){f.Select(f.Index+1);return;}
            if(f.Options!=null){form.Picking=true;form.Pick=f.Index;}
            else form.Edit=new EditBuffer(f.Text,f.Multi,f.Max);
        }
        void FormKey(string k,string text){
            var d=form;var f=d.Active;
            if(d.Edit!=null){
                if(k=="Esc"){d.Edit=null;return;}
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
            if(k=="Esc"){form=null;return;}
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
            if(k=="Ctrl+V" && f.Options==null){EditField();d.Edit.Key("Ctrl+A","");d.Edit.Key(k,text);}
        }
        void ShowForm(){
            var d=form;var f=d.Active;
            int w=Math.Min(width-4,102),x=(width-w)/2;
            if(d.Picking){
                b.Text(x+1,top,w-12,f.Label,UI.Peach);
                b.Right(x+w-11,top,10,(d.Pick+1)+"/"+f.Options.Length);
                int count=f.Options.Length,h=Math.Max(1,end-top-2);
                int start=UI.Limit(d.Pick-h/2,0,count-h);
                b.Fill(x,top+2,w,h,UI.Side);
                for(int i=0;i<h && start+i<count;i++){
                    int j=start+i,y=top+2+i;
                    if(j==d.Pick)b.Fill(x,y,w,1,UI.Hover);
                    b.Text(x+2,y,w-4,(j==d.Pick?">  ":"   ")+f.Options[j],j==d.Pick?UI.Peach:UI.Text);
                    b.Hot(x,y,w,1,()=>{d.Pick=j;Input("Enter");});
                }
                b.Scroll(x+w-1,top+2,h,count,start);
                Hints("Enter","选定","Esc","取消","PgDn","下页","PgUp","上页");return;
            }
            if(d.Edit!=null){
                b.Text(x+1,top,w-17,f.Label,UI.Peach);
                b.Right(x+w-16,top,15,d.Edit.Value.Length+" / "+f.Max);
                int h=d.Edit.Multi?Math.Max(2,end-top-4):3;
                d.Edit.Draw(b,x,top+2,w,h,"在此输入"+f.Label);
                if(top+2+h<end)b.Text(x+1,top+2+h,w-2,f.Note!=""?f.Note:d.Edit.Multi?"Enter 换行，F2 完成编辑后返回表单。":"Enter 完成当前字段，Tab 编辑下一项。",UI.Dim);
                Hints("F2","完成编辑","Esc","取消","Ctrl+A","全选","Ctrl+V","粘贴","Ctrl+Y","复制");return;
            }
            var note=UI.Wrap(f.Note!=""?f.Note:d.Note,w-4).Take(Math.Max(1,Math.Min(4,(end-top)/4))).ToArray();
            int countRows=end-top-note.Length-2;
            int step=countRows>=d.Fields.Count*2 && height>=22?2:1;
            int visible=Math.Max(1,countRows/step);
            d.Top=UI.Limit(d.Top,Math.Max(0,d.At-visible+1),Math.Min(d.At,Math.Max(0,d.Fields.Count-visible)));
            int col=UI.Limit(d.Fields.Max(a=>UI.Len(a.Label))+5,12,Math.Min(28,w/2));
            b.Fill(x,top,w,Math.Min(visible,d.Fields.Count)*step,UI.Side);
            for(int i=0;i<visible && i+d.Top<d.Fields.Count;i++){
                int j=i+d.Top,y=top+i*step;
                var item=d.Fields[j];
                bool selected=j==d.At;
                if(selected){b.Fill(x,y,w,1,UI.Hover);b.Text(x+1,y,1,">",UI.Peach);}
                b.Text(x+3,y,col-4,item.Label,selected?UI.Peach:UI.Hint);
                string value=UI.One(item.Display);
                string prefix=item.Flag?(item.On?"[x] ":"[ ] "):item.Options!=null?"‹ ":"";
                string suffix=item.Options!=null && !item.Flag?" ›":"";
                b.Text(x+col,y,w-col-2,prefix+(value==""?"未填写":value)+suffix,value==""?UI.Dim:item.Flag && item.On?UI.Mint:UI.Text);
                b.Hot(x,y,w,step,()=>{d.At=j;EditField();});
            }
            b.Scroll(x+w-1,top,visible*step,d.Fields.Count*step,d.Top*step);
            for(int i=0;i<note.Length;i++)b.Text(x+1,end-note.Length-1+i,w-2,note[i],UI.Hint);
            bool folder=f.Folder || f.File;
            b.Text(x+1,end,w-2,(d.At+1)+" / "+d.Fields.Count+"    上下选择    "+(f.File?"B 浏览文件":folder?"B 浏览目录":f.Flag?"空格切换":f.Options!=null?"左右切换":"Enter 编辑"),UI.Dim);
            if(folder)Hints("F2",d.Button,"B","浏览","Enter","输入","Esc","返回");
            else Hints("F2",d.Button,"Enter",f.Options==null?"编辑":"选择","Esc","返回","Tab","下一项");
        }
    }
}
