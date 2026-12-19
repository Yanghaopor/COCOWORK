namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Web.Script.Serialization;

    internal sealed class Employee {
        public int Id, Lead;
        public string Avatar="2", Name="", Unit=L.T("项目组"), Title="", Trait="", Duties="", Memory="";
        public string Engine="Codex", Model="gpt-6-luna", Mood="平静", Left="", Joined=Company.Now;
        public int Stress, Voice;
        public int CareCount, LastGesture=-1;
        public string LastCare="";
        public bool Active { get {return Left=="";} }
        public override string ToString(){return Id==0?L.T("老板"):"#"+Id+"  "+Name+" · "+Title+(Active?"":L.T("（已离职）"));}
    }
    internal sealed class Posting {
        public int Id, From, To, Thread, Job;
        public string Channel="", Subject="", Text="", Mood="", Time=Company.Now;
        public bool Read,SystemNotice;
        internal bool BossText {get{return From==0 && To>0 && Job==0 && !SystemNotice;}}
        internal string Sender(Company c){return SystemNotice?L.Pick("系统通知","System notice"):c.Name(From);}
    }
    internal sealed class Work {
        public int Id, Owner, Reviewer, After, Parent, Thread, Peer, Revisions, Limit;
        public string Kind="", Title="", Brief="", State="排队", Project="", Rules="", Created=Company.Now;
        public string Result="", Feedback="", Error="", Evidence="", Branch="", Folder="", Base="", PatchHash="", Log="", LastModel="", PrInstructions="";
        public string RunEvidence="";
        public int CollaborationId;
        public string ConversationNote="";
        public List<int> Reviewed=new List<int>();
        public int BlockedBy;
        public bool Pr, PlanPr, Request, Applied;
        public bool Closed {get {return State=="完成" || State=="取消" || State=="否决";}}
        public bool Social {get {return Kind=="聊天" || Kind=="邮件";}}
        public bool Direct {get {return Social && Peer==0;}}
        public bool Proposal {get {return Kind=="架构" || Kind=="拆单" || Kind=="人设";}}
        public void Record(string text){Log+=Company.Now+"  "+text+"\r\n";}
        public override string ToString(){return "#"+Id+"  "+Title;}
    }
    internal sealed class Ledger {
        public int Version=1, Manager, ChatterToday, Serial;
        public long ChatterCursor;
        public bool Delegate, Pr, Paused=false, Social=true;
        public int VoiceMode=1, VoiceVolume=40;
        public string Folder="", Rules="", Charter="", Day="", NextChat="", Harness="";
        public List<int> SavedMoves=new List<int>();
        public List<Employee> People=new List<Employee>();
        public List<Posting> Posts=new List<Posting>();
        public List<Work> Jobs=new List<Work>();
    }
    internal sealed partial class Company : IDisposable {
        public static string Now {get {return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");}}
        public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=64*1024*1024,RecursionLimit=45};}
        public static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        public static string Cut(string value,int max){value=(value??"").Trim();return value.Length<=max?value:value.Substring(0,max);}
        public static string Needed(string value,int max,string label){
            value=(value??"").Trim();Require(value.Length>0 && value.Length<=max,label+L.T("应为 1–")+max+L.T(" 字。"));return value;
        }
        public static string Plain(string value,int max,string label){
            value=Needed(value,max,label);Require(!value.Any(char.IsControl),label+L.T("不能含换行或控制符。"));return value;
        }

        readonly FileStream lease;
        readonly string file,peopleDir,skill;
        public readonly string Home,Root;
        public readonly List<Actor> Catalog;
        public Ledger Data;
        public int Revision;
        public IEnumerable<Employee> Staff {get{return Data.People.Where(p=>p.Active);}}
        public Employee Get(int id){return Data.People.SingleOrDefault(x=>x.Id==id);}
        public Employee Live(int id){var p=Get(id);Require(p!=null && p.Active,L.T("请先选择在职员工。"));return p;}
        public string Name(int id){var p=Get(id);return id==0?L.T("老板"):p==null?"#"+id:p.Name;}
        public Work Job(int id){return Data.Jobs.SingleOrDefault(x=>x.Id==id);}
        public Actor Sprite(Employee p){return Catalog.Single(x=>x.Key==p.Avatar[0]);}
        public Company(string root,string home,ProjectSpace space=null,Conversation reply=null){
            Root=root;Home=home;Space=space;
            converse=reply??((run,p,dir,prompt)=>run.Call(p,dir,prompt,false,false,true));
            Directory.CreateDirectory(home);
            peopleDir=Path.Combine(home,"employees");Directory.CreateDirectory(peopleDir);
            file=Path.Combine(home,"company.json");
            try{lease=new FileStream(Path.Combine(home,"company.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
            catch(IOException ex){throw new IOException(L.T("无法锁定公司账册。请检查是否已经打开了同一工作台。"),ex);}
            try {
                Catalog=Actor.Load(root);
                skill=File.ReadAllText(Path.Combine(root,"company","skills","humanizer-zh","SKILL.md"));
                bool fresh=!File.Exists(file);
                Data=fresh?new Ledger():Json().Deserialize<Ledger>(File.ReadAllText(file));
                Require(Data!=null && Data.Version==1,L.T("公司档案版本不支持，已停止写入。"));
                if(Data.SavedMoves==null)Data.SavedMoves=new List<int>();
                if(fresh && Space!=null)SeedProject();
                if(Space!=null)Require(Space.Folder.Equals(Data.Folder,StringComparison.OrdinalIgnoreCase),L.T("账册与当前目录不一致，未启动派工。"));
                ImportSeats(peopleDir);
                foreach(var job in Data.Jobs.Where(x=>x.State=="执行中" || x.State=="审批中")){
                    if(job.Direct && job.Revisions==0 && Staff.Any(p=>p.Id==job.Owner) &&
                        !Data.Posts.Any(m=>m.Job==job.Id && m.From==job.Owner)){
                        job.Revisions++;job.State="排队";job.Error="";
                        job.Record(L.Pick("上次连接中断，恢复未回复的消息。","Recovering an unanswered message after an interrupted session."));
                        continue;
                    }
                    job.State="中断";job.Error=L.T("上次退出时仍在运行。请检查工作目录后重试。");
                }
                CheckTree(Staff);
                RestoreReviews();
                RestoreNotices();
                // The seat marker may have reached disk just before an interrupted ledger save.
                foreach(var p in Staff.ToArray()){
                    string marker=Path.Combine(PersonDir(p.Id),"departed.txt");
                    if(File.Exists(marker))Depart(p,File.GetLastWriteTime(marker).ToString("yyyy-MM-dd HH:mm:ss"));
                }
                ReRoute();
                if(Data.NextChat=="")ScheduleChat();
                Save();
            } catch {lease.Dispose();throw;}
        }
        void RestoreNotices(){
            // Earlier ledgers used sender 0 for both boss mail and notices.
            // Send creates its direct reply job immediately after the posting.
            var replies=Data.Jobs.Where(w=>w.Direct).ToLookup(w=>w.Id);
            foreach(var m in Data.Posts){
                if(m.From!=0 || m.SystemNotice || m.Channel!="邮件")continue;
                m.SystemNotice=m.Job!=0 || !replies[m.Id+1].Any(w=>w.Owner==m.To && w.Kind==m.Channel && w.Thread==m.Thread);
            }
        }
        public void Save(){
            SyncDependencies();
            // Delivered conversations never run again. Keep the visible exchange
            // and its audit trail, without duplicating the project prompt per reply.
            foreach(var w in Data.Jobs)if(w.State=="完成" && w.Social)w.Rules=w.PrInstructions="";
            string temp=file+".next";
            File.WriteAllText(temp,Json().Serialize(Data),new UTF8Encoding(false));
            if(File.Exists(file)) File.Replace(temp,file,file+".bak");else File.Move(temp,file);
            Revision++;
        }
        public void Dispose(){try{StopRunner();}finally{lease.Dispose();}}
        static void CheckTree(IEnumerable<Employee> people){
            var map=people.ToDictionary(x=>x.Id);
            Require(map.Values.Select(p=>p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()==map.Count,L.T("员工姓名重复。"));
            foreach(var p in map.Values){
                int id=p.Id;
                var seen=new HashSet<int>();
                while(id!=0){
                    Require(map.ContainsKey(id) && seen.Add(id),L.T("上级必须在职，汇报关系不能成环。"));
                    id=map[id].Lead;
                }
            }
        }
        static void ValidateEmployee(Employee p){
            p.Name=Plain(p.Name,24,L.T("姓名"));
            Require(p.Name!="老板" && !p.Name.Equals("Boss",StringComparison.OrdinalIgnoreCase),L.T("老板是保留名称。"));
            p.Unit=Plain(p.Unit,36,L.T("部门"));p.Title=Plain(p.Title,36,L.T("职位"));
            p.Trait=Needed(p.Trait,1200,L.T("性格"));p.Duties=Needed(p.Duties,6000,L.T("岗位提示词"));
            p.Model=Plain(p.Model,100,L.T("模型"));
            Require(ModelCatalog.Valid(p.Model),L.T("请输入正确的模型 ID。"));
            Require(AgentRun.Engines.Contains(p.Engine),L.T("不支持的执行器。"));
            Require(p.Voice>=0 && p.Voice<VoiceFx.Names.Length,L.T("音色无效。"));
            Require(p.Memory!=null && p.Memory.Length<=12000,L.T("记忆上限 12000 字。"));
        }
        string PersonDir(int id){return Path.Combine(peopleDir,id.ToString());}
        internal int NextId(){
            int top=Data.People.Select(p=>p.Id).DefaultIfEmpty().Max();
            while(Directory.Exists(PersonDir(top+1)))top++;
            return top+1;
        }
        static void WriteNew(string path,string content){
            using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var w=new StreamWriter(f,new UTF8Encoding(false)))w.Write(content);
        }
        void Register(Employee p) {
            Directory.CreateDirectory(PersonDir(p.Id));
            int trait=Array.IndexOf(Actor.Traits,p.Trait);
            WriteNew(Path.Combine(PersonDir(p.Id),"profile.txt"),p.Avatar+"."+(trait<0?1:trait+1));
        }
        public void Edit(Employee p){
            Require(p!=null && p.Active && p.Avatar!=null && p.Avatar.Length==1 && Catalog.Any(a=>a.Key==p.Avatar[0]),
                L.T("原型和工号不可重写。"));
            ValidateEmployee(p);
            if(p.Id==0){
                Require(Staff.Count()<Capacity(),L.T("当前系统资源不足，暂时没有空余名额。"));
                p.Id=NextId();
                try {
                    CheckTree(Staff.Concat(new[]{p}));
                    Register(p);
                }catch{p.Id=0;throw;}
                Data.People.Add(p);
            }else{
                var old=Live(p.Id);
                Require(p.Avatar==old.Avatar && p.Active,L.T("原型和工号不可重写。"));
                Require(Data.Manager!=p.Id || p.Lead==0,L.T("总经理直接向老板汇报。"));
                Require(p.Lead==old.Lead || !Busy,L.T("请等本轮结束再调整汇报线。"));
                Require(!RoleInUse(p.Id) || (p.Name==old.Name && p.Title==old.Title && p.Unit==old.Unit &&
                    p.Duties==old.Duties && p.Trait==old.Trait),
                    L.Pick("请等员工完成当前轮次后再调整岗位或人设。","Wait until this employee's turn ends to change their role or profile."));
                p.CareCount=old.CareCount;p.LastGesture=old.LastGesture;p.LastCare=old.LastCare;
                CheckTree(Staff.Where(x=>x.Id!=p.Id).Concat(new[]{p}));
                Data.People[Data.People.IndexOf(old)]=p;
                if(old.Lead!=p.Lead)ReRoute();
            }
            Save();
        }
        public void Appoint(int id,bool delegated){
            Require(!Busy,L.T("请等当前轮次结束或停止后再调整审批链。"));
            if(id!=0){
                Live(id).Lead=0;
                foreach(var p in Staff)if(p.Id!=id && p.Lead==0)p.Lead=id;
            }
            Data.Manager=id;Data.Delegate=id!=0 && delegated;
            ReRoute();Save();
        }
        public void Fire(int id){
            var p=Live(id);
            foreach(var active in running.Where(r=>r.Job.Owner==id || r.Job.Reviewer==id || r.Job.Peer==id).ToArray())
                StopRunner(active.Job);
            string stamp=Now;
            WriteNew(Path.Combine(PersonDir(id),"departed.txt"),stamp);
            Depart(p,stamp);
            Save();
        }
        void Depart(Employee p,string stamp){
            int id=p.Id;
            p.Left=stamp;
            if(Data.Manager==id){Data.Manager=0;Data.Delegate=false;}
            foreach(var child in Staff.Where(x=>x.Lead==id))child.Lead=p.Lead;
            foreach(var w in Data.Jobs.Where(x=>!x.Closed)){
                if(w.Owner==id || (w.Social && w.Peer==id)){
                    w.Record(L.T("员工离职，原负责人 ")+p.Name);
                    w.Reviewer=0;w.Request=false;w.Reviewed.Clear();w.BlockedBy=0;
                    if(w.Social || w.Proposal){w.State="取消";continue;}
                    w.Owner=p.Lead;w.State="待交接";
                }
            }
            ReRoute();
            Post(0,p.Lead,"邮件",L.T("离职交接 · ")+p.Name,L.T("请检查待交接任务和直属下属。历史记录已保留。"),0,0).SystemNotice=true;
        }
        public void Project(string folder,string rules,bool pr,string harness,bool social){
            folder=(folder??"").Trim();
            if(folder!="")folder=ProjectFolder(folder,Space==null?Home:Space.DefaultHome);
            if(Space!=null)Require(Space.Folder.Equals(folder,StringComparison.OrdinalIgnoreCase),L.T("请到目标文件夹运行 coco 以切换项目。"));
            Require(rules.Length<=32000 && harness.Length<=12000,L.T("提示词过长。"));
            if(pr){Require(folder!="",L.T("PR 模式需要项目目录。"));PrHarness.Check(folder);}
            if(social && !Data.Social)ScheduleChat();
            Data.Folder=folder;Data.Rules=rules;Data.Pr=pr;Data.Harness=harness;Data.Social=social;
            Save();
        }
    }
}
