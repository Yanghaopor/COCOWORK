namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;

    // A single keyboard/mouse index for the gallery and a real employee's desk.
    internal sealed class MotionPicker {
        static readonly string[] titles={
            L.Pick("工作","Work"),L.Pick("日常","Life"),L.Pick("关怀","Care"),L.Pick("创作","Make"),
            L.Pick("动物","Pets"),L.Pick("休闲","Play"),L.Pick("联动","Duo"),L.Pick("收藏","Saved")
        };
        static int[] Range(int from,int to){return Enumerable.Range(from,to-from).ToArray();}
        static readonly int[][] tracks={
            new[]{0,2,3,4,7,8,9,12,16,17},new[]{1,5,6,10,11,13,14,15},
            Range(Scene.CareStart,Scene.StudioStart),Range(Scene.StudioStart,Scene.CrittersStart),
            Range(Scene.CrittersStart,Scene.BreaktimeStart),Range(Scene.BreaktimeStart,Scene.LinkStart),
            Range(Scene.LinkStart,Scene.Actions.Length)
        };
        readonly HashSet<int> stars;
        readonly bool live;
        int group,index,offset,frame,last=-1;
        int[] choices;
        bool paused;
        public bool Animated {get{return !paused && Current>=0;}}
        public int Current {get{return choices.Length==0?-1:choices[index];}}
        public bool Paired {get{return Current>=Scene.LinkStart;}}
        public MotionPicker(int action,HashSet<int> favorites,bool real=false){
            stars=favorites;live=real;
            int section=Array.FindIndex(tracks,a=>a.Contains(action));
            Select(Math.Max(0,section),action);
        }
        void Select(int section,int action=-1){
            group=(section+titles.Length)%titles.Length;
            choices=group<tracks.Length?tracks[group]:stars.OrderBy(i=>i).ToArray();
            offset=0;
            Move(Math.Max(0,Array.IndexOf(choices,action)));
        }
        void Move(int at){
            index=choices.Length==0?0:(at+choices.Length)%choices.Length;
            frame=0;last=-1;
        }
        public void Key(string k){
            if(k.Length==1 && k[0]>='1' && k[0]<'1'+titles.Length)Select(k[0]-'1');
            else switch(k){
                case "Left":case "PgUp": Select(group-1);break;
                case "Right":case "PgDn":Select(group+1);break;
                case "Up":case "K":case "P":Move(index-1);break;
                case "Down":case "J":case "N":Move(index+1);break;
                case "Home":Move(0);break;
                case "End":Move(choices.Length-1);break;
                case "R":Move(index);paused=false;break;
                case "Space":paused=!paused;last=-1;break;
                case ".":paused=true;frame=(frame+1)%Scene.Cycle;break;
                case "S":
                    if(Current<0)break;
                    if(!stars.Remove(Current))stars.Add(Current);
                    if(group==tracks.Length){int old=index;Select(group);Move(Math.Min(old,choices.Length-1));}
                    break;
            }
        }
        void Tabs(Board b,int y){
            int width=(b.W-2)/titles.Length;
            if(width<(L.English?8:7)){
                b.Tag(1,y,"<",UI.Field,UI.Text,"Left");
                b.Center(5,y,b.W-10,(group+1)+" / "+titles.Length+"   "+titles[group]+"  "+choices.Length,UI.Accent);
                b.Tag(b.W-4,y,">",UI.Field,UI.Text,"Right");
                return;
            }
            for(int i=0;i<titles.Length;i++){
                int x=1+i*width,at=i;
                b.Fill(x,y,width-1,1,i==group?UI.Red:UI.Panel);
                b.Center(x,y,width-1,(i+1)+" "+titles[i],i==group?UI.On:UI.Hint);
                b.Hot(x,y,width-1,1,()=>Select(at));
            }
        }
        void Menu(Board b,int w,int y,int h){
            int step=h>=choices.Length*2?2:1,rows=h/step;
            offset=UI.Limit(offset,Math.Max(0,index-rows+1),Math.Max(0,Math.Min(index,choices.Length-rows)));
            b.Fill(1,y,w,h,UI.Panel);
            for(int i=offset;i<choices.Length && i<rows+offset;i++){
                int row=y+(i-offset)*step,a=choices[i],item=i;
                if(i==index)b.Fill(1,row,w-1,1,UI.Selected);
                b.Tag(1,row,(a+1).ToString("00"),i==index?UI.Red:UI.Panel,i==index?UI.On:UI.Dim);
                b.Text(6,row,w-8,Scene.Actions[a],i==index?UI.Text:UI.Hint,-1,i==index);
                if(stars.Contains(a))b.Heading(w-1,row,1,"*",UI.Accent);
                b.Hot(1,row,w-1,step,()=>Move(item));
            }
            b.Scroll(w,y,h,choices.Length,offset,Move);
        }
        void Stage(Board b,int x,int y,int w,int rows,Actor actor,Actor peer,int tick){
            if(Paired && peer!=null && w<68){
                Flight.Compact(b,x,y,w,rows,actor,peer,Current,frame);return;
            }
            int cols=Paired && peer!=null?2:1,pane=w/cols;
            int scale=Math.Max(1,Math.Min(pane/43,rows/12));
            int sw=Math.Min(78,pane/scale),sh=Math.Min(44,rows*2/scale);
            if(sh%2!=0)sh--;
            int left=x+(w-sw*scale*cols)/2,top=y+(rows-sh*scale/2)/2;
            var current=new Scene(sw,sh,actor,0,false,cols==2);
            current.Draw(Current,frame,cols==2?8:-1,frame,tick);
            b.Screen.Blit(current,left,top,scale);
            if(cols==2){
                var other=new Scene(sw,sh,peer,1,true,true);
                other.Draw(8,frame,Current,frame,tick);
                b.Screen.Blit(other,left+sw*scale,top,scale);
            }
        }
        public Board Draw(int width,int height,int tick,Actor actor,string name,Actor peer,string peerName,
                          Action<string> key,Action<string[]> more){
            var b=new Board(width,height,key,more);
            if(last>=0 && Animated)frame=(frame+UI.Limit(tick-last,0,Scene.Cycle))%Scene.Cycle;
            last=tick;
            bool tall=height>=20,compact=height<16;
            int head=tall?1:0,tabs=tall?3:1,top=tabs+(tall?2:1);
            int menu=width>=64 && !compact?Math.Min(width/3,29):0;
            if(Paired && peer!=null && width-menu-4<68)menu=0;
            int x=menu==0?1:menu+3,w=width-x-1,foot=height-1;
            int bottom=foot-(tall?3:compact?1:2);
            b.Tag(1,head,"ESC",UI.Red,UI.On,"Esc");
            string title=L.Pick("动作库","Moves")+"  "+Scene.Actions.Length;
            b.Heading(8,head,Math.Min(17,width-19),title);
            int start=Paired && live && peer!=null && width>=72?43:23;
            b.Right(start,head,width-start-1,Paired && peer!=null?name+"  /  "+peerName:name,UI.Text);
            b.Hot(22,head,width-22,1,()=>key("Tab"));
            Tabs(b,tabs);
            if(menu>0)Menu(b,menu,top,foot-top-(tall?1:0));
            if(Current>=0){
                Stage(b,x,top,w,bottom-top,actor,peer,frame);
                b.Hot(x,top,w,bottom-top,()=>key("Space"));
                b.Tag(x,bottom,"<",UI.Field,UI.Text,"Up");
                string mark=stars.Contains(Current)?"* ":"";
                string num=(Current+1).ToString("00");
                b.Center(x+3,bottom,w-6,num+"   "+mark+Scene.Actions[Current],UI.Text);
                b.Tag(x+w-3,bottom,">",UI.Field,UI.Text,"Down");
                b.Hot(x+3,bottom,w-6,1,()=>key("Enter"));
                if(!compact){
                    int y=bottom+1;
                    string time=(frame+1).ToString("00")+" / "+Scene.Cycle;
                    b.Text(x,y,8,time,UI.Dim);
                    b.Line(x+9,y,w-18);
                    b.Line(x+9,y,(w-18)*(frame+1)/Scene.Cycle,UI.Red);
                    b.Right(x+w-9,y,9,paused?L.Pick("暂停","Paused"):"4.0 s",UI.Hint);
                    b.Pointer(x+9,y,w-18,1,(u,v)=>{frame=u*(Scene.Cycle-1)/(w-19);paused=true;});
                }
            }else{
                b.Center(x,top+(bottom-top)/2,w,L.Pick("选中动作后按 S 收藏","Press S on a move to save it"),UI.Hint);
            }
            string apply=live?L.Pick("互动","Play"):L.Pick("锁定","Pin");
            if(Paired && live && peer!=null && width>=72){
                b.Tag(23,head,L.Pick("C 聊天","C Chat"),UI.Field,UI.Text,"C");
                b.Tag(33,head,L.Pick("M 邮件","M Mail"),UI.Field,UI.Text,"M");
            }
            var controls=new List<string>{"Enter",apply,"Esc",L.Pick("返回","Back"),
                "Tab",Paired && live?L.Pick("换搭档","Partner"):L.Pick("换人","Actor"),
                "S",Current>=0 && stars.Contains(Current)?L.Pick("取消收藏","Unsave"):L.Pick("收藏","Save"),
                "Space",paused?L.Pick("继续","Play"):L.Pick("暂停","Pause"),
                "Right",L.Pick("分类","Group"),"Down",L.Pick("下一个","Next"),
                "R",L.Pick("重播","Replay"),".",L.Pick("逐帧","Step")};
            if(Paired && live && peer!=null)
                controls.AddRange(new[]{"C",L.T("聊天"),"M",L.T("邮件")});
            b.Keys(1,foot,width-2,UI.Panel,controls.ToArray());
            return b;
        }
    }
}
