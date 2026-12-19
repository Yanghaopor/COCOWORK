namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;

    public static class InteractionTests {
        static void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);}
        static string Text(Board view){return string.Join("\n",view.Screen.Text.Select(l=>l.Value));}
        static Board View(IConsoleView app,int width=120,int height=36){
            var b=app.Render(width,height,4);
            TerminalTests.Check(b,width+"x"+height+" "+Text(b).Split('\n').FirstOrDefault());
            return b;
        }
        static void Tap(IConsoleView app,string label,int width=120,int height=36){
            var view=View(app,width,height);
            var target=view.Screen.Text.LastOrDefault(l=>l.Value.Trim()==label);
            Check(target!=null,"button missing: "+label+" / "+Text(view));
            app.Click(view,target.X+1,target.Y);
        }
        static void MenuAndDraft(Company c){
            using(var app=new Dashboard(c,new TerminalTests.Output())){
                var first=View(app);
                Check(UI.Canvas==0 && first.Screen.Pixels[0,0]==0 && first.Screen.Pixels[0,1]==UI.Red,"black canvas and Swiss red");
                Tap(app,"≡ 菜单",54,18);Tap(app,"员工",54,18);
                Check(Text(View(app,54,18)).Contains(c.Name(1)),"narrow menu destination");
                Tap(app,"详情",54,18);Tap(app,"更多",54,18);Check(Text(View(app,54,18)).Contains("更多操作"),"overflow");
                Tap(app,"Esc",54,18);
                app.Input("X");Tap(app,"Esc");Check(c.Live(1).Active,"click cancellation");
                Tap(app,"聊天");Tap(app,"N 新建");Tap(app,"正文");app.Input("","first draft");
                Tap(app,"F6");
                Check(!c.Data.Jobs.Any() && Text(View(app)).Contains("first draft"),"convert while editing");
                Tap(app,"Esc");Check(View(app).CursorX>0,"restore compose editor");
                Tap(app,"F2");Tap(app,"F6");
                Check(!c.Data.Jobs.Any() && Text(View(app)).Contains("调研"),"draft not dispatched or written");
                Tap(app,"Esc");Check(Text(View(app)).Contains("first draft"),"compose draft preserved");
                Tap(app,"F6");Tap(app,"F2");
                var job=c.Data.Jobs.Single();
                Check(job.Kind=="调研" && job.Brief=="first draft" && job.Owner==1 && !c.Data.Posts.Any(),"convert compose without chat");
                c.Send(1,"聊天","","first request");
                var reply=c.Data.Jobs.Last();
                c.SubmitForTest(reply,new Answer{text="colleague text"});
                c.Send(1,"聊天","","next request",reply.Thread);
                c.SubmitForTest(c.Data.Jobs.Last(),new Answer{text="another reply"});
                Tap(app,"聊天");Tap(app,"first request");Tap(app,"F6");
                Check(Text(View(app)).Contains("first request") && !Text(View(app)).Contains("colleague text"),"own selected message only");
                Tap(app,"Esc");app.Input("Enter");app.Input("","unsent note");Tap(app,"F6");Tap(app,"Esc");
                Check(View(app).CursorX>=0 && Text(View(app)).Contains("unsent note"),"typing preserved on cancel");
                Tap(app,"F6");Tap(app,"F2");
                Check(c.Data.Jobs.Last().Brief=="unsent note" && c.Data.Posts.Count==4,"draft converted without sending");
                c.Send(1,"邮件","read me","mail text");
                Tap(app,"邮箱");Tap(app,"F6");Tap(app,"F2");
                Check(c.Data.Jobs.Last().Title=="read me" && c.Data.Jobs.Last().Brief=="mail text","mail transfer");
                Tap(app,"办公室");
                app.Input("V");var grid=View(app);
                app.Click(grid,12,5);Check(Text(View(app)).Contains("1/1"),"single seat zoom");
                app.Input("Q");
                Check(Text(View(app)).Contains("审批"),"back from album");
                var buffer=new EditBuffer("甲乙abc\n123",true,40);
                var board=new Board(70,20,k=>{});buffer.Draw(board,2,2,44,4,"");
                board.Click(5,2);buffer.Key("","A");Check(buffer.Value.StartsWith("甲A乙"),"wide caret");
                buffer.Draw(board,2,2,44,4,"");
                board.Click(4,3);Check(buffer.Pos=="甲A乙abc\n1".Length,"multiline caret");
            }
        }
        static void Picker(Company c,string temp,string adapter){
            string custom=AgentRun.Engines[3];
            string path=Path.Combine(temp,"models.json");
            string exe=Environment.GetEnvironmentVariable("COCO_HARNESS_EXE"),list=Environment.GetEnvironmentVariable("COCO_HARNESS_MODELS");
            try{
                Environment.SetEnvironmentVariable("COCO_HARNESS_EXE",adapter);
                Environment.SetEnvironmentVariable("COCO_HARNESS_MODELS",null);
                var live=ModelCatalog.Load(new AgentRun(),custom,c.Root);
                Check(live.Models.SequenceEqual(new[]{"local/one","local/two"}) && live.Source.Contains("--list-models"),"adapter invocation");
                File.WriteAllText(path,"{\"data\":[\"alpha\",\"alpha\",{\"id\":\"beta\"},{\"id\":\"hidden\",\"enabled\":false},\"-bad\",null]}");
                Environment.SetEnvironmentVariable("COCO_HARNESS_MODELS",path);
                var choices=ModelCatalog.Load(new AgentRun(),custom,c.Root);
                Check(choices.Models.SequenceEqual(new[]{"alpha","beta"}),"model file filtering");
                Check(ModelCatalog.Valid("opus[1m]") && !ModelCatalog.Valid("bad\n") && !ModelCatalog.Valid("id --param") && !ModelCatalog.Valid(new string('m',101)),"model validation");
                var settings=new Dictionary<string,object>{{"availableModels",new[]{"sonnet","opus"}},{"deniedModels",new[]{"opus"}}};
                Check(ModelCatalog.Settings("Claude Code",settings).Models.SequenceEqual(new[]{"sonnet"}),"Claude catalog restriction");
                var gemini=Company.Json().Deserialize<Dictionary<string,object>>("{\"modelConfigs\":{\"customAliases\":{\"desk\":{}}}}");
                Check(ModelCatalog.Settings("Gemini CLI",gemini).Models.Contains("desk"),"Gemini alias");
                using(var app=new Dashboard(c,new TerminalTests.Output())){
                    View(app);Tap(app,"员工");app.Input("E");Tap(app,"执行器");Tap(app,custom);Tap(app,"模型 ID");
                    c.Live(1).Memory="while editing";c.Live(1).Mood="开心";
                    ResponseTests.Until(()=>{app.Tick();return Text(View(app)).Contains("beta");},"model options");
                    Tap(app,"beta");Check(c.Live(1).Engine=="Codex","selection applied before save");
                    Tap(app,"F2");Check(c.Live(1).Engine==custom && c.Live(1).Model=="beta","model selection");
                    Check(c.Live(1).Memory=="while editing" && c.Live(1).Mood=="开心","profile does not lose a concurrent reply");
                    Tap(app,"办公室");app.Input("L");app.Input("Esc");app.Input("Up");app.Input("Right");
                    Check(Text(View(app)).Contains("gpt-6-luna"),"per-engine default");
                    app.Input("Left");Check(Text(View(app)).Contains("beta"),"per-engine draft");
                    app.Input("Down");app.Input("Enter");
                    c.Live(1).Memory="reply arrived";
                    ResponseTests.Until(()=>{app.Tick();return Text(View(app)).Contains("alpha");},"quick model picker");
                    Tap(app,"alpha");Tap(app,"F2");
                    Check(c.Live(1).Model=="alpha" && c.Live(1).Memory=="reply arrived","concurrent memory preserved");
                    Tap(app,"酒馆");app.Input("E");Tap(app,"执行器");Tap(app,custom);Tap(app,"模型 ID");
                    ResponseTests.Until(()=>{app.Tick();return Text(View(app)).Contains("beta");},"tavern catalog");
                    Tap(app,"beta");Tap(app,"F2");Check(Text(View(app)).Contains("beta") && c.Live(1).Model=="alpha","tavern model isolation");
                }
            }finally{
                Environment.SetEnvironmentVariable("COCO_HARNESS_EXE",exe);
                Environment.SetEnvironmentVariable("COCO_HARNESS_MODELS",list);
            }
        }
        public static void Run(string root,string temp,string adapter){
            var home=ResponseTests.Seat(temp,"pointer");
            using(var c=new Company(root,home)){
                c.Data.Paused=true;c.Data.VoiceMode=0;
                c.Project(Directory.CreateDirectory(Path.Combine(temp,"pointer-project")).FullName,"",false,"",false);
                MenuAndDraft(c);Picker(c,temp,adapter);
            }
            using(var gallery=new Gallery(root,home,"",null)){
                Tap(gallery,"2  Codex");Check(Text(View(gallery)).Contains("性格"),"gallery detail");
                gallery.Wheel(20,1);Check(Text(View(gallery)).Contains("OpenCode"),"gallery wheel");
                gallery.Input("Esc");View(gallery,38,14);
            }
            Console.WriteLine("PASS: pointer and caret, drafts to reviewed tasks, menu, gallery, harness discovery, model switches and RP separation");
        }
        static void EnglishView(IConsoleView app,int w,int h){
            var view=View(app,w,h);
            string mixed=view.Screen.Text.Select(t=>t.Value).FirstOrDefault(s=>Regex.IsMatch(s,@"[\u4e00-\u9fff]"));
            Check(mixed==null,"untranslated UI at "+w+"x"+h+" / "+mixed);
        }
        public static void English(string root,string temp){
            Check(L.English && !L.UseEnglish(null,CultureInfo.GetCultureInfo("zh-TW")) &&
                L.UseEnglish(null,CultureInfo.GetCultureInfo("fr-FR")) && !L.UseEnglish("zh_CN",CultureInfo.GetCultureInfo("en-GB")),"Windows locale or override");
            var answer=Answer.Parse("{\"text\":\"Yes\",\"mood\":\"focused\",\"tasks\":[{\"kind\":\"research\"}]}",true);
            Check(answer.mood=="专注" && answer.tasks[0].kind=="调研","English response protocol");
            var home=ResponseTests.Seat(temp,"en");
            using(var c=new Company(root,home)){
                c.Data.Paused=true;c.Data.VoiceMode=0;
                c.Project(Directory.CreateDirectory(Path.Combine(temp,"work")).FullName,"Keep it short.",false,"",false);
                var task=c.Assign(1,"调研","Scan","Read the file.");
                c.SubmitForTest(task,new Answer{decision="done",text="Done."});
                c.Send(1,"聊天","","hi");
                var reply=c.Data.Jobs.Last();
                Check(c.Prompt(reply,c.Live(1)).Contains("[Local time]"),"English time context");
                c.SubmitForTest(reply,new Answer{text="Hi, Alex."});
                using(var gallery=new Gallery(root,home,"",null)){
                    foreach(int w in new[]{38,54,76,79,99,100,120,158,210})foreach(int h in new[]{14,24,26,36,48}){
                        EnglishView(gallery,w,h);
                        using(var app=new Dashboard(c,new TerminalTests.Output())){
                            foreach(string k in new[]{"1","2","3","4","5","6","7","Esc","H","Esc","?","Esc","9","E","Esc","Esc","V"}){
                                app.Input(k);EnglishView(app,w,h);
                                if(w<76 && "23456".Contains(k)){
                                    app.Input("Tab");EnglishView(app,w,h);
                                }
                            }
                        }
                    }
                }
                c.Live(1).Name="未读";
                using(var app=new Dashboard(c,new TerminalTests.Output())){
                    Check(Text(View(app)).Contains("未读"),"do not translate employee names");
                }
            }
            Console.WriteLine("PASS: OS language selection, English screens, layout widths, wire codes and user text");
        }
    }
}
