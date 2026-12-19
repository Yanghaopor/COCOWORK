namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;

    internal sealed class Discussion {
        public int Id,Latest;
        public int[] Members;
        public Posting[] Posts;
        public Work Pending;
        public int Waiting;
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
        public int Filter,Peer,Spoken,Keep,Source,Revision=-1;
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
            Peer=Spoken=Source=0;
        }
        public void Update(Company c){
            if(Revision==c.Revision)return;
            var posts=c.Data.Posts.Where(m=>m.Channel==Channel).ToLookup(m=>m.Thread);
            var pending=c.Data.Jobs.Where(w=>!w.Closed && w.Kind==Channel && w.Thread>0)
                .GroupBy(j=>j.Thread).ToDictionary(g=>g.Key,g=>g.OrderBy(w=>c.Running(w)?0:w.State=="排队"?1:2).ThenBy(w=>w.Id).ToArray());
            var result=new List<Discussion>();
            foreach(int id in posts.Select(g=>g.Key).Union(pending.Keys)){
                var messages=posts[id].ToArray();
                var last=messages.LastOrDefault();
                Work[] tasks;pending.TryGetValue(id,out tasks);
                var job=tasks==null?null:tasks[0];
                int[] members=last==null?new[]{job.Owner,job.Peer}:messages.SelectMany(m=>new[]{m.From,m.To}).Distinct().ToArray();
                if(Filter!=0 && !members.Contains(Filter))continue;
                if(Unread && id!=Keep && !messages.Any(m=>!m.Read))continue;
                string names=string.Join(" / ",members.Where(n=>n!=0).Select(c.Name));
                string title=Mail?(last==null?job.Title:last.Subject):names;
                string preview=last==null?job.Brief:c.Name(last.From)+L.T("：")+UI.One(last.Text);
                if(Query!="" && !new[]{names,title,preview}.Concat(messages.Select(m=>m.Text)).Any(s=>s.IndexOf(Query,StringComparison.OrdinalIgnoreCase)>=0))continue;
                result.Add(new Discussion{Id=id,Posts=messages,Members=members,Pending=job,Waiting=tasks==null?0:tasks.Length-1,Title=title,
                    Time=last==null?job.Created:last.Time,Latest=last==null?id:last.Id,Preview=preview});
            }
            Threads=result.OrderByDescending(t=>t.Latest).ToArray();
            Move(c,0);Revision=c.Revision;
        }
        public void Move(Company c,int delta){
            int old=State.Id;
            State.Pick(Threads.Select(thread=>thread.Id).ToArray(),delta);
            if(State.Id!=old){Peer=Spoken=Source=0;State.Scroll=0;Keep=0;}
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
            Company.Require(c.Staff.Count()>=(pair?2:1),pair?L.T("需要两位在职员工才能发起讨论。"):L.T("请先招聘一位员工。"));
            var d=new Sheet(pair?box.Mail?L.T("安排同事通信"):L.T("发起同事讨论"):box.Mail?L.T("写内部邮件"):L.T("新聊天"),pair?L.T("发起"):L.T("发送"),
                pair?box.Mail?L.T("发件员工撰写邮件，收件员工回信。"):L.T("两位同事按各自的性格交流，最多三轮。"):
                L.Pick("内部消息只用于交流。让员工使用工具时，按 F6 转为任务。","Internal messages are for conversation. Press F6 to create a task that can use tools."));
            var from=pair?d.Person(L.T("发件员工"),c.Staff,box.Filter):null;
            int peer=pair?c.Staff.First(p=>p.Id!=from.Id).Id:box.Filter;
            var to=d.Person(L.T("收件员工"),c.Staff,peer);
            if(pair)from.Changed=()=>{if(from.Id==to.Id)to.Select(to.Index+1);};
            var subject=box.Mail && !pair?d.Text(L.T("主题"),"",100):null;
            var body=d.Text(pair?L.T("话题和背景"):L.T("正文"),"",12000,true);
            if(!pair)d.CreateTask=()=>NewTask(to.Id,false,body.Text,subject==null?"":subject.Text);
            d.Submit=()=>{
                if(pair)c.Discuss(from.Id,to.Id,body.Text,box.Channel);
                else c.Send(to.Id,box.Channel,subject==null?"":subject.Text,body.Text);
                box.Reset(0,c.Data.Jobs.Last().Thread);box.Update(c);
                Toast(pair?L.T("已安排同事交流。"):L.T("已发送，等待回复。"));
            };
            form=d;
        }
        void Filter(){
            var d=new Sheet(L.T("按员工筛选"),L.T("应用"));
            var all=new[]{new Employee{Name=L.T("全部员工")}}.Concat(c.Data.People);
            var who=d.Person(L.T("员工"),all,Box.Filter);
            who.Options[0]=L.T("全部员工");
            d.Submit=()=>Box.Reset(who.Id);form=d;
        }
        void BeginWrite(bool search){
            var box=Box;
            if(search){searching=true;writing=new EditBuffer(box.Query,false,120);return;}
            var t=box.Active;
            if(t==null){Compose(false);return;}
            Company.Require(t.Posts.Length>0,L.T("请等待第一条消息。"));
            Company.Require(box.Peer>0,L.T("会话中的员工已离职，仍可查阅记录。"));
            searching=false;
            string draft;box.Drafts.TryGetValue(t.Id,out draft);
            writing=new EditBuffer(draft??"",true,12000);
        }
        void WriteKey(string k,string text){
            var box=Box;
            if(!searching && k=="F6"){MessageTask();return;}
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
                Company.Require(t!=null,L.T("会话已变更。"));
                c.Send(box.Peer,box.Channel,t.Posts.Last().Subject,writing.Value,t.Id);
                box.Drafts.Remove(t.Id);box.State.Scroll=0;box.Spoken=box.Source=0;
                writing=null;Toast(L.T("已发送给 ")+c.Name(box.Peer));return;
            }
            writing.Key(k,text);
        }
        void CyclePeer(){
            if(Box.Active==null)return;
            var ids=Box.Active.Recipients(c);
            Box.Source=0;
            if(ids.Length>0)Box.Peer=ids[(Array.IndexOf(ids,Box.Peer)+1)%ids.Length];
        }
        void MessageTask(){
            var box=Box;var thread=box.Active;
            if(thread==null){NewTask(box.Filter,false,"");return;}
            Company.Require(box.Peer>0,L.T("会话中的员工已离职，仍可查阅记录。"));
            // Only the boss's own text can become an instruction. Never copy a
            // colleague's reply, quoted history or an AI proposal implicitly.
            string draft;
            if(writing!=null)draft=writing.Value;
            else box.Drafts.TryGetValue(thread.Id,out draft);
            var source=thread.Posts.LastOrDefault(m=>m.From==0 && m.To==box.Peer && (box.Source==0 || m.Id==box.Source));
            bool useDraft=writing!=null || (box.Source==0 && !string.IsNullOrWhiteSpace(draft));
            string text=useDraft?draft:source==null?"":source.Text;
            string subject=box.Mail && thread.Posts.Length>0?thread.Posts.Last().Subject:"";
            NewTask(box.Peer,false,text,subject,()=>{
                if(useDraft)box.Drafts.Remove(thread.Id);
                box.Source=0;writing=null;
            });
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
            if(k=="F6"){MessageTask();return;}
            if(k=="L" && box.Peer!=0){SwitchModel(box.Peer);return;}
            var reply=box.Active==null?null:box.Active.Pending;
            if(k=="R" && reply!=null && (reply.State=="失败" || reply.State=="中断")){
                c.Retry(reply);Toast(L.Pick("已重新排队。","Reply queued again."));return;
            }
            if(k=="!" && reply!=null){Info(L.Pick("回复详情","Reply details"),c.Report(reply));return;}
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
            int side=width>=154 && end-top>=22 && t!=null && box.Peer!=0?Math.Min(38,width/5):0;
            if(side>0)Contact(c.Live(box.Peer),width-side-1,side);
            if(show)Timeline(box,t,left,width-left-side-(side>0?1:0));
            if(writing!=null){
                if(searching)b.ClearHits();
                if(searching){
                    b.Screen.Text.RemoveAll(l=>l.Y==end-1);
                    b.Fill(0,end-1,width,2,UI.Field);b.Text(1,end,width-2,L.T("搜索"),UI.Accent);
                    writing.Draw(b,7,end,width-8,1,L.T("输入姓名、主题或正文"));
                    Hints("Enter",L.T("查找"),"Esc",L.T("取消"));
                }else Hints("F2",L.T("发送"),"F6",L.Pick("转为任务","Create task"),"Esc",L.T("存草稿"),"Enter",L.T("换行"),"Tab",L.T("切换收件人"),"Ctrl+V",L.T("粘贴"));
            }else if(!show)Hints("Enter",L.T("打开"),"N",L.T("新建"),"D",L.T("同事互发"),"/",L.T("搜索"),"F",L.T("筛选"),"Esc",L.T("返回"));
            else Hints("N",box.Mail?L.T("写邮件"):L.T("新聊天"),"F6",L.Pick("转为任务","Create task"),"D",box.Mail?L.T("同事互发"):L.T("同事讨论"),"/",L.T("搜索"),"F",L.T("筛选"),"I",L.T("未读"),"Space",L.T("重听"),"Y",L.T("复制"),"Esc",L.T("返回"));
        }
        void Contact(Employee person,int x,int w){
            int y=top+1;
            b.Fill(x,top,w,end-top,UI.Panel);
            b.Tag(x+2,y,"#"+person.Id,UI.Red);
            b.Heading(x+7+person.Id.ToString().Length,y,w-10,person.Name);
            b.Text(x+2,y+2,w-4,person.Unit+"  /  "+person.Title,UI.Hint);
            b.Text(x+2,y+3,w-4,L.T("直属上级")+"    "+c.Name(person.Lead),UI.Dim);
            b.Hot(x,y,w,4,()=>ShowPerson(person.Id));
            string state,line;Status(person,out state,out line);
            b.Text(x+2,y+5,w-4,state+"   /   "+L.T(person.Mood),UI.Success);
            b.Line(x+2,y+6,w-4);
            b.Heading(x+2,y+8,w-4,L.T(person.Engine));
            b.Text(x+2,y+9,w-4,person.Model,UI.Hint);
            b.Tag(x+2,y+10,L.Pick("L 切换模型","L Switch model"),UI.Field,UI.Hint,"L");
            b.Hot(x+1,y+8,w-2,3,()=>SwitchModel(person.Id));
            b.Line(x+2,y+12,w-4);
            b.Heading(x+2,y+14,w-4,L.Pick("在办任务","Open tasks"));
            int row=y+16;
            foreach(var job in c.Data.Jobs.AsEnumerable().Reverse().Where(j=>!j.Social && !j.Closed && (j.Owner==person.Id || j.Reviewer==person.Id))){
                if(row+1>=end)break;
                b.Text(x+2,row,w-4,"#"+job.Id+"  "+job.Title);
                b.Text(x+2,row+1,w-4,L.T(job.State),UI.State(job.State));
                b.Hot(x,row,w,2,()=>OpenEvent(new Event{Target=job.Id}));
                row+=3;
            }
            if(row==y+16)b.Text(x+2,row,w-4,L.Pick("暂无任务","No open tasks"),UI.Dim);
        }
        void ThreadList(Inbox box,int w){
            var s=box.State;
            b.Fill(0,top,w,end-top,UI.Panel);
            b.Heading(2,top+1,w-12,box.Mail?L.T("内部邮箱"):L.T("同事聊天"));
            b.Tag(w-10,top+1,L.T("N 新建"),UI.Red,UI.On,"N");
            string query=box.Query!=""?box.Query:box.Filter==0?L.T("搜索姓名或正文"):c.Name(box.Filter);
            b.Fill(2,top+3,w-4,1,UI.Field);
            b.Text(2,top+3,w-4," /  "+query,UI.Hint);
            b.Hot(1,top+3,w-2,1,()=>BeginWrite(true));
            int start=top+5;
            if(height>=22){
                b.Text(2,start,w-12,(box.Unread?L.T("只看未读"):L.T("全部会话"))+(w<26?" ":"  ")+box.Threads.Length,box.Unread?UI.Accent:UI.Hint);
                b.Right(w-10,start,8,L.T("未读 ")+box.Threads.Count(r=>r.Unread),UI.Accent);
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
                    b.Fill(1,y,w-2,Math.Max(2,step-1),UI.Selected);
                    b.Fill(1,y,1,Math.Max(2,step-1),UI.Accent);
                }
                int head=y+(step==5?1:0);
                string time=UI.Time(t.Time);
                b.Heading(3,head,w-6-UI.Len(time),t.Title,active?UI.Accent:UI.Text);
                b.Right(w-3-UI.Len(time),head,UI.Len(time),time,UI.Dim);
                string preview=t.Pending!=null?"["+ReplyStatus(t)+"] "+t.Preview:t.Preview;
                if(box.Drafts.ContainsKey(t.Id) && box.Drafts[t.Id]!="")preview=L.T("[草稿] ")+box.Drafts[t.Id];
                b.Text(3,head+1,w-6,preview,t.Unread?UI.Text:UI.Hint);
                if(t.Unread)b.Text(w-3,head+1,1,"●",UI.Accent);
                b.Hot(1,y,w-2,step,()=>{s.Id=t.Id;s.Scroll=0;box.Spoken=box.Peer=box.Source=0;box.Move(c,0);s.Detail=true;});
            }
            if(box.Threads.Length==0)b.Text(2,start,w-4,box.Filter!=0 || box.Unread || box.Query!=""?L.T("没有匹配项，Esc 清除"):L.T("尚无会话"),UI.Dim);
            b.Scroll(w-1,start,end-start,box.Threads.Length*step,s.Top*step,index=>{
                s.Id=box.Threads[index/step].Id;s.Scroll=0;box.Spoken=box.Peer=box.Source=0;box.Move(c,0);
            });
            if(end-start-box.Threads.Length*step>=7)Skyline(w,end);
        }
        void Skyline(int w,int baseline){
            int[] skyline={4,6,3,8,5,2,4,5,3,7,4};
            for(int i=0;i<w;i++){
                int h=skyline[(i/4)%skyline.Length];
                for(int j=0;j<h;j++){
                    int tint=i%4==3?UI.Field:i%4==1 && j%2==1 && (i+j)%6!=0?0xA67563:UI.Selected;
                    b.Pixel(i,baseline*2-1-j,tint);
                }
            }
            b.Pixel(3,baseline*2-10,UI.Hint);b.Pixel(17,baseline*2-9,UI.Dim);
            string[] moon={"..##.",".#...","##...","##..#",".###."};
            for(int j=0;j<moon.Length;j++)for(int i=0;i<moon[j].Length;i++)
                if(moon[j][i]=='#')b.Pixel(w-8+i,baseline*2-14+j,UI.Accent);
        }
    }
}
