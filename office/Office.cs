namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Diagnostics;
    using System.Threading;
    using System.Runtime.InteropServices;

    public sealed class Office {
        public const int FPS=12;
        const int PageTime=3*Scene.Cycle;
        readonly List<Actor> demo;
        readonly List<Actor> employees;
        List<Actor> cast;
        int focus, frame, phase, pinned=-1, manualStart, capacity=4;
        bool paused, zoom, auto, twoColumns, flipSolo;
        string hint="";
        bool Demo {get {return cast==demo;}}

        readonly bool album;
        internal bool IsAlbum {get{return album;}}
        public Office(string root,string home,string entry,bool photos=false) {
            demo=Actor.Load(root);
            employees=Actor.Hired(demo,home);
            album=photos;
            auto=!album;
            cast=demo;
            if (entry=="team") {
                if(employees.Count>0) {cast=employees; auto=false;}
                else hint=album?"名册为空，显示全员工位照":"名册为空，显示全员动作";
            } else if(entry.Length==1) {
                int at=demo.FindIndex(p=>p.Key==char.ToUpperInvariant(entry[0]));
                if(at>=0) {focus=at; zoom=true; auto=false;}
            }
        }
        internal void Seek(int index,int tick,int effect) {
            if (index<0 || index>=cast.Count || tick<0 || effect>=Scene.Actions.Length)
                throw new ArgumentOutOfRangeException();
            focus=index; frame=tick; pinned=effect; manualStart=0;
            int round=frame/Scene.Cycle, pages=(cast.Count+capacity-1)/capacity;
            phase=auto ? round%3+round/(3*pages)*3 : round;
        }
        internal void Tick() {
            if(album || paused) return;
            Advance();
        }
        void Advance() {
            frame++;
            if(frame%Scene.Cycle!=0) return;
            phase++;
            if(auto && frame%PageTime==0) {
                MovePage(1);
                if(focus!=0) phase-=3;
            }
            phase=(phase+Scene.Actions.Length)%Scene.Actions.Length;
        }
        void MovePage(int direction) {
            int pages=(cast.Count+capacity-1)/capacity;
            focus=((focus/capacity+pages+direction)%pages)*capacity;
            pinned=-1;
        }
        int ActionAt(int i) {
            if(i==focus && pinned>=0) return pinned;
            int initial=Demo ? (i==3?5:i==5?3:i) : (i+cast[i].Style)%Scene.Actions.Length;
            if (!Demo && initial==3) initial=5;
            return (initial+phase)%Scene.Actions.Length;
        }
        internal bool Input(ConsoleKey key) {
            hint="";
            switch(key) {
                case ConsoleKey.Q: case ConsoleKey.Escape: return false;
                case ConsoleKey.Spacebar: if(!album) paused=!paused; break;
                case ConsoleKey.OemPeriod: case ConsoleKey.Decimal:
                    if(!album) {paused=true; Advance();}
                    break;
                case ConsoleKey.R:
                    if(!album) {pinned=ActionAt(focus); manualStart=frame; auto=false;}
                    break;
                case ConsoleKey.A:
                    if(!album) auto=!auto; pinned=-1; break;
                case ConsoleKey.M:
                    if(employees.Count==0) {hint="名册为空"; break;}
                    cast=Demo?employees:demo;
                    focus=frame=phase=0; pinned=-1; auto=Demo&&!album; zoom=false;
                    break;
                case ConsoleKey.Tab:
                    auto=false; focus=(focus+1)%cast.Count; pinned=-1; break;
                case ConsoleKey.Z: case ConsoleKey.Enter:
                    if(!zoom && !album) flipSolo=twoColumns && focus%2!=0;
                    zoom=!zoom; auto=false; break;
                case ConsoleKey.LeftArrow: case ConsoleKey.P:
                    auto=false; MovePage(-1); break;
                case ConsoleKey.RightArrow: case ConsoleKey.N:
                    auto=false; MovePage(1); break;
                case ConsoleKey.UpArrow: case ConsoleKey.DownArrow:
                case ConsoleKey.J: case ConsoleKey.K:
                    if(album) break;
                    int n=Scene.Actions.Length;
                    int delta=(key==ConsoleKey.UpArrow||key==ConsoleKey.K)?-1:1;
                    pinned=(ActionAt(focus)+n+delta)%n;
                    auto=false; manualStart=frame;
                    break;
                case ConsoleKey.D1: case ConsoleKey.D2: case ConsoleKey.D3: case ConsoleKey.D4:
                    int slot=key-ConsoleKey.D1;
                    int index=focus/capacity*capacity+slot;
                    if(slot<capacity && index<cast.Count) {
                        focus=index; pinned=-1; auto=false;
                    }
                    break;
            }
            return true;
        }

        internal Screen Render(int width,int height) {
            int cols=Math.Min(width,190), rows=Math.Min(height,70);
            if(cols<38 || rows<14) {
                var tiny=new Screen(Math.Max(1,cols),Math.Max(1,rows));
                if(cols>=20) tiny.Write(0,0,"COCO : 39 x 14 min",Screen.Focus,Screen.Night);
                return tiny;
            }
            var view=new Screen(cols,rows);
            int nx=zoom || cols<78 ? 1:2;
            int ny=zoom || rows<28 ? 1:2;
            twoColumns=nx==2;
            capacity=nx*ny;
            int first=focus/capacity*capacity;
            int count=Math.Min(capacity,cast.Count-first);
            int pane=cols/nx, level=(rows-2)/ny;
            int scale=Math.Max(1,Math.Min(pane/49,(level-1)/13));
            int sw=Math.Min(78,pane/scale), sh=Math.Min(40,(level-1)*2/scale);
            int left=(cols-sw*scale*nx)/2;
            int top=1+(rows-2-ny*level)/2;

            view.Fill(0,0,cols,1,Screen.Panel);
            view.Write(1,0," COCO ",Screen.Night,Screen.Focus);
            string page=(first/capacity+1)+"/"+((cast.Count+capacity-1)/capacity);
            string title=(album ? (Demo?"工位图鉴":"在职工位") : (Demo?"动作演示":"名册演示"))+"  "+page;
            view.Write(9,0,title,Screen.White,Screen.Panel);
            string state=album?"工位照":paused?"暂停":auto?"自动巡场":pinned>=0?"动作锁定":"手动巡场";
            view.Write(cols-10,0,state,Screen.Secondary,Screen.Panel);
            if(cols>=76 && hint.Length>0)
                view.Write((cols-Screen.Length(hint))/2,0,hint,Screen.Gray,Screen.Panel);

            for(int i=0;i<capacity;i++) {
                int index=i+first, sx=left+(i%nx)*sw*scale, sy=top+i/nx*level;
                int pad=(level-1-sh*scale/2)/2;
                int ty=sy+pad+sh*scale/2, available=sw*scale;
                if(i>=count) {
                    bool coffee=i%2==1;
                    var amenity=new Scene(sw,sh,index,coffee,nx==2 && (i^1)>=count);
                    amenity.BreakRoom(frame,coffee);
                    view.Blit(amenity,sx,sy+pad,scale);
                    view.Fill(sx,ty,available,1,Screen.Panel);
                    view.Write(sx+2,ty,coffee?"咖啡角":"休息区",Screen.Gray,Screen.Panel);
                    continue;
                }
                Actor who=cast[index];
                bool paired=nx==2 && (i^1)<count;
                var scene=new Scene(sw,sh,who,index,zoom?flipSolo:i%nx==1,paired);
                if (album) {
                    scene.Portrait();
                } else {
                    int t=frame-((index==focus && pinned>=0)?manualStart:0);
                    int neighbor=first+(i^1);
                    int partnerTick=frame-((neighbor==focus && pinned>=0)?manualStart:0);
                    int partner=paired?ActionAt(neighbor):-1;
                    scene.Draw(ActionAt(index),t,partner,partnerTick,frame);
                }
                view.Blit(scene,sx,sy+pad,scale);
                bool selected=index==focus;
                int bg=selected?Screen.Selected:Screen.Panel;
                view.Fill(sx,ty,available,1,bg);
                view.Write(sx+1,ty," "+(i+1)+" ",Screen.Night,selected?Screen.Focus:Screen.Gray);
                string name=Demo ? who.Name : "#"+who.Number+" "+who.Name;
                string person=Demo ? who.Nick : Actor.Traits[who.Style];
                if(Screen.Length(name)+Screen.Length(person)+21<=available) name+="  "+person;
                view.Write(sx+5,ty,name,Screen.White,bg);
                string verb=album ? who.Role : Scene.Actions[ActionAt(index)];
                view.Write(sx+available-2-Screen.Length(verb),ty,verb,selected?Screen.Focus:Screen.Secondary,bg);
            }
            string help=cols>=100 ?
                "1-4 选座   左右 翻页   上下 换动作   Enter 放大   空格 暂停   A 自动   M 切换花名册   Q 返回" :
                cols>=72 ? "Tab 选座   P/N 翻页   J/K 动作   Z 放大   空格 暂停   M 名册   Q 返回":
                "Tab选座 P/N翻页 J/K动作 Z放大 Q退";
            if(paused) help=cols>=72 ?
                "空格 继续    . 逐帧    R 重播选中动作    J/K 换动作    Z 放大    Q 返回" :
                "空格继续 .逐帧 R重播 J/K动作 Q退";
            if(album) help=cols>=72 ? "1-4 选座    左右 翻页    Enter 放大    M 切换花名册    Q 返回" :
                "Tab选座 P/N翻页 Z放大 M名册 Q退";
            view.Write((cols-Screen.Length(help))/2,rows-1,help,Screen.Gray,Screen.Night);
            return view;
        }

        [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int id);
        [DllImport("kernel32.dll")] static extern bool GetConsoleMode(IntPtr handle,out uint value);
        [DllImport("kernel32.dll")] static extern bool SetConsoleMode(IntPtr handle,uint value);

        public static void Run(string root,string home,string entry,bool photos) {
            if(Console.IsInputRedirected || Console.IsOutputRedirected)
                throw new InvalidOperationException("请在交互式 CMD 窗口打开办公室。");
            var office=new Office(root,home,entry??"",photos);
            var writer=new Painter();
            var handle=GetStdHandle(-11);
            uint mode;
            if(!GetConsoleMode(handle,out mode) || !SetConsoleMode(handle,mode|4))
                throw new InvalidOperationException("请使用 Windows Terminal 的命令提示符。");
            var original=Console.OutputEncoding;
            bool nested=entry!=null && entry.Length>0;
            bool control=Console.TreatControlCAsInput;
            try {
                Console.OutputEncoding=new UTF8Encoding(false);
                Console.TreatControlCAsInput=true;
                Console.Write((nested?"":"\x1b[?1049h")+"\x1b[?25l");
                if (office.album) {
                    while (true) {
                        Console.Write(writer.Diff(office.Render(Console.WindowWidth-1,Console.WindowHeight)));
                        var key=Console.ReadKey(true);
                        if(key.KeyChar==3 || !office.Input(key.Key)) return;
                    }
                }
                var clock=Stopwatch.StartNew();
                long next=1000/FPS;
                int width=0,height=0;
                bool dirty=true;
                while (true) {
                    while(Console.KeyAvailable) {
                        var key=Console.ReadKey(true);
                        if(key.KeyChar==3 || !office.Input(key.Key)) return;
                        if(!office.paused) next=clock.ElapsedMilliseconds+1000/FPS;
                        dirty=true;
                    }
                    long now=clock.ElapsedMilliseconds;
                    if(now>=next && !office.paused) {
                        office.Tick();
                        next=Math.Max(now+1,next+1000/FPS);
                        dirty=true;
                    }
                    int cols=Console.WindowWidth-1, rows=Console.WindowHeight;
                    if(dirty || cols!=width || rows!=height) {
                        width=cols; height=rows;
                        string diff=writer.Diff(office.Render(width,height));
                        if(diff.Length>0) Console.Write(diff);
                        dirty=false;
                    }
                    Thread.Sleep(office.paused?40:12);
                }
            } finally {
                Console.Write("\x1b[0m"+(nested?"":"\x1b[?25h\x1b[?1049l"));
                Console.TreatControlCAsInput=control;
                Console.OutputEncoding=original;
                SetConsoleMode(handle,mode);
            }
        }
    }
}
