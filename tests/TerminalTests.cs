namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Collections.Generic;

    public static class TerminalTests {
        internal sealed class Output : IAudio {
            public byte[] Bytes;
            public int Starts,Stops;
            public void Start(byte[] wav){Bytes=wav;Starts++;}
            public void Stop(){Bytes=null;Stops++;}
        }
        static void Expect(bool ok,string name){if(!ok)throw new InvalidOperationException(name);}
        static string Text(Board view){return string.Join("\n",view.Screen.Text.Select(l=>l.Value));}
        internal static void Check(Board board,string state){
            var s=board.Screen;
            foreach(var group in s.Text.GroupBy(l=>l.Y)){
                int x=0;
                foreach(var item in group.OrderBy(l=>l.X)){
                    Expect(item.X>=x,state+" text overlap at "+group.Key+" / "+item.Value);
                    Expect(!item.Value.Any(char.IsControl),"control sequence from text");
                    x=item.X+Screen.Length(item.Value);
                    Expect(x<=s.Width,"label overflow");
                }
            }
            if(board.CursorX>=0)Expect(board.CursorX<s.Width && board.CursorY>=0 && board.CursorY<s.Height,"cursor clipped");
            var painter=new Painter();
            string rendered=painter.Diff(s);
            Expect(rendered.Contains("\x1b[48;2;") && painter.Diff(s)=="","ANSI incremental paint");
        }
        static void Enter(Dashboard ui,string text){
            ui.Input("Enter");ui.Input("Ctrl+A");ui.Input("",text);ui.Input("F2");
        }
        internal static void WaitForAudio(Dashboard app,Output output){
            for(int i=0;i<200 && output.Bytes==null;i++){app.Tick();Thread.Sleep(12);}
        }
        static void Seat(string dir,int id){
            var home=Directory.CreateDirectory(Path.Combine(dir,"employees",id.ToString()));
            File.WriteAllText(Path.Combine(home.FullName,"profile.txt"),id+".1");
        }
        static void Layouts(Company c){
            foreach(int w in new[]{38,50,73,74,75,76,79,81,82,84,85,98,109,110,113,120,158,210})
            foreach(int h in new[]{14,18,22,24,25,30,36,43,70}){
                using(var app=new Dashboard(c,new Output())){
                    string size=w+"x"+h+" / ";
                    foreach(string k in new[]{"1","2","3","4","5","6","7"}){
                        app.Input(k);Check(app.Render(w,h,32),size+k);
                        if(k!="1" && k!="7" && w<76){
                            app.Input("Tab");Check(app.Render(w,h,33),size+k+" detail");
                        }
                    }
                    app.Input("Enter");Check(app.Render(w,h,35),size+"editor");
                    app.Input("Esc");app.Input("Esc");app.Input("2");app.Input("X");Check(app.Render(w,h,2),size+"confirmation");
                    app.Input("Esc");app.Input("5");app.Render(w,h,2);
                    if(w<76)app.Input("Enter");
                    app.Input("Enter");app.Input("","测试输入\n第二行");Check(app.Render(w,h,4),size+"composer");
                    app.Input("Esc");app.Input("9");
                    var story=app.Render(w,h,5);Check(story,size+"tavern");
                    Expect(Text(story).Contains("雨灯酒馆") && Text(story).Contains("停运"),size+"story visible");
                    app.Input("Enter");app.Input("","接过钥匙。");Check(app.Render(w,h,6),size+"roleplay input");
                }
            }
        }
        public static void Run(string root,string temp){
            string home=Path.Combine(temp,"terminal"),folder=Directory.CreateDirectory(Path.Combine(temp,"界面测试")).FullName;
            for(int i=1;i<=4;i++)Seat(home,i);
            using(var c=new Company(root,home)){
                c.Data.Paused=true;c.Project(folder,"共享",false,"",false);c.Appoint(1,false);
                var output=new Output();
                using(var app=new Dashboard(c,output)){
                    var initial=app.Render(120,36,4);
                    Expect(Text(initial).Contains("员工"),"navigation");
                    app.Input("2");app.Render(120,36,5);
                    app.Input("E");Enter(app,"林小溪");
                    app.Input("F2");Expect(c.Name(1)=="林小溪","employee edit");
                    app.Input("7");app.Input("B");Expect(Text(app.Render(120,36,5)).Contains("选择工作目录"),"in-terminal folders");
                    app.Input("Space");app.Input("Down");Enter(app,"第一行\n第二行");app.Input("F2");
                    Expect(c.Data.Rules=="第一行\n第二行" && c.Data.Folder==folder,"project form");
                    app.Input("1");app.Input("N");app.Input("Down");app.Input("Down");Enter(app,"实现列表");
                    app.Input("Down");Enter(app,"标明状态");app.Input("F2");
                    var w=c.Data.Jobs.Single();
                    Expect(w.Title=="实现列表" && w.Owner==1 && w.State=="排队","new task");
                    c.SubmitForTest(w,new Answer{decision="done",text="交付说明"});
                    app.Input("4");app.Render(120,36,7);app.Input("A");app.Input("F2");
                    Expect(w.State=="完成","approval");
                    app.Input("5");app.Input("D");app.Input("Down");app.Input("Down");Enter(app,"讨论周末值班");app.Input("F2");
                    var task=c.Data.Jobs.Last();Expect(task.Peer==2 && task.Owner==1,"discussion");
                    Expect(Text(app.Render(120,36,7)).Contains("等待"),"pending conversation");
                    c.SubmitForTest(task,new Answer{text="大家好，今天谁值班？"});
                    c.SubmitForTest(c.Data.Jobs.Last(),new Answer{text="你好呀，我值班。"});
                    c.SubmitForTest(c.Data.Jobs.Last(),new Answer{text="辛苦啦！"});
                    var chat=app.Render(120,36,8);
                    Expect(Text(chat).Contains("辛苦啦") && Text(chat).Contains("谁值班"),"chat timeline: "+Text(chat));
                    app.Input("Enter");app.Input("","给开发同事的消息");
                    var narrow=app.Render(50,18,8);Check(narrow,"narrow draft");
                    Expect(narrow.CursorX>0 && Text(narrow).Contains("给开发同事的消息"),"draft after resizing");
                    app.Render(120,36,9);app.Input("Esc");
                    app.Input("Enter");app.Input("Tab");app.Input("F2");
                    Expect(c.Data.Posts.Last().From==0 && c.Data.Posts.Last().To==2 && c.Data.Posts.Last().Text=="给开发同事的消息","draft, target, reply");
                    app.Input("/");app.Input("","不存在的句子");app.Input("Enter");
                    Expect(Text(app.Render(120,36,8)).Contains("没有匹配项"),"filter");
                    app.Input("Esc");app.Input("6");app.Input("N");app.Input("Down");Enter(app,"改天开会");
                    app.Input("Down");Enter(app,"下周二\n看看进度");app.Input("F2");
                    var m=c.Data.Posts.Last();
                    Expect(m.Channel=="邮件" && m.Subject=="改天开会" && m.Text.Contains("看看进度"),"mail form");
                    app.Input("2");app.Render(120,36,9);app.Input("X");app.Input("Esc");Expect(c.Live(1).Active,"offboarding cancel");
                    app.Input("0");Expect(c.Data.VoiceMode==0,"mute");
                    app.Input("0");app.Input("-");Expect(c.Data.VoiceVolume==30 && c.Data.VoiceMode!=0,"volume");
                    app.Input("5");app.Render(120,36,10);app.Input("Space");
                    WaitForAudio(app,output);
                    Expect(output.Bytes!=null && output.Starts==1,"replay");
                    app.Input("Space");Expect(output.Bytes==null,"stop audio");
                    c.Discuss(1,2,"午饭吃什么");
                    c.SubmitForTest(c.Data.Jobs.Last(),new Answer{text="来碗面吧。",mood="开心"});
                    Expect(c.Data.Posts.Last().Mood=="开心","message voice keeps its original mood");
                    WaitForAudio(app,output);
                    Expect(output.Bytes!=null && output.Starts==2,"new chat autoplay");
                    app.Input("0");Expect(output.Bytes==null,"mute interrupts current sound");
                    c.SubmitForTest(c.Data.Jobs.Last(),new Answer{text="好啊。",mood="平静"});
                    app.Tick();app.Input("0");app.Tick();
                    Expect(output.Starts==2 && app.TickDelay==200,"muted lines not replayed after enabling sound");
                    app.Input("V");Expect(Text(app.Render(120,36,10)).Contains("演示"),"integrated motion");
                    app.Input("Q");Expect(!app.Done,"exit preview");
                    app.Input("Q");Expect(app.Done,"exit from console");
                }
                c.Assign(2,"验证","边界检查","测试任务");
                c.Send(2,"聊天","","第 1 行\u001b[2J\n服务器 🍊 说："+new string('长',200));
                Layouts(c);
            }
            var edit=new EditBuffer("中🍊文",true,200);
            edit.Key("Left","");edit.Key("Backspace","");Expect(edit.Value=="中文","grapheme editing");
            Expect(Screen.Length("中A，🍊")==7 && UI.Fit("甲乙🍊",5)=="甲乙…","cell widths");
            Expect(UI.Wrap(new string('a',600),10).All(x=>UI.Len(x)<=10),"long tokens");
            Console.WriteLine("PASS: terminal pages, input, ANSI safety, workflows and responsive layouts");
        }
        public static void Audio(string root){
            var engine=new VoiceFx(root);
            string readings=string.Join(" ",engine.Pronounce("妈麻马骂吗重庆银行"));
            Expect(readings=="ma1 ma2 ma3 ma4 ma5 chong2 qing4 yin2 hang2","polyphonic reading and tones");
            Expect(VoiceFx.Contour(2,0)<VoiceFx.Contour(2,1) && VoiceFx.Contour(4,0)>VoiceFx.Contour(4,1) &&
                VoiceFx.Contour(3,0)>VoiceFx.Contour(3,0.45) && VoiceFx.Contour(3,1)>VoiceFx.Contour(3,0.45),"pitch direction");
            var hashes=new HashSet<string>();
            for(int i=1;i<VoiceFx.Names.Length-1;i++){
                var clip=engine.Render(3,i,"开心","COCO，周末好！",70,8,CancellationToken.None);
                Expect(Encoding.ASCII.GetString(clip.Wav,0,4)=="RIFF" && BitConverter.ToInt32(clip.Wav,24)==VoiceFx.Rate &&
                    BitConverter.ToInt32(clip.Wav,40)+44==clip.Wav.Length && clip.Peaks.Max()>1000 && clip.Peaks.Max()<32767,"WAV and headroom");
                using(var sha=System.Security.Cryptography.SHA256.Create())Expect(hashes.Add(Convert.ToBase64String(sha.ComputeHash(clip.Wav))),"distinct presets");
            }
            Func<string,string,VoiceFx.Clip> render=(mood,s)=>engine.Render(1,2,mood,s,100,4,CancellationToken.None);
            Expect(render("生气","马上就好！").Duration<render("疲惫","马上就好！").Duration,"emotion changes cadence");
            Expect(render("开心","你好，老板！").Duration>render("开心","你好老板！").Duration,"punctuation");
            Expect(render("平静",new string('哈',300)).Duration<=4000 && render("平静","…") == null,"bounded phrases");
            Console.WriteLine("PASS: local pinyin, tone, punctuation, emotion, six procedural voices and WAV");
        }
    }
}
