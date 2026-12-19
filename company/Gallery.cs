namespace Coco {
    using System;
    using System.IO;
    using System.Collections.Generic;
    using System.Linq;

    internal sealed class Gallery : IConsoleView, IDisposable {
        readonly string root,home,profiles;
        readonly List<Actor> cast;
        readonly HashSet<int> favorites=new HashSet<int>();
        readonly ToolPanel tools;
        readonly Terminal terminal;
        readonly Dictionary<char,string> installed=new Dictionary<char,string>();
        List<Actor> members;
        Commands menu;
        int selected=-1,first,perPage=16,trait,limit,cpu,memory,height;
        bool team,versions;
        string notice="";
        public bool Done {get;private set;}
        public bool Animated {get{return versions && tools.Busy;}}
        public int TickDelay {get{return 200;}}
        public int Revision {get{return 0;}}
        public Gallery(string source,string folder,string entry,Terminal console){
            root=source;home=folder;profiles=Path.Combine(home,"employees");terminal=console;
            cast=Actor.Load(root);
            if(!string.IsNullOrEmpty(entry)){
                selected=cast.FindIndex(a=>a.Key.ToString().Equals(entry,StringComparison.OrdinalIgnoreCase));
                if(selected<0)throw new ArgumentException(L.Pick("请选择 1–9 或 A–G，使用 coco --help 查看命令。","Select 1–9 or A–G. See coco --help."));
            }
            tools=new ToolPanel(root);
            Refresh();
            trait=members.Count%Actor.Traits.Length;
            if(terminal!=null)tools.ScanVersions();
        }
        void Refresh(){
            installed.Clear();
            var dirs=(Environment.GetEnvironmentVariable("PATH")??"").Split(';')
                .Select(d=>d.Trim().Trim('"')).Where(d=>d.Length>=3 && Path.IsPathRooted(d)).ToArray();
            foreach(var a in cast){
                foreach(string cmd in a.Command.Split(' ')){
                    if(dirs.Any(dir=>new[]{".exe",".cmd",".bat"}.Any(ext=>File.Exists(Path.Combine(dir,cmd+ext))))){
                        installed[a.Key]=cmd;break;
                    }
                }
            }
            members=Actor.Hired(cast,profiles);
            limit=Company.Capacity(out cpu,out memory);
        }
        public void Dispose(){tools.Dispose();}
        public bool Tick(){
            if(!tools.FinishScan())return false;
            if(tools.Updates && selected<0 && !team && menu==null)versions=true;
            return true;
        }
        public void Click(Board view,int x,int y){view.Click(x,y);}
        public void Wheel(int x,int direction){
            Input(menu!=null || versions?direction>0?"Down":"Up":direction>0?"N":"P");
        }
        internal Office Preview(bool photos){
            string entry=team?"team":selected<0?"all":cast[selected].Key.ToString();
            return new Office(root,profiles,entry,photos,null,favorites);
        }
        void Hire(){
            var actor=cast[selected];
            Company.Require(installed.ContainsKey(actor.Key),L.Pick("未在 PATH 找到该命令。","Command not found on PATH."));
            using(var c=new Company(root,home)){
                var p=new Employee{Name=actor.Nick,Title=actor.Role,Trait=Actor.Traits[trait],Avatar=actor.Key.ToString(),Duties=actor.Role,Lead=c.Data.Manager};
                if(c.Staff.Any(person=>person.Name.Equals(p.Name,StringComparison.OrdinalIgnoreCase)))p.Name+="-"+c.NextId();
                c.Edit(p);
                notice=L.Pick("入职成功  ","Hired  ")+"#"+p.Id+"  "+p.Name+"  ·  "+p.Trait;
            }
            trait=(trait+1)%Actor.Traits.Length;
            Refresh();
        }
        public void Input(string k,string text=""){
            notice="";
            if(menu!=null){
                string action=menu.Key(k,height);
                if(action==null)return;
                menu=null;
                if(k=="Esc" || k=="Ctrl+C")return;
                k=action;
            }
            try{
                if(k=="Q" || k=="Ctrl+C"){Done=true;return;}
                if(versions){
                    if(k=="Esc" || k=="0"){versions=false;return;}
                    tools.Key(k,height,()=>terminal.Review(root));return;
                }
                if(k=="Esc" && !team && selected<0){Done=true;return;}
                if(k=="0" || k=="Esc"){team=false;selected=-1;first=0;return;}
                if(k=="U"){versions=true;if(tools.Empty)tools.ScanVersions();return;}
                if(k=="T"){team=!team;first=0;return;}
                if(k=="R" || k=="F5"){Refresh();return;}
                if(k=="H" && selected>=0 && !team){Hire();return;}
                if(k=="S" && selected>=0 && !team){trait=(trait+1)%Actor.Traits.Length;return;}
                if(k=="W" || k=="V" || k=="O" || k=="L"){
                    terminal.Nested(()=>{
                        if(k=="W" || k=="V")Preview(k=="W").Show(true);
                        else Boss.Run(root,home,true,k=="L");
                    });
                    if(k=="O" || k=="L")Refresh();
                    return;
                }
                int step=k=="Left" || k=="P" || k=="PgUp"?-1:k=="Right" || k=="N" || k=="PgDn"?1:0;
                if(step!=0){
                    if(!team && selected>=0)selected=(selected+step+cast.Count)%cast.Count;
                    else {
                        int pages=Math.Max(1,((team?members:cast).Count+perPage-1)/perPage);
                        first=((first/perPage+pages+step)%pages)*perPage;
                    }
                    return;
                }
                int at=cast.FindIndex(a=>a.Key.ToString()==k);
                if(at>=0){team=false;selected=at;}
            }catch(Exception ex){notice=UI.One(ex.Message);}
        }
        string Seats {get{return L.Pick("在职 ","Staff ")+members.Count+" / "+(cpu<0?"?":limit.ToString());}}
        public Board Render(int cols,int rows,int tick){
            height=rows;
            var b=new Board(cols,rows,k=>Input(k),pairs=>menu=new Commands(L.Pick("更多操作","More actions"),pairs));
            if(cols<38 || rows<14){
                b.Center(0,rows/2,cols,L.Pick("至少 39 × 14   Q 退出","Min. 39 × 14   Q Quit"),UI.Accent);
                b.Hot(0,rows/2,cols,1,()=>Input("Q"));return b;
            }
            if(menu!=null)return menu.Draw(cols,rows,k=>Input(k));
            b.Fill(0,0,cols,1,UI.Panel);
            b.Tag(1,0,"COCO",UI.Red,UI.On,"0");
            string caption=versions?L.Pick("工具","Tools"):team?L.Pick("花名册","Staff"):selected<0?
                L.Pick("全员图鉴","Gallery"):cast[selected].Key+"  "+cast[selected].Name;
            b.Heading(9,0,cols>=75?cols-52:cols-20,caption);
            b.Tag(cols-9,0,versions?L.Pick("返回","Back"):L.Pick("退出","Quit"),UI.Field,UI.Hint,versions?"Esc":"Q");
            if(versions)tools.Draw(b,2,rows-3,tick);
            else{
                if(cols>=75){
                    b.Text(cols-42,0,15,Seats,UI.Hint);b.Hot(cols-43,0,16,1,()=>Input("T"));
                    b.Text(cols-26,0,16,tools.VersionStatus("U"),UI.Accent);b.Hot(cols-26,0,16,1,()=>Input("U"));
                }
                if(team)Roster(b);
                else if(selected>=0)Detail(b,cast[selected]);
                else Overview(b);
                var keys=new List<string>();
                if(team || selected>=0)keys.AddRange(new[]{"0",L.Pick("全员","All")});
                if(!team && selected>=0)keys.AddRange(new[]{"S",L.Pick("性格","Trait"),"H",L.Pick("招聘","Hire")});
                if(!team && selected>=0 || perPage<(team?members:cast).Count)
                    keys.AddRange(new[]{"P",L.Pick("上一页","Prev"),"N",L.Pick("下一页","Next")});
                keys.AddRange(new[]{"V",L.Pick("动作","Live"),"W",L.Pick("工位照","Photos"),"T",L.Pick("名册","Staff"),
                    "O",L.Pick("办公室","Office"),"L",L.Pick("酒馆","Tavern"),"U",L.Pick("版本","Tools"),"R",L.Pick("刷新","Refresh")});
                b.Fill(0,rows-1,cols,1,UI.Panel);
                b.Keys(1,rows-1,cols-2,UI.Panel,keys.ToArray());
            }
            if(notice!=""){
                b.Screen.Text.RemoveAll(label=>label.Y==rows-2);
                b.Fill(0,rows-2,cols,1,UI.Alert);
                b.Text(2,rows-2,cols-4,notice,UI.Accent);b.Hot(0,rows-2,cols,1,()=>notice="");
            }
            return b;
        }
        void Overview(Board b){
            int columns=Math.Min(4,b.W/19),rows=Math.Min(4,(b.H-2)/6);
            perPage=columns*rows;first=UI.Limit(first/perPage,0,(cast.Count-1)/perPage)*perPage;
            int w=Math.Min(32,b.W/columns),h=Math.Min(9,(b.H-2)/rows);
            if(perPage<cast.Count)b.Text(19,0,11,(first/perPage+1)+"/"+((cast.Count+perPage-1)/perPage),UI.Accent);
            else if(b.W>=108)b.Text(26,0,b.W-70,L.Pick("本机发现 ","On PATH  ")+installed.Count+" / "+cast.Count,UI.Dim);
            for(int i=0;i<perPage && first+i<cast.Count;i++){
                var actor=cast[first+i];
                int x=(b.W-w*columns)/2+(i%columns)*w,y=(b.H-h*rows)/2+i/columns*h;
                int top=y+(h-6)/2;
                b.Portrait(actor,x+(w-16)/2,top,false);
                string label=actor.Key+"  "+actor.Name;
                b.Center(x,top+5,w,label,installed.ContainsKey(actor.Key)?UI.Accent:UI.Hint);
                b.Hot(x,y,w,h,()=>Input(actor.Key.ToString()));
            }
        }
        void Detail(Board b,Actor actor){
            string found;
            bool available=installed.TryGetValue(actor.Key,out found);
            int scale=Math.Max(1,Math.Min((b.W-4)/16,(b.H-8)/5));
            int x=(b.W-16*scale)/2,y=(b.H-5*scale-3)/2;
            b.Center(1,2,b.W-2,actor.Nick+"  ·  "+actor.Role);
            for(int row=0;row<10*scale;row++)for(int col=0;col<16*scale;col++){
                int color=actor.Sprite[row/scale,col/scale];
                if(color>=0)b.Pixel(x+col,y*2+row,color);
            }
            b.Hot(x,y,16*scale,5*scale,()=>Input("V"));
            b.Center(1,b.H-4,b.W-2,(available?L.Pick("已发现 ","Found ")+found:L.Pick("未发现命令","Not on PATH"))+"  /  "+actor.Route,available?UI.Success:UI.Dim);
            b.Center(1,b.H-3,b.W-2,Seats+"   ·   "+L.Pick("性格 ","Trait ")+Actor.Traits[trait],UI.Accent);
            b.Hot(0,b.H-3,b.W,1,()=>Input("S"));
        }
        void Roster(Board b){
            b.Text(2,2,b.W-4,Seats+"   CPU "+(cpu<0?"?":cpu+"%")+"   RAM "+(memory<0?"?":memory+" MiB"),UI.Hint);
            perPage=b.H-6;first=UI.Limit(first/perPage,0,Math.Max(0,(members.Count-1)/perPage))*perPage;
            if(members.Count==0)b.Text(2,4,b.W-4,L.Pick("选择角色，再按 H 招聘。","Select a character and press H to hire."),UI.Dim);
            for(int i=0;i<perPage && first+i<members.Count;i++){
                var a=members[first+i];int y=4+i;
                b.Text(2,y,b.W-4,"#"+a.Number+"   "+a.Name+"   "+Actor.Traits[a.Style]+(b.W>=60?"   "+a.Nick+" · "+a.Role:""));
                b.Hot(1,y,b.W-2,1,()=>Input(a.Key.ToString()));
            }
            b.Scroll(b.W-1,4,perPage,members.Count,first,index=>first=index);
        }
    }
}
