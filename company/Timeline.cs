namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;

    internal sealed partial class Dashboard {
        sealed class Bubble {
            public Posting Post;
            public int Y,Height,Width;
            public string Date;
            public string[] Body;
        }
        readonly List<Bubble> bubbles=new List<Bubble>();
        int cachedThread,cachedLast,cachedWidth,cachedHeight,total;
        void Arrange(Discussion t,int w,int h,bool mailView){
            if(cachedThread==t.Id && cachedLast==t.Latest && w==cachedWidth && h==cachedHeight)return;
            cachedThread=t.Id;cachedLast=t.Latest;cachedWidth=w;cachedHeight=h;
            int y=0;string last="";
            bubbles.Clear();
            int max=mailView?w-8:Math.Min(90,Math.Max(w*2/3,w-36));
            if(w<56 && !mailView)max=w-(w<50?9:15);
            foreach(var m in t.Posts){
                string day=UI.Day(m.Time);
                if(day!=last && h>=11){
                    bubbles.Add(new Bubble{Date=day,Y=y,Height=2});y+=2;last=day;
                }
                var lines=UI.Wrap(m.Text,max-4).ToArray();
                int space=mailView?4:h<16?2:3;
                int span=mailView?w-4:Math.Min(max,Math.Max(12,lines.Max(line=>UI.Len(line))+4));
                int size=lines.Length+space;
                bubbles.Add(new Bubble{Post=m,Y=y,Height=size,Width=span,Body=lines});
                y+=size;
            }
            total=y;
        }
        void Timeline(Inbox box,Discussion t,int x,int w){
            if(t==null){
                int y=(top+end)/2;
                if(end-top>=13)b.Stamp(x+w/2-6,y-5,UI.Peach);
                b.Center(x,y+1,w,box.Mail?"没有选中的邮件":"没有选中的对话",UI.Text);
                b.Center(x,y+3,w,"N 联系员工    D 安排同事交流",UI.Hint);
                return;
            }
            int start=top+(height>=23?4:2);
            int pad=writing!=null && !searching?Math.Min(6,Math.Max(3,(end-start)/3)):height>=20?3:2;
            int stop=end-pad;
            bool pending=t.Pending!=null;
            bool playing=sound.Active && sound.Thread==t.Id;
            string title=t.Title;
            if(!box.Mail && !t.Members.Contains(0))title=string.Join("  /  ",t.Members.Select(c.Name));
            string status=playing?sound.Name+"  "+sound.Meter:pending?c.Name(t.Pending.Owner)+"  "+t.Pending.State:
                t.Posts.Length+" 条"+(box.Mail?"邮件":"消息");
            int side=Math.Min(w/2,UI.Len(status)+3);
            b.Text(x+3,top+1,w-side-4,title);
            b.Right(x+w-side-1,top+1,side-1,status,playing?UI.Mint:pending?UI.Peach:UI.Dim);
            if(start==top+4){
                string label=box.Mail?"内部通信":t.Members.Contains(0)?"与老板的对话":"同事讨论";
                if(t.Members.Any(n=>n>0 && !c.Get(n).Active))label+="  /  含离职员工";
                string speaking=box.Spoken>0?"第 "+(Array.FindIndex(t.Posts,m=>m.Id==box.Spoken)+1)+" 条":"最近一条";
                b.Text(x+3,top+2,w-29,label,UI.Hint);
                if(w>=56)b.Right(x+w-29,top+2,27,"[ ] 选听    "+speaking,UI.Dim);
                b.Rule(x+2,top+3,w-4);
            }
            int h=Math.Max(1,stop-start);
            if(t.Posts.Length==0){
                b.Center(x,start+h/2,w,pending?"等待 "+c.Name(t.Pending.Owner)+" 的第一条消息":"暂无消息",UI.Hint);
                if(pending)b.Center(x+1,start+h/2+1,w-2,t.Pending.Error,UI.Rose);
            }else{
                Arrange(t,w,h,box.Mail);
                historyMax=Math.Max(0,total-h);
                box.State.Scroll=UI.Limit(box.State.Scroll,0,historyMax);
                int skip=historyMax-box.State.Scroll;
                foreach(var item in bubbles){
                    if(item.Y+item.Height<=skip || item.Y>=skip+h)continue;
                    int y=start+item.Y-skip;
                    if(item.Date!=null){
                        if(y>=start)b.Center(x,y,w,item.Date,UI.Dim);
                    }else DrawMessage(t,item,x,y,w,start,stop,box.Mail);
                }
                b.Scroll(width-1,start,h,total,skip);
            }
            ReplyBar(box,t,x,w,stop,pad);
        }
        void DrawMessage(Discussion t,Bubble item,int x,int y,int w,int topY,int bottom,bool isMail){
            var m=item.Post;
            int color=UI.Tone(m.From);
            bool right=!isMail && (m.From==0 || (!t.Members.Contains(0) && m.From!=t.Members[0]));
            bool big=w>=76 && item.Height>=5;
            int icon=w<50?0:big?16:8;
            int bx=isMail?x+2:right?x+w-item.Width-icon-4:x+icon+4;
            int bg=isMail?UI.Side:m.From==0?UI.Warm:right?UI.Cool:UI.Block;
            bool compact=item.Height-item.Body.Length==2;
            int body=y+(compact?1:2);
            int first=Math.Max(body,topY),last=Math.Min(bottom,body+item.Body.Length);
            bool focus=Box.Spoken==m.Id || sound.Active && m.Id==sound.Message;
            if(isMail){
                int a=Math.Max(y,topY),z=Math.Min(bottom,y+item.Height-1);
                b.Fill(bx,a,item.Width,z-a,bg);
                b.Fill(bx,a,1,z-a,color);
                if(y>=topY){
                    string job=m.Job==0?"":"   #"+m.Job;
                    b.Text(bx+2,y,item.Width-12,c.Name(m.From)+"  →  "+c.Name(m.To)+job,color);
                    b.Right(bx+item.Width-9,y,7,UI.Clock(m.Time),UI.Dim);
                }
            }else{
                if(icon!=0 && y>=topY && y+(big?5:3)<=bottom){
                    int face=right?x+w-icon-2:x+2;
                    int rise=sound.Active && sound.Message==m.Id && y>topY?Math.Min(1,sound.Lift):0;
                    b.Face(c,m.From,face,y,!big,rise);
                    b.Hot(face,y,icon,big?5:3,()=>{if(m.From>0){Box.Spoken=m.Id;Listen("Space");}});
                }
                if(y>=topY){
                    string role=m.From==0?"":c.Get(m.From).Title;
                    string who=c.Name(m.From);
                    if(t.Members.Length>2)who+=" → "+c.Name(m.To);
                    string meta=(role!="" && w>=66?"  "+UI.Fit(role,12):"")+"   "+UI.Clock(m.Time);
                    int span=w-icon-7;
                    who=UI.Fit(who,Math.Max(4,span-UI.Len(meta)));
                    int at=right?bx+item.Width-UI.Len(who)-UI.Len(meta):bx;
                    b.Text(at,y,span,who,color);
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
                if(c.Get(m.From).Active)Box.Peer=m.From;
                Box.Spoken=m.Id;
            });
        }
        void ReplyBar(Inbox box,Discussion t,int x,int w,int y,int h){
            string name=c.Name(box.Peer);
            bool can=box.Peer!=0 && t.Posts.Length>0;
            string target=can?"回复 "+name:t.Posts.Length==0?"等待来信":"历史记录";
            bool editing=writing!=null && !searching;
            b.Fill(x+2,y,w-4,h,UI.Side);
            int label=Math.Min(w-25,UI.Len(target)+4);
            if(editing){
                b.Text(x+4,y,w-22,target,UI.Peach);
                b.Right(x+w-17,y,13,writing.Value.Length+" / 12000",UI.Dim);
                writing.Draw(b,x+3,y+1,w-6,h-1,"以老板身份发言…");
                return;
            }
            int ty=y+(h==3?1:0);
            b.Text(x+4,ty,label,target,can?UI.Peach:UI.Dim);
            if(can){
                bool multi=t.Recipients(c).Length>1;
                if(multi){
                    string swap=width<SplitAt?"← →":"Tab";
                    if(w-label-24>=3)b.Text(x+4+label,ty,w-label-24,swap+(w-label>=33?" 换人":""),UI.Dim);
                    b.Hot(x+2,y,w/2,h,CyclePeer);
                }
                string msg=box.Drafts.ContainsKey(t.Id)&&box.Drafts[t.Id]!=""?"继续草稿":"输入消息";
                b.Tag(x+w-20,ty,"Enter "+msg,UI.Hover,UI.Text,"Enter");
                b.Hot(x+w/2,y,w/2-2,h,()=>BeginWrite(false));
            }
        }
    }
}
