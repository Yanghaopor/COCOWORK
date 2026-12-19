namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Text;

    public static class ProjectBriefTests {
        static void Check(bool ok,string label){
            if(!ok)throw new InvalidOperationException("Project brief · "+label);
        }
        static string Put(string root,string relative,string content=""){
            string file=Path.Combine(root,relative);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file,content,new UTF8Encoding(false));
            return file;
        }

        static void Snapshot(string temp){
            string root=Directory.CreateDirectory(Path.Combine(temp,"项目 [α] & 中文")).FullName;
            var empty=ProjectBrief.Inspect(root);
            Check(empty.Summary==L.Pick("空项目","Empty project") && !empty.Partial,"empty folder");
            Check(ProjectBrief.Inspect("").Checks.Length==0 && ProjectBrief.Inspect(null).Entries.Length==0,"no folder");
            Check(ProjectBrief.Inspect(Path.Combine(root,"missing")).Partial,"missing folder");
            Check(ProjectBrief.Inspect("relative").Partial && ProjectBrief.Inspect(@"\\?\"+root).Partial,"unsafe paths");
            Put(root,"package.json","{\"scripts\":{\"test\":\"test-body\",\"build\":\"build-body\",\"publish\":\"do-not-emit\"}}");
            Put(root,"pnpm-lock.yaml");
            Put(root,"src/main.ts","sensitive source content");
            Put(root,"tests/中文.test.ts");
            string doc=Put(root,"docs/使用指南.md","no doc contents");
            foreach(string file in new[]{"node_modules/lib/main.go","out/tests/internal.py","dist/index.js",
                ".coco/project.json",".env","docs/credentials.md","secret/tests/private.cs","private-key.py",
                "target/release/main.rs","tests/token_test.py","vendor/package.json","生成物/私钥.csproj"})
                Put(root,file,"never include");
            using(File.Open(doc,FileMode.Open,FileAccess.Read,FileShare.None)){
                var brief=ProjectBrief.Inspect(root);
                Check(!brief.Partial && brief.Types.Contains("TypeScript") && brief.Types.Contains("Node.js"),"node project");
                Check(brief.Docs.SequenceEqual(new[]{"docs/使用指南.md"}) && brief.Tests.SequenceEqual(new[]{"tests/中文.test.ts"}),"safe doc and test names");
                Check(brief.Entries.SequenceEqual(new[]{"src/main.ts"}),"only real entry points");
                Check(brief.Checks.SequenceEqual(new[]{"pnpm run test","pnpm run build"}),"known script names only");
                var text=string.Join("\n",brief.Lines());
                Check(!new[]{root,"-body","no doc contents","sensitive","do-not-emit","never include","私钥"}.Any(text.Contains),"no private data");
            }
            Put(root,"scripts/demo-entry.mjs");
            Put(root,"package.json","{\"main\":\"./scripts/demo-entry.mjs\",\"module\":\"../outside.js\",\"packageManager\":\"yarn@4\",\"scripts\":{\"lint\":\"lint-body\",\"test\":\"echo no test specified\"}}");
            var changed=ProjectBrief.Inspect(root);
            Check(changed.Checks.SequenceEqual(new[]{"yarn run lint"}),"refresh and ignore placeholders");
            Check(changed.Entries.Contains("scripts/demo-entry.mjs") && changed.Entries.Length==2,"manifest entry restricted to observed local files");
            foreach(string bad in new[]{"{","[]","{\"scripts\":12}",new string('x',33000)}){
                Put(root,"package.json",bad);
                var invalid=ProjectBrief.Inspect(root);
                Check(invalid.Partial && invalid.Checks.Length==0 && invalid.Entries.Length==1,"unreadable package metadata");
            }
        }

        static void Engines(string temp){
            string game=Path.Combine(temp,"工作台游戏");
            Put(game,"ProjectSettings/ProjectVersion.txt");
            Put(game,"Assets/Scenes/主场景.unity");
            Put(game,"Assets/Tests/LeapTests.cs");
            Put(game,"Library/Cache/ignored.csproj");
            Put(game,"Assembly-CSharp.csproj");
            var unity=ProjectBrief.Inspect(game);
            Check(unity.Types.Contains("Unity") && unity.Entries.Contains("Assets/Scenes/主场景.unity") &&
                unity.Tests.Contains("Assets/Tests/LeapTests.cs") && unity.Checks.Length==0,"Unity project files");
            string multi=Path.Combine(temp,"mixed");
            Put(multi,"server/go.mod");Put(multi,"server/main.go");
            Put(multi,"engine/Cargo.toml");Put(multi,"engine/src/main.rs");
            Put(multi,"tools/pyproject.toml");Put(multi,"tools/tests/test_hello.py");
            var stacks=ProjectBrief.Inspect(multi);
            Check(new[]{"Go","Python","Rust"}.All(stacks.Types.Contains),"mixed types");
            Check(stacks.Checks.Contains("server/ · go test ./...") && stacks.Checks.Contains("engine/ · cargo check") &&
                stacks.Checks.Contains("tools/ · python -m pytest"),"nested checks");
            string net=Path.Combine(temp,"managed");
            Put(net,"TestApp.sln");Put(net,"app/Program.cs");Put(net,"app/TestApp.csproj");
            Put(net,"test/TestApp.Tests.csproj");Put(net,"test/CheckTests.cs");
            var dotnet=ProjectBrief.Inspect(net);
            Check(dotnet.Types.Contains(".NET") && dotnet.Entries.Contains("app/Program.cs") &&
                dotnet.Checks.Contains("test/ · dotnet test") && dotnet.Tests.Length==2,"managed project");
            string priority=Path.Combine(temp,"many folders");
            for(int i=0;i<30;i++)Put(priority,"art"+i+"/level.txt");
            Put(priority,"src/main.cpp");Put(priority,"tests/example_test.cpp");
            var first=ProjectBrief.Inspect(priority);
            Check(first.Partial && first.Entries.Contains("src/main.cpp") && first.Tests.Contains("tests/example_test.cpp"),"prioritize source folders");
            string huge=Path.Combine(temp,"large");
            for(int i=0;i<200;i++)Put(huge,"test_"+i+".py");
            var limit=ProjectBrief.Inspect(huge);
            Check(limit.Partial && limit.Tests.Length==5 && string.Join("\n",limit.Lines()).Length<1600,"bounded large folder");
        }

        static void Context(string root,string temp){
            string home=Path.Combine(temp,"brief-ledger");
            string project=Path.Combine(temp,"brief-work");
            Put(project,"src/index.js");
            Put(project,"package.json","{\"scripts\":{\"test\":\"internal-payload\"}}");
            Put(home,"employees/1/profile.txt","2.1");
            Put(home,"employees/2/profile.txt","1.2");
            using(var c=new Company(root,home)){
                c.Project(project,"shared-guidance",false,"",false);
                c.Support(1,3);
                var p=c.Live(1);
                string gesture=Scene.Actions[Scene.CareStart+3];
                c.Send(1,"聊天","","unrelated-chat");
                var chat=c.Data.Jobs.Last();
                string personal=c.Prompt(chat,p);
                Check(personal.Contains(gesture) && personal.Contains(p.LastCare) && !personal.Contains("src/index.js"),"private care context");
                string last=p.LastCare;
                p.LastCare=DateTime.Now.AddDays(-3).ToString("yyyy-MM-dd HH:mm:ss");
                Check(!c.Prompt(chat,p).Contains(gesture),"expired gesture");
                p.LastCare=last;p.LastGesture=999;
                Check(!c.Prompt(chat,p).Contains(gesture),"unknown gesture");
                p.LastGesture=3;
                c.Send(1,"邮件","mail-subject","unrelated-mail");
                var mail=c.Data.Jobs.Last();
                c.Discuss(1,2,"unrelated-peer");
                var peers=c.Data.Jobs.Last();
                var profile=c.Assign(1,"人设","identity","identity-only");
                foreach(var job in new[]{mail,peers,profile}){
                    string quiet=c.Prompt(job,p);
                    Check(!quiet.Contains("unrelated-chat") && !quiet.Contains(gesture) && !quiet.Contains("src/index.js"),"quiet channel isolation");
                }
                var plan=c.Assign(1,"拆单","planned","original-goal");
                var design=c.Assign(2,"调研","design","design-brief");
                var build=c.Assign(2,"开发","build","build-brief");
                var verify=c.Assign(1,"验证","verify","verify-brief");
                var next=c.Assign(2,"开发","continue","downstream-brief");
                foreach(var child in new[]{design,build,verify,next})child.Parent=plan.Id;
                design.Result="interface-record";design.State="完成";
                build.After=design.Id;build.Result="change-record"+new string('x',5000)+"open-risk";
                build.RunEvidence="working-tree-record";build.Feedback="approval-notes";build.State="完成";
                verify.After=build.Id;next.After=verify.Id;
                verify.Result="previous-submission";verify.Feedback="revision-guidance";
                verify.RunEvidence=new string('x',3500)+"latest-run-signal";
                string prompt=c.Prompt(verify,p);
                Check(new[]{"src/index.js","npm run test","shared-guidance","original-goal","interface-record",
                    "change-record","open-risk","approval-notes","working-tree-record","verify-brief",
                    "previous-submission","revision-guidance","latest-run-signal","downstream-brief"}.All(prompt.Contains),"handoff chain");
                Check(!new[]{"internal-payload","unrelated-chat","unrelated-mail","unrelated-peer",gesture}.Any(prompt.Contains),"work channel isolation");
                verify.Reviewer=2;verify.Log=new string('y',5000)+"last-review";
                string review=c.Prompt(verify,c.Live(2));
                Check(review.Contains("latest-run-signal") && review.Contains("last-review"),"latest evidence at approval");
                Check(review.Contains(L.Pick("【派工顺序】","[Dispatch order]")) && review.Contains(L.Pick("用 up","use up")) &&
                    review.Contains(c.NextStepLabel(next)),"reviewer was asked to wait on a blocked step");
                build.Project=Path.Combine(temp,"other-project");
                Check(!c.Prompt(verify,p).Contains("change-record"),"cross-project boundary");
                verify.After=int.MaxValue;
                Check(!c.Prompt(verify,p).Contains("change-record"),"unavailable record");
                verify.Folder=Path.Combine(temp,"branch");
                Put(verify.Folder,"project.godot");
                string branch=c.Prompt(verify,p);
                Check(branch.Contains("project.godot") && !branch.Contains("src/index.js"),"isolated working tree");
            }
        }

        static void RetryIsolation(string root,string temp){
            string home=Path.Combine(temp,"reply-context");
            Put(home,"employees/1/profile.txt","2.1");
            using(var c=new Company(root,home)){
                c.Send(1,"聊天","","earlier-question");
                var earlier=c.Data.Jobs.Last();
                c.Send(1,"聊天","","retry-question",earlier.Thread);
                var retry=c.Data.Jobs.Last();
                // The response to the earlier message lands after the next job was queued.
                c.SubmitForTest(earlier,new Answer{text="earlier-answer",memory="earlier-note"});
                retry.State="失败";
                c.Send(1,"聊天","","later-question",earlier.Thread);
                var later=c.Data.Jobs.Last();
                c.SubmitForTest(later,new Answer{text="later-answer",memory="later-private-note"});
                c.Send(1,"聊天","","another-dialogue");
                var other=c.Data.Jobs.Last();
                Check(!c.Prompt(other,c.Live(1)).Contains("earlier-note"),"private notes leaked to another conversation");
                c.SubmitForTest(other,new Answer{text="another-response",memory="another-private-note"});
                c.Retry(retry);
                string prompt=c.Prompt(retry,c.Live(1));
                Check(new[]{"earlier-question","earlier-answer","retry-question"}.All(prompt.Contains),"queued context retained on retry");
                Check(prompt.Contains("earlier-note") && !c.Report(earlier).Contains("earlier-note"),"same-thread private notes");
                Check(!new[]{"later-question","later-answer","another-dialogue","another-response","later-private-note","another-private-note"}.Any(prompt.Contains),
                    "retry exposed a later message or response");
            }
        }

        static void Collaboration(string root,string temp){
            string home=Path.Combine(temp,"work-discussion");
            string project=Directory.CreateDirectory(Path.Combine(temp,"direct handoff")).FullName;
            for(int i=1;i<=3;i++)Put(home,"employees/"+i+"/profile.txt",i+"."+i);
            int id;
            using(var c=new Company(root,home,null,(run,p,dir,prompt)=>{
                Check(p.Id==2 && prompt.Contains("request-data"),"collaborator prompt");
                return Company.Json().Serialize(new Answer{text="specific-reply",memory="collaborator-note"});
            })){
                c.Project(project,"work-rule",false,"",false);
                c.Appoint(3,false);
                var w=c.Assign(1,"调研","request","read the project");
                id=w.Id;
                var next=c.Assign(2,"验证","TEAM-CHECK","verify original task");
                next.After=w.Id;
                c.SubmitForTest(w,new Answer{decision="done",text="delivery",to=2,mail="request-data",subject="verify inputs"});
                var reply=c.Collaborators(w).Single();
                Check(reply.Peer==1 && reply.Owner==2 && reply.Kind=="邮件","wrong collaborator");
                string consult=c.Prompt(reply,c.Live(2));
                Check(consult.Contains("TEAM-CHECK") && consult.Contains(L.Pick("不要重复申请","Do not request it again")) &&
                    !consult.Contains(L.Pick("建议老板按 F6","suggest F6")),"peer asked to dispatch a queued check");
                c.Tick();
                Check(c.Running(reply) && !c.Running(w),"review jumped past coworker reply");
                var timer=System.Diagnostics.Stopwatch.StartNew();
                while(c.Busy && timer.ElapsedMilliseconds<5000){c.Tick(false);System.Threading.Thread.Sleep(1);}
                Check(reply.State=="完成" && w.State=="待上级" && c.Data.Jobs.Count==3,"fresh response missing or duplicate");
                string review=c.Prompt(w,c.Live(3));
                Check(review.Contains("request-data") && review.Contains("specific-reply") && !review.Contains("collaborator-note"),"work response visible with private data");
                c.SubmitForTest(w,new Answer{decision="revise",text="recheck"});
                Check(c.Prompt(w,c.Live(1)).Contains("specific-reply"),"missed revision feedback");
                var other=c.Assign(2,"验证","different","different scope");
                Check(!c.Prompt(other,c.Live(2)).Contains("collaborator-note") && !c.Prompt(other,c.Live(2)).Contains("specific-reply"),
                    "private social notes or task response reached another job");
                c.Reassign(w,2,"handover");
                Check(c.Collaborators(w).Length==0,"disclosed earlier owner's conversation");
                c.Reassign(w,1,"resume");
            }
            using(var c=new Company(root,home)){
                var work=c.Job(id);
                Check(c.Report(work).Contains("specific-reply") && !c.Report(work).Contains("collaborator-note"),"work conversation after restart");
                var reply=c.Collaborators(work).Single();
                reply.Project=Path.Combine(project,"different");
                Check(!c.Prompt(work,c.Live(1)).Contains("specific-reply"),"feedback crossed projects");
            }
        }

        public static void Run(string root,string temp){
            Snapshot(temp);
            Engines(temp);
            Context(root,temp);
            RetryIsolation(root,temp);
            Collaboration(root,temp);
            Console.WriteLine("PASS: project inspection, workflow handoffs, scoped notes and employee feedback");
        }
    }
}
