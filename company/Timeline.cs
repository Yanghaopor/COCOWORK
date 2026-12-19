namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;

    internal sealed partial class Dashboard {
        static string NoticeHint {get{return L.Pick("系统通知不能派工，请先写要求。","Notices cannot become tasks.");}}
        sealed class Bubble {
            public Posting Post;
            public int Y,Height,Width;
            public string Date;
            public string[] Body;
        }
        readonly List<Bubble> bubbles=new List<Bubble>();
        int cachedThread,cachedLast,cachedWidth,cachedHeight,cachedRoom,cachedCount,total;
        bool cachedMail;
        void Arrange(Discussion t,int w,int h,bool mailView,int room){
            // Posts are append-only. Rewrap existing text only if its width
            // or spacing changes, not every time a pending reply arrives.
            bool append=cachedThread==t.Id && w==cachedWidth && mailView==cachedMail &&
                (room>=11)==(cachedRoom>=11) && (mailView || (room>=16)==(cachedRoom>=16)) &&
                cachedCount>0 && cachedCount<=t.Posts.Length && t.Posts[cachedCount-1].Id==cachedLast;
            int from=append?cachedCount:0;
            cachedThread=t.Id;cachedLast=t.Latest;cachedWidth=w;cachedHeight=h;
            cachedCount=t.Posts.Length;cachedMail=mailView;cachedRoom=room;
            if(from==cachedCount)return;
            int y=append?total:0;string last=append?UI.Day(t.Posts[from-1].Time):"";
            if(!append)bubbles.Clear();
            int max=mailView?w-8:Math.Min(90,Math.Max(w*2/3,w-36));
            if(w<56 && !mailView)max=w-(w<50?9:15);
            for(int i=from;i<t.Posts.Length;i++){
                var m=t.Posts[i];
                string day=UI.Day(m.Time);
                if(day!=last && room>=11){
                    bubbles.Add(new Bubble{Date=day,Y=y,Height=2});y+=2;last=day;
                }
                var lines=UI.Wrap(m.Text,max-4).ToArray();
                int space=mailView?4:room<16?2:3;
                int span=mailView?w-4:Math.Min(max,Math.Max(12,lines.Max(line=>UI.Len(line))+4));
                int size=lines.Length+space;
                bubbles.Add(new Bubble{Post=m,Y=y,Height=size,Width=span,Body=lines});
                y+=size;
            }
            total=y;
        }
        int FirstVisible(int skip){
            int lo=0,hi=bubbles.Count;
            while(lo<hi){
                int mid=lo+(hi-lo)/2;
                if(bubbles[mid].Y+bubbles[mid].Height<=skip)lo=mid+1;
                else hi=mid;
            }
            return lo;
        }
        string ReplyStatus(Discussion t){
            var reply=t.Pending;
            if(c.Running(reply))return c.Progress(reply);
            if(reply.State=="排队" && c.Data.Paused)return L.Pick("派工已暂停","Paused");
            return L.T(reply.State);
        }
        void Timeline(Inbox box,Discussion t,int x,int w){
            if(t==null){
                int y=(top+end)/2;
                if(end-top>=13)b.Stamp(x+w/2-6,y-5,UI.Accent);
                b.Center(x,y+1,w,box.Mail?L.T("没有选中的邮件"):L.T("没有选中的对话"),UI.Text);
                b.Center(x,y+3,w,L.T("N 联系员工    D 安排同事交流"),UI.Hint);
                return;
            }
            int start=top+(height>=23?4:2);
            int pad=writing!=null && !searching?Math.Min(6,Math.Max(3,(end-start)/3)):height>=20?3:2;
            int stop=end-pad,room=stop-start;
            bool pending=t.Pending!=null;
            bool playing=sound.Active && sound.Thread==t.Id;
            string title=t.Title;
            if(!box.Mail && !t.Members.Contains(0))title=string.Join("  /  ",t.Members.Select(c.Name));
            string status=playing?sound.Name+"  "+sound.Meter:pending?ReplyStatus(t)+(t.Waiting>0?" +"+t.Waiting:""):
                t.Posts.Length+(L.English?(t.Posts.Length==1?" message":" messages"):" 条"+(box.Mail?"邮件":"消息"));
            bool unseen=t.Unread && box.State.Scroll>0 && writing==null;
            if(unseen)status="End ↓ "+t.UnreadCount+L.Pick(" 条新消息"," new");
            int side=Math.Min(w-13,UI.Len(status)+3);
            b.Heading(x+3,top+1,w-side-4,title);
            b.Right(x+w-side-1,top+1,side-1,status,unseen?UI.On:playing?UI.Success:pending?UI.Accent:UI.Dim,unseen?UI.Red:-1);
            if(unseen || pending)b.Hot(x+w-side-1,top+1,side,1,()=>Input(unseen?"End":"!"));
            if(start==top+4){
                string label=box.Mail?L.T("内部通信"):t.Members.Contains(0)?L.T("与老板的对话"):L.T("同事讨论");
                if(t.Members.Any(n=>n>0 && !c.Get(n).Active))label+=L.T("  /  含离职员工");
                else if(w>=62)label+=L.Pick("   /   仅交流","   /   Chat only");
                string speaking=box.Spoken>0?L.T("第 ")+(Array.FindIndex(t.Posts,m=>m.Id==box.Spoken)+1)+L.Pick(" 条",""):L.T("最近一条");
                b.Text(x+3,top+2,w-(w>=56?33:6),label,UI.Hint);
                if(w>=56)b.Right(x+w-29,top+2,27,L.T("[ ] 选听    ")+speaking,UI.Dim);
                b.Rule(x+2,top+3,w-4);
            }
            if(pending && stop-start>=2){
                bool retry=t.Problem!=null;
                bool resume=c.Data.Paused && t.Pending.State=="排队";
                string key=retry?"R":resume?"P":"!";
                string button=retry?L.Pick("R 重试","R Retry"):resume?L.Pick("P 继续","P Resume"):L.Pick("! 详情","! Details");
                string why=retry?c.Name(t.Problem.Owner)+"  ·  "+L.T(t.Problem.State)+"  "+t.Problem.Error:
                    resume?L.Pick("请恢复派工以继续回复。","Resume dispatch for replies."):
                    c.Name(t.Pending.Owner)+"  ·  "+ReplyStatus(t);
                int at=x+w-4-UI.Len(button);
                b.Text(x+3,stop-1,at-x-4,why,retry?UI.Danger:UI.Success);
                b.Hot(x+2,stop-1,at-x-2,1,()=>Input("!"));
                b.Tag(at,stop-1,button,UI.Field,retry?UI.Accent:UI.Hint,key);
                stop--;
            }
            int h=Math.Max(1,stop-start);
            if(t.Posts.Length==0){
                b.Center(x,start+h/2,w,pending?L.T("等待 ")+c.Name(t.Pending.Owner)+L.T(" 的第一条消息"):L.T("暂无消息"),UI.Hint);
                historyMax=0;
            }else{
                bool layout=cachedThread!=t.Id || cachedLast!=t.Latest || cachedWidth!=w || cachedHeight!=h || cachedRoom!=room;
                Arrange(t,w,h,box.Mail,room);
                historyMax=Math.Max(0,total-h);
                // Reading history pins a message and row, even across a new
                // reply, a resize, or a visit to the other inbox.
                if(layout && box.AnchorThread==t.Id && box.State.Scroll>0 && box.State.Scroll==box.AnchorScroll){
                    var anchor=bubbles.FirstOrDefault(item=>item.Post!=null && item.Post.Id==box.AnchorPost);
                    if(anchor!=null)box.State.Scroll=historyMax-anchor.Y-Math.Min(box.AnchorOffset,anchor.Height-1);
                }
                box.State.Scroll=UI.Limit(box.State.Scroll,0,historyMax);
                int skip=historyMax-box.State.Scroll;
                box.AnchorThread=0;
                for(int i=FirstVisible(skip);i<bubbles.Count;i++){
                    var item=bubbles[i];
                    if(item.Y>=skip+h)break;
                    if(item.Post!=null && box.AnchorThread==0 && box.State.Scroll>0){
                        box.AnchorThread=t.Id;box.AnchorPost=item.Post.Id;
                        box.AnchorOffset=skip-item.Y;box.AnchorScroll=box.State.Scroll;
                    }
                    int y=start+item.Y-skip;
                    if(item.Date!=null){
                        if(y>=start)b.Center(x,y,w,item.Date,UI.Dim);
                    }else DrawMessage(t,item,x,y,w,start,stop,box.Mail);
                }
                b.Scroll(x+w-1,start,h,total,skip,index=>box.State.Scroll=Math.Max(0,historyMax-index));
            }
            ReplyBar(box,t,x,w,end-pad,pad);
        }
        void DrawMessage(Discussion t,Bubble item,int x,int y,int w,int topY,int bottom,bool isMail){
            var m=item.Post;
            int color=UI.Tone(m.From);
            bool right=!isMail && (m.From==0 || (!t.Members.Contains(0) && m.From!=t.Members[0]));
            int icon=w<50?0:8;
            int bx=isMail?x+2:right?x+w-item.Width-icon-4:x+icon+4;
            int bg=isMail?UI.Panel:m.From==0?UI.Alert:right?UI.Note:UI.Field;
            bool compact=item.Height-item.Body.Length==2;
            int body=y+(compact?1:2);
            int first=Math.Max(body,topY),last=Math.Min(bottom,body+item.Body.Length);
            bool focus=Box.Source==m.Id || Box.Spoken==m.Id || sound.Active && m.Id==sound.Message;
            if(isMail){
                int a=Math.Max(y,topY),z=Math.Min(bottom,y+item.Height-1);
                b.Fill(bx,a,item.Width,z-a,bg);
                b.Fill(bx,a,1,z-a,color);
                if(y>=topY){
                    string job=m.Job==0?"":"   #"+m.Job;
                    b.Heading(bx+2,y,item.Width-12,m.Sender(c)+"  →  "+c.Name(m.To)+job,color);
                    b.Right(bx+item.Width-9,y,7,UI.Clock(m.Time),UI.Dim);
                }
            }else{
                if(icon!=0 && y>=topY && y+3<=bottom){
                    int face=right?x+w-icon-2:x+2;
                    int rise=sound.Active && sound.Message==m.Id && y>topY?Math.Min(1,sound.Lift):0;
                    b.Face(c,m.From,face,y,true,rise);
                    b.Hot(face,y,icon,3,()=>{if(m.From>0){Box.Spoken=m.Id;Listen("Space");}});
                }
                if(y>=topY){
                    string role=m.From==0?"":c.Get(m.From).Title;
                    string who=c.Name(m.From);
                    if(t.Members.Length>2)who+=" → "+c.Name(m.To);
                    string meta=(role!="" && w>=66?"  "+UI.Fit(role,12):"")+"   "+UI.Clock(m.Time);
                    int span=w-icon-7;
                    who=UI.Fit(who,Math.Max(4,span-UI.Len(meta)));
                    int at=right?bx+item.Width-UI.Len(who)-UI.Len(meta):bx;
                    b.Heading(at,y,span,who,color);
                    b.Text(at+UI.Len(who),y,span-UI.Len(who),meta,UI.Dim);
                }
                if(!compact && body-1>=topY && body-1<bottom)b.Line(bx+1,body-1,item.Width-2,bg);
                if(body+item.Body.Length>=topY && body+item.Body.Length<bottom)
                    for(int i=1;i<item.Width-1;i++)b.Pixel(bx+i,(body+item.Body.Length)*2,bg);
                b.Fill(bx,first,item.Width,last-first,bg);
            }
            if(focus)b.Fill(right?bx+item.Width-1:bx,first,1,last-first,color);
            for(int j=first;j<last;j++)b.Text(bx+2,j,item.Width-4,item.Body[j-body]);
            if(m.From>0)b.Hot(bx,first,item.Width,last-first,()=>{
                if(c.Get(m.From).Active){Box.Peer=m.From;Box.Source=0;}
                Box.Spoken=m.Id;
            });
            else if(m.SystemNotice)b.Hot(bx,first,item.Width,last-first,()=>Toast(NoticeHint));
            else if(m.BossText && c.Get(m.To)!=null && c.Get(m.To).Active)b.Hot(bx,first,item.Width,last-first,()=>{
                Box.Peer=m.To;Box.Source=Box.Source==m.Id?0:m.Id;
            });
        }
        void ReplyBar(Inbox box,Discussion t,int x,int w,int y,int h){
            string name=c.Name(box.Peer);
            bool can=box.Peer!=0 && t.Posts.Length>0;
            string target=can?L.T("回复 ")+name:t.Posts.Length==0?L.T("等待来信"):L.T("历史记录");
            bool editing=writing!=null && !searching;
            b.Fill(x+2,y,w-4,h,UI.Panel);
            if(editing){
                b.ClearHits();
                b.Text(x+4,y,w-22,target,UI.Accent);
                b.Hot(x+2,y,w-4,1,CyclePeer);
                b.Right(x+w-17,y,13,writing.Value.Length+" / 12000",UI.Dim);
                writing.Draw(b,x+3,y+1,w-6,h-1,L.T("以老板身份发言…"));
                return;
            }
            int ty=y+(h==3?1:0);
            if(!can){b.Text(x+4,ty,w-8,target,UI.Dim);return;}
            bool multi=t.Recipients(c).Length>1;
            bool draft=box.Draft(t.Id,box.Peer)!="";
            string msg=draft?L.T("继续草稿"):L.T("输入消息");
            string enter="Enter "+msg;
            int right=x+w-UI.Len(enter)-5;
            b.Hot(x+2,y,w-4,h,()=>BeginWrite(false));
            b.Tag(right,ty,enter,UI.Red,UI.On,"Enter");
            string transfer=box.Source==0?L.Pick("F6 转为任务","F6 Create task"):L.Pick("F6 派发所选","F6 Use selection");
            int task=right-UI.Len(transfer)-4;
            if((!t.NoticeOnly || draft) && task>=x+17){
                b.Tag(task,ty,transfer,UI.Selected,box.Source==0?UI.Text:UI.Accent,"F6");
                right=task;
            }
            int label=Math.Min(right-x-6,UI.Len(target)+3);
            b.Heading(x+4,ty,label,target,UI.Text);
            if(multi){
                string swap=width<SplitAt?"← →":"Tab";
                int room=right-x-5-label;
                if(room>=3)b.Text(x+4+label,ty,room,swap+(room>=12?L.T(" 换人"):""),UI.Dim);
                b.Hot(x+2,y,right-x-3,h,CyclePeer);
            }
        }
    }
}
