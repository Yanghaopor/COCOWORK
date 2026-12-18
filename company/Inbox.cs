namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;

    internal sealed class Discussion {
        public int Id,Latest;
        public int[] Members;
        public Posting[] Posts;
        public Work Pending;
        public string Title,Time,Preview;
        public bool Unread {get{return Posts.Any(p=>!p.Read);}}
        public int[] Recipients(Company c){return Members.Where(id=>id>0 && c.Get(id)!=null && c.Get(id).Active).ToArray();}
        public string History(Company c){
            return string.Join("\r\n\r\n",Posts.Select(m=>m.Time+"   "+c.Name(m.From)+" → "+c.Name(m.To)+"\r\n"+(m.Subject==""?"":m.Subject+"\r\n")+m.Text));
        }
    }
    internal sealed class Inbox {
        public readonly string Channel;
        public readonly ListState State=new ListState();
        public int Filter,Peer,Spoken,Keep,Revision=-1;
        public string Query="";
        public bool Unread;
        public readonly Dictionary<int,string> Drafts=new Dictionary<int,string>();
        public Discussion[] Threads=new Discussion[0];
        public Discussion Active {get{return Threads.FirstOrDefault(x=>x.Id==State.Id);}}
        public bool Mail {get{return Channel=="邮件";}}
        public Inbox(string channel){Channel=channel;}
        public void Reset(int filter=0,int thread=0){
            Filter=filter;Query="";Unread=false;Keep=0;Revision=-1;
            State.Id=thread;State.Detail=thread>0;State.Scroll=0;State.Top=0;
            Peer=Spoken=0;
        }
        public void Update(Company c){
            if(Revision==c.Revision)return;
            var posts=c.Data.Posts.Where(m=>m.Channel==Channel).ToLookup(m=>m.Thread);
            var pending=c.Data.Jobs.Where(w=>!w.Closed && w.Kind==Channel && w.Thread>0)
                .GroupBy(j=>j.Thread).ToDictionary(g=>g.Key,g=>g.Last());
            var result=new List<Discussion>();
            foreach(int id in posts.Select(g=>g.Key).Union(pending.Keys)){
                var messages=posts[id].ToArray();
                var last=messages.LastOrDefault();
                Work job;pending.TryGetValue(id,out job);
                int[] members=last==null?new[]{job.Owner,job.Peer}:messages.SelectMany(m=>new[]{m.From,m.To}).Distinct().ToArray();
                if(Filter!=0 && !members.Contains(Filter))continue;
                if(Unread && id!=Keep && !messages.Any(m=>!m.Read))continue;
                string names=string.Join(" / ",members.Where(n=>n!=0).Select(c.Name));
                string title=Mail?(last==null?job.Title:last.Subject):names;
                string preview=last==null?job.Brief:c.Name(last.From)+"："+UI.One(last.Text);
                if(Query!="" && !new[]{names,title,preview}.Concat(messages.Select(m=>m.Text)).Any(s=>s.IndexOf(Query,StringComparison.OrdinalIgnoreCase)>=0))continue;
                result.Add(new Discussion{Id=id,Posts=messages,Members=members,Pending=job,Title=title,
                    Time=last==null?job.Created:last.Time,Latest=last==null?id:last.Id,Preview=preview});
            }
            Threads=result.OrderByDescending(t=>t.Latest).ToArray();
            Move(c,0);Revision=c.Revision;
        }
        public void Move(Company c,int delta){
            int old=State.Id;
            State.Pick(Threads.Select(thread=>thread.Id).ToArray(),delta);
            if(State.Id!=old){Peer=Spoken=0;State.Scroll=0;Keep=0;}
            var t=Active;
            if(t==null)return;
            if(!t.Recipients(c).Contains(Peer)){
                var last=t.Posts.LastOrDefault();
                Peer=last==null?0:last.From==0?last.To:last.From;
                if(!t.Recipients(c).Contains(Peer))Peer=t.Recipients(c).FirstOrDefault();
            }
        }
        public void Read(Company c){
            var t=Active;
            if(t==null || !t.Unread)return;
            foreach(var m in t.Posts)m.Read=true;
            if(Unread)Keep=t.Id;
            c.Save();Revision=c.Revision;
        }
    }

    internal sealed partial class Dashboard {
        readonly Inbox chat=new Inbox("聊天"),mail=new Inbox("邮件");
        Inbox Box {get{return page==6?mail:chat;}}
        EditBuffer writing;
        bool searching;
        int historyMax;
        void OpenInbox(string channel,int filter=0,int thread=0){
            page=channel=="邮件"?6:5;
            Box.Reset(filter,thread);Box.Update(c);
        }
        void Compose(bool pair){
            var box=Box;
            Company.Require(c.Staff.Count()>=(pair?2:1),pair?"需要两位在职员工才能发起讨论。":"请先招聘一位员工。");
            var d=new Sheet(pair?box.Mail?"安排同事通信":"发起同事讨论":box.Mail?"写内部邮件":"新聊天",pair?"发起":"发送",
                pair?box.Mail?"发件员工撰写邮件，收件员工回信。":"两位同事按各自的性格交流，最多三轮。":"以老板的身份发送。仅在公司内部可见。");
            var from=pair?d.Person("发件员工",c.Staff,box.Filter):null;
            int peer=pair?c.Staff.First(p=>p.Id!=from.Id).Id:box.Filter;
            var to=d.Person("收件员工",c.Staff,peer);
            if(pair)from.Changed=()=>{if(from.Id==to.Id)to.Select(to.Index+1);};
            var subject=box.Mail && !pair?d.Text("主题","",100):null;
            var body=d.Text(pair?"话题和背景":"正文","",12000,true);
            d.Submit=()=>{
                if(pair)c.Discuss(from.Id,to.Id,body.Text,box.Channel);
                else c.Send(to.Id,box.Channel,subject==null?"":subject.Text,body.Text);
                box.Reset(0,c.Data.Jobs.Last().Thread);box.Update(c);
                Toast(pair?"已安排同事交流。":"已发送，等待回复。");
            };
            form=d;
        }
        void Filter(){
            var d=new Sheet("按员工筛选","应用");
            var all=new[]{new Employee{Name="全部员工"}}.Concat(c.Data.People);
            var who=d.Person("员工",all,Box.Filter);
            who.Options[0]="全部员工";
            d.Submit=()=>Box.Reset(who.Id);form=d;
        }
        void BeginWrite(bool search){
            var box=Box;
            if(search){searching=true;writing=new EditBuffer(box.Query,false,120);return;}
            var t=box.Active;
            if(t==null){Compose(false);return;}
            Company.Require(t.Posts.Length>0,"请等待第一条消息。");
            Company.Require(box.Peer>0,"会话中的员工已离职，仍可查阅记录。");
            searching=false;
            string draft;box.Drafts.TryGetValue(t.Id,out draft);
            writing=new EditBuffer(draft??"",true,12000);
        }
        void WriteKey(string k,string text){
            var box=Box;
            if(k=="Esc"){
                if(!searching)box.Drafts[box.State.Id]=writing.Value;
                writing=null;return;
            }
            if(searching && (k=="Enter" || AcceptKey(k))){
                box.Query=writing.Value.Trim();box.State.Id=0;box.State.Detail=false;box.Revision=-1;writing=null;return;
            }
            if(!searching && k=="Tab"){CyclePeer();return;}
            if(AcceptKey(k)){
                var t=box.Active;
                Company.Require(t!=null,"会话已变更。");
                c.Send(box.Peer,box.Channel,t.Posts.Last().Subject,writing.Value,t.Id);
                box.Drafts.Remove(t.Id);box.State.Scroll=0;box.Spoken=0;
                writing=null;Toast("已发送给 "+c.Name(box.Peer));return;
            }
            writing.Key(k,text);
        }
        void CyclePeer(){
            if(Box.Active==null)return;
            var ids=Box.Active.Recipients(c);
            if(ids.Length>0)Box.Peer=ids[(Array.IndexOf(ids,Box.Peer)+1)%ids.Length];
        }
        void InboxKey(string k){
            var box=Box;box.Update(c);
            bool compact=width<SplitAt;
            if(k=="Esc"){
                if(compact && box.State.Detail){box.State.Detail=false;return;}
                if(box.Filter!=0 || box.Unread || box.Query!=""){box.Reset();return;}
                Go(1);return;
            }
            if(k=="N" || k=="D"){Compose(k=="D");return;}
            if(k=="/"){BeginWrite(true);return;}
            if(k=="F"){Filter();return;}
            if(k=="I"){box.Unread=!box.Unread;box.Keep=0;box.State.Detail=false;box.Revision=-1;return;}
            if(k=="Tab" && compact){box.State.Detail=!box.State.Detail;return;}
            if(k=="Left" || k=="Right" || k=="Tab"){CyclePeer();return;}
            if(k=="Enter"){
                if(compact && !box.State.Detail && box.Active!=null){box.State.Detail=true;return;}
                BeginWrite(false);return;
            }
            if(k=="Y" && box.Active!=null){Copy(box.Active.History(c));return;}
            if(k=="Space" || k=="[" || k=="]"){Listen(k);return;}
            if((k=="Up" || k=="Down") && !(compact && box.State.Detail)){
                box.Move(c,k=="Up"?-1:1);return;
            }
            int offset=Scrolled(historyMax-box.State.Scroll,k);
            box.State.Scroll=UI.Limit(historyMax-offset,0,historyMax);
        }
        void InboxPage(){
            var box=Box;box.Update(c);
            bool split=width>=SplitAt;
            var t=box.Active;
            bool show=split || (t!=null && (box.State.Detail || writing!=null && !searching));
            if(show && writing==null)box.Read(c);
            int left=split?ListWidth:show?0:width;
            if(left>0)ThreadList(box,left);
            if(show)Timeline(box,t,left,width-left);
            if(writing!=null){
                if(searching){
                    b.Screen.Text.RemoveAll(l=>l.Y==end-1);
                    b.Fill(0,end-1,width,2,UI.Block);b.Text(1,end,width-2,"搜索",UI.Peach);
                    writing.Draw(b,7,end,width-8,1,"输入姓名、主题或正文");
                    Hints("Enter","查找","Esc","取消");
                }else Hints("F2","发送","Esc","存草稿","Enter","换行","Tab","切换收件人","Ctrl+V","粘贴");
            }else if(!show)Hints("Enter","打开","N","新建","D","同事互发","/","搜索","F","筛选","Esc","返回");
            else Hints("N",box.Mail?"写邮件":"新聊天","D",box.Mail?"同事互发":"同事讨论","/","搜索","F","筛选","I","未读","Space","重听","Y","复制","Esc","返回");
        }
        void ThreadList(Inbox box,int w){
            var s=box.State;
            b.Fill(0,top,w,end-top,UI.Side);
            b.Text(2,top+1,w-12,box.Mail?"内部邮箱":"同事聊天");
            b.Tag(w-10,top+1,"N 新建",UI.Peach,UI.On,"N");
            string query=box.Query!=""?box.Query:box.Filter==0?"搜索姓名或正文":c.Name(box.Filter);
            b.Fill(2,top+3,w-4,1,UI.Block);
            b.Text(2,top+3,w-4," /  "+query,UI.Hint);
            b.Hot(1,top+3,w-2,1,()=>BeginWrite(true));
            int start=top+5;
            if(height>=22){
                b.Text(2,start,w-12,(box.Unread?"只看未读":"全部会话")+(w<26?" ":"  ")+box.Threads.Length,box.Unread?UI.Peach:UI.Hint);
                b.Right(w-10,start,8,"未读 "+box.Threads.Count(r=>r.Unread),UI.Peach);
                b.Hot(1,start,w-2,1,()=>Input("I"));start+=2;
            }
            int step=height>=26?5:height>=18?3:2;
            int rows=Math.Max(1,(end-start)/step);
            s.Reveal(Math.Max(0,Array.IndexOf(box.Threads,box.Active)),rows,box.Threads.Length);
            for(int i=0;i<rows && i+s.Top<box.Threads.Length;i++){
                var t=box.Threads[i+s.Top];
                int y=start+i*step;
                bool active=s.Id==t.Id;
                if(active){
                    b.Fill(1,y,w-2,Math.Max(2,step-1),UI.Hover);
                    b.Fill(1,y,1,Math.Max(2,step-1),UI.Peach);
                }
                int head=y+(step==5?1:0);
                string time=UI.Time(t.Time);
                b.Text(3,head,w-6-UI.Len(time),t.Title,active?UI.Peach:UI.Text);
                b.Right(w-3-UI.Len(time),head,UI.Len(time),time,UI.Dim);
                string preview=t.Pending!=null && t.Posts.Length==0?t.Pending.State+"  "+t.Preview:t.Preview;
                if(box.Drafts.ContainsKey(t.Id) && box.Drafts[t.Id]!="")preview="[草稿] "+box.Drafts[t.Id];
                b.Text(3,head+1,w-6,preview,t.Unread?UI.Text:UI.Hint);
                if(t.Unread)b.Text(w-3,head+1,1,"●",UI.Peach);
                b.Hot(1,y,w-2,step,()=>{s.Id=t.Id;s.Scroll=0;box.Spoken=box.Peer=0;box.Move(c,0);s.Detail=true;});
            }
            if(box.Threads.Length==0)b.Text(2,start,w-4,box.Filter!=0 || box.Unread || box.Query!=""?"没有匹配项，Esc 清除":"尚无会话",UI.Dim);
            b.Scroll(w-1,start,end-start,box.Threads.Length*step,s.Top*step);
            if(end-start-box.Threads.Length*step>=7)Skyline(w,end);
        }
        void Skyline(int w,int baseline){
            int[] skyline={4,6,3,8,5,2,4,5,3,7,4};
            for(int i=0;i<w;i++){
                int h=skyline[(i/4)%skyline.Length];
                for(int j=0;j<h;j++){
                    int tint=i%4==3?UI.Block:i%4==1 && j%2==1 && (i+j)%6!=0?0xA67563:UI.Hover;
                    b.Pixel(i,baseline*2-1-j,tint);
                }
            }
            b.Pixel(3,baseline*2-10,UI.Hint);b.Pixel(17,baseline*2-9,UI.Dim);
            string[] moon={"..##.",".#...","##...","##..#",".###."};
            for(int j=0;j<moon.Length;j++)for(int i=0;i<moon[j].Length;i++)
                if(moon[j][i]=='#')b.Pixel(w-8+i,baseline*2-14+j,UI.Gold);
        }
    }
}
