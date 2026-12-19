namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;

    internal sealed partial class AgentRun {
        internal void WorkflowEvent(string dir,int exitCode){
            ObserveItem(dir,new Dictionary<string,object>{
                {"type","commandExecution"},{"id","fixture-turn"},{"status","completed"},{"exitCode",exitCode}
            });
        }
    }

    internal sealed partial class Company {
        internal void WorkflowWorker(Work w,Answer a){
            var turn=CreateRound(w,Live(w.Owner),new AgentRun());
            if(turn.Patch!=null){
                turn.Patch.Evidence=w.Evidence;
                w.PatchHash=w.Evidence="";
            }
            turn.Pending=System.Threading.Tasks.Task.FromResult(a);
            w.State="执行中";running.Add(turn);
        }
        internal bool WorkflowReady(Work w){
            return running.Any(r=>r.Job==w && r.Pending.IsCompleted);
        }
        internal void WorkflowCheck(Work w){
            string dir=w.Project;
            var source=BindWorktree(w,ref dir);
            Require(source!=null && source.Folder==dir,"verification did not bind the delivered tree");
            PrHarness.CheckDelivery(new AgentRun(),source);
        }
    }

    // Only the injected conversation lane runs. The failure before dispatch
    // deliberately targets a nonexistent directory in this test's own sandbox.
    public static class WorkflowTests {
        static void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);}
        static void Reject(Action action,string name){
            try{action();}
            catch(InvalidOperationException){return;}
            throw new InvalidOperationException("Unexpectedly accepted "+name);
        }
        static Employee Clone(Employee p){
            return Company.Json().Deserialize<Employee>(Company.Json().Serialize(p));
        }
        static Answer Reply(string decision="done",string memory=""){
            return new Answer{text="fixture-result",decision=decision,memory=memory,mood="专注"};
        }
        static Answer Profile(int id){
            var a=Reply();
            a.members=new[]{new Suggestion{id=id,name="Lin",unit="QA",title="Tester",trait="Patient",duties="Run tests"}};
            return a;
        }
        static string Setup(string root,string temp,string name,int count=4){
            string home=Path.Combine(temp,name);
            for(int i=1;i<=count;i++){
                string seat=Directory.CreateDirectory(Path.Combine(home,"employees",i.ToString())).FullName;
                File.WriteAllText(Path.Combine(seat,"profile.txt"),"123456789ABCDEFG"[(i-1)%16]+".1");
            }
            using(var c=new Company(root,home)){
                c.Project(Directory.CreateDirectory(Path.Combine(temp,name+"-project")).FullName,"rules",false,"",false);
                c.Appoint(1,false);
                if(count>=3)c.Live(3).Lead=2;
                if(count>=4)c.Live(4).Lead=3;
                c.Save();
            }
            return home;
        }
        static void Dependencies(string root,string temp){
            string home=Setup(root,temp,"dependencies");
            int plan;
            using(var c=new Company(root,home)){
                var w=c.Assign(1,"拆单","plan","ordered steps");
                plan=w.Id;
                var a=Reply();
                a.tasks=Enumerable.Range(1,4).Select(i=>new Suggestion{owner=1,kind="验证",title="step "+i,brief="verify"}).ToArray();
                c.SubmitForTest(w,a);c.Decide(w,"approve","ok");
                var line=c.Data.Jobs.Where(j=>j.Parent==plan).ToArray();
                foreach(var step in line)step.Project=Path.Combine(temp,"missing-project");
                c.Tick();
                Check(line[0].State=="失败" && line[0].Error!="","missing project must fail before dispatch");
                Check(line.Skip(1).All(j=>j.State=="前置受阻" && j.BlockedBy==line[0].Id),"failed ancestor did not block chain");
                Reject(()=>c.Reassign(line[1],4,"skip failure"),"reassign past failed prerequisite");
                Reject(()=>c.Retry(line[3]),"retry a blocked descendant");
                Reject(()=>c.SubmitForTest(line[2],Reply()),"premature completion");
                Check(c.Report(line[3]).Contains("#"+line[0].Id),"report omits failed ancestor");
            }
            using(var c=new Company(root,home)){
                var line=c.Data.Jobs.Where(j=>j.Parent==plan).ToArray();
                Check(line.Length==4 && line.Skip(1).All(j=>j.State=="前置受阻"),"blocked jobs after reload");
                foreach(var step in line)step.Project=c.Data.Folder;
                c.Retry(line[0]);
                Check(line.All(j=>j.State=="排队" && j.BlockedBy==0),"retry did not release blocked labels");
                Reject(()=>c.SubmitForTest(line[1],Reply()),"queued upstream still required");
                c.SubmitForTest(line[0],Reply());c.Decide(line[0],"reject","rejected");
                Check(line.Skip(1).All(j=>j.State=="前置终止" && j.BlockedBy==line[0].Id),"rejection did not propagate");
                Reject(()=>c.Reassign(line[2],1,"jump"),"detach grandchild");
                c.Reassign(line[1],1,"recover");
                Check(line[1].After==0 && line[2].After==line[1].Id && line[3].After==line[2].Id,"released more than one edge");
                c.Cancel(line[1]);
                Check(line.Skip(2).All(j=>j.State=="前置终止" && j.BlockedBy==line[1].Id),"cancellation did not propagate");
                c.Reassign(line[2],1,"recover");
                c.SubmitForTest(line[2],Reply());
                Reject(()=>c.SubmitForTest(line[3],Reply()),"unapproved prerequisite");
                c.Decide(line[2],"approve","ok");c.SubmitForTest(line[3],Reply());
                Check(line[3].State=="待老板","valid successor not released");
                var foreign=c.Assign(1,"调研","foreign","legacy");
                foreign.After=line[2].Id;foreign.Project=Path.Combine(temp,"another-project");c.Save();
                Check(foreign.State=="前置受阻","another workspace was accepted as a handoff");
                Reject(()=>c.SubmitForTest(foreign,Reply()),"cross-project dependency");
                var orphan=c.Assign(1,"调研","orphan","legacy");
                orphan.After=1000000;c.Save();
                Check(orphan.State=="前置受阻" && c.Report(orphan).Contains("1000000"),"missing predecessor disappeared");
                Reject(()=>c.Reassign(orphan,1,"orphan"),"missing predecessor");
                var loop=c.Assign(1,"验证","loop","legacy");
                loop.After=orphan.Id;orphan.After=loop.Id;c.Save();
                Check(loop.State=="前置受阻" && orphan.State=="前置受阻","dependency cycle");
            }
        }

        static void Chain(string root,string temp){
            string home=Setup(root,temp,"chain");
            int id;
            using(var c=new Company(root,home)){
                var job=c.Assign(4,"验证","approval","inspect");
                id=job.Id;
                c.SubmitForTest(job,Reply());c.SubmitForTest(job,Reply("approve"));
                Check(job.Reviewer==2 && job.Reviewed.SequenceEqual(new[]{3}),"review prefix");
                string log=job.Log;
                c.Appoint(1,false);
                Check(job.Reviewer==2 && job.Log==log,"repeated appointment restarted review");
                job.Reviewed.Clear();c.Save(); // Simulate a pre-upgrade ledger.
            }
            using(var c=new Company(root,home)){
                var job=c.Job(id);
                Check(job.Reviewed.SequenceEqual(new[]{3}),"legacy routing prefix");
                c.Fire(2);
                Check(c.Live(3).Lead==1 && job.Reviewer==1,"departed reviewer did not route up");
                c.SubmitForTest(job,Reply("up"));
                string log=job.Log;
                c.Appoint(3,true);
                Check(job.State=="待老板" && job.Reviewer==0 && job.Log==log,"explicit boss escalation was demoted");
                c.Decide(job,"approve","ok");
                var second=c.Assign(4,"调研","next","review");
                c.SubmitForTest(second,Reply());c.SubmitForTest(second,Reply("revise"));
                Check(second.State=="排队" && second.Reviewed.Count==0,"revision must reset review history");
                c.SubmitForTest(second,Reply());c.SubmitForTest(second,Reply("approve"));
                Check(second.State=="完成","delegated approval after revision");
                Reject(()=>c.SubmitForTest(second,Reply("approve")),"approve twice");
                var moved=c.Assign(4,"验证","moved","review");
                c.SubmitForTest(moved,Reply());
                var worker=Clone(c.Live(4));worker.Lead=1;c.Edit(worker);
                Check(moved.Reviewer==1,"pending job not routed to new lead");
                c.Appoint(4,true);
                Check(moved.State=="待老板" && moved.Reviewer==0,"self approval after appointment");
            }
        }

        static void InvalidAnswers(string root,string temp){
            string home=Setup(root,temp,"invalid-answers");
            using(var c=new Company(root,home)){
                var w=c.Assign(4,"调研","invalid","verify");
                Reject(()=>c.SubmitForTest(w,Reply("approve","owner-poison")),"owner approval");
                var malformed=Reply("done","bad-subject");malformed.to=1;malformed.mail="body";malformed.subject="bad\nsubject";
                Reject(()=>c.SubmitForTest(w,malformed),"malformed follow-up mail");
                Check(w.Result=="" && c.Live(4).Memory=="" && c.Data.Posts.Count==0,"invalid worker changed ledger");
                c.SubmitForTest(w,Reply("done","private-4"));
                int count=c.Data.Posts.Count;
                string log=w.Log;
                Reject(()=>c.SubmitForTest(w,Reply("done","review-poison")),"invalid reviewer decision");
                var huge=Reply("revise","huge-poison");huge.text=new string('x',10001);
                Reject(()=>c.SubmitForTest(w,huge),"invalid revision");
                Check(c.Live(3).Memory=="" && w.Log==log && w.Reviewer==3 && c.Data.Posts.Count==count,"invalid review left a side effect");
                var proposal=c.Assign(4,"人设","bad profile","proposal");
                var answer=Profile(3);answer.memory="proposal-poison";
                Reject(()=>c.SubmitForTest(proposal,answer),"wrong profile owner");
                Check(proposal.Result=="" && c.Live(4).Memory=="private-4","invalid proposal wrote result or memory");
                proposal.Result="{}";
                Check(c.Report(proposal).Length>0,"malformed legacy proposal broke task view");
                c.Send(2,"聊天","","hello");
                var chat=c.Data.Jobs.Last();
                Reject(()=>c.SubmitForTest(chat,Reply("approve","chat-poison")),"approval through chat");
                Check(c.Live(2).Memory=="" && !chat.Closed,"chat polluted memory");
                c.SubmitForTest(chat,Reply());chat.State="中断";
                Reject(()=>c.Retry(chat),"duplicate message delivery");
                Reject(()=>c.Discuss(2,3,"bad","开发"),"development through social channel");
            }
        }

        static void Drain(Company c,Work w){
            ResponseTests.Until(()=>{c.Tick(false);return !c.Running(w);},"waiting for isolated round");
        }
        static void Evidence(string root,string temp){
            string home=Setup(root,temp,"run-evidence");
            int id,round=0;
            using(var started=new ManualResetEventSlim())
            using(var release=new ManualResetEventSlim())
            using(var c=new Company(root,home,null,(run,p,folder,prompt)=>{
                int index=Interlocked.Increment(ref round);
                run.WorkflowEvent(folder,index==1?17:0);
                if(index==1){
                    started.Set();
                    Check(release.Wait(8000),"worker not released");
                    throw new InvalidOperationException("fixture-diagnostic");
                }
                if(index==2)return Company.Json().Serialize(Profile(2));
                return Company.Json().Serialize(index==3?Reply("done","bad-memory"):Reply("up","valid-review"));
            })){
                var w=c.Assign(2,"人设","evidence","review");
                id=w.Id;w.Evidence="existing-attachment";
                try{
                    c.Tick();
                    Check(started.Wait(3000),"worker did not start");
                    Check(c.Progress(w,false).Contains("1") && c.Report(w).Contains("17") && c.Report(w).Contains(L.Pick("执行人 #2","Worker #2")),"live evidence missing");
                    var p=Clone(c.Live(2));p.Duties="changed";
                    Reject(()=>c.Edit(p),"change active duties");
                    Reject(()=>c.Appoint(3,true),"appoint while working");
                }finally{release.Set();}
                Drain(c,w);
                Check(w.State=="失败" && w.Error=="fixture-diagnostic" && w.RunEvidence.Contains(L.Pick("退出码 17","Exit 17")),"failed run did not retain evidence");
                c.Retry(w);c.Tick();Drain(c,w);
                Check(w.State=="待上级" && w.Reviewer==1 && w.RunEvidence.Contains(L.Pick("退出码 0","Exit 0")),"worker retry");
                c.Tick();
                var changed=Clone(c.Live(2));changed.Title="edited during review";
                Reject(()=>c.Edit(changed),"change author role during review");
                Drain(c,w);
                Check(w.State=="失败" && w.Reviewer==1 && c.Live(1).Memory=="" && w.RunEvidence.Contains(L.Pick("审批人 #1","Reviewer #1")),"failed review was accepted");
                c.Retry(w);c.Tick();Drain(c,w);
                Check(w.State=="待老板" && c.Live(1).Memory=="valid-review","review retry not applied to current reviewer");
                c.Decide(w,"approve","ok");
            }
            using(var c=new Company(root,home)){
                var w=c.Job(id);
                Check(w.State=="完成" && c.Name(2)=="Lin" && w.Evidence=="existing-attachment","approval attachment overwritten");
                Check(w.RunEvidence.Split(new[]{L.Pick("执行人 #2","Worker #2")},StringSplitOptions.None).Length==3 &&
                    w.RunEvidence.Split(new[]{L.Pick("审批人 #1","Reviewer #1")},StringSplitOptions.None).Length==3,"missing or duplicated evidence rounds");
                Check(w.RunEvidence.Contains(L.Pick("退出码 17","Exit 17")) && c.Report(w).Contains("existing-attachment"),"missing prior evidence on reload");
            }
        }
        static void Departures(string root,string temp){
            string home=Setup(root,temp,"departure");
            int job;
            using(var started=new ManualResetEventSlim())
            using(var c=new Company(root,home,null,(run,p,folder,prompt)=>{
                run.WorkflowEvent(folder,0);started.Set();
                return Company.Json().Serialize(Reply("approve","must-not-survive"));
            })){
                var w=c.Assign(4,"人设","role","review");
                c.SubmitForTest(w,Profile(4));c.Tick();
                Check(started.Wait(3000),"reviewer not started");
                c.Fire(3);
                Check(!c.Busy && c.Live(4).Lead==2 && w.Reviewer==2 && w.State=="待上级","active reviewer not replaced");
                Check(c.Get(3).Memory=="" && w.RunEvidence.Contains(L.Pick("审批人 #3","Reviewer #3")),"aborted review wrote memory or lost evidence");
                var transfer=c.Assign(2,"验证","handoff","pending");
                job=transfer.Id;
                var next=c.Assign(4,"验证","later","after");next.After=job;
                c.Save();
            }
            File.WriteAllText(Path.Combine(home,"employees","2","departed.txt"),Company.Now);
            using(var c=new Company(root,home)){
                var w=c.Job(job);
                Check(!c.Get(2).Active && c.Live(4).Lead==1 && w.Owner==1 && w.State=="待交接","interrupted offboarding not recovered");
                var next=c.Data.Jobs.Single(j=>j.After==job);
                Check(next.State=="前置受阻" && next.BlockedBy==job,"handoff did not block successor");
                c.Reassign(w,1,"handover");Check(next.State=="排队" && next.After==w.Id,"handoff lost dependency");
            }
            using(var c=new Company(root,home)){
                Check(c.Data.Posts.Count(m=>m.Subject.StartsWith(L.T("离职交接 · ")))==2,"repeated offboarding notification");
            }
        }

        static void CompactHistory(string root,string temp){
            string home=Setup(root,temp,"conversation-storage");
            string rules=new string('R',31990),harness=new string('H',11990);
            int pending,work,failed;
            string posts,report;
            using(var c=new Company(root,home)){
                c.Project(c.Data.Folder,rules,false,harness,false);
                c.Send(1,"聊天","","visible message");
                var chat=c.Data.Jobs.Last();c.SubmitForTest(chat,Reply());
                report=c.Report(chat);
                c.Send(1,"邮件","subject","visible mail");c.SubmitForTest(c.Data.Jobs.Last(),Reply());
                c.Discuss(3,4,"team discussion");
                for(int i=0;i<3;i++)c.SubmitForTest(c.Data.Jobs.Last(),Reply());
                Check(c.Data.Jobs.All(w=>w.Social && w.State=="完成" && w.Rules=="" && w.PrInstructions==""),"delivered dialogue retained snapshots");
                var task=c.Assign(1,"调研","keep","normal job");
                work=task.Id;c.SubmitForTest(task,Reply());c.Decide(task,"approve","ok");
                c.Send(2,"聊天","","unfinished");pending=c.Data.Jobs.Last().Id;
                c.Send(3,"邮件","retry","failed");var mail=c.Data.Jobs.Last();failed=mail.Id;
                mail.State="失败";c.Save();
                posts=Company.Json().Serialize(c.Data.Posts);
                foreach(var item in c.Data.Jobs.Where(j=>j.Social && j.State=="完成")){
                    item.Rules=rules;item.PrInstructions=harness;
                }
                File.WriteAllText(Path.Combine(home,"company.json"),Company.Json().Serialize(c.Data));
            }
            string ledger=Path.Combine(home,"company.json");
            long before=new FileInfo(ledger).Length;
            using(var c=new Company(root,home)){
                Check(before-new FileInfo(ledger).Length>5L*(rules.Length+harness.Length)-10,"legacy snapshots not compacted");
                Check(c.Report(c.Data.Jobs.First())==report && Company.Json().Serialize(c.Data.Posts)==posts,"visible history changed");
                foreach(int id in new[]{pending,failed,work}){
                    var job=c.Job(id);
                    Check(job.Rules==rules && job.PrInstructions==harness,"non-delivered or ordinary task lost its context");
                }
                Check(c.Data.Rules==rules && c.Data.Harness==harness,"project settings overwritten");
                c.Retry(c.Job(failed));Check(c.Prompt(c.Job(failed),c.Live(3)).Contains(rules),"retry missing shared rules");
            }
        }

        static void RoundRobin(string root,string temp,int count){
            string home=Setup(root,temp,"crew-"+count,count);
            int total=count*(count-1),index=0;
            var turns=new HashSet<string>();
            var pairs=new HashSet<string>();
            var participants=new HashSet<int>();
            while(index<total){
                using(var c=new Company(root,home,null,(run,p,dir,prompt)=>{throw new Exception("unexpected dispatch");})){
                    Check(c.Data.ChatterCursor==index,"rotation did not persist");
                    c.Data.Day="2000-01-01";c.Data.Social=true;
                    for(int today=0;today<4 && index<total;today++,index++){
                        if(index%(count/2)==0)participants.Clear();
                        if(index%(total/2)==0)pairs.Clear();
                        c.Data.NextChat="";int jobs=c.Data.Jobs.Count;
                        c.Tick();
                        Check(c.Data.Jobs.Count==jobs+1 && !c.Busy,"expected one queued conversation");
                        var w=c.Data.Jobs.Last();
                        Check(w.Social && w.Owner>0 && w.Peer>0 && w.Peer!=w.Owner && c.Data.ChatterToday==today+1,"invalid pair");
                        Check(participants.Add(w.Owner) && participants.Add(w.Peer),"repeat within one rotation");
                        Check(pairs.Add(Math.Min(w.Owner,w.Peer)+"-"+Math.Max(w.Owner,w.Peer)),"pair repeated before the circuit ended");
                        Check(turns.Add(w.Owner+">"+w.Peer),"initiator did not rotate");
                        c.Cancel(w);
                    }
                    if(index<total){
                        c.Data.NextChat="";int jobs=c.Data.Jobs.Count;
                        c.Tick();
                        Check(c.Data.Jobs.Count==jobs && c.Data.ChatterToday==4 && c.Data.ChatterCursor==index,"daily conversation cap");
                    }
                }
            }
            Check(turns.Count==total,"team member missed in rotation");
        }

        static void QuietAndIsolated(string root,string temp){
            string home=Setup(root,temp,"talk-isolation");
            using(var started=new ManualResetEventSlim())
            using(var release=new ManualResetEventSlim())
            using(var c=new Company(root,home,null,(run,p,folder,prompt)=>{
                started.Set();Check(release.Wait(5000),"direct reply blocked");return "ok";
            })){
                c.Data.NextChat="";c.Tick();Check(c.Data.Jobs.Count==0,"disabled chat scheduled");
                c.Data.Social=true;c.Data.Paused=true;c.Tick();Check(c.Data.Jobs.Count==0,"paused chat scheduled");
                c.Data.Paused=false;c.Send(1,"聊天","","direct");
                var direct=c.Data.Jobs.Last();
                try{
                    c.Tick();Check(started.Wait(3000),"direct lane not active");
                    c.Tick();
                    Check(c.Data.ChatterCursor==0 && c.Data.Jobs.Count==1,"chat scheduled during another turn");
                }finally{release.Set();}
                Drain(c,direct);c.Tick();
                var auto=c.Data.Jobs.Last();
                Check(auto.Peer!=0 && c.Data.ChatterCursor==1,"idle conversation was skipped");
                c.Cancel(auto);c.Fire(4);c.Fire(3);
                c.Data.NextChat="";c.Tick();
                var next=c.Data.Jobs.Last();
                Check(next.Peer<3 && next.Owner<3 && next.Peer!=next.Owner,"departed employee selected");
                c.Cancel(next);c.Fire(2);
                c.Data.NextChat="";int jobs=c.Data.Jobs.Count;c.Tick();
                Check(c.Data.Jobs.Count==jobs,"single employee selected for peer talk");
                c.Data.ChatterCursor=9;c.Data.SavedMoves.Add(Scene.StudioStart);c.Save();
            }
            foreach(string id in new[]{"a","b"}){
                string dir=Directory.CreateDirectory(Path.Combine(temp,"talk-workspace-"+id)).FullName;
                var space=new ProjectSpace(home,dir);
                using(var other=new Company(root,space.Home,space)){
                    Check(other.Data.ChatterCursor==0 && other.Data.ChatterToday==0 && other.Data.Posts.Count==0 &&
                        other.Data.Jobs.Count==0 && other.Data.SavedMoves.Count==0,"company inherited another project's activity or saved moves");
                    other.Data.ChatterCursor=3;other.Save();
                }
            }
            using(var c=new Company(root,home))Check(c.Data.ChatterCursor==9 && c.Data.SavedMoves.SequenceEqual(new[]{Scene.StudioStart}),
                "project rewrote main company schedule or saved moves");
        }

        static void DepartedContact(string root,string temp){
            string home=Setup(root,temp,"departed-contact");
            using(var c=new Company(root,home)){
                var w=c.Assign(1,"开发","delivery","fixture");
                var a=Reply();a.to=4;a.mail="follow up";a.chat="check";
                c.WorkflowWorker(w,a);
                c.Fire(4);
                c.Tick(false);
                Check(w.State=="待老板" && w.Result==a.text && w.Error=="","departed contact discarded completed work");
                Check(w.Log.Contains(L.Pick("未送达","not sent")) && !c.Data.Posts.Any(m=>m.To==4) &&
                    c.Data.Jobs.Count==1,"lost notice or sent to departed contact");
                Reject(()=>c.Retry(w),"replay successful development");
                var other=c.Assign(1,"开发","other","fixture");
                Reject(()=>c.SubmitForTest(other,a),"recipient was already gone at dispatch");
                a.to=int.MaxValue;
                Reject(()=>c.SubmitForTest(other,a),"invented recipient");
            }
        }

        static void ConcurrentProfile(string root,string temp,bool together){
            string home=Setup(root,temp,"concurrent-profile-"+together);
            int reviews=0;
            using(var releaseReview=new ManualResetEventSlim())
            using(var releaseReply=new ManualResetEventSlim())
            using(var c=new Company(root,home,null,(run,p,dir,prompt)=>{
                if(p.Id==1){
                    Interlocked.Increment(ref reviews);
                    Check(releaseReview.Wait(8000),"approval timed out");
                    return Company.Json().Serialize(Reply("approve"));
                }
                Check(releaseReply.Wait(8000),"reply timed out");
                return "direct-reply";
            })){
                try{
                    c.Appoint(1,true);
                    var profile=c.Assign(2,"人设","profile","draft");
                    c.SubmitForTest(profile,Profile(2));c.Tick();
                    c.Send(2,"聊天","","direct");
                    var direct=c.Data.Jobs.Last();c.Tick();
                    Check(c.Running(profile) && c.Running(direct),"profile and chat did not overlap");
                    releaseReview.Set();
                    ResponseTests.Until(()=>c.WorkflowReady(profile),"approval not ready");
                    if(!together){
                        c.Tick(false);
                        Check(c.Running(profile) && profile.State=="审批中" && c.Name(2)!="Lin","approval failed or replaced a busy profile");
                    }
                    releaseReply.Set();
                    ResponseTests.Until(()=>c.WorkflowReady(direct),"reply not ready");
                    c.Tick(false);
                    Check(!c.Busy && direct.State=="完成" && profile.State=="完成" && c.Name(2)=="Lin" &&
                        profile.Error=="" && reviews==1,"profile was dropped or approved twice");
                    Check(c.Data.Posts.Count(p=>p.Job==profile.Id && p.From==1)==1,"duplicate approval notice");
                }finally{releaseReview.Set();releaseReply.Set();}
            }
        }

        // Run after CompanyTests.VerifyPr, reusing only its local baseline commit.
        public static void VerifyDeliveries(string root,string temp){
            string home=Setup(root,temp,"delivery-checks");
            string seed=Path.Combine(temp,"项目 A");
            string project=Directory.CreateDirectory(Path.Combine(temp,"local-review")).FullName;
            var run=new AgentRun();
            Check(Directory.Exists(Path.Combine(seed,".git")),"missing local PR fixture");
            run.Git(project,"clone -q --local --no-hardlinks -- "+AgentRun.Quote(seed)+" .");
            using(var c=new Company(root,home)){
                c.Project(project,"rules",true,"criteria",false);
                var first=c.Assign(1,"开发","one","fixture");
                first.Base=run.Git(project,"rev-parse HEAD");first.Branch="coco/qa";
                string parent=Directory.CreateDirectory(Path.Combine(home,"交付")).FullName;
                first.Folder=Path.Combine(parent,"工作树");
                string dir=PrHarness.Prepare(run,first);
                File.WriteAllText(Path.Combine(dir,"one.txt"),"first\n");
                string cache=Directory.CreateDirectory(Path.Combine(dir,"__pycache__")).FullName;
                File.WriteAllText(Path.Combine(cache,"derived.pyc"),"ignored");
                first.Evidence=PrHarness.Evidence(run,first);
                var answer=Reply();answer.to=4;answer.chat="inform colleague";
                c.WorkflowWorker(first,answer);c.Fire(4);c.Tick(false);
                Check(first.PatchHash!="" && first.Evidence!="" && first.State=="待老板","contact departure lost pending PR metadata");
                c.Decide(first,"approve","ok");
                var check=c.VerifyDelivery(first.Id,2,"verify one","read only");
                c.WorkflowCheck(check);
                var copy=Company.Json().Deserialize<Work>(Company.Json().Serialize(first));
                copy.Branch="coco/changed";
                Reject(()=>PrHarness.CheckDelivery(run,copy),"wrong branch");
                copy.Branch=first.Branch;copy.Project=seed;
                Reject(()=>PrHarness.CheckDelivery(run,copy),"identical commit from another repository");
                Reject(()=>PrHarness.Prepare(run,copy),"developer entering another repository's worktree");
                File.WriteAllText(Path.Combine(dir,"two.txt"),"second\n");
                Reject(()=>c.WorkflowCheck(check),"unexpected untracked file");
                var second=c.Assign(2,"开发","two","reuse tree");
                second.After=first.Id;second.Folder=dir;second.Base=first.Base;second.Branch=first.Branch;
                second.Evidence=PrHarness.Evidence(run,second);
                c.SubmitForTest(second,Reply());c.WorkflowCheck(second);
                c.SubmitForTest(second,Reply("up"));c.Decide(second,"approve","ok");
                Reject(()=>c.WorkflowCheck(check),"later staged delivery under the previous job");
                var latest=c.VerifyDelivery(second.Id,1,"verify two","read only");
                c.WorkflowCheck(latest);
                c.SubmitForTest(latest,Reply());c.Decide(latest,"approve","ok");
                var downstream=c.Assign(3,"调研","inspect","read only");
                downstream.After=latest.Id;
                c.WorkflowCheck(downstream);
                File.AppendAllText(Path.Combine(dir,"two.txt"),"unreviewed\n");
                Reject(()=>c.WorkflowCheck(latest),"unstaged edits after delivery");
                Reject(()=>c.WorkflowCheck(downstream),"unreviewed changes beyond a verification step");
                foreach(var job in new[]{first,second}){
                    string patch=Path.Combine(parent,"changes-"+job.Id+".patch");
                    Check(PrHarness.Digest(patch)==job.PatchHash,"verification rewrote an existing patch");
                }
                Check(!Directory.GetFiles(parent,"verify-*.diff").Any(),"temporary verification diff retained");
            }
            Console.WriteLine("PASS: verification checks the approved repository, branch and delivery snapshot");
        }

        public static void Run(string root,string temp){
            Dependencies(root,temp);Chain(root,temp);InvalidAnswers(root,temp);Evidence(root,temp);Departures(root,temp);
            CompactHistory(root,temp);RoundRobin(root,temp,2);RoundRobin(root,temp,5);RoundRobin(root,temp,10);
            QuietAndIsolated(root,temp);
            DepartedContact(root,temp);ConcurrentProfile(root,temp,false);ConcurrentProfile(root,temp,true);
            Console.WriteLine("PASS: chained dependencies, review routing, rejected answers, offboarding, per-turn evidence, compact history and peer rotation");
        }
    }
}
