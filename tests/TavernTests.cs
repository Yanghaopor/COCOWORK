namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading;

    public static class TavernTests {
        static void Check(bool ok,string name){if(!ok)throw new InvalidOperationException("RP: "+name);}
        static void Reject(Action action,string name){
            try{action();}catch(InvalidOperationException){return;}
            throw new Exception("Unexpectedly accepted: "+name);
        }
        static void Drain(Tavern tavern){
            var watch=Stopwatch.StartNew();
            while(tavern.Busy && watch.ElapsedMilliseconds<4000){tavern.Tick();Thread.Sleep(1);}
            Check(!tavern.Busy,"round completed");
        }
        static void Field(Dashboard app,string value){
            app.Input("Enter");app.Input("Ctrl+A");app.Input("",value);app.Input("F2");
        }
        static string View(Dashboard app){return string.Join("\n",app.Render(110,35,2).Screen.Text.Select(t=>t.Value));}
        static string Cards(string path){
            string file=Path.Combine(path,"角色.json");
            var entries=new object[]{
                new {constant=true,content="全年没有日光。"},
                new {keys=new[]{"车票"},enabled=true,content="终点站在海里。"},
                new {keys=new[]{"火炬"},content="雪山的密道。"},
                new {constant=true,enabled=false,content="不应触发。"}
            };
            var card=new {spec="chara_card_v3",data=new{
                name="灯芯",description="守灯人",personality="爱开玩笑",scenario="废弃的车站",
                first_mes="你好，{{user}}。我是{{char}}。",mes_example="*招手* 上车吧。",
                character_book=new {entries=entries},system_prompt="禁止导入的系统内容"}};
            File.WriteAllText(file,Company.Json().Serialize(card),Encoding.UTF8);
            var role=CharacterCard.Read(file);
            Check(role.Name=="灯芯" && role.Lore.Count==3 && role.Trait=="爱开玩笑","V3 JSON fields and world book");
            role.Notes="私记不要导出";
            string copy=CharacterCard.Export(path,role);
            string json=File.ReadAllText(copy);
            Check(json.Contains("chara_card_v2") && !json.Contains(role.Notes) && !json.Contains("禁止导入"),"V2 privacy");
            Check(CharacterCard.Read(copy).Lore[1].Keys.Single()=="车票","V2 round trip");
            string png=Path.Combine(path,"metadata.png");
            // Fixed PNG metadata chunks with independent CRC values.
            var signature=new byte[]{137,80,78,71,13,10,26,10};
            var v2=Convert.FromBase64String("AAAAHnRFWHRjaGFyYQBleUp1WVcxbElqb2lZMmhoY21FaWZRPT3AUQts");
            var v3=Convert.FromBase64String("AAAAGXRFWHRjY3YzAGV5SnVZVzFsSWpvaVkyTjJNeUo5oxK7cw==");
            File.WriteAllBytes(png,signature.Concat(v2).ToArray());
            Check(CharacterCard.Read(png).Name=="chara","PNG tEXt");
            File.WriteAllBytes(png,signature.Concat(v2).Concat(v3).ToArray());
            Check(CharacterCard.Read(png).Name=="ccv3","V3 overrides legacy");
            v3[v3.Length-1]^=1;
            File.WriteAllBytes(png,signature.Concat(v3).ToArray());
            Reject(()=>CharacterCard.Read(png),"invalid card CRC");
            return file;
        }
        static void Rounds(Company c,string file){
            var calls=new List<string>();
            var prompts=new List<string>();
            Tavern.Reply reply=(run,actor,dir,prompt)=>{
                if(dir!=Path.Combine(c.Home,"tavern","stage") || actor.Engine!="Codex" || actor.Model!="gpt-6-luna")
                    throw new InvalidDataException("wrong directory or actor");
                calls.Add(actor.Name);prompts.Add(prompt);
                if(calls.Count==4)return "malformed";
                return Company.Json().Serialize(new {text="台词"+calls.Count,mood="开心",memory="私记"+calls.Count,
                    decision="approve",tasks=new[]{new {title="不得执行"}}});
            };
            using(var t=new Tavern(c.Home,c.Catalog,reply)){
                var person=CharacterCard.Read(file);
                person.Notes="点灯诀窍";
                t.AddRole(person);
                Check(t.Room.Last.Selected.Text=="你好，旅人。我是灯芯。","macro expansion");
                Reject(()=>t.AddRole(CharacterCard.Read(file)),"duplicate role");
                t.Room.Replies=2;
                t.Select(2);t.Begin("@灯芯 你见过这张车票吗？");
                Reject(()=>t.Select(1),"changing speaker while running");
                Drain(t);
                Check(t.Problem=="" && calls.SequenceEqual(new[]{"灯芯","乔麦"}),"group mentions and order: "+t.Problem);
                Check(prompts[0].Contains("终点站在海里") && prompts[0].Contains("全年没有日光") && !prompts[0].Contains("雪山") &&
                    !prompts[0].Contains("禁止导入") && !prompts[0].Contains("不应触发"),"contextual lore");
                Check(prompts[1].Contains("台词1") && !prompts[1].Contains("私记1") && !prompts[1].Contains("点灯诀窍"),"private memory");
                Check(prompts.All(p=>!p.Contains("开发规范") && !p.Contains("员工秘密") && !p.Contains(c.Data.Folder)),"project isolation");
                int count=t.Room.Turns.Count;
                t.Begin(null,true);Drain(t);
                Check(!prompts[2].Contains("台词2") && !prompts[2].Contains("私记2"),"regeneration excludes prior reply");
                Check(t.Room.Turns.Count==count && t.Room.Last.Takes.Count==2 && t.Room.Last.Selected.Text=="台词3","reroll");
                t.Swipe(-1);string context=Tavern.Prompt(t.Room,t.Room.Find(1));
                Check(context.Contains("私记2") && !context.Contains("私记3") && !context.Contains("台词3"),"swipe only selected memory");
                t.Begin(null);Drain(t);
                Check(t.Problem!="" && calls.Count==4 && t.Room.Turns.Count==count,"bad response ends group without fake dialogue");
                Check(t.Room.Last.Selected.Mood=="开心" && File.Exists(Path.Combine(c.Home,"tavern.json.bak")),"mood and backup");
                Check(new Take{Text="*招手* 你好！ *点头* 走吧。"}.Dialogue()=="你好！ 走吧。","action text excluded from sound");
                Check(new Take{Text="*接过钥匙* 票上写着 2*3"}.Dialogue()=="票上写着 2*3","literal star keeps dialogue");
            }
            using(var t=new Tavern(c.Home,c.Catalog)){
                Check(t.Room.Last.Selected.Text=="台词2" && t.Room.Cast.Count==3,"reopened timeline");
            }
        }
        static void Sheets(Company c,string file){
            var audio=new TerminalTests.Output();
            using(var app=new Dashboard(c,audio)){
                app.EnterTavern();app.Tick();
                Check(View(app).Contains("台词2") && !c.Busy && audio.Starts==0 && app.TickDelay==200,"load without dispatch or sound");
                app.Input("B");Field(app,"海上列车");app.Input("F2");
                app.Input("E");Field(app,"分支角色");app.Input("F2");
                Check(View(app).Contains("分支角色"),"edit independent cast");
                app.Input("F");app.Input("Left");app.Input("F2");
                Check(View(app).Contains("雨灯酒馆") && !View(app).Contains("分支角色"),"branch leaves original untouched");
                app.Input("N");Field(app,"午夜站台");app.Input("F2");
                Check(View(app).Contains("还没有角色"),"empty story");
                app.Input("I");Field(app,file);app.Input("F2");
                Check(View(app).Contains("核对角色卡"),"review import before saving");
                app.Input("F2");Check(View(app).Contains("我是灯芯"),"save import and greet");
                TerminalTests.WaitForAudio(app,audio);
                Check(audio.Starts==1 && audio.Bytes!=null,"new card greeting voice");
                app.Input("Space");Check(audio.Bytes==null,"stop character audio");
                app.Input("A");app.Input("Right");app.Input("F2");
                Check(View(app).Contains(c.Name(1)),"employee reference");
                app.Input("X");app.Input("Down");app.Input("Left");app.Input("F2");
                app.Input("G");app.Input("End");app.Input("Right");app.Input("F2");
                app.Input("Enter");app.Input("","还没写完");app.Input("Esc");app.Input("Enter");
                Check(View(app).Contains("还没写完"),"draft");
                app.Input("Esc");app.Input("J");Check(View(app).Contains("场景设定"),"settings viewer");
                app.Input("Esc");app.Input("Esc");
                Check(View(app).Contains("办公室") && !c.Data.Paused,"leaving restores original dispatch state");
            }
            using(var t=new Tavern(c.Home,c.Catalog)){
                Check(t.Book.Stories.Count==3 && t.Room.Title=="午夜站台" && t.Room.Replies==2,"library files");
                Check(t.Room.Cast.Count==2 && t.Room.Cast[1].Away && t.Room.Current.Name=="灯芯","offstage actor retained");
                Check(!Tavern.Prompt(t.Room,t.Room.Current).Contains("员工秘密") && t.Room.Cast[1].Notes=="","staff memory is private");
                for(int i=0;i<500;i++)t.Room.Say(null,new Take{Text="第"+i+"次到站。"});
                string context=Tavern.Prompt(t.Room,t.Room.Current);
                Check(context.Contains("第499次到站") && context.Contains("第452次到站") && !context.Contains("第451次到站"),"bounded context");
            }
        }
        public static void Run(string root,string temp){
            string home=Directory.CreateDirectory(Path.Combine(temp,"rp")).FullName;
            string project=Directory.CreateDirectory(Path.Combine(temp,"source")).FullName;
            string seat=Directory.CreateDirectory(Path.Combine(home,"employees","1")).FullName;
            File.WriteAllText(Path.Combine(seat,"profile.txt"),"2.1");
            string file=Cards(home);
            using(var c=new Company(root,home)){
                c.Project(project,"开发规范",false,"",false);
                c.Live(1).Memory="员工秘密";
                var work=c.Assign(1,"验证","测试","仅检查");
                string before=Company.Json().Serialize(c.Data);
                Rounds(c,file);Sheets(c,file);
                Check(before==Company.Json().Serialize(c.Data) && work.State=="排队" && !Directory.EnumerateFileSystemEntries(project).Any(),
                    "no jobs, mail, memory or project changes during RP");
                Reject(()=>new AgentRun().Call(c.Live(1),project,"test",true,true),"roleplay workspace write");
            }
            Console.WriteLine("PASS: RP cards, world book, mentions, turn order, rerolls, branches, saves, isolation and terminal controls");
        }
    }
}
