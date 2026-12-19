namespace Coco {
    using System;
    using System.Text;
    using System.Threading;
    using System.Diagnostics;
    using System.Runtime.InteropServices;
    using System.IO;

    internal interface IConsoleView {
        bool Done {get;}
        bool Animated {get;}
        int TickDelay {get;}
        int Revision {get;}
        bool Tick();
        void Click(Board view,int x,int y);
        void Wheel(int x,int direction);
        void Input(string key,string text);
        Board Render(int cols,int rows,int frame);
    }

    // Read native input records so that a mouse click, an IME commit and a
    // resize can share one non-blocking loop with the running employees.
    internal sealed class Terminal : IDisposable {
        [StructLayout(LayoutKind.Explicit,Size=20)]
        struct Record {
            [FieldOffset(0)] public ushort Type;
            [FieldOffset(4)] public int Down;
            [FieldOffset(8)] public ushort Repeat;
            [FieldOffset(10)] public ushort Key;
            [FieldOffset(14)] public ushort Unicode;
            [FieldOffset(16)] public uint Mods;
            [FieldOffset(4)] public short X;
            [FieldOffset(6)] public short Y;
            [FieldOffset(8)] public int Buttons;
            [FieldOffset(16)] public uint MouseFlags;
        }
        [DllImport("kernel32.dll")]static extern IntPtr GetStdHandle(int id);
        [DllImport("kernel32.dll")]static extern bool GetConsoleMode(IntPtr handle,out uint value);
        [DllImport("kernel32.dll")]static extern bool SetConsoleMode(IntPtr handle,uint value);
        [DllImport("kernel32.dll")]static extern bool GetNumberOfConsoleInputEvents(IntPtr h,out uint count);
        [DllImport("kernel32.dll")]static extern bool ReadConsoleInputW(IntPtr h,[Out] Record[] events,uint max,out uint count);
        const uint MouseInput=16,WindowInput=8,QuickEdit=64,Extended=128,Processed=1,VtInput=512,VtOutput=4;
        // ConPTY frontends that do not speak Win32 input need explicit mouse reporting.
        const string ReportClicks="\x1b[?1000h\x1b[?1006h",EndClicks="\x1b[?1006l\x1b[?1000l";
        readonly IntPtr input=GetStdHandle(-10),output=GetStdHandle(-11);
        readonly uint oldIn,oldOut;
        readonly Encoding original=Console.OutputEncoding;
        readonly bool nested;
        readonly Record[] events=new Record[128];
        Painter painter=new Painter();
        bool mouseDown;
        char high;
        int at,used;
        public Terminal(bool inside){
            nested=inside;
            if(Console.IsInputRedirected || Console.IsOutputRedirected || !GetConsoleMode(input,out oldIn) || !GetConsoleMode(output,out oldOut))
                throw new InvalidOperationException(L.T("请在 Windows Terminal 或 CMD 的交互式终端运行。"));
            try{
                Enable();
                Console.Write((nested?"":"\x1b[?1049h")+ReportClicks+"\x1b[?25l");
            }catch{Restore();throw;}
        }
        void Enable(){
            Console.OutputEncoding=new UTF8Encoding(false);
            uint mode=(oldIn|Extended|MouseInput|WindowInput)&~(Processed|QuickEdit|VtInput);
            if(!SetConsoleMode(output,oldOut|VtOutput|Processed)||!SetConsoleMode(input,mode))
                throw new InvalidOperationException(L.T("终端不支持 ANSI 彩色显示，请用 Windows Terminal 打开。"));
            painter=new Painter();mouseDown=false;at=used=0;
        }
        void Restore(){
            SetConsoleMode(input,oldIn);SetConsoleMode(output,oldOut);
            Console.OutputEncoding=original;
        }
        public void Dispose(){
            try{Console.Write("\x1b[0m"+(nested?"\x1b[?25l":EndClicks+"\x1b[?25h\x1b[?1049l"));}
            finally{Restore();}
        }
        public void Nested(Action open){
            // The nested view repaints the same buffer; discard any cached
            // diff and clicks from the previous screen when it returns.
            try{open();}finally{Enable();}
        }
        public void Review(string root){
            // The existing updater owns the Y/N prompt and inherits this console.
            Console.Write(EndClicks+"\x1b[0m\x1b[2J\x1b[H\x1b[?25h");
            Restore();
            try{
                var start=new ProcessStartInfo(ToolPanel.PowerShell,ToolPanel.VersionArgs(root,"Review")){
                    UseShellExecute=false,WorkingDirectory=root
                };
                using(var child=Process.Start(start)){
                    child.WaitForExit();
                    Company.Require(child.ExitCode==0,L.T("更新检查未完成，请重试。"));
                }
            }finally{Enable();Console.Write(ReportClicks+"\x1b[?25l");}
        }
        public void Show(Board view){
            string diff=painter.Diff(view.Screen);
            if(view.CursorX>=0){
                Console.Write("\x1b[?25l"+diff+"\x1b["+(view.CursorY+1)+";"+(view.CursorX+1)+"H\x1b[?25h");
            }else if(diff!="")Console.Write("\x1b[?25l"+diff);
        }
        static string Translate(Record r){
            bool ctrl=(r.Mods&12)!=0,shift=(r.Mods&16)!=0;
            var k=(ConsoleKey)r.Key;
            switch(k){
                case ConsoleKey.Escape:return "Esc";
                case ConsoleKey.Enter:return ctrl?"Ctrl+Enter":shift?"Shift+Enter":"Enter";
                case ConsoleKey.Tab:return shift?"Shift+Tab":"Tab";
                case ConsoleKey.PageUp:return "PgUp";
                case ConsoleKey.PageDown:return "PgDn";
                case ConsoleKey.UpArrow:return "Up";
                case ConsoleKey.DownArrow:return "Down";
                case ConsoleKey.LeftArrow:return "Left";
                case ConsoleKey.RightArrow:return "Right";
                case ConsoleKey.Spacebar:return "Space";
                case ConsoleKey.Backspace:return "Backspace";
                case ConsoleKey.Delete:return "Delete";
                case ConsoleKey.Home:case ConsoleKey.End:case ConsoleKey.F1:case ConsoleKey.F2:case ConsoleKey.F5:case ConsoleKey.F6:return k.ToString();
            }
            if(ctrl && k>=ConsoleKey.A && k<=ConsoleKey.Z)return "Ctrl+"+k;
            return char.ToUpperInvariant((char)r.Unicode).ToString();
        }
        bool Poll(IConsoleView app,Board screen){
            uint count,read;
            if(at>=used){
                if(!GetNumberOfConsoleInputEvents(input,out count))throw new IOException(L.T("无法读取终端状态。"));
                if(count==0)return false;
                if(!ReadConsoleInputW(input,events,Math.Min(count,(uint)events.Length),out read))throw new IOException(L.T("读取终端输入失败。"));
                at=0;used=(int)read;
            }
            bool dirty=false;
            while(at<used && !app.Done){
                var r=events[at];
                if(dirty && r.Type==2)return true;
                at++;
                if(r.Type==4)return true;
                if(r.Type==2){
                    int x=r.X-Console.WindowLeft,y=r.Y-Console.WindowTop;
                    bool down=(r.Buttons&1)!=0;
                    if(r.MouseFlags==4){app.Wheel(x,r.Buttons<0?1:-1);dirty=true;}
                    else if(r.MouseFlags==0 && down && !mouseDown && x>=0 && y>=0 && x<screen.W && y<screen.H){
                        app.Click(screen,x,y);dirty=true;
                    }
                    mouseDown=down;
                    if(dirty)return true;
                    continue;
                }
                if(r.Type!=1 || r.Down==0 || (r.Key>=16 && r.Key<=18) || r.Key==229 && r.Unicode==0)continue;
                char ch=(char)r.Unicode;
                if(char.IsHighSurrogate(ch)){high=ch;continue;}
                string text=char.IsLowSurrogate(ch)&&high!=0?new string(new[]{high,ch}):char.IsControl(ch)?"":ch.ToString();
                high='\0';
                string key=Translate(r);
                for(int n=0;n<Math.Max(1,(int)r.Repeat) && !app.Done;n++)app.Input(key,text);
                // A navigation key can change the viewport, selected employee or
                // page capacity. Resolve it before interpreting queued shortcuts.
                // Ordinary text still arrives in batches for pastes and IME input.
                if(screen.CursorX<0 || text.Length==0 || (r.Mods&12)!=0)return true;
                dirty=true;
            }
            return dirty;
        }
        public void Run(IConsoleView app){
            var clock=Stopwatch.StartNew();
            long nextFrame=0,nextTick=0;
            int width=0,height=0,revision=-1;
            Board view=null;
            while(!app.Done){
                long now=clock.ElapsedMilliseconds;
                bool dirty=false;
                if(now>=nextTick){dirty=app.Tick();nextTick=now+app.TickDelay;}
                int cols=Math.Max(1,Math.Min(240,Console.WindowWidth-1)),rows=Math.Max(1,Math.Min(100,Console.WindowHeight));
                if(view!=null && Poll(app,view))dirty=true;
                if(app.Done)break;
                if(dirty || cols!=width || rows!=height || app.Revision!=revision || now>=nextFrame){
                    width=cols;height=rows;
                    view=app.Render(width,height,(int)(now*Office.FPS/1000));
                    Show(view);revision=app.Revision;
                    // Keep frame boundaries tied to the clock. An input redraw or a
                    // slow terminal write must not push every following frame back.
                    nextFrame=app.Animated?((now*Office.FPS/1000+1)*1000+Office.FPS-1)/Office.FPS:now+1000;
                }
                if(at<used)continue;
                long wait=Math.Min(nextFrame,nextTick)-clock.ElapsedMilliseconds;
                Thread.Sleep((int)Math.Max(1,Math.Min(12,wait)));
            }
        }
    }

    public static class Boss {
        public static void GalleryView(string root,string home,string entry,bool print){
            using(var terminal=print?null:new Terminal(false))
            using(var gallery=new Gallery(root,home,entry,terminal)){
                if(print)Console.Write(new Painter().Print(gallery.Render(116,30,0).Screen));
                else terminal.Run(gallery);
            }
        }
        public static void OpenProject(string root,string defaultHome,string directory,bool initOnly){
            var space=new ProjectSpace(defaultHome,directory);
            if(initOnly || Console.IsInputRedirected || Console.IsOutputRedirected){
                if(!File.Exists(Path.Combine(space.Home,"company.json"))){
                    using(var company=new Company(root,space.Home,space)){
                        Console.WriteLine(L.T("COCO   在职员工  ")+System.Linq.Enumerable.Count(company.Staff));
                    }
                }
                Console.WriteLine("COCO   "+(space.Created?L.T("项目已创建"):L.T("项目已存在"))+"   "+UI.One(space.Name));
                Console.WriteLine("       "+UI.One(space.Folder));
                Console.WriteLine(L.T("       .coco\\project.json   /   运行 coco 打开工作台"));
                return;
            }
            Run(root,space.Home,false,false,space);
        }
        public static void Run(string root,string home){Run(root,home,false,false);}
        public static void Run(string root,string home,bool nested,bool roleplay){
            Run(root,home,nested,roleplay,null);
        }
        static void Run(string root,string home,bool nested,bool roleplay,ProjectSpace space){
            using(var terminal=new Terminal(nested))
            using(var c=new Company(root,home,space))
            using(var app=new Dashboard(c)){
                app.Review=()=>terminal.Review(root);
                if(roleplay)app.EnterTavern();
                if(!nested)app.Tools.ScanVersions();
                terminal.Run(app);
            }
        }
    }
}
