namespace Coco {
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Threading;

    public static class ResponseTests {
        static void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);}
        internal static string Seat(string temp,string name){
            string home=Path.Combine(temp,name);
            string seat=Directory.CreateDirectory(Path.Combine(home,"employees","1")).FullName;
            File.WriteAllText(Path.Combine(seat,"profile.txt"),"2.1");
            return home;
        }
        internal static void Until(Func<bool> ready,string name){
            var timer=Stopwatch.StartNew();
            while(!ready()){
                if(timer.ElapsedMilliseconds>5000)throw new TimeoutException(name);
                Thread.Sleep(8);
            }
        }
        static void ParallelReplies(string root,string temp){
            string home=Seat(temp,"conversations");
            string project=Directory.CreateDirectory(Path.Combine(temp,"source-files")).FullName;
            using(var blocked=new ManualResetEventSlim())
            using(var release=new ManualResetEventSlim())
            using(var c=new Company(root,home,null,(run,p,folder,prompt)=>{
                Check(Path.GetFullPath(folder)==Path.Combine(home,"quiet"),"conversation exposed project directory");
                if(prompt.Contains("profile-fixture")){
                    blocked.Set();
                    Check(release.Wait(9000),"stalled profile");
                    return "{\"text\":\"draft\",\"members\":[{\"id\":1,\"lead\":0,\"name\":\"Leo\",\"unit\":\"IT\",\"title\":\"QA\",\"trait\":\"Quiet\",\"duties\":\"Test\"}]}";
                }
                Check(prompt.Contains("【本机当前时间】") && prompt.Contains("不调用工具") && prompt.Contains("F6"),"chat clock and isolation");
                if(prompt.Contains("follow-up-fixture")){
                    Check(prompt.Contains("first-reply"),"second reply lacks previous response");
                    return "{\"text\":\"second-reply\"}";
                }
                Check(prompt.Contains("start-fixture"),"incorrect conversation context");
                return "{\"text\":\"first-reply\"}";
            })){
                try{
                    c.Project(project,"rules",false,"",false);
                    var profile=c.Assign(1,"人设","profile","profile-fixture");
                    c.Tick();
                    Check(blocked.Wait(3000),"profile not started");
                    c.Send(1,"聊天","","start-fixture");
                    var first=c.Data.Jobs.Last();
                    c.Send(1,"聊天","","follow-up-fixture",first.Thread);
                    var second=c.Data.Jobs.Last();
                    Check(!c.Prompt(first,c.Live(1)).Contains("follow-up-fixture"),"future message leaked");
                    c.Tick();
                    Check(c.ActiveFor(1)==first && c.Current==profile && second.State=="排队","direct lane or queue ordering");
                    var inbox=new Inbox("聊天");inbox.Update(c);
                    Check(inbox.Active.Pending==first && inbox.Active.Waiting==1,"active reply not visible");
                    Until(()=>{c.Tick(false);return !c.Running(first);},"finish while editing");
                    Check(first.State=="完成" && second.State=="排队","dispatch blocked in modal");
                    Until(()=>{c.Tick();return !c.Running(second) && second.State!="排队";},"second reply");
                    Check(second.State=="完成" && c.Running(profile),"direct reply blocked by profile");
                    Check(c.Data.Posts.Where(m=>m.From==1).Select(m=>m.Text).SequenceEqual(new[]{"first-reply","second-reply"}),"duplicate or reordered messages");
                    c.Abort(first);Check(c.Running(profile),"stale stop confirmation stopped another job");
                    release.Set();
                    Until(()=>{c.Tick();return !c.Busy;},"finish profile");
                    Check(profile.State=="待老板","profile review lost");
                }finally{release.Set();}
            }
        }
        static void Recovery(string root,string temp){
            string home=Seat(temp,"recovery");
            int work,chat,mail,stopped,answered;
            using(var c=new Company(root,home)){
                c.Project(Directory.CreateDirectory(Path.Combine(temp,"recovery-files")).FullName,"",false,"",false);
                work=c.Assign(1,"开发","write","protected write").Id;
                c.Send(1,"聊天","","recover chat");chat=c.Data.Jobs.Last().Id;
                c.Send(1,"邮件","mail","recover mail");mail=c.Data.Jobs.Last().Id;
                c.Send(1,"聊天","","stop");stopped=c.Data.Jobs.Last().Id;
                c.Send(1,"聊天","","already answered");answered=c.Data.Jobs.Last().Id;
                c.SubmitForTest(c.Job(answered),new Answer{text="response"});
                foreach(var job in c.Data.Jobs)job.State=job.Id==stopped?"中断":"执行中";
                c.Save();
            }
            using(var c=new Company(root,home)){
                Check(c.Job(chat).State=="排队" && c.Job(mail).State=="排队" && c.Job(chat).Revisions==1,"unanswered chat and mail should resume");
                foreach(int id in new[]{work,stopped,answered})Check(c.Job(id).State=="中断","unsafe automatic replay");
                c.Job(chat).State="执行中";c.Save();
            }
            using(var c=new Company(root,home)){
                Check(c.Job(chat).State=="中断","repeat recovery loop");
                c.Retry(c.Job(chat));Check(c.Job(chat).State=="排队","manual retry");
            }
        }
        public static void Run(string root,string temp){
            ParallelReplies(root,temp);Recovery(root,temp);
            Console.WriteLine("PASS: isolated clock context, parallel dispatch, reply order, modal completion, safe stop and recovery");
        }
    }
}
