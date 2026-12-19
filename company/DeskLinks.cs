namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;

    internal sealed partial class Dashboard {
        sealed class DeskMoment {
            public int From,To,Action,Start;
            public bool Manual;
            public Posting Message;
            public bool Pair {get{return Action>=Scene.LinkStart;}}
            public bool Care {get{return Action>=Scene.CareStart && Action<Scene.StudioStart;}}
        }
        readonly HashSet<int> savedMoves=new HashSet<int>();
        readonly Queue<Posting> deliveries=new Queue<Posting>();
        int seenPosts,moveOwner,movePeer,nextVisit,visitIndex;
        MotionPicker moves;
        DeskMoment moment;
        struct Hand {
            public int X,Y,Ceiling;
            public Hand(int x,int y,int ceiling){X=x;Y=y;Ceiling=ceiling;}
        }
        readonly Dictionary<int,Hand> hands=new Dictionary<int,Hand>();
        static readonly string[] reactions={
            L.Pick("眯起眼睛，又往掌心蹭了蹭。","Leans into one more pat."),
            L.Pick("把花插进了最喜欢的杯子。","Finds a favorite mug for the flower."),
            L.Pick("啪！这一掌够响。","Smack! That was a good one."),
            L.Pick("把下巴埋进了围巾。","Tucks their chin into the scarf."),
            L.Pick("把好运分给了大家。","Shares the good luck around."),
            L.Pick("闭上眼睛，悄悄许了个愿。","Closes their eyes and makes a wish.")
        };
        static readonly string[] chirps={
            L.Pick("嗯，嘿嘿","Mmm, hehe"),L.Pick("哇，好香","Oh, so sweet"),
            L.Pick("耶","Yay"),L.Pick("暖和啦","So cozy"),L.Pick("叮，接好","Ding, catch"),
            L.Pick("嘘，许个愿","Shh, wish")
        };
        void SaveFavorites(){
            if(savedMoves.SetEquals(c.Data.SavedMoves))return;
            var previous=c.Data.SavedMoves;
            c.Data.SavedMoves=savedMoves.OrderBy(i=>i).ToList();
            try{c.Save();}
            catch{
                c.Data.SavedMoves=previous;savedMoves.Clear();savedMoves.UnionWith(previous);
                moves=null;album=null;throw;
            }
        }
        void PickMove(int person,string key){
            var p=c.Live(person);
            var crew=c.Staff.ToArray();
            moveOwner=p.Id;
            movePeer=NextPeer(crew,person,person);
            string state,line;
            int action=key=="I"?Scene.CareStart:key=="K"?Scene.LinkStart:Status(p,out state,out line);
            if(key=="K" && movePeer==0){Toast(L.Pick("需要两位在职员工才能隔桌互动。","Duo moves need two employees."));return;}
            moves=new MotionPicker(action,savedMoves,true);
        }
        static int NextPeer(Employee[] crew,int current,int exclude){
            if(crew.Length<2)return 0;
            int next=Array.FindIndex(crew,p=>p.Id==current);
            do{next=(next+1)%crew.Length;}while(crew[next].Id==exclude);
            return crew[next].Id;
        }
        // An editable invitation, never a sent message. Pairing an action with a
        // topic keeps a scene going without putting it in anybody's work history.
        static readonly string[] topics={
            L.Pick("午休时，纸团滚到了隔壁的键盘边。里面画了什么？让同事猜猜看。","A paper ball rolls onto the next keyboard at lunch. Ask your teammate to guess the drawing inside."),
            L.Pick("假如办公室养了只送信的鸽子，给它起个名字，和同事商量它的第一趟差事。","Name the office carrier pigeon and plan its first delivery with a teammate."),
            L.Pick("用一个表情形容今天的心情，让同事猜猜为什么。","Pick one emoji for your mood today. Ask a teammate to guess why."),
            L.Pick("如果咖啡能坐滑板送到工位，你会给同事点什么？聊聊彼此的口味。","If coffee arrived by skateboard, what would you order for your teammate? Compare tastes."),
            L.Pick("挑一处你喜欢的同事的小习惯，跟对方说句贴心的话。不了解的事就直接问。","Share a small thing you appreciate about your teammate. Ask about anything you don't know."),
            L.Pick("约同事比一场回旋纸飞机。各自说一个离谱但公平的比赛规则。","Challenge your teammate to a paper plane contest. Each of you gets one silly but fair rule.")
        };
        void MoveKey(string k){
            if(k=="Esc" || k=="F" || k=="Ctrl+C" || k=="Q"){moves=null;return;}
            var crew=c.Staff.ToArray();
            if(crew.Length==0){moves=null;return;}
            if(k=="Tab"){
                if(moves.Paired)movePeer=NextPeer(crew,movePeer,moveOwner);
                else if(crew.Length>1){
                    moveOwner=NextPeer(crew,moveOwner,0);
                    movePeer=NextPeer(crew,moveOwner,moveOwner);
                }
                return;
            }
            if(moves.Paired && movePeer!=0 && (k=="C" || k=="M")){
                string topic=topics[moves.Current-Scene.LinkStart];
                moves=null;OpenInbox(k=="C"?"聊天":"邮件",moveOwner);Compose(true,movePeer,topic);return;
            }
            if(k!="Enter" || moves.Current<0){moves.Key(k);return;}
            if(moves.Paired && movePeer==0){moves=null;Toast(L.Pick("需要另一位在职员工。","Choose a second employee first."));return;}
            int action=moves.Current;
            var who=c.Live(moveOwner);
            if(moves.Paired)c.Live(movePeer);
            if(action>=Scene.CareStart && action<Scene.StudioStart){
                int gesture=action-Scene.CareStart;
                c.Support(who.Id,gesture);
                if(!Muted && !sound.Pending && !sound.Active)
                    sound.Speak(who,new Posting{Text=chirps[gesture]},c.Data.VoiceVolume,false);
            }
            moment=new DeskMoment{From=moveOwner,To=moves.Paired?movePeer:0,Action=action,Start=frame,Manual=true};
            moves=null;news=false;seat=Array.FindIndex(crew,p=>p.Id==who.Id);Go(1);
            nextVisit=frame+Scene.Cycle*4;
        }
        Board MoveView(){
            var actor=c.Get(moveOwner);var peer=c.Get(movePeer);
            if(actor==null || !actor.Active){moves=null;return Render(width,height,frame);}
            if(peer==null || !peer.Active)movePeer=0;
            return moves.Draw(width,height,frame,c.Sprite(actor),actor.Name,movePeer==0?null:c.Sprite(peer),c.Name(movePeer),
                k=>Input(k),More);
        }

        // Consume only appended posts. Opening an old ledger must never replay it.
        void CollectDeliveries(){
            if(seenPosts>c.Data.Posts.Count){deliveries.Clear();seenPosts=c.Data.Posts.Count;}
            while(seenPosts<c.Data.Posts.Count){
                var post=c.Data.Posts[seenPosts++];
                if(post.From<=0 || post.To<=0 || post.From==post.To)continue;
                if(deliveries.Count>=8)deliveries.Dequeue();
                deliveries.Enqueue(post);
            }
        }
        bool Resting(Employee p){
            return c.ActiveFor(p.Id)==null && !pendingJobs.ContainsKey(p.Id);
        }
        void StartMoments(Employee[] crew,int first){
            hands.Clear();
            CollectDeliveries();
            if(moment!=null && (frame<moment.Start || frame-moment.Start>=Scene.Cycle ||
                !crew.Any(p=>p.Id==moment.From) || moment.Pair && !crew.Any(p=>p.Id==moment.To)))moment=null;
            if(moment!=null && (moment.Manual || moment.Message!=null || deliveries.Count==0))return;
            while(deliveries.Count>0){
                var m=deliveries.Dequeue();
                if(!crew.Any(p=>p.Id==m.From) || !crew.Any(p=>p.Id==m.To))continue;
                moment=new DeskMoment{From=m.From,To=m.To,Action=Scene.LinkStart+(m.Channel=="邮件"?Flight.Mail:Flight.Message),Message=m,Start=frame};
                nextVisit=frame+Scene.Cycle*4;return;
            }
            if(nextVisit==0)nextVisit=frame+Scene.Cycle*2;
            if(frame<nextVisit || !c.Data.Social || c.Data.Paused || crew.Length<2)return;
            nextVisit=frame+Scene.Cycle*4;
            var free=crew.Skip(first).Take(seats).Where(Resting).ToArray();
            if(free.Length<2)return;
            var a=free[visitIndex%free.Length];
            var other=free[(visitIndex+1+visitIndex/free.Length%(free.Length-1))%free.Length];
            int kind=other.Stress>2?Flight.Coffee:idleLinks[visitIndex%idleLinks.Length];
            visitIndex++;
            moment=new DeskMoment{From=a.Id,To=other.Id,Action=Scene.LinkStart+kind,Start=frame};
        }
        static readonly int[] idleLinks={Flight.Paper,Flight.Plane,Flight.Coffee,Flight.Heart};
        void MomentOverlay(int x,int y,int w,int h){
            if(moment==null)return;
            var play=moment;
            Hand origin,destination;
            bool left=hands.TryGetValue(play.From,out origin),right=hands.TryGetValue(play.To,out destination);
            if(play.Pair && (left || right)){
                if(!left)origin=new Hand(destination.X>x+w/2?x+4:x+w-5,destination.Y,destination.Ceiling);
                if(!right)destination=new Hand(origin.X>x+w/2?x+4:x+w-5,origin.Y,origin.Ceiling);
                int minX=width,minY=height,maxX=-1,maxY=-1;
                Flight.Draw((px,py,rgb)=>{
                    if(px<x || px>=x+w || py<(y+1)*2 || py>=(y+h)*2)return;
                    b.Pixel(px,py,rgb);
                    minX=Math.Min(minX,px);maxX=Math.Max(maxX,px);
                    minY=Math.Min(minY,py/2);maxY=Math.Max(maxY,py/2);
                },play.Action-Scene.LinkStart,frame-play.Start,origin.X,origin.Y,destination.X,destination.Y,Math.Min(origin.Ceiling,destination.Ceiling));
                if(play.Message!=null && maxX>=minX)
                    b.Hot(minX,minY,maxX-minX+1,maxY-minY+1,()=>Follow(play.Message));
            }
            string name=c.Name(play.From);
            string text=play.Pair?name+"  →  "+c.Name(play.To)+"     "+Scene.Actions[play.Action]:
                play.Care?name+"   "+reactions[play.Action-Scene.CareStart]:
                L.Pick("动作预览   ","Preview   ")+name+"   /   "+Scene.Actions[play.Action];
            if(play.Message!=null)text+="    "+L.Pick("O 打开","O to open");
            b.Text(2,end,width-4,text,play.Care?UI.Accent:UI.Text);
            if(play.Message!=null)b.Hot(1,end,width-2,1,()=>Follow(play.Message));
        }
        void Follow(Posting m){moment=null;OpenInbox(m.Channel,0,m.Thread);}
    }
}
