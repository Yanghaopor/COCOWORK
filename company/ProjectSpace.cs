namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;

    // Only identity and a display name travel with source control. A copied
    // checkout must never start the original checkout's pending work.
    internal sealed class ProjectSpace {
        sealed class Marker {
            public int version;
            public string id="",name="";
        }
        const int Schema=1, MaxMarkerBytes=16384;
        static readonly Encoding Utf8=new UTF8Encoding(false,true);
        public readonly string Folder,Name,Home,DefaultHome;
        public readonly bool Created;

        public ProjectSpace(string defaultHome,string directory){
            DefaultHome=Path.GetFullPath(defaultHome);
            Folder=Company.ProjectFolder(directory,DefaultHome);
            string dir=Path.Combine(Folder,".coco");
            Company.Require(!File.Exists(dir),L.T(".coco 已是文件，无法在此创建项目。"));
            Directory.CreateDirectory(dir);
            RequireLocal(dir);
            string path=Path.Combine(dir,"project.json");
            Company.Require(!Directory.Exists(path),L.T("项目配置位置已被目录占用。"));
            if(!File.Exists(path)){
                var marker=new Marker{version=Schema,id=Guid.NewGuid().ToString("N"),name=Path.GetFileName(Folder)};
                string temp=Path.Combine(dir,"project-"+marker.id+".tmp");
                using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var writer=new StreamWriter(file,Utf8))writer.WriteLine(Company.Json().Serialize(marker));
                try{
                    // File.Move will not replace another launcher's winning file.
                    File.Move(temp,path);Created=true;
                }catch(IOException){if(!File.Exists(path))throw;}
                finally{if(File.Exists(temp))File.Delete(temp);}
            }
            RequireLocal(path);
            var data=ReadMarker(path);
            Name=Company.Plain(data.name,255,L.T("项目名称"));
            string identity=data.id.ToLowerInvariant()+"\n"+Folder.ToUpperInvariant();
            using(var hash=SHA256.Create()){
                string key=BitConverter.ToString(hash.ComputeHash(Utf8.GetBytes(identity))).Replace("-","").ToLowerInvariant();
                Home=Path.Combine(DefaultHome,"projects",key);
            }
        }
        static void RequireLocal(string path){
            Company.Require((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,L.T(".coco 配置不能使用重解析点或符号链接。"));
        }
        static Marker ReadMarker(string path){
            Marker data;
            try{
                using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    Company.Require(file.Length>0 && file.Length<=MaxMarkerBytes,L.T(".coco/project.json 为空或超过 16 KiB。"));
                    using(var reader=new StreamReader(file,Utf8,true))
                        data=Company.Json().Deserialize<Marker>(reader.ReadToEnd());
                }
            }catch(ArgumentException ex){throw new InvalidDataException(L.T("无法解析 .coco/project.json，已保留原文件。"),ex);}
            Guid id;
            Company.Require(data!=null && data.version==Schema && Guid.TryParseExact(data.id,"N",out id) && id!=Guid.Empty,
                L.T(".coco/project.json 的格式或版本不受支持，已保留原文件。"));
            return data;
        }
    }

    internal sealed partial class Company {
        public readonly ProjectSpace Space;
        public static string ProjectFolder(string directory,string home){
            Require(!string.IsNullOrWhiteSpace(directory) && Path.IsPathRooted(directory),L.T("请填写项目绝对路径。"));
            string full=Path.GetFullPath(directory);
            string folder=full.TrimEnd('\\');
            Require(folder.Length>Path.GetPathRoot(full).TrimEnd('\\').Length && Directory.Exists(folder),L.T("请选择具体的项目目录。"));
            string privateRoot=Path.GetFullPath(home).TrimEnd('\\')+"\\";
            Require(!(folder+"\\").StartsWith(privateRoot,StringComparison.OrdinalIgnoreCase) &&
                !privateRoot.StartsWith(folder+"\\",StringComparison.OrdinalIgnoreCase),L.T("请将项目和公司档案分开存放。"));
            return folder;
        }
        static Employee FromSeat(Actor a){
            return new Employee{Id=a.Number,Name=a.Nick,Title=a.Role,Trait=Actor.Traits[a.Style],Avatar=a.Key.ToString(),Duties=a.Role};
        }
        void ImportSeats(string dir,Ledger original=null){
            foreach(var a in Actor.Hired(Catalog,dir)){
                if(Get(a.Number)!=null || original!=null && original.People.Any(p=>p.Id==a.Number))continue;
                var person=FromSeat(a);
                if(Staff.Any(x=>x.Name==person.Name))person.Name+="-"+a.Number;
                Data.People.Add(person);
            }
        }
        void SeedProject(){
            Data.Folder=Space.Folder;
            string source=Path.Combine(Space.DefaultHome,"company.json");
            Ledger baseline=null;
            if(File.Exists(source)){
                baseline=Json().Deserialize<Ledger>(File.ReadAllText(source));
                Require(baseline!=null && baseline.Version==1 && baseline.People!=null,L.T("默认公司账册格式错误，未导入团队。"));
                Data.Manager=baseline.Manager;Data.Paused=baseline.Paused;
                Data.Social=baseline.Social;Data.VoiceMode=baseline.VoiceMode;Data.VoiceVolume=baseline.VoiceVolume;
                // Explicit allowlist: no old work, authority, mail or personal memories.
                foreach(var p in baseline.People.Where(p=>p.Active)){
                    Data.People.Add(new Employee{Id=p.Id,Lead=p.Lead,Name=p.Name,Unit=p.Unit,Title=p.Title,
                        Avatar=p.Avatar,Duties=p.Duties,Trait=p.Trait,Engine=p.Engine,Model=p.Model,Voice=p.Voice});
                }
            }
            ImportSeats(Path.Combine(Space.DefaultHome,"employees"),baseline);
            CheckTree(Staff);
            foreach(var p in Staff){
                Sprite(p);
                if(!File.Exists(Path.Combine(PersonDir(p.Id),"profile.txt")))Register(p);
            }
        }
    }
}
