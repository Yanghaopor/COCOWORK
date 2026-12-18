namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Text;

    public static class ProjectTests {
        static void Check(bool ok,string label){if(!ok)throw new InvalidOperationException("Project: "+label);}
        static void Reject(Action action,string name){
            try{action();}
            catch(InvalidOperationException){return;}
            catch(IOException){return;}
            catch(InvalidDataException){return;}
            throw new Exception("Unexpectedly accepted: "+name);
        }
        static void Seat(string home,int number){
            string folder=Directory.CreateDirectory(Path.Combine(home,"employees",number.ToString())).FullName;
            File.WriteAllText(Path.Combine(folder,"profile.txt"),"2.1");
        }
        public static void Run(string root,string temp){
            string home=Path.Combine(temp,"profiles");
            string folder=Directory.CreateDirectory(Path.Combine(temp,"项目 [A] & source!")).FullName;
            string other=Directory.CreateDirectory(Path.Combine(temp,"另一个项目")).FullName;
            string file=Path.Combine(folder,"README.md");
            File.WriteAllText(file,"已有工程");
            Seat(home,1);Seat(home,2);Seat(home,3);
            using(var c=new Company(root,home)){
                c.Live(1).Name="林经理";c.Live(1).Memory="其他项目的私记";
                c.Live(2).Voice=4;c.Live(2).Duties="负责测试";
                c.Appoint(1,true);c.Fire(3);c.Project(other,"旧要求",false,"",false);
                c.Assign(2,"开发","上次的任务","写一份报表");
                c.Send(2,"聊天","","旧对话");c.Data.VoiceMode=0;c.Save();
            }
            string baseFile=Path.Combine(home,"company.json");
            string baseline=File.ReadAllText(baseFile);
            var scope=new ProjectSpace(home,folder);
            string config=Path.Combine(folder,".coco","project.json");
            string header=File.ReadAllText(config);
            Check(scope.Created && scope.Name==Path.GetFileName(folder) && File.ReadAllText(file)=="已有工程","create in a non-empty folder");
            Check(!header.Contains("林经理") && !header.Contains("旧对话") && !header.Contains("旧要求") && !header.Contains(temp),"public marker");
            using(var c=new Company(root,scope.Home,scope)){
                Check(c.Data.Folder==folder && c.Data.Rules=="" && c.Data.Manager==1 && !c.Data.Delegate,"folder and authority");
                Check(c.Data.Jobs.Count==0 && c.Data.Posts.Count==0 && c.Live(1).Memory=="" && c.Live(1).Name=="林经理","private state isolation");
                Check(c.Staff.Count()==2 && c.Get(3)==null && c.Live(2).Lead==1 && c.Live(2).Duties=="负责测试" &&
                    c.Live(2).Voice==4 && c.Data.VoiceMode==0 && !c.Data.Social,"team snapshot");
                Reject(()=>{using(var second=new Company(root,scope.Home,scope))second.Save();},"two writers");
                Reject(()=>c.Project(other,"",false,"",false),"redirecting a scoped project");
                using(var ui=new Dashboard(c,new TerminalTests.Output())){
                    Check(ui.Render(120,36,1).Screen.Text.Any(l=>l.Value.Contains(scope.Name)),"folder title");
                    ui.Input("7");
                    Check(ui.Render(120,36,2).Screen.Text.Any(l=>l.Value.Contains("全员项目要求")),"settings");
                    ui.Input("Enter");ui.Input("","只维护项目 A");ui.Input("F2");ui.Input("F2");
                    Check(c.Data.Rules=="只维护项目 A","edit requirements");
                }
                var job=c.Assign(2,"验证","检查目录","检查交付文件");
                Check(job.Project==folder && job.Rules==c.Data.Rules,"job targets caller directory");
            }
            var reopened=new ProjectSpace(home,folder+"\\.");
            Check(!reopened.Created && reopened.Home==scope.Home && File.ReadAllText(config)==header,"stable identity");
            using(var c=new Company(root,reopened.Home,reopened)){
                Check(c.Data.Rules=="只维护项目 A" && c.Data.Jobs.Single().State=="排队","resume state");
            }
            string cloneConfig=Path.Combine(Directory.CreateDirectory(Path.Combine(other,".coco")).FullName,"project.json");
            File.Copy(config,cloneConfig);
            var clone=new ProjectSpace(home,other);
            Check(!clone.Created && clone.Home!=scope.Home,"copied folder gets separate ledger");
            using(var c=new Company(root,clone.Home,clone)){
                Check(c.Data.Jobs.Count==0 && c.Data.Folder==other && c.Data.Rules=="","copy cannot run source jobs");
            }
            Check(File.ReadAllText(baseFile)==baseline,"default company unchanged");
            foreach(string bad in new[]{"not json","{}","{\"version\":1,\"id\":\"..\",\"name\":\"x\"}",new string('X',18000)}){
                File.WriteAllText(cloneConfig,bad,Encoding.UTF8);
                Reject(()=>new ProjectSpace(home,other),"corrupt project marker");
                Check(File.ReadAllText(cloneConfig)==bad,"existing marker intact");
            }
            Reject(()=>new ProjectSpace(home,home),"private directory");
            Reject(()=>new ProjectSpace(home,temp),"parent of private state");
            Reject(()=>new ProjectSpace(home,Path.GetPathRoot(folder)),"drive root");
            string legacy=Path.Combine(temp,"archive-only");
            Seat(legacy,1);
            string third=Directory.CreateDirectory(Path.Combine(temp,"historical")).FullName;
            var old=new ProjectSpace(legacy,third);
            using(var c=new Company(root,old.Home,old))Check(c.Staff.Count()==1 && c.Live(1).Model=="gpt-6-luna","legacy roster");
            Console.WriteLine("PASS: project creation, settings, isolated staff, resume, directory binding, copies and invalid markers");
        }
    }
}
