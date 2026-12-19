namespace Coco {
    using System;
    using System.IO;
    using System.Linq;

    public static class InboxFlowTests {
        static void Check(bool ok,string note){if(!ok)throw new InvalidOperationException(note);}
        static Board View(Dashboard app,int width=120,int height=30){
            var result=app.Render(width,height,2);
            TerminalTests.Check(result,"inbox "+width+"x"+height);
            return result;
        }
        static bool Has(Board board,string value){return board.Screen.Text.Any(row=>row.Value.Contains(value));}
        static void Tap(Dashboard app,Board view,string text){
            var row=view.Screen.Text.LastOrDefault(line=>line.Value.Contains(text));
            Check(row!=null,"missing inbox control "+text);
            app.Click(view,row.X+1,row.Y);
        }
        static void AnswerLast(Company c,string text){
            c.SubmitForTest(c.Data.Jobs.Last(),new Answer{text=text});
        }
        static void Recipients(Company c){
            c.Discuss(1,2,"group");
            AnswerLast(c,"one");AnswerLast(c,"two");AnswerLast(c,"three");
            using(var app=new Dashboard(c,new TerminalTests.Output())){
                View(app);app.Input("Right");app.Input("C");View(app);
                app.Input("Enter");app.Input("","draft-for-two");app.Input("Esc");
                app.Input("Tab");app.Input("F6");
                Check(!Has(View(app),"draft-for-two"),"F6 used another person's draft");
                app.Input("Esc");app.Input("Enter");
                Check(!Has(View(app),"draft-for-two"),"reply editor copied another person's draft");
                app.Input("","draft-for-one");app.Input("Esc");
                Tap(app,View(app),"two");
                app.Input("Enter");Check(Has(View(app),"draft-for-two"),"filtered employee lost their draft");
                app.Input("Tab");app.Input("F2");
                var sent=c.Data.Posts.Last();
                Check(sent.From==0 && sent.To==1 && sent.Text=="draft-for-one","retarget overwrote another saved draft");
                app.Input("Tab");app.Input("F6");app.Input("F2");
                var task=c.Data.Jobs.Last();
                Check(task.Owner==2 && task.Kind=="调研" && task.Brief=="draft-for-two","wrong task owner or text");
            }
        }
        static void RoundTrip(Company c){
            c.Discuss(1,2,"switch");
            AnswerLast(c,"first");AnswerLast(c,"second");AnswerLast(c,"third");
            using(var app=new Dashboard(c,new TerminalTests.Output())){
                View(app);app.Input("5");View(app);
                app.Input("Enter");app.Input("","only-for-one");app.Input("Esc");
                app.Input("Tab");app.Input("Enter");
                Check(!Has(View(app),"only-for-one"),"new editor leaked another recipient's draft");
                app.Input("Tab");
                Check(Has(View(app),"only-for-one"),"Tab did not open the saved draft");
                app.Input("Tab");
                Check(!Has(View(app),"only-for-one"),"Tab copied a saved draft back into an empty editor");
                app.Input("","only-for-two");app.Input("F2");
                var sent=c.Data.Posts.Last();
                Check(sent.To==2 && sent.Text=="only-for-two","round trip changed the outgoing text");
                app.Input("Tab");app.Input("Enter");
                Check(Has(View(app),"only-for-one"),"round trip consumed the original draft");
            }
        }
        static void NoticeView(Company c){
            int jobs=c.Data.Jobs.Count;
            using(var app=new Dashboard(c,new TerminalTests.Output())){
                View(app);app.Input("6");
                var mail=View(app);
                Check(Has(mail,L.Pick("系统通知","System notice")) && !Has(mail,"F6"),"notice offered as an instruction");
                app.Input("F6");
                Check(Has(View(app),L.Pick("系统通知不能派工","Notices cannot")),"no explanation for notice");
                app.Input("F2");
                Check(c.Data.Jobs.Count==jobs,"notice became a task");
                app.Input("Enter");app.Input("","my own request");app.Input("F6");app.Input("F2");
                var task=c.Data.Jobs.Last();
                Check(task.Owner==1 && task.Kind=="调研" && task.Title=="my own request" && task.Brief=="my own request",
                    "notice leaked into a personal assignment");
            }
        }
        static void Notices(Company c){
            c.Appoint(1,false);
            var work=c.Assign(1,"调研","approval","initial");
            c.SubmitForTest(work,new Answer{decision="done",text="report"});
            c.Decide(work,"approve","review-note");
            var review=c.Data.Posts.Last();
            Check(review.SystemNotice && !review.BossText,"missing approval notice flag");
            NoticeView(c);
            c.Fire(2);
            var handoff=c.Data.Posts.Last();
            Check(handoff.SystemNotice && !handoff.BossText && handoff.Job==0,"missing offboarding flag");
            NoticeView(c);
            using(var app=new Dashboard(c,new TerminalTests.Output())){
                View(app);app.Input("2");View(app);app.Input("Down");app.Input("C");
                app.Input("/");app.Input("","missing-search-fixture");app.Input("Enter");View(app);
                foreach(var key in new[]{"N","F6"}){
                    app.Input(key);
                    Check(Has(View(app),L.Pick("该员工已离职","This employee has left")),"departed filter silently changed recipient");
                }
            }
            // Language and wording cannot identify a notice. A human can type
            // the exact same text, including in a reply on the notice thread.
            c.Send(1,"邮件",handoff.Subject,handoff.Text,handoff.Thread);
            c.Send(1,"邮件",handoff.Subject,handoff.Text);
            review.SystemNotice=handoff.SystemNotice=false;
            c.Save();
        }
        static void Reopened(Company c){
            var notices=c.Data.Posts.Where(m=>m.SystemNotice).ToArray();
            Check(notices.Length==2 && notices.Any(m=>m.Job==0) && notices.Any(m=>m.Job!=0),"legacy notices");
            var handoff=notices.Single(m=>m.Job==0);
            Check(c.Data.Posts.Count(m=>m.BossText && m.Text==handoff.Text)==2,"manual mail incorrectly marked as a notice");
            using(var app=new Dashboard(c,new TerminalTests.Output())){
                View(app);app.Input("6");View(app);app.Input("F6");app.Input("F2");
                var task=c.Data.Jobs.Last();
                Check(task.Kind=="调研" && task.Title==handoff.Subject && task.Brief==handoff.Text,"preserve manually written mail");
            }
        }
        static void History(Company c,string channel,int width,int height){
            int thread=0;
            for(int i=0;i<9;i++){
                c.Send(1,channel,"subject","ask-"+i,thread);
                thread=c.Data.Jobs.Last().Thread;
                AnswerLast(c,"response-"+i);
            }
            using(var app=new Dashboard(c,new TerminalTests.Output())){
                View(app,width,height);app.Input(channel=="聊天"?"5":"6");
                if(width<76)app.Input("Enter");
                Check(Has(View(app,width,height),"response-8") && c.Data.Posts.Last().Read,"open at end");
                app.Input("Home");
                var start=View(app,width,height);
                int row=start.Screen.Text.First(t=>t.Value=="ask-0").Y;
                c.Send(1,channel,"subject","next",thread);
                var pending=View(app,width,height);
                Check(pending.Screen.Text.Any(t=>t.Value=="ask-0" && t.Y==row),"queue shifted history "+width+" expected "+row+" got "+string.Join(",",pending.Screen.Text.Where(t=>t.Value=="ask-0").Select(t=>t.Y)));
                AnswerLast(c,"new-incoming");
                var arrived=c.Data.Posts.Last();
                var waiting=View(app,width,height);
                Check(!arrived.Read && Has(waiting,"End ↓ 1"),"unseen reply marked read");
                Check(waiting.Screen.Text.Any(t=>t.Value=="ask-0" && t.Y==row),"new message shifted history");
                View(app,width+6,height+2);
                Check(!arrived.Read,"resize consumed hidden reply");
                Tap(app,View(app,width,height),"End ↓");
                Check(Has(View(app,width,height),"new-incoming") && arrived.Read,"jump to unread");
                app.Input("Home");View(app,width,height);
                app.Input(channel=="聊天"?"6":"5");View(app,120,30);
                c.Send(1,channel,"subject","again",thread);
                AnswerLast(c,"another-reply");
                app.Input(channel=="聊天"?"5":"6");
                Check(Has(View(app,width,height),"ask-0") && !c.Data.Posts.Last().Read,"swapping inboxes lost the history anchor");
                app.Input("End");
                Check(Has(View(app,width,height),"another-reply") && c.Data.Posts.Last().Read,"keyboard jump to end");
            }
        }
        static void Retry(Company c){
            c.Send(2,"聊天","","request-a");
            var failed=c.Data.Jobs.Last();
            failed.State="失败";failed.Error="retry-fixture";
            c.Send(2,"聊天","","request-b",failed.Thread);
            using(var app=new Dashboard(c,new TerminalTests.Output())){
                View(app);app.Input("5");var view=View(app);
                Check(Has(view,"retry-fixture"),"queued reply obscured failure");
                Tap(app,view,L.Pick("R 重试","R Retry"));
                Check(failed.State=="排队" && failed.Error=="","retry chose the wrong turn");
            }
        }
        public static void Run(string root,string temp){
            var home=ResponseTests.Seat(temp,"inbox-flow");
            string seat=Directory.CreateDirectory(Path.Combine(home,"employees","2")).FullName;
            File.WriteAllText(Path.Combine(seat,"profile.txt"),"1.1");
            using(var c=new Company(root,home)){
                c.Data.Paused=true;c.Data.VoiceMode=0;
                c.Project(Directory.CreateDirectory(Path.Combine(temp,"inbox-work")).FullName,"",false,"",false);
                Recipients(c);
                RoundTrip(c);
                History(c,"聊天",120,30);
                History(c,"邮件",48,18);
                Retry(c);
                Notices(c);
            }
            using(var c=new Company(root,home))Reopened(c);
            Console.WriteLine("PASS: recipient drafts, anchored chat and mail, unread jumps, retry visibility and notice isolation");
        }
    }
}
