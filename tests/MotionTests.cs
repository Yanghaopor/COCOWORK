namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    public static class MotionTests {
        static void Assert(bool ok,string problem){
            if(!ok)throw new InvalidOperationException("Motion: "+problem);
        }
        static string Labels(Board b){return string.Join(" ",b.Screen.Text.Select(l=>l.Value));}
        static Board View(Dashboard app,int t,int w=120,int h=36){
            var b=app.Render(w,h,t);TerminalTests.Check(b,"motion "+w+"x"+h+" t="+t);return b;
        }
        static void Tap(Board b,string key){
            var hit=b.Screen.Text.First(l=>l.Value.Trim()==key);
            b.Click(hit.X+1,hit.Y);
        }
        static long Sample(int[,] pixels,int skipRow=-1){
            long sum=0;
            for(int y=0;y<pixels.GetLength(0);y++){
                if(y==skipRow)continue;
                for(int x=0;x<pixels.GetLength(1);x++)sum=unchecked(sum*31+pixels[y,x]);
            }
            return sum;
        }
        static void Choreography(string root){
            var people=Actor.Load(root);
            Assert(people.Count==16 && Scene.Actions.Length==78 && Scene.Cycle==72,"catalog size");
            Assert(Scene.Actions.Distinct().Count()==Scene.Actions.Length,"duplicate name");
            int min=Scene.Cycle;
            int[][] sizes={new[]{34,20},new[]{60,32},new[]{78,40}};
            foreach(var size in sizes)for(int n=0;n<people.Count;n++)for(int side=0;side<2;side++){
                var tracks=new HashSet<long>();
                int w=size[0],h=size[1];
                for(int a=0;a<Scene.Actions.Length;a++){
                    var frames=new HashSet<long>();var full=new HashSet<long>();
                    long signature=0;
                    var seat=new Scene(w,h,people[n],n,side==1);
                    for(int t=0;t<Scene.Cycle;t++){
                        // Freeze ambient scenery and exclude the backlit keyboard row.
                        seat.Draw(a,t,-1,0,0);
                        long sample=Sample(seat.Image,h-8);
                        frames.Add(sample);full.Add(Sample(seat.Image));
                        signature=unchecked(signature*59+sample);
                    }
                    min=Math.Min(min,frames.Count);
                    string key=people[n].Name+" / "+Scene.Actions[a]+" / "+side+" / "+w+"x"+h;
                    Assert(full.Count==Scene.Cycle,key+" repeated frame with frozen scenery");
                    Assert(frames.Count>50,key+" has only "+frames.Count+" distinct frames");
                    Assert(tracks.Add(signature),"duplicated track "+key);
                }
            }
            Console.WriteLine("PASS: 16 prototypes x 78 tracks x 72 distinct frames x 3 sizes x both directions. Minimum distinct frames excluding keyboard: "+min);
        }

        static void Catalog(string root,string temp){
            var cast=Actor.Load(root);
            var index=new MotionPicker(0,new HashSet<int>());
            var all=new HashSet<int>();
            for(int group=1;group<=7;group++){
                index.Key(group.ToString());
                do{
                    Assert(all.Add(index.Current),"repeated catalog item");
                    index.Key("Down");
                }while(!all.Contains(index.Current));
            }
            Assert(all.Count==Scene.Actions.Length,"unreachable action");
            var office=new Office(root,Path.Combine(temp,"no-roster"),"all");
            office.Tick(12);office.Tick(14);
            var first=office.Render(116,40);
            office.Tick(14);
            Assert(Sample(first.Pixels)==Sample(office.Render(116,40).Pixels),"redraw advanced the clock");
            var reel=new Office(root,Path.Combine(temp,"no-roster"),"all");
            reel.Key("T");reel.Tick(0);
            var labels=new HashSet<string>();
            for(int page=0;page<21;page++){
                reel.Tick(page*Scene.Cycle);
                var view=reel.Render(120,36);
                labels.UnionWith(view.Text.Select(l=>l.Value));
            }
            Assert(reel.ReelLength==21 && Scene.Actions.All(labels.Contains),"reel coverage");
            office.Key("F");office.Key("6");office.Key("End");office.Key("Enter");
            Assert(office.Render(116,40).Text.Any(l=>l.Value==Scene.Actions[Scene.LinkStart-1]),"pin chosen move");
            office.Key("Space");var still=Sample(office.Render(116,40).Pixels);
            office.Tick(500);
            Assert(still==Sample(office.Render(116,40).Pixels),"pause");
            office.Key(".");Assert(still!=Sample(office.Render(116,40).Pixels),"single step");
            foreach(int w in new[]{38,54,64,70,79,80,98,100,101,112,132,190,226})
                foreach(int h in new[]{14,15,16,19,20,24,37,60}){
                    var moves=new MotionPicker(Scene.LinkStart,new HashSet<int>(),true);
                    var b=moves.Draw(w,h,0,cast[0],"Employee with a long name",cast[1],"青萝",k=>{},null);
                    TerminalTests.Check(b,"duo preview");
                    long a=Sample(b.Screen.Pixels);
                    var next=moves.Draw(w,h,0,cast[0],"A",cast[2],"B",k=>{},null);
                    Assert(a!=Sample(next.Screen.Pixels),"second actor missing "+w+"x"+h);
                }
        }
        static void Team(Company c){
            for(int i=0;i<4;i++)c.Edit(new Employee{
                Name="Partner"+i,Avatar="127F"[i].ToString(),Title=i==2?"QA":"Developer",Trait="Inventive",Duties="Build and test"});
            c.Data.VoiceMode=0;c.Data.Social=true;
            c.Save();
        }
        static void Interactions(string root,string temp){
            string home=Path.Combine(temp,"moves-"+(L.English?"en":"zh"));
            using(var c=new Company(root,home)){
                Team(c);
                using(var app=new Dashboard(c,new TerminalTests.Output())){
                    c.Live(1).Mood="生气";c.Live(1).Stress=4;
                    Tap(View(app,0),"I");var menu=View(app,1);
                    Assert(Labels(menu).Contains(Scene.Actions[Scene.CareStart]),"care button");
                    Tap(menu,"S");app.Input("Enter");
                    Assert(c.Live(1).Stress==3 && c.Live(1).CareCount==1 && c.Live(1).Mood=="不爽","local support");
                    Assert(c.Data.Jobs.Count==0 && c.Data.Posts.Count==0,"gesture consumed a model turn");
                    app.Input("V");app.Input("F");app.Input("8");
                    Assert(Labels(View(app,2)).Contains(Scene.Actions[Scene.CareStart]),"shared gallery stars");
                    app.Input("Esc");app.Input("Q");
                    app.Input("K");app.Input("Tab");View(app,10,80,24);app.Input("Enter");
                    foreach(int w in new[]{38,70,80,110,128}){
                        var pair=View(app,31,w,w<70?14:24);
                        Assert(Labels(pair).Contains("Partner2") && !Labels(pair).Contains("Partner1"),"cross-page pair "+w);
                    }
                    Assert(c.Data.Jobs.Count==0 && c.Data.Posts.Count==0,"paper toss created posts");
                    var normal=View(app,90,80,24);
                    Assert(Labels(normal).Contains("Partner1") && !Labels(normal).Contains("Partner2"),"page restored");
                    app.Input("Right");app.Input("K");app.Input("Enter");
                    var swapped=View(app,90,80,24);
                    Assert(Labels(swapped).Contains("Partner2") && Labels(swapped).Contains("Partner1"),"temporary seat");
                    app.Click(swapped,10,9);app.Input("1");
                    Assert(Labels(View(app,90,80,24)).Contains("Partner2"),"returned to an invisible employee");
                    app.Input("Left");app.Input("Left");
                    app.Input("K");app.Input("Tab");
                    Tap(View(app,90,54,20),L.Pick("更多","More"));
                    Tap(View(app,91,54,20),"M");
                    Assert(Labels(View(app,91)).Contains("Partner2"),"mail addressee");
                    app.Input("Esc");app.Input("1");
                    Assert(c.Data.Jobs.Count==0 && c.Data.Posts.Count==0,"opening a draft sent it");
                    foreach(string channel in new[]{"聊天","邮件"}){
                        c.Discuss(1,2,"desk-test\r\nlet us talk",channel);
                        var w=c.Data.Jobs.Last();
                        Assert(w.Brief.Contains("\n") && !w.Title.Contains("\n"),"multi-line topic");
                        c.SubmitForTest(w,new Answer{text="desk "+channel});
                        int t=channel=="聊天"?100:200;
                        View(app,t);
                        var frame=View(app,t+22);
                        int kind=channel=="聊天"?Flight.Message:Flight.Mail;
                        Assert(Labels(frame).Contains(Scene.Actions[Scene.LinkStart+kind]),"wrong delivery art");
                        app.Input("O");
                        Assert(Labels(View(app,t+23)).Contains("desk "+channel),"open delivered conversation");
                        app.Input("1");
                    }
                    app.Input("K");app.Input("End");app.Input("Tab");app.Input("C");
                    app.Input("F2");
                    var invitation=c.Data.Jobs.Last();
                    Assert(invitation.Kind=="聊天" && invitation.Owner==1 && invitation.Peer==3 &&
                        invitation.Brief.Contains(L.Pick("纸飞机","paper plane")),"conversation from a move");
                }
            }
            using(var c=new Company(root,home)){
                Assert(c.Data.SavedMoves.SequenceEqual(new[]{Scene.CareStart}) && c.Live(1).CareCount==1,"saved gestures");
                var posts=c.Data.Posts.Count;
                using(var app=new Dashboard(c,new TerminalTests.Output())){
                    Assert(!Labels(View(app,1)).Contains(L.Pick("O 打开","O to open")) && c.Data.Posts.Count==posts,"replayed old inbox");
                }
            }
        }

        static void Brief(string root,string temp){
            string home=Path.Combine(temp,"brief-ui-"+(L.English?"en":"zh"));
            string dir=Directory.CreateDirectory(Path.Combine(temp,"my project "+(L.English?"en":"zh"))).FullName;
            File.WriteAllText(Path.Combine(dir,"main.py"),"# fixture");
            using(var c=new Company(root,home)){
                Team(c);
                c.Project(dir,"BRIEF-SPEC",false,"",false);
                using(var app=new Dashboard(c,new TerminalTests.Output())){
                    View(app,0);app.Input("D");
                    foreach(int w in new[]{38,54,75,90,126})foreach(int h in new[]{14,20,35}){
                        View(app,1,w,h);app.Input("Tab");View(app,1,w,h);app.Input("Tab");
                    }
                    Assert(Labels(View(app,2)).Contains("main.py"),"project inventory");
                    app.Input("R");string assessment=Labels(View(app,3));
                    Assert(assessment.Contains(L.T("调研")) && (!L.English || !assessment.Contains("调研")),"localized assessment");
                    app.Input("Esc");
                    Assert(c.Data.Jobs.Count==0,"draft ran without submit");
                    app.Input("T");string testing=Labels(View(app,4));
                    Assert(testing.Contains(L.T("验证")) && (!L.English || !testing.Contains("验证")),"localized verification");
                    app.Input("F2");
                    Assert(c.Data.Jobs.Single().Kind=="验证","wrong check permission");
                    c.Cancel(c.Data.Jobs.Single());
                    var dev=c.Assign(1,"开发","DELIVERY-A","Write a function");
                    c.SubmitForTest(dev,new Answer{decision="done",text="delivered"});
                    c.Decide(dev,"approve","ok");
                    app.Input("1");app.Input("D");View(app,5);app.Input("Enter");View(app,6);
                    app.Input("T");View(app,7);app.Input("F2");
                    var test=c.Data.Jobs.Last();
                    Assert(test.Kind=="验证" && test.After==dev.Id && test.Owner==3,"verification handoff");
                    View(app,8);app.Input("O");
                    Assert(Labels(View(app,9)).Contains("Write a function"),"upstream jump");
                    app.Input("]");
                    Assert(Labels(View(app,10)).Contains("#"+test.Id+"  "+test.Title),"downstream jump");
                    app.Input("O");View(app,11);app.Input("T");
                    Assert(Labels(View(app,12)).Contains("#"+test.Id+"  "+test.Title) && c.Data.Jobs.Count==3,
                        "opened duplicate verification instead of existing check");
                    for(int i=0;i<6;i++){app.Input("F");View(app,13+i,78,16);}
                }
            }
        }
        public static void Run(string root,string temp){
            if(!L.English)Choreography(root);
            Catalog(root,temp);Interactions(root,temp);Brief(root,temp);
            Console.WriteLine("PASS: motion picker, pair delivery, gestures, cross-page seats and project checks ("+(L.English?"en":"zh")+")");
        }
    }
}
