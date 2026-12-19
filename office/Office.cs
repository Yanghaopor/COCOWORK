namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public sealed class Office {
        public const int FPS=18;
        const int PageTime=3*Scene.Cycle;
        readonly List<Actor> demo;
        readonly List<Actor> employees;
        List<Actor> cast;
        int focus, frame, phase, pinned=-1, manualStart, capacity=4;
        bool paused, zoom, auto, twoColumns=true, flipSolo, tour;
        int lastTick=-1,browse;
        readonly HashSet<int> favorites;
        MotionPicker picker;
        internal bool Animated {get{return picker!=null?picker.Animated:!album && !paused;}}
        string hint="";
        bool Demo {get {return cast==demo;}}

        readonly bool album;
        internal bool IsAlbum {get{return album;}}
        public Office(string root,string home,string entry,bool photos=false):this(root,home,entry,photos,null,null){}
        internal Office(string root,string home,string entry,bool photos,Company company,HashSet<int> saved) {
            demo=company==null?Actor.Load(root):company.Catalog;
            favorites=saved??new HashSet<int>();
            employees=company==null?Actor.Hired(demo,home):
                company.Staff.Select(p=>company.Sprite(p).AsEmployee(p)).ToList();
            album=photos;
            auto=!album;
            cast=demo;
            if (entry=="team") {
                if(employees.Count>0) {cast=employees; auto=false;}
                else hint=album?L.T("名册为空，显示全员工位照"):L.T("名册为空，显示全员动作");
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
        internal void Tick(int tick) {
            // Resizes and mouse events can redraw the same tick repeatedly.
            int elapsed=lastTick<0?0:UI.Limit(tick-lastTick,0,Scene.Cycle);
            lastTick=tick;
            if(album || paused || picker!=null)return;
            for(int i=0;i<elapsed;i++)Advance();
        }
        void Advance() {
            frame++;
            if(tour || frame%Scene.Cycle!=0) return;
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
        // The reel interleaves the collections; reserve both seats for duets.
        static readonly int[] score={
            40,41,42,43, 24,25,26,27, 56,57,58,59, 18,19,20,21,
            44,45,46,47, 28,29,30,31, 60,61,62,63, 0,3,2,4,
            48,49,50,51, 32,33,34,35, 64,65,66,67, 6,5,8,11,
            52,53,54,55, 36,37,38,39, 68,69,70,71, 12,14,9,15,
            16,7,1,10, 22,23,13,17
        };
        int SoloPages {get{return score.Length/capacity;}}
        int PairCount {get{return twoColumns?capacity/2:capacity;}}
        internal int ReelLength {get{return SoloPages+(Scene.Actions.Length-Scene.LinkStart)/PairCount;}}
        int SceneIndex {get{return frame/Scene.Cycle%ReelLength;}}
        int ReelSeat {get{return SceneIndex*capacity%cast.Count+focus%capacity;}}
        bool Receiver(int i){
            return twoColumns && (tour ? SceneIndex>=SoloPages && i%2!=0 :
                pinned>=Scene.LinkStart && (focus^1)==i);
        }
        int SelectedActor {
            get{
                if(!tour)return focus;
                int seat=ReelSeat;
                // The catcher borrows an idle pose. Controls belong to the duet.
                return Receiver(seat)?seat-1:seat;
            }
        }
        Actor Partner(int index){
            if(cast.Count<2)return null;
            // Stacked rows need different guests. A last unpaired employee can
            // still perform with a colleague from the previous page.
            int stride=!twoColumns && capacity==2 && cast.Count>=4?2:1;
            int other=index^stride;
            return cast[other<cast.Count?other:(index+1)%cast.Count];
        }
        int ActionAt(int i) {
            if(Receiver(i))return 8;
            if(tour){
                int slot=i%capacity;
                if(SceneIndex<SoloPages)return score[SceneIndex*capacity+slot];
                return Scene.LinkStart+(SceneIndex-SoloPages)*PairCount+(twoColumns?slot/2:slot);
            }
            if(i==focus && pinned>=0) return pinned;
            int initial=Demo ? (i==3?5:i==5?3:i) : (i+cast[i].Style)%Scene.Actions.Length;
            if (!Demo && initial==3) initial=5;
            return (initial+phase)%Scene.Actions.Length;
        }
        internal bool Input(ConsoleKey key) {
            hint="";
            if(!album && !tour && key==ConsoleKey.T){
                tour=true;zoom=auto=paused=false;cast=demo;
                focus=phase=manualStart=frame=0;pinned=lastTick=-1;return true;
            }
            if(tour){
                if(key==ConsoleKey.P || key==ConsoleKey.LeftArrow || key==ConsoleKey.N || key==ConsoleKey.RightArrow){
                    int direction=key==ConsoleKey.P || key==ConsoleKey.LeftArrow?-1:1;
                    frame=(SceneIndex+direction+ReelLength)%ReelLength*Scene.Cycle;
                    return true;
                }
                if(key==ConsoleKey.R){frame-=frame%Scene.Cycle;return true;}
                if(key==ConsoleKey.Tab){focus=focus/capacity*capacity+(focus+1)%capacity;return true;}
                if(key>=ConsoleKey.D1 && key<=ConsoleKey.D4){
                    int seat=key-ConsoleKey.D1;
                    if(seat<capacity)focus=focus/capacity*capacity+seat;
                    return true;
                }
                if(key==ConsoleKey.T || key==ConsoleKey.Enter || key==ConsoleKey.Z || key==ConsoleKey.J ||
                   key==ConsoleKey.K || key==ConsoleKey.UpArrow || key==ConsoleKey.DownArrow || key==ConsoleKey.A || key==ConsoleKey.M){
                    focus=SelectedActor;pinned=ActionAt(focus);manualStart=frame-frame%Scene.Cycle;tour=false;
                }
            }
            switch(key) {
                case ConsoleKey.Q: case ConsoleKey.Escape: return false;
                case ConsoleKey.F:
                    if(!album){browse=SelectedActor;picker=new MotionPicker(ActionAt(browse),favorites);}
                    break;
                case ConsoleKey.Spacebar: if(!album){paused=!paused;lastTick=-1;} break;
                case ConsoleKey.OemPeriod: case ConsoleKey.Decimal:
                    if(!album) {paused=true; Advance();}
                    break;
                case ConsoleKey.R:
                    if(!album) {pinned=ActionAt(focus); manualStart=frame; auto=false;}
                    break;
                case ConsoleKey.A:
                    if(!album) auto=!auto; pinned=-1; break;
                case ConsoleKey.M:
                    if(employees.Count==0) {hint=L.T("名册为空"); break;}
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

        internal Screen Render(int width,int height) {return RenderView(width,height,null,null).Screen;}
        internal Board RenderView(int width,int height,Action<string> input,Action<string[]> more) {
            int cols=Math.Min(width,190), rows=Math.Min(height,70);
            if(cols<38 || rows<14) {
                var tiny=new Screen(Math.Max(1,cols),Math.Max(1,rows));
                if(cols>=20) tiny.Write(0,0,"COCO : 39 x 14 min",Screen.Focus,Screen.Night);
                var small=new Board(tiny,input);
                if(input!=null)small.Hot(0,0,cols,1,()=>input("Q"));
                return small;
            }
            if(picker!=null){
                Actor peer=Partner(browse);
                return picker.Draw(cols,rows,Math.Max(0,lastTick),cast[browse],cast[browse].Name,peer,peer==null?"":peer.Name,input,more);
            }
            var view=new Screen(cols,rows);
            var board=new Board(view,input,more);
            int nx=zoom || cols<78 ? 1:2;
            int ny=zoom || rows<28 ? 1:2;
            twoColumns=nx==2;
            capacity=nx*ny;
            if(tour)focus=ReelSeat;
            int first=focus/capacity*capacity;
            int count=Math.Min(capacity,cast.Count-first);
            int pane=cols/nx, level=(rows-2)/ny;
            int scale=Math.Max(1,Math.Min(pane/49,(level-1)/13));
            int sw=Math.Min(78,pane/scale), sh=Math.Min(40,(level-1)*2/scale);
            int left=(cols-sw*scale*nx)/2;
            int top=1+(rows-2-ny*level)/2;

            view.Fill(0,0,cols,1,Screen.Panel);
            board.Tag(1,0,"COCO",UI.Red);
            string page=(first/capacity+1)+"/"+((cast.Count+capacity-1)/capacity);
            string title=(album ? (Demo?L.T("工位图鉴"):L.T("在职工位")) : (Demo?L.T("动作演示"):L.T("名册演示")))+"  "+page;
            if(tour)title=L.Pick("全员连播","Reel")+"   "+(SceneIndex+1).ToString("00")+" / "+ReelLength;
            board.Heading(9,0,cols-21,title);
            if(input!=null){board.Hot(0,0,8,1,()=>input("Q"));board.Hot(8,0,cols-20,1,()=>input("M"));}
            string state=album?L.T("工位照"):paused?L.T("暂停"):tour?Scene.Actions.Length+L.Pick(" 动作"," moves"):auto?L.T("自动巡场"):pinned>=0?L.T("动作锁定"):L.T("手动巡场");
            board.Right(cols-12,0,11,state,Screen.Secondary,Screen.Panel);
            if(input!=null && !album)board.Hot(cols-12,0,12,1,()=>input("Space"));
            if(cols>=76 && hint.Length>0)board.Center(34,0,cols-48,hint,Screen.Gray,Screen.Panel);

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
                    view.Write(sx+2,ty,coffee?L.T("咖啡角"):L.T("休息区"),Screen.Gray,Screen.Panel);
                    continue;
                }
                Actor who=cast[index];
                bool receiver=Receiver(index);
                bool switchSeat=index!=focus && (tour || !receiver);
                if(input!=null){
                    string key=(i+1).ToString();
                    board.Hot(sx,sy,available,level,()=>{if(!zoom && switchSeat)input(key);input("Z");});
                    board.Hot(sx,ty,available,1,()=>input(key));
                }
                bool paired=nx==2 && (i^1)<count;
                int action=album?-1:ActionAt(index);
                int t=frame-((index==focus && pinned>=0)?manualStart:0);
                Actor guest=!paired && action>=Scene.LinkStart?Partner(index):null;
                if(guest!=null){
                    Flight.Compact(board,sx,sy+pad,available,sh*scale/2,who,guest,action,t%Scene.Cycle);
                }else{
                    var scene=new Scene(sw,sh,who,index,zoom?flipSolo:i%nx==1,paired);
                    if(album)scene.Portrait();
                    else{
                        int neighbor=first+(i^1);
                        int partnerTick=frame-((neighbor==focus && pinned>=0)?manualStart:0);
                        int partner=paired?ActionAt(neighbor):-1;
                        scene.Draw(action,t,partner,partnerTick,frame);
                    }
                    view.Blit(scene,sx,sy+pad,scale);
                }
                bool selected=index==focus;
                int bg=selected?Screen.Selected:Screen.Panel;
                view.Fill(sx,ty,available,1,bg);
                board.Tag(sx+1,ty,(i+1).ToString(),selected?UI.Red:UI.Field,selected?UI.On:UI.Hint);
                string name=Demo ? who.Name : "#"+who.Number+" "+who.Name;
                string person=Demo ? who.Nick : Actor.Traits[who.Style];
                string verb=album ? who.Role : receiver?L.Pick("接住回传","Catch & return"):Scene.Actions[action];
                int n=Math.Min(available-13,Screen.Length(verb));
                if(guest!=null){
                    int space=available-n-11;
                    name=UI.Fit(name,space/2)+" / "+UI.Fit(guest.Name,space-space/2);
                }else if(Screen.Length(name)+Screen.Length(person)+n+11<=available)name+="  "+person;
                board.Text(sx+5,ty,available-n-8,name,UI.Text,bg,selected);
                board.Right(sx+available-2-n,ty,n,verb,selected?Screen.Focus:Screen.Secondary,bg);
                if(!album && input!=null){string slot=(i+1).ToString();board.Hot(sx+available-n-2,ty,n+1,1,()=>{if(switchSeat)input(slot);input("J");});}
            }
            var controls=new List<string>{
                "Q",L.Pick("返回","Back"),"P",L.Pick("上页","Prev"),"N",L.Pick("下页","Next")
            };
            if(!album)controls.InsertRange(2,new[]{"F",L.Pick("动作库","Moves"),"T",tour?L.Pick("锁定","Pin"):L.Pick("全员连播","Reel")});
            if(!album)controls.AddRange(new[]{
                "Space",paused?L.Pick("继续","Play"):L.Pick("暂停","Pause"),
                "J",L.Pick("下一动作","Next move"),"K",L.Pick("上一动作","Prev move")});
            controls.AddRange(new[]{"Z",zoom?L.Pick("总览","Grid"):L.Pick("放大","Zoom"),
                "M",Demo?L.Pick("花名册","Staff"):L.Pick("全员","All"),"Tab",L.Pick("选座","Select")});
            if(!album)controls.AddRange(new[]{"A",L.Pick("自动巡场","Auto tour"),".",L.Pick("逐帧","Step"),"R",L.Pick("重播","Replay")});
            board.Keys(1,rows-1,cols-2,Screen.Night,controls.ToArray());
            return board;
        }
        internal bool Key(string k){
            if(picker!=null){
                if(k=="Esc" || k=="Q" || k=="F" || k=="Ctrl+C"){picker=null;lastTick=-1;}
                else if(k=="Tab")browse=(browse+1)%cast.Count;
                else if(k=="Enter" && picker.Current>=0){
                    focus=browse;pinned=picker.Current;
                    if(!zoom)flipSolo=twoColumns && focus%2!=0;
                    manualStart=frame;picker=null;paused=false;auto=tour=false;lastTick=-1;
                }else picker.Key(k);
                return true;
            }
            if(k=="Esc" || k=="Q" || k=="Ctrl+C")return false;
            ConsoleKey code;
            string name=k=="Space"?"Spacebar":k=="."?"OemPeriod":k=="Left"||k=="Right"||k=="Up"||k=="Down"?k+"Arrow":
                k.Length==1 && char.IsDigit(k[0])?"D"+k:k;
            return !Enum.TryParse(name,true,out code) || Input(code);
        }
        public static void Run(string root,string home,string entry,bool photos) {
            new Office(root,home,entry??"",photos).Show(false);
        }
        internal void Show(bool nested) {
            using(var terminal=new Terminal(nested))
                terminal.Run(new ViewingRoom(this));
        }
        sealed class ViewingRoom : IConsoleView {
            readonly Office office;
            Commands menu;
            int height;
            public ViewingRoom(Office source){office=source;}
            public bool Done {get;private set;}
            public bool Animated {get{return office.Animated && menu==null;}}
            public int TickDelay {get{return 200;}}
            public int Revision {get{return 0;}}
            public bool Tick(){return false;}
            public void Click(Board view,int x,int y){view.Click(x,y);}
            public void Wheel(int x,int direction){Input(menu==null?direction>0?"N":"P":direction>0?"Down":"Up");}
            public void Input(string k,string text=""){
                if(menu!=null){
                    var action=menu.Key(k,height);
                    if(action==null)return;
                    menu=null;
                    if(k=="Esc" || k=="Ctrl+C")return;
                    k=action;
                }
                Done=!office.Key(k);
            }
            public Board Render(int cols,int rows,int tick){
                height=rows;
                if(menu!=null && cols>=38 && rows>=14)return menu.Draw(cols,rows,k=>Input(k));
                office.Tick(tick);
                return office.RenderView(cols,rows,k=>Input(k),pairs=>menu=new Commands(L.Pick("工位操作","Desk controls"),pairs));
            }
        }
    }
}
