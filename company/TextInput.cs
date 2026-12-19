namespace Coco {
    using System;
    using System.Linq;
    using System.Runtime.InteropServices;
    using System.Collections.Generic;

    internal static class Clip {
        [DllImport("kernel32.dll")]static extern IntPtr GetConsoleWindow();
        [DllImport("user32.dll")]static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")]static extern bool CloseClipboard();
        [DllImport("user32.dll")]static extern bool EmptyClipboard();
        [DllImport("user32.dll")]static extern IntPtr GetClipboardData(uint type);
        [DllImport("user32.dll")]static extern IntPtr SetClipboardData(uint type,IntPtr data);
        [DllImport("kernel32.dll")]static extern IntPtr GlobalAlloc(uint flags,UIntPtr size);
        [DllImport("kernel32.dll")]static extern IntPtr GlobalLock(IntPtr data);
        [DllImport("kernel32.dll")]static extern bool GlobalUnlock(IntPtr data);
        [DllImport("kernel32.dll")]static extern IntPtr GlobalFree(IntPtr data);
        const int UnicodeText=13;
        static void Open(){Company.Require(OpenClipboard(GetConsoleWindow()),L.T("暂时无法访问剪贴板。"));}
        public static string Read(){
            Open();
            try{
                IntPtr data=GetClipboardData(UnicodeText);
                Company.Require(data!=IntPtr.Zero,L.T("剪贴板没有文本。"));
                IntPtr p=GlobalLock(data);
                Company.Require(p!=IntPtr.Zero,L.T("无法读取剪贴板。"));
                try{return Marshal.PtrToStringUni(p);}finally{GlobalUnlock(data);}
            }finally{CloseClipboard();}
        }
        public static void Write(string text){
            string s=text.Replace("\r\n","\n").Replace("\n","\r\n")+"\0";
            var data=GlobalAlloc(2,(UIntPtr)(s.Length*2));
            Company.Require(data!=IntPtr.Zero,L.T("文本过长，无法复制。"));
            try{
                IntPtr p=GlobalLock(data);
                Company.Require(p!=IntPtr.Zero,L.T("无法复制文本。"));
                try{Marshal.Copy(s.ToCharArray(),0,p,s.Length);}finally{GlobalUnlock(data);}
                Open();
                try{
                    Company.Require(EmptyClipboard() && SetClipboardData(UnicodeText,data)!=IntPtr.Zero,L.T("剪贴板写入失败。"));
                    data=IntPtr.Zero;
                }finally{CloseClipboard();}
            }finally{if(data!=IntPtr.Zero)GlobalFree(data);}
        }
    }

    internal sealed class EditBuffer {
        public string Value {get;private set;}
        public int Pos {get;private set;}
        public readonly bool Multi;
        public readonly int Max;
        bool all;
        int top,width=60;
        readonly List<int> starts=new List<int>();
        public EditBuffer(string text,bool multi,int max){
            Multi=multi;Max=max;Value=UI.Clean(text,multi);Pos=Value.Length;
        }
        int Layout(){
            starts.Clear();starts.Add(0);
            int row=0;
            for(int i=0;i<Value.Length;){
                int j=UI.Break(Value,i,width);
                if(j==Value.Length)break;
                i=j+(Value[j]=='\n'?1:0);
                starts.Add(i);if(i<=Pos)row++;
            }
            return row;
        }
        string Line(int i){
            int end=i+1<starts.Count?starts[i+1]:Value.Length;
            return Value.Substring(starts[i],end-starts[i]).TrimEnd('\n');
        }
        void Replace(string s){
            if(s.Length+(all?0:Value.Length)>Max)throw new InvalidOperationException(L.T("当前字段最多 ")+Max+L.T(" 字。"));
            if(all){Pos=0;Value="";all=false;}
            Value=Value.Insert(Pos,s);Pos+=s.Length;
        }
        public void Key(string k,string text){
            if(k=="Ctrl+A"){all=true;return;}
            if(k=="Ctrl+V"){Replace(UI.Clean(Clip.Read(),Multi));return;}
            if(k=="Ctrl+Y"){Clip.Write(Value);return;}
            if(k=="Backspace" || k=="Delete"){
                if(all){Replace("");return;}
                if(k=="Backspace" && Pos>0){int start=UI.Retreat(Value,Pos);Value=Value.Remove(start,Pos-start);Pos=start;}
                if(k=="Delete" && Pos<Value.Length)Value=Value.Remove(Pos,UI.Advance(Value,Pos)-Pos);
                return;
            }
            if(k=="Enter" || k=="Shift+Enter"){if(Multi)Replace("\n");return;}
            if(text.Length>0 && !k.StartsWith("Ctrl+")){Replace(UI.Clean(text,Multi));return;}
            all=false;
            if(k=="Left" && Pos>0)Pos=UI.Retreat(Value,Pos);
            if(k=="Right" && Pos<Value.Length)Pos=UI.Advance(Value,Pos);
            if(k=="Home")Pos=Pos==0?0:Value.LastIndexOf('\n',Pos-1)+1;
            if(k=="End"){int end=Value.IndexOf('\n',Pos);Pos=end<0?Value.Length:end;}
            if(k=="Up" || k=="Down"){
                int row=Layout(),next=UI.Limit(row+(k=="Up"?-1:1),0,starts.Count-1);
                int col=UI.Len(Value.Substring(starts[row],Pos-starts[row]));
                int offset=UI.Break(Line(next),0,col);
                if(next+1<starts.Count && starts[next]+offset==starts[next+1])offset=UI.Retreat(Line(next),offset);
                Pos=starts[next]+offset;
            }
        }
        void Place(int row,int column){
            row=UI.Limit(row,0,starts.Count-1);
            string line=Line(row);
            int offset=UI.Break(line,0,Math.Max(0,column));
            if(row+1<starts.Count && starts[row]+offset==starts[row+1] && offset>0)offset=UI.Retreat(line,offset);
            Pos=starts[row]+offset;all=false;
        }
        public void Draw(Board b,int x,int y,int w,int h,string placeholder){
            width=Math.Max(2,w-3);
            int row=Layout();
            top=UI.Limit(top,Math.Max(0,row-h+1),Math.Min(row,Math.Max(0,starts.Count-h)));
            b.Fill(x,y,w,h,UI.Field);
            for(int r=top;r<starts.Count && r<top+h;r++)
                b.Text(x+1,y+r-top,width,Line(r),all?UI.Canvas:UI.Text,all?UI.Bright:UI.Field);
            if(Value=="")b.Text(x+1,y,width,placeholder,UI.Dim);
            b.Pointer(x,y,w,h,(col,r)=>Place(r+top,col-1));
            b.Scroll(x+w-1,y,h,starts.Count,top,index=>Place(index,0));
            b.CursorX=x+1+UI.Len(Value.Substring(starts[row],Pos-starts[row]));
            b.CursorY=y+row-top;
        }
    }
    internal sealed partial class Dashboard {
        void Copy(string s){Clip.Write(s);Toast(L.T("已复制到剪贴板。"));}
    }
}
