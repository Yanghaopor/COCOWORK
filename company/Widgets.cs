namespace Coco {
    using System;
    using System.Linq;
    using System.Text;
    using System.Collections.Generic;

    internal static class UI {
        public const int Ink=0x12151D,Side=0x1B202C,Block=0x242A38,Hover=0x2E3545,Line=0x384154,
            Text=0xF3F2ED,Hint=0xB5BED0,Dim=0x909CB4,Peach=0xFFAD83,Mint=0x82DEBD,
            Rose=0xFF918E,Blue=0x9ABEFF,Gold=0xEFCB8A,Lilac=0xC7AFFE,On=0x18191E,
            Warm=0x46302D,Cool=0x233D3D,Ocean=0x23314B;
        static readonly int[] tones={Peach,Mint,Blue,Lilac,Gold,Rose};
        public static int Tone(int id){return tones[id%tones.Length];}
        public static int Limit(int n,int min,int max){return Math.Max(min,Math.Min(n,max));}
        public static int Len(string s){return Screen.Length(s??"");}
        public static string One(string s){return Clean(s,false).Trim();}
        // Neither the model nor a filename can issue instructions to the terminal.
        public static string Clean(string s,bool multiline){
            if(string.IsNullOrEmpty(s))return "";
            var b=new StringBuilder(s.Length);
            for(int i=0;i<s.Length;i++){
                char ch=s[i];
                if(ch=='\r' && i+1<s.Length && s[i+1]=='\n')continue;
                if(ch=='\r'||ch=='\n'){b.Append(multiline?'\n':' ');continue;}
                if(ch=='\t'){b.Append("  ");continue;}
                if(char.IsControl(ch)||(ch>=0x202A && ch<=0x202E)||(ch>=0x2066 && ch<=0x2069))continue;
                if(char.IsSurrogatePair(s,i)){b.Append(ch).Append(s[++i]);continue;}
                b.Append(char.IsSurrogate(ch)?'\uFFFD':ch);
            }
            return b.ToString();
        }
        public static int Advance(string s,int index){
            int next=index+(char.IsSurrogatePair(s,index)?2:1);
            while(next<s.Length && Screen.Cells(s[next])==0 && s[next]!='\u200D')next++;
            return next;
        }
        public static int Retreat(string s,int index){
            int i=index-1;
            while(i>0 && Screen.Cells(s[i])==0 && s[i]!='\u200D')i--;
            return i>0 && char.IsSurrogatePair(s,i-1)?i-1:i;
        }
        public static int Break(string s,int start,int width){
            int i=start,n=0;
            while(i<s.Length && s[i]!='\n'){
                int cp=char.IsSurrogatePair(s,i)?char.ConvertToUtf32(s,i):s[i];
                n+=Screen.Cells(cp);
                if(n>width)break;
                i=Advance(s,i);
            }
            return i;
        }
        public static string Fit(string text,int width){
            if(width<=0 || string.IsNullOrEmpty(text))return "";
            var s=Clean(text,false);
            if(Break(s,0,width)==s.Length)return s;
            return s.Substring(0,Break(s,0,width-1))+"…";
        }
        public static IEnumerable<string> Wrap(string text,int width){
            width=Math.Max(2,width);
            foreach(var para in Clean(text,true).Split('\n')){
                if(para.Length==0)yield return "";
                for(int i=0;i<para.Length;){
                    int j=Break(para,i,width);
                    if(j<para.Length && j>i+2){
                        if("，。；！？：、）》】”’".IndexOf(para[j])>=0)j=Retreat(para,j);
                        else if(para[j]<128 && char.IsLetterOrDigit(para[j]) && para[j-1]<128){
                            int space=para.LastIndexOf(' ',j-1,j-i);
                            if(space>i+(j-i)/2)j=space+1;
                        }
                    }
                    yield return para.Substring(i,j-i);
                    i=j;
                }
            }
        }
        public static string Time(string time){
            DateTime d;if(!DateTime.TryParse(time,out d))return time;
            if(d.Date==DateTime.Today)return d.ToString("HH:mm");
            if(d.Date==DateTime.Today.AddDays(-1))return "昨天";
            return d.ToString(d.Year==DateTime.Today.Year?"MM/dd":"yy/MM/dd");
        }
        public static string Day(string time){
            DateTime d;if(!DateTime.TryParse(time,out d))return time;
            return d.ToString("MM 月 dd 日")+"  周"+"日一二三四五六"[(int)d.DayOfWeek];
        }
        public static string Clock(string stamp){return stamp.Length>=16?stamp.Substring(11,5):stamp;}
        public static int State(string value){
            switch(value){
                case "待老板":case "待上级":case "待交接":case "可更新":return Peach;
                case "失败":case "中断":case "前置终止":case "否决":return Rose;
                case "完成":case "已是最新":return Mint;
                case "执行中":case "审批中":return Blue;
                default:return Hint;
            }
        }
    }

    internal sealed class Board {
        public readonly Screen Screen;
        public readonly int W,H;
        public int CursorX=-1,CursorY;
        readonly List<Area> areas=new List<Area>();
        readonly Action<string> key;
        sealed class Area {
            public int X,Y,Width,Height;
            public Action Hit;
        }
        public Board(int w,int h,Action<string> input){
            W=w;H=h;key=input;Screen=new Screen(w,h);Fill(0,0,w,h,UI.Ink);
        }
        public Board(Screen rendered){Screen=rendered;W=rendered.Width;H=rendered.Height;}
        public void Fill(int x,int y,int w,int h,int bg){
            int l=Math.Max(0,x),t=Math.Max(0,y);
            int a=Math.Min(W,x+w)-l,b=Math.Min(H,y+h)-t;
            if(a>0 && b>0)Screen.Fill(l,t,a,b,bg);
        }
        public void Pixel(int x,int y,int color){
            if(x>=0 && x<W && y>=0 && y<H*2)Screen.Pixels[y,x]=color;
        }
        public void Line(int x,int y,int w,int color=UI.Line){
            for(int i=0;i<w;i++)Pixel(x+i,y*2+1,color);
        }
        public void Rule(int x,int y,int w,int color=UI.Line){
            Text(x,y,w,new string('─',Math.Max(0,w)),color);
        }
        public void Logo(int x,int y){
            for(int a=0;a<4;a++)for(int j=0;j<5;j++)for(int i=0;i<3;i++){
                if(i==0 || j==0 || j==4 || (i==2 && a%2==1))Pixel(x+4*a+i,y*2+j,UI.Peach);
            }
        }
        public void Text(int x,int y,int w,string text,int fg=UI.Text,int bg=-1){
            if(x<0 || y<0 || x>=W || y>=H)return;
            string value=UI.Fit(text,Math.Min(W-x,w));
            if(value.Length!=0)Screen.Write(x,y,value,fg,bg<0?Screen.Pixels[y*2,x]:bg);
        }
        public void Right(int x,int y,int w,string s,int fg=UI.Hint,int bg=-1){
            string text=UI.Fit(s,w);Text(x+w-UI.Len(text),y,w,text,fg,bg);
        }
        public void Center(int x,int y,int w,string s,int fg=UI.Hint,int bg=-1){
            string text=UI.Fit(s,w);Text(x+(w-UI.Len(text))/2,y,w,text,fg,bg);
        }
        public void Hot(int x,int y,int w,int h,Action go){
            areas.Add(new Area{X=x,Y=y,Width=w,Height=h,Hit=go});
        }
        public void Click(int x,int y){
            var a=areas.LastOrDefault(p=>p.X<=x && x<p.X+p.Width && p.Y<=y && y<p.Y+p.Height);
            if(a!=null)a.Hit();
        }
        public void Tag(int x,int y,string label,int bg,int fg=UI.On,string action=null){
            int n=UI.Len(label)+2;
            Text(x,y,n," "+label+" ",fg,bg);
            if(action!=null)Hot(x,y,n,1,()=>key(action));
        }
        public void Keys(int x,int y,int w,int bg,params string[] pairs){
            int start=x;
            for(int i=0;i<pairs.Length-1;i+=2){
                string k=pairs[i],caption=pairs[i+1];
                int kw=UI.Len(k)+2,n=kw+1+UI.Len(caption);
                if(x+n>start+w)continue;
                Tag(x,y,k,UI.Hover,UI.Peach);
                Text(x+kw+1,y,n-kw-1,caption,UI.Hint,bg);
                Hot(x,y,n,1,()=>key(k));x+=n+2;
            }
        }
        public void Scroll(int x,int y,int height,int count,int start){
            if(height<1 || count<=height)return;
            int size=Math.Max(1,height*height/count),offset=(height-size)*start/(count-height);
            Fill(x,y,1,height,UI.Block);Fill(x,y+offset,1,size,UI.Line);
        }
        public void Face(Company c,int id,int x,int y,bool compact=false,int rise=0){
            var p=c.Get(id);
            if(p==null){
                string[] boss={"#...#...#","##.###.##","#########",".#######.",".#######."};
                for(int j=0;j<boss.Length;j++)for(int i=0;i<boss[j].Length;i++)
                    if(boss[j][i]=='#')Pixel(x+i+(compact?0:3),y*2+j+(compact?0:2),UI.Peach);
                return;
            }
            Portrait(c.Sprite(p),x,y,compact,rise);
        }
        public void Portrait(Actor a,int x,int y,bool compact,int rise=0){
            int step=compact?2:1;
            for(int i=0;i<16;i+=step)for(int j=0;j<10;j+=step){
                int rgb=a.Sprite[j,i];if(rgb>=0)Pixel(x+i/step,y*2+j/step-rise,rgb);
            }
        }
        public void Stamp(int x,int y,int color){
            string[] mark={"..########..",".##########.","############","###..##..###","###..##..###",
                "############",".##########.","..####......","..##........"};
            for(int j=0;j<mark.Length;j++)for(int i=0;i<12;i++)
                if(mark[j][i]=='#')Pixel(x+i,y*2+j,color);
        }
    }

    internal sealed class ListState {
        public int Id,Top,Scroll;
        public bool Detail;
        public int Pick(int[] ids,int move=0){
            int i=Array.IndexOf(ids,Id);
            if(i<0)i=0;
            if(move!=0){i=UI.Limit(i+move,0,ids.Length-1);Scroll=0;}
            int next=ids.Length==0?0:ids[i];
            if(Id!=next)Scroll=0;
            Id=next;
            return i;
        }
        public void Reveal(int i,int rows,int count){
            Top=UI.Limit(Top,Math.Max(0,i-rows+1),Math.Min(i,Math.Max(0,count-rows)));
        }
    }
}
