namespace Coco {
    using System;
    using System.Linq;
    using System.IO;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    internal sealed partial class Company {
        public Work Current;
        public bool Busy {get{return Current!=null;}}
        AgentRun runner;
        Task<Answer> pending;
        public string Activity {get{return runner==null?"":runner.Step;}}
        static readonly string[] moods={"平静","开心","专注","不爽","生气","疲惫"};
        public static readonly string[] WorkKinds={"开发","验证","调研"};
        void ScheduleChat(){Data.NextChat=DateTime.Now.AddMinutes(30).ToString("yyyy-MM-dd HH:mm:ss");}
        Work NewWork(int id,string kind,string title,string brief){
            Live(id);
            var w=new Work{Owner=id,Kind=kind,Title=Plain(title,100,"标题"),Brief=Needed(brief,24000,"任务说明"),
                Project=Data.Folder,Rules=Data.Rules,PrInstructions=Data.Harness};
            if(!w.Social && kind!="人设" && kind!="架构")Require(Directory.Exists(w.Project),"请在项目设置中先选择工作目录。");
            w.Pr=Data.Pr && kind=="开发";w.PlanPr=Data.Pr;
            w.Id=++Data.Serial;
            w.Record("派给 "+Name(id));Data.Jobs.Add(w);return w;
        }
        public Work Assign(int id,string kind,string title,string brief,int limit=0) {
            Require(WorkKinds.Contains(kind)||kind=="架构"||kind=="拆单"||kind=="人设","任务类型无效。");
            if(kind=="架构"){
                Require(id==Data.Manager,"请先任命总经理。");
                Require(limit>=0 && limit<=20,"增聘上限为 20。");
                Data.Charter=brief;
            }
            var w=NewWork(id,kind,title,brief);w.Limit=limit;
            Save();return w;
        }
        Posting Post(int from,int to,string channel,string subject,string text,int thread,int job){
            var m=new Posting{Id=++Data.Serial,From=from,To=to,Channel=channel,Subject=Cut(subject,100),
                Text=Needed(text,50000,"正文"),Mood=from==0?"":Get(from).Mood,Job=job,Read=from==0};
            m.Thread=thread==0?m.Id:thread;Data.Posts.Add(m);
            return m;
        }
        Work Respond(Posting m) {
            var w=NewWork(m.To,m.Channel,m.Subject.Length==0?"接着聊":m.Subject,"请回应这条"+m.Channel+"："+Cut(m.Text,12000));
            w.Thread=m.Thread;w.Peer=m.From;
            return w;
        }
        public void Send(int to,string channel,string subject,string text,int thread=0){
            Live(to);Require(channel=="邮件"||channel=="聊天","渠道无效。");
            if(channel=="邮件")subject=Plain(subject,100,"主题");
            text=Needed(text,12000,"正文");
            if(thread!=0)Require(Data.Posts.Any(x=>x.Thread==thread && x.Channel==channel && (x.From==to || x.To==to)),"对话不存在。");
            Respond(Post(0,to,channel,subject,text,thread,0));Save();
        }
        public void Discuss(int first,int second,string topic,string channel="聊天") {
            Live(first);Live(second);Require(first!=second,"请选两位不同的同事。");
            var w=NewWork(first,channel,channel=="聊天"?"茶水间":Cut(topic,70),topic);
            w.Peer=second;w.Thread=w.Id;Save();
        }
        void SmallTalk(){
            if(!Data.Social || Staff.Count()<2 || string.CompareOrdinal(Now,Data.NextChat)<0)return;
            string day=Now.Substring(0,10);
            if(Data.Day!=day){Data.Day=day;Data.ChatterToday=0;}
            ScheduleChat();
            if(Data.ChatterToday>=4){Save();return;}
            var crew=Staff.OrderByDescending(p=>p.Stress).ToList();
            int i=Data.ChatterToday++%crew.Count;
            var a=crew[i];var b=crew[(i+1)%crew.Count];
            Discuss(a.Id,b.Id,"工作间隙，结合最近的工作或聊天主动找同事聊一句。有分歧可以直接说，也可以关心对方。别重复上一轮话题。");
        }
        public void Tick(){
            if(Busy){
                if(!pending.IsCompleted)return;
                var w=Current;
                try{
                    var answer=pending.GetAwaiter().GetResult();
                    Finish(w,answer);
                }catch(Exception ex){
                    w.State="失败";w.Error=Cut(ex.Message,900);w.Record("失败 · "+w.Error);
                    var owner=Get(w.Reviewer!=0?w.Reviewer:w.Owner);
                    if(owner!=null){owner.Stress=Math.Min(5,owner.Stress+1);owner.Mood="不爽";}
                }finally{Current=null;pending=null;runner=null;Save();}
                return;
            }
            if(Data.Paused)return;
            var next=Data.Jobs.Where(w=>(w.State=="排队" || w.State=="待上级") &&
                (w.After==0 || (Job(w.After)!=null && Job(w.After).State=="完成")))
                .OrderBy(w=>w.Reviewer!=0?0:w.Social && w.Peer==0?1:w.Social?3:2).ThenBy(w=>w.Id).FirstOrDefault();
            if(next==null){SmallTalk();return;}
            try{Start(next);}
            catch(Exception e){next.State="失败";next.Error=Cut(e.Message,900);next.Record(next.Error);Current=null;runner=null;pending=null;Save();}
        }
        void Start(Work w){
            var p=Live(w.Reviewer==0?w.Owner:w.Reviewer);
            bool write=w.Kind=="开发" && w.Reviewer==0;
            bool strict=!w.Social;
            string dir=w.Project;
            if(w.Social || w.Kind=="人设" || w.Kind=="架构"){
                dir=Path.Combine(Home,"quiet");Directory.CreateDirectory(dir);
            }
            Require(Directory.Exists(dir),"项目文件夹不可用。");
            string prompt=Prompt(w,p);
            var run=new AgentRun();
            if(w.After!=0){
                var prior=Job(w.After);
                if(prior!=null && prior.Folder!=""){
                    w.Folder=prior.Folder;w.Branch=prior.Branch;w.Base=prior.Base;
                    dir=w.Folder;
                    Require(Directory.Exists(dir),"前序任务工作树已不存在。");
                }
            }
            if(w.Pr && w.Branch==""){
                PrHarness.Check(dir);
                w.Base=run.Git(dir,"rev-parse HEAD");
                w.Branch="coco/task-"+w.Id+"-"+Guid.NewGuid().ToString("N").Substring(0,6);
                w.Folder=Path.Combine(Home,"reviews",w.Branch.Substring(5),"work");
                Directory.CreateDirectory(Path.GetDirectoryName(w.Folder));
            }
            w.State=w.Reviewer!=0?"审批中":"执行中";w.Error="";
            w.LastModel=p.Engine+" / "+p.Model;w.Record(p.Name+" "+w.State+" · "+w.LastModel);
            Current=w;runner=run;Save();
            pending=Task.Run(()=>{
                if(w.Pr)dir=PrHarness.Prepare(run,w);
                string raw=run.Call(p,dir,prompt,write);
                var answer=Answer.Parse(raw,strict);
                if(w.Pr && write && answer.decision!="request")w.Evidence=PrHarness.Evidence(run,w);
                return answer;
            });
        }
        void StopRunner(){
            if(!Busy)return;
            runner.Cancel();
            try{pending.GetAwaiter().GetResult();}
            catch(Exception e){Current.Record("停止 · "+Cut(e.Message,160));}
            Current.State="中断";Current.Record("老板停止本轮，保留已有文件。");
            Current=null;pending=null;runner=null;Save();
        }
        public void Abort(){StopRunner();}
        public void ApplyPatch(Work w){
            Require(!Busy,"请等当前任务结束再合入。");
            Require(w.Pr && w.State=="完成" && !w.Applied,"只能应用已批准且未合入的 PR。");
            var run=new AgentRun();
            string file=Path.Combine(Path.GetDirectoryName(w.Folder),"changes-"+w.Id+".patch");
            Require(File.Exists(file),"找不到批准时生成的补丁。");
            Require(PrHarness.Digest(file)==w.PatchHash,"补丁已被修改，请重新审核。");
            Require(run.Git(w.Project,"rev-parse HEAD")==w.Base,"原项目的 HEAD 已改变，请人工合并。");
            Require(run.Git(w.Project,"status --porcelain")=="","原项目有未提交的修改，请先处理。");
            run.Git(w.Project,"apply --check "+AgentRun.Quote(file));
            run.Git(w.Project,"apply "+AgentRun.Quote(file));
            w.Applied=true;w.Record("老板已将补丁应用至原项目，未提交。");Save();
        }
        static void Remember(Employee p,Answer a){
            if(moods.Contains(a.mood))p.Mood=a.mood;
            if(!string.IsNullOrWhiteSpace(a.memory)){
                string memo=Cut(a.memory,350);
                if(!p.Memory.Contains(memo) && p.Memory.Length+memo.Length+2<=12000)p.Memory=(p.Memory+"\r\n"+memo).Trim();
            }
            p.Stress=Math.Max(0,Math.Min(5,p.Stress+(p.Mood=="生气"||p.Mood=="不爽"?1:-1)));
        }
        void Finish(Work w,Answer a){
            var p=Live(w.Reviewer!=0?w.Reviewer:w.Owner);
            Remember(p,a);
            if(w.Reviewer!=0){
                Require(a.decision=="approve"||a.decision=="revise"||a.decision=="up","审批结果应为 approve、revise 或 up。");
                w.Record(p.Name+" · "+a.decision+" · "+a.text);
                Post(p.Id,w.Owner,"邮件","审批 · "+w.Title,a.text,0,w.Id);
                if(a.decision=="revise" && w.Revisions<2){Revise(w,a.text);return;}
                if(a.decision=="approve" && Data.Delegate && p.Id==Data.Manager && (!w.Request || w.Revisions<2)){
                    w.Feedback=Cut(a.text,3500);
                    Accept(w,p.Id);
                }
                else Route(w,a.decision=="revise"?0:p.Lead);
                return;
            }
            // Only the submitted proposal travels up the chain. Personal notes stay with the author.
            w.Result=w.Proposal?Json().Serialize(new {a.text,a.members,a.tasks}):a.text;
            if(w.Social){
                var m=Post(w.Owner,w.Peer,w.Kind,w.Kind=="邮件"?w.Title:"",a.text,w.Thread,w.Id);
                w.State="完成";
                if(w.Peer!=0 && Data.Posts.Count(x=>x.Thread==w.Thread)<(w.Kind=="聊天"?3:2))Respond(m);
                return;
            }
            if(w.Proposal){
                ValidateProposal(w,a);
                w.Record("方案已提交");
                Route(w,p.Lead);
                Post(p.Id,p.Lead,"邮件","方案 · "+w.Title,a.text,0,w.Id);
                if(Data.Delegate && w.Owner==Data.Manager && w.Kind!="人设"){
                    try {Accept(w,w.Owner);}
                    catch(InvalidOperationException ex){w.Record("转交老板 · "+ex.Message);w.Error=ex.Message;}
                }
                return;
            }
            Require(a.decision=="done" || a.decision=="request","请让员工明确说明已完成或需请示。");
            w.Request=a.decision=="request";
            w.Record(w.Request?"提出请示":"提交成果");
            Route(w,p.Lead);
            Post(p.Id,p.Lead,"邮件",(w.Request?"请示 · ":"交付 · ")+w.Title,a.text,0,w.Id);
            if(a.to>0 && a.to!=p.Id && Staff.Any(x=>x.Id==a.to)){
                if(!string.IsNullOrWhiteSpace(a.mail))Respond(Post(p.Id,a.to,"邮件",string.IsNullOrWhiteSpace(a.subject)?w.Title:a.subject,Cut(a.mail,6000),0,w.Id));
                if(!string.IsNullOrWhiteSpace(a.chat))Respond(Post(p.Id,a.to,"聊天","",Cut(a.chat,1000),0,w.Id));
            }
        }
        void Route(Work w,int reviewer){
            Require(reviewer!=w.Owner || reviewer==0,"不能审批自己的任务。");
            if(reviewer!=0)Live(reviewer);
            w.Reviewer=reviewer;w.State=reviewer==0?"待老板":"待上级";
            w.Record("送审 → "+Name(reviewer));
        }
        void Revise(Work w,string feedback){
            w.Feedback=Needed(feedback,10000,"修改要求");w.Reviewer=0;w.State="排队";w.Revisions++;w.Request=false;
            var p=Live(w.Owner);p.Stress=Math.Min(5,p.Stress+2);p.Mood=p.Stress>=3?"生气":"不爽";
            w.Record("退回修改 · "+w.Feedback);
        }
        public void Decide(Work w,string decision,string note){
            Require(w.State=="待老板","此单目前不在老板审批队列。");
            if(decision=="approve"){
                w.Feedback=Cut(note,5000);
                Accept(w,0);
            }else if(decision=="revise")Revise(w,note);
            else if(decision=="reject"){w.State="否决";w.Record("老板否决 · "+Cut(note,5000));BlockNext(w);}
            else throw new InvalidOperationException("审批动作无效。");
            Post(0,w.Owner,"邮件","批复 · "+w.Title,w.Log.Split(new[]{"\r\n"},StringSplitOptions.RemoveEmptyEntries).Last(),0,w.Id);
            Save();
        }
        void Accept(Work w,int by){
            if(w.Request){
                Require(w.Revisions<3 || by==0,"请示次数过多，需老板接手。");
                w.Request=false;w.Revisions++;w.Reviewer=0;w.State="排队";
                w.Feedback="上级同意本次请示，仍限已授予的本地项目权限。"+Cut(w.Result,3000)+" "+w.Feedback;
                w.Record(Name(by)+" 同意请示，继续执行");return;
            }
            if(w.Proposal)ApplyProposal(w);
            w.Record(Name(by)+" 批准 · "+w.Feedback);w.Error="";
            if(w.Pr)PrHarness.Deliver(w);
            w.State="完成";w.Reviewer=0;
            var p=Live(w.Owner);p.Mood="开心";p.Stress=Math.Max(0,p.Stress-2);
        }
        public void Reassign(Work w,int owner,string instructions){
            Require(w!=Current && !w.Closed && !w.Social && !w.Proposal,"请先停止任务，或重新发起申请。");
            Live(owner);
            if(w.After>0 && Job(w.After).State!="完成"){
                Require(Job(w.After).Closed,"请先完成前置任务。");
                w.Record("老板重新安排，解除前置依赖 #"+w.After);w.After=0;
            }
            w.Owner=owner;w.Reviewer=0;w.Request=false;w.Feedback=Cut(instructions,6000);
            w.State="排队";w.Record("老板重新指派 → "+Name(owner)+" "+w.Feedback);Save();
        }
        public void Retry(Work w){
            Require(w.State=="失败" || w.State=="中断","只能重试失败或中断的任务。");
            Live(w.Owner);
            if(w.Reviewer!=0)Live(w.Reviewer);
            w.State=w.Reviewer==0?"排队":"待上级";w.Record("老板安排重试");Save();
        }
        public void Cancel(Work w){
            Require(!w.Closed,"该任务已结束。");if(w==Current)Abort();
            w.State="取消";w.Record("老板取消任务。");BlockNext(w);Save();
        }
        void BlockNext(Work w){
            foreach(var next in Data.Jobs.Where(x=>!x.Closed && x.After==w.Id)){
                next.State="前置终止";next.Record("等待老板重新指派，前置任务已终止。");
            }
        }
    }
}
