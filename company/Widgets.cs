namespace Coco {
    using System;
    using System.Linq;
    using System.Text;
    using System.Collections.Generic;

    internal static class UI {
        // One neutral scale, one signal red. Role sprites keep their own colors.
        public const int Canvas=0x000000,Panel=0x101010,Field=0x1C1C1C,Selected=0x292929,Line=0x373737,
            Text=0xF6F6F4,Bright=0xE0E0DD,Hint=0xC9C9C7,Dim=0xA0A09E,On=0xFFFFFF,
            Red=0xDB2516,Accent=0xFF5843,Danger=0xFF6957,Success=0xA5D4B6,Alert=0x301510,Note=0x15211B;
        static readonly int[] tones={Accent,Text,Hint,Text,Bright,Text};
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
            if(d.Date==DateTime.Today.AddDays(-1))return L.T("昨天");
            return d.ToString(d.Year==DateTime.Today.Year?"MM/dd":"yy/MM/dd");
        }
        public static string Day(string time){
            DateTime d;if(!DateTime.TryParse(time,out d))return time;
            if(L.English)return d.ToString("ddd, MMM d",System.Globalization.CultureInfo.InvariantCulture);
            return d.ToString("MM 月 dd 日")+"  周"+"日一二三四五六"[(int)d.DayOfWeek];
        }
        public static string Clock(string stamp){return stamp.Length>=16?stamp.Substring(11,5):stamp;}
        public static int State(string value){
            switch(value){
                case "待老板":case "待上级":case "待交接":case "可更新":return Accent;
                case "失败":case "中断":case "前置终止":case "前置受阻":case "否决":return Danger;
                case "完成":case "已是最新":return Success;
                case "执行中":case "审批中":return Bright;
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
        readonly Action<string[]> more;
        sealed class Area {
            public int X,Y,Width,Height;
            public Action<int,int> Hit;
        }
        public Board(int w,int h,Action<string> input,Action<string[]> expand=null){
            W=w;H=h;key=input;more=expand;Screen=new Screen(w,h);Fill(0,0,w,h,UI.Canvas);
        }
        public Board(Screen rendered,Action<string> input=null,Action<string[]> expand=null){
            Screen=rendered;W=rendered.Width;H=rendered.Height;key=input;more=expand;
        }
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
            Fill(x,y,6,3,UI.Red);
            for(int j=1;j<5;j++)for(int i=1;i<5;i++)
                if(i==2 || i==3 || j==2 || j==3)Pixel(x+i,y*2+j,UI.On);
            x+=8;
            for(int a=0;a<4;a++)for(int j=0;j<5;j++)for(int i=0;i<3;i++){
                if(i==0 || j==0 || j==4 || (i==2 && a%2==1))Pixel(x+4*a+i,y*2+j,UI.Text);
            }
        }
        public void Text(int x,int y,int w,string text,int fg=UI.Text,int bg=-1,bool bold=false){
            if(x<0 || y<0 || x>=W || y>=H)return;
            string value=UI.Fit(text,Math.Min(W-x,w));
            if(value.Length!=0)Screen.Write(x,y,value,fg,bg<0?Screen.Pixels[y*2,x]:bg,bold);
        }
        public void Heading(int x,int y,int w,string text,int color=UI.Text){Text(x,y,w,text,color,-1,true);}
        public void Right(int x,int y,int w,string s,int fg=UI.Hint,int bg=-1){
            string text=UI.Fit(s,w);Text(x+w-UI.Len(text),y,w,text,fg,bg);
        }
        public void Center(int x,int y,int w,string s,int fg=UI.Hint,int bg=-1){
            string text=UI.Fit(s,w);Text(x+(w-UI.Len(text))/2,y,w,text,fg,bg);
        }
        public void Hot(int x,int y,int w,int h,Action go){
            Pointer(x,y,w,h,(a,b)=>go());
        }
        public void ClearHits(){areas.Clear();}
        public void Pointer(int x,int y,int w,int h,Action<int,int> go){
            areas.Add(new Area{X=x,Y=y,Width=w,Height=h,Hit=go});
        }
        public void Click(int x,int y){
            var a=areas.LastOrDefault(p=>p.X<=x && x<p.X+p.Width && p.Y<=y && y<p.Y+p.Height);
            if(a!=null)a.Hit(x-a.X,y-a.Y);
        }
        public void Tag(int x,int y,string label,int bg,int fg=UI.On,string action=null){
            int n=UI.Len(label)+2;
            Text(x,y,n," "+label+" ",fg,bg,true);
            if(action!=null)Hot(x,y,n,1,()=>key(action));
        }
        public void Option(int x,int y,int width,int index,string value,bool active,bool saved){
            if(active)Fill(x,y,width,1,UI.Selected);
            string number=(index+1).ToString("00");
            Tag(x,y,number,active?UI.Red:UI.Panel,active?UI.On:UI.Dim);
            int size=Math.Max(6,number.Length+4);
            Text(x+size,y,width-size-5,value,active?UI.Text:UI.Hint,-1,active);
            if(saved)Text(x+width-4,y,2,"✓",UI.Success);
        }
        public void Keys(int x,int y,int w,int bg,params string[] pairs){
            bool footer=y==H-1;
            if(footer){bg=UI.Panel;Fill(0,y,W,1,bg);}
            int start=x;
            int needed=-2;
            for(int i=0;i<pairs.Length-1;i+=2)needed+=UI.Len(pairs[i])+UI.Len(pairs[i+1])+5;
            const int primary=6;
            if((needed>w || footer && pairs.Length>primary*2) && more!=null){
                string label=L.Pick("更多","More");
                int length=UI.Len(label)+2,at=start+w-length;
                Tag(at,y,label,UI.Red,UI.On);
                Hot(at,y,length,1,()=>more(pairs));
                w-=length+1;
            }
            for(int i=0;i<pairs.Length-1;i+=2){
                string k=pairs[i],caption=pairs[i+1];
                int kw=UI.Len(k)+2,n=kw+1+UI.Len(caption);
                if(x+n>start+w || footer && more!=null && i>=primary*2)break;
                Tag(x,y,k,i==0 && footer?UI.Red:UI.Selected,i==0 && footer?UI.On:UI.Text);
                Text(x+kw+1,y,n-kw-1,caption,footer?UI.Text:UI.Hint,bg);
                Hot(x,y,n,1,()=>key(k));x+=n+2;
            }
        }
        public void Scroll(int x,int y,int height,int count,int start,Action<int> jump=null){
            if(height<1 || count<=height)return;
            int size=Math.Max(1,height*height/count),offset=(height-size)*UI.Limit(start,0,count-height)/(count-height);
            Fill(x,y,1,height,UI.Field);Fill(x,y+offset,1,size,UI.Dim);
            if(jump!=null)Pointer(x,y,1,height,(a,row)=>jump((int)((long)row*(count-1)/Math.Max(1,height-1))));
        }
        public void Face(Company c,int id,int x,int y,bool compact=false,int rise=0){
            var p=c.Get(id);
            if(p==null){
                string[] boss={"#...#...#","##.###.##","#########",".#######.",".#######."};
                for(int j=0;j<boss.Length;j++)for(int i=0;i<boss[j].Length;i++)
                    if(boss[j][i]=='#')Pixel(x+i+(compact?0:3),y*2+j+(compact?0:2),UI.Accent);
                return;
            }
            Portrait(c.Sprite(p),x,y,compact,rise);
        }
        public void Portrait(Actor a,int x,int y,bool compact,int rise=0){
            int step=compact?2:1;
            for(int i=0;i<16;i+=step)for(int j=0;j<10;j+=step){
                int rgb=compact?SmallPixel(a,i,j):a.Sprite[j,i];
                if(rgb>=0)Pixel(x+i/step,y*2+j/step-rise,rgb);
            }
        }
        // Preserve eyes, highlights and thin limbs when compressing each 2x2 block.
        static int SmallPixel(Actor a,int x,int y){
            int pixel=-1,best=-1,solid=0;
            for(int row=y;row<y+2;row++)for(int column=x;column<x+2;column++){
                int color=a.Sprite[row,column];
                if(color<0)continue;
                solid++;
                int rank=color==a.Coat?0:color==a.Edge?1:2+((color>>16)+(color>>8&255)+(color&255));
                if(rank>best){best=rank;pixel=color;}
            }
            return solid<2?-1:pixel;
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
