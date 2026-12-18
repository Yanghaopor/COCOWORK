namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Collections.Generic;

    internal sealed partial class Company {
        internal void SubmitForTest(Work job,Answer answer){Finish(job,answer);Save();}
    }

    // Deterministic workflow tests, with no CLI calls, user profiles or network.
    public static class CompanyTests {
        static void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);}
        static void Reject(Action action,string name){
            try{action();}catch(InvalidOperationException){return;}
            throw new Exception("Unexpectedly accepted: "+name);
        }
        static Answer Reply(string value="done"){
            return new Answer{text="测试记录",decision=value,memory="验收需要检查周末边界。",mood="专注"};
        }
        static void RegisterFixture(string home,int id,string avatar){
            string d=Path.Combine(home,"employees",id.ToString());
            Directory.CreateDirectory(d);File.WriteAllText(Path.Combine(d,"profile.txt"),avatar+".1");
        }
        public static void Run(string root,string temp){
            string home=Path.Combine(temp,"archive");
            string project=Path.Combine(temp,"project");
            Directory.CreateDirectory(project);
            RegisterFixture(home,1,"2");RegisterFixture(home,2,"2");RegisterFixture(home,3,"1");
            using(var c=new Company(root,home)){
                Check(c.Staff.Count()==3 && c.Name(1)!=c.Name(2),"legacy duplicate employees");
                c.Project(project,"项目共享要求",false,"",false);
                c.Appoint(1,false);
                c.Live(2).Lead=1;c.Live(3).Lead=2;
                var invalid=Company.Json().Deserialize<Employee>(Company.Json().Serialize(c.Live(2)));
                invalid.Lead=3;
                Reject(()=>c.Edit(invalid),"reporting cycle");
                var dev=c.Assign(3,"开发","实验","单元测试");
                c.Live(3).Memory="仅本人可见的记录";
                string prompt=c.Prompt(dev,c.Live(3));
                Check(new[]{"项目共享要求","单元测试","仅本人可见的记录","humanizer-zh",c.Live(3).Trait,c.Live(3).Duties}.All(prompt.Contains),"prompt layers");
                Check(!c.Prompt(dev,c.Live(1)).Contains("仅本人可见的记录"),"memory isolation");
                c.SubmitForTest(dev,Reply());
                Check(dev.Reviewer==2,"first review");
                Reject(()=>c.Decide(dev,"approve",""),"skip manager");
                c.SubmitForTest(dev,Reply("revise"));
                Check(dev.State=="排队" && dev.Revisions==1 && c.Live(3).Mood=="不爽","feedback");
                c.SubmitForTest(dev,Reply());c.SubmitForTest(dev,Reply("approve"));
                Check(dev.Reviewer==1,"director review");
                c.SubmitForTest(dev,Reply("approve"));
                Check(dev.State=="待老板","owner approval");
                c.Decide(dev,"approve","验收通过");Check(dev.State=="完成","shipped");

                c.Appoint(1,true);
                var ask=c.Assign(2,"调研","请示","请示边界");c.SubmitForTest(ask,Reply("request"));
                c.SubmitForTest(ask,Reply("approve"));Check(ask.State=="排队","decision to continue");
                c.SubmitForTest(ask,Reply());c.SubmitForTest(ask,Reply("approve"));
                Check(ask.State=="完成","manager delegation");
                var bossJob=c.Assign(1,"验证","总经理交付","不可自批");c.SubmitForTest(bossJob,Reply());
                Check(bossJob.State=="待老板","no self approval");
                var plan=c.Assign(1,"拆单","生成计划","依次执行");
                var response=Reply();response.tasks=new[]{
                    new Suggestion{owner=3,kind="开发",title="实现",brief="功能"},
                    new Suggestion{owner=2,kind="验证",title="测试",brief="边界"}};
                c.SubmitForTest(plan,response);
                var children=c.Data.Jobs.Where(w=>w.Parent==plan.Id).ToArray();
                Check(children.Length==2 && children[1].After==children[0].Id,"task sequence");
                c.Cancel(children[0]);Check(children[1].State=="前置终止","blocked downstream");
                c.Reassign(children[1],3,"接手");Check(children[1].After==0,"dependency recovery");

                var peerPlan=c.Assign(3,"拆单","小组提案","报给主管");
                c.SubmitForTest(peerPlan,response);
                Check(peerPlan.Reviewer==2 && !peerPlan.Result.Contains(response.memory),"private notes excluded from proposal");
                c.SubmitForTest(peerPlan,Reply("approve"));Check(peerPlan.Reviewer==1,"plan routed to director");
                c.SubmitForTest(peerPlan,Reply("approve"));Check(peerPlan.Closed,"plan accepted under delegation");
                var bio=c.Assign(3,"人设","员工档案","写档案");
                var bioResult=Reply();
                bioResult.members=new[]{new Suggestion{id=3,name="小文",unit="测试",title="工程师",trait="耐心",duties="回归测试"}};
                c.SubmitForTest(bio,bioResult);
                Check(bio.Reviewer==2 && c.Name(3)!="小文","profile pending review");
                c.SubmitForTest(bio,Reply("up"));c.SubmitForTest(bio,Reply("up"));
                Check(bio.State=="待老板","escalate to boss");
                c.Decide(bio,"approve","");Check(c.Name(3)=="小文" && c.Live(3).Lead==2,"approved profile");

                foreach(string channel in new[]{"聊天","邮件"}){
                    c.Discuss(2,3,"互相讨论",channel);
                    int thread=c.Data.Jobs.Last().Thread;
                    int rounds=channel=="邮件"?2:3;
                    for(int i=0;i<rounds;i++){
                        var job=c.Data.Jobs.Last();
                        Check(job.Owner==(i%2==0?2:3) && job.Thread==thread,channel+" turn");
                        c.SubmitForTest(job,Reply());
                    }
                    Check(c.Data.Jobs.Last().Closed && c.Data.Posts.Count(m=>m.Thread==thread)==rounds,channel+" bounded");
                }
                var handoff=c.Assign(2,"验证","交接单","保留历史");
                c.Fire(2);
                Check(!c.Get(2).Active && c.Live(3).Lead==1 && handoff.Owner==1 && handoff.State=="待交接","offboard");
                Reject(()=>c.Assign(2,"调研","不应执行","离职员工"),"assignment to former employee");
                Check(Actor.Hired(c.Catalog,Path.Combine(home,"employees")).Select(p=>p.Number).SequenceEqual(new[]{1,3}),"legacy roster");
                Check(c.Data.Posts.Any(m=>m.From==2),"keep posts");
                c.Save();
            }
            using(var after=new Company(root,home)){
                Check(after.Get(2)!=null && !after.Get(2).Active && after.Staff.Count()==2,"persistent offboarding");
                Check(after.Live(3).Memory.Contains("周末边界"),"personal memory");
            }
            CheckMotion(root);
            Console.WriteLine("PASS: company workflow, compatibility, prompts, approvals, messages, handover and animation");
        }
        public static void VerifyPr(string root,string temp){
            string project=Path.Combine(temp,"项目 A"),home=Path.Combine(temp,"PR 验证");
            Directory.CreateDirectory(project);
            RegisterFixture(home,1,"2");
            var run=new AgentRun();
            run.Git(project,"init -q");
            File.WriteAllText(Path.Combine(project,"hello.txt"),"hello\n");
            run.Git(project,"add hello.txt");
            run.Git(project,"-c user.name=COCO -c user.email=test@example.invalid commit -qm setup");
            using(var c=new Company(root,home)){
                c.Project(project,"离线测试",true,"核对文件",false);
                var w=c.Assign(1,"开发","变更","新增文件");
                w.Folder=Path.Combine(home,"交付","工作树");Directory.CreateDirectory(Path.GetDirectoryName(w.Folder));
                w.Branch="coco/check";w.Base=run.Git(project,"rev-parse HEAD");
                string dir=PrHarness.Prepare(run,w);
                File.WriteAllText(Path.Combine(dir,"world.txt"),"world\n");
                Directory.CreateDirectory(Path.Combine(dir,"__pycache__"));
                File.WriteAllText(Path.Combine(dir,"__pycache__","foo.pyc"),"ignore");
                w.Evidence=PrHarness.Evidence(run,w);
                Check(!w.Evidence.Contains("pyc"),"build cache included");
                c.SubmitForTest(w,Reply());
                Reject(()=>c.ApplyPatch(w),"unapproved patch");
                c.Decide(w,"approve","通过");
                string patch=Path.Combine(Path.GetDirectoryName(dir),"changes-"+w.Id+".patch");
                byte[] original=File.ReadAllBytes(patch);
                File.AppendAllText(patch,"damaged");
                Reject(()=>c.ApplyPatch(w),"tampered patch");
                File.WriteAllBytes(patch,original);
                c.ApplyPatch(w);
                Check(File.Exists(Path.Combine(project,"world.txt")),"apply to project");
                Reject(()=>c.ApplyPatch(w),"duplicate application");
            }
            Console.WriteLine("PASS: PR isolation, review, integrity and local patch");
        }
        static void CheckMotion(string root){
            foreach(var a in Actor.Load(root).Where(x=>"127ADF".Contains(x.Key))){
                for(int action=0;action<Scene.Actions.Length;action++)for(int flip=0;flip<2;flip++){
                    var masks=new HashSet<long>();
                    for(int t=0;t<Scene.Cycle;t++){
                        var s=new Scene(60,32,a,0,flip==1);s.Draw(action,t);
                        long hash=0;
                        foreach(int pixel in s.Image)if((pixel>>16)*0x010101!=pixel)hash=unchecked(hash*31+pixel);
                        masks.Add(hash);
                    }
                    Check(masks.Count>=2,a.Name+" static: "+action);
                }
            }
        }
    }
}
