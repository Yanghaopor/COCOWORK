namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Web.Script.Serialization;

    // A bounded snapshot. No shell, Git, package manager or project code is run.
    // Only package.json is opened, and only fixed script names ever leave this class.
    internal sealed class ProjectBrief {
        const int MaxDepth=3, MaxFolders=28, MaxItems=512, PerFolder=192;
        const int MaxPackages=4, MaxPackageBytes=32768, MaxPathChars=86;
        static readonly StringComparer Cmp=StringComparer.OrdinalIgnoreCase;
        static readonly string[] SkipDirs={
            "node_modules","vendor","dist","build","bin","obj","out","target","artifacts","coverage",
            "library","temp","logs","userSettings","derivedData","__pycache__","venv","env","generated",
            "builds","intermediate","saved","binaries","cache","third_party","thirdparty","backups"
        };
        static readonly string[] Priority={
            "projectsettings","src","tests","test","__tests__","spec","docs","app","apps","packages",
            "cmd","assets","scenes","scripts","web","server","client","backend","frontend","lib"
        };
        static readonly string[] MainFiles={
            "main.py","app.py","manage.py","__main__.py","program.cs","main.go","main.rs","lib.rs",
            "main.c","main.cpp","main.java","main.kt","main.dart","main.swift","index.php",
            "index.html","app.vue","app.svelte","project.godot","start.ps1","install.ps1","main.ps1",
            "mainactivity.kt","mainactivity.java","app.xaml","main.m","main.cc","app.rb"
        };
        static readonly string[] ScriptFiles={"index","main","app","server","page","cli"};
        static readonly string[] ScriptExt={".ts",".tsx",".js",".jsx",".mjs",".cjs"};
        static readonly string[] TestExt={
            ".py",".go",".rs",".cs",".fs",".java",".kt",".cpp",".cc",".c",".php",".rb",".swift",".dart",".ps1",".sh"
        };
        static readonly string[] CheckNames={"test","check","typecheck","type-check","lint","build"};
        const FileAttributes SkipAttributes=FileAttributes.Hidden | FileAttributes.System |
            FileAttributes.ReparsePoint | FileAttributes.Offline;

        public string[] Types {get;private set;}
        public string[] Entries {get;private set;}
        public string[] Checks {get;private set;}
        public string[] Docs {get;private set;}
        public string[] Tests {get;private set;}
        public bool Partial {get;private set;}
        public string Summary {get;private set;}

        // The prompt uses compact rows. The terminal keeps each path intact.
        public string[] Lines(bool stacked=false){
            var lines=new List<string>();
            Action<string,string[]> section=(label,values)=>{
                if(values.Length==0)return;
                if(!stacked){lines.Add(label+"  "+string.Join("  ·  ",values));return;}
                lines.Add("◆ "+label);lines.AddRange(values);lines.Add("");
            };
            section(L.Pick("类型","Stack"),new[]{Summary});
            section(L.Pick("入口","Entries"),Entries);
            section(L.Pick("文档","Docs"),Docs);
            section(L.Pick("测试","Tests"),Tests);
            section(L.Pick("建议检查（未运行）","Suggested checks (not run)"),Checks);
            if(Partial)lines.Add(L.Pick("仅读取了部分项目线索。","Only part of the project was inspected."));
            return lines.ToArray();
        }

        public static ProjectBrief Inspect(string folder){
            var snapshot=new ProjectBrief();
            snapshot.Scan(folder);
            return snapshot;
        }

        static bool SafeName(string name){
            return name.Length>0 && name.Length<=MaxPathChars && name[0]!='.' &&
                name.All(c=>char.IsLetterOrDigit(c) || " ._-+".Contains(c)) &&
                !AgentRun.SensitivePath(name);
        }

        // Reject device paths and network shares before any filesystem access.
        // Check ancestors from the drive down, never by walking through a junction.
        static bool LocalDirectory(string path){
            if(string.IsNullOrEmpty(path) || path.Length<4 || path[1]!=':' ||
                !char.IsLetter(path[0]) || (path[2]!='\\' && path[2]!='/'))return false;
            string full=Path.GetFullPath(path);
            var root=Path.GetPathRoot(full);
            if(root.Length!=3 || new DriveInfo(root).DriveType==DriveType.Network)return false;
            string current=root;
            foreach(string part in full.Substring(root.Length).Split(new[]{'\\'},StringSplitOptions.RemoveEmptyEntries)){
                current=Path.Combine(current,part);
                FileAttributes attr=File.GetAttributes(current);
                if((attr&FileAttributes.Directory)==0 || (attr&(FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)return false;
            }
            return current.Length>root.Length;
        }

        // Depth and item limits are global. Filtering happens after charging the item
        // so even a folder full of ignored files cannot tie up the terminal.
        void Visit(string root,string prefix,List<string> files,HashSet<string> dirs,Queue<string> primary,
            Queue<string> secondary,ref int items){
            int depth=prefix.Count(ch=>ch=='/');
            try{
                string here=Path.Combine(root,prefix);
                if(!LocalDirectory(here)){Partial=true;return;}
                int seen=0;
                foreach(var item in new DirectoryInfo(here).EnumerateFileSystemInfos()){
                    if(++items>MaxItems || ++seen>PerFolder){Partial=true;break;}
                    if(!SafeName(item.Name) || (item.Attributes&SkipAttributes)!=0)continue;
                    string relative=prefix+item.Name;
                    if(relative.Length>MaxPathChars)continue;
                    if((item.Attributes&FileAttributes.Directory)==0){files.Add(relative);continue;}
                    if(SkipDirs.Contains(item.Name,Cmp))continue;
                    dirs.Add(relative);
                    if(depth>=MaxDepth)continue;
                    var queue=Priority.Contains(item.Name,Cmp) ? primary : secondary;
                    queue.Enqueue(relative+"/");
                }
            }catch(IOException){Partial=true;}
            catch(UnauthorizedAccessException){Partial=true;}
            catch(System.Security.SecurityException){Partial=true;}
        }

        static bool IsDoc(string name,string at){
            string ext=Path.GetExtension(name);
            return (ext=="" || ext==".md" || ext==".txt" || ext==".rst") &&
                (name=="readme" || name.StartsWith("readme.",StringComparison.Ordinal) ||
                name=="agents.md" || name=="contributing.md" || name=="architecture.md" ||
                at.EndsWith("docs/",StringComparison.OrdinalIgnoreCase) && ext==".md");
        }

        static bool IsTest(string name,string ext,string at){
            string stem=Path.GetFileNameWithoutExtension(name);
            if(ext==".csproj")return stem.EndsWith("tests",StringComparison.Ordinal) || stem.EndsWith("test",StringComparison.Ordinal);
            if(!TestExt.Contains(ext) && !ScriptExt.Contains(ext))return false;
            string path="/"+at.ToLowerInvariant();
            return path.Contains("/tests/") || path.Contains("/__tests__/") || path.Contains("/test/") ||
                path.Contains("/spec/") || stem.StartsWith("test_",StringComparison.Ordinal) ||
                stem.EndsWith("_test",StringComparison.Ordinal) || stem.EndsWith(".test",StringComparison.Ordinal) ||
                stem.EndsWith(".spec",StringComparison.Ordinal) || stem.EndsWith("_spec",StringComparison.Ordinal) ||
                (ext==".cs" || ext==".java" || ext==".kt") &&
                    (stem.EndsWith("tests",StringComparison.Ordinal) || stem.EndsWith("test",StringComparison.Ordinal));
        }

        static void Add(List<string> list,string item){
            if(!list.Contains(item,Cmp))list.Add(item);
        }

        void Package(string file,string at,string pm,HashSet<string> paths,List<string> entries,List<string> checks){
            try{
                var info=new FileInfo(file);
                if((info.Attributes&SkipAttributes)!=0 || !LocalDirectory(info.DirectoryName) ||
                    info.Length<=0 || info.Length>MaxPackageBytes){Partial=true;return;}
                string json;
                using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    if(input.Length>MaxPackageBytes){Partial=true;return;}
                    using(var reader=new StreamReader(input,new UTF8Encoding(false,true),true))
                        json=reader.ReadToEnd();
                }
                var parser=new JavaScriptSerializer{RecursionLimit=20,MaxJsonLength=MaxPackageBytes};
                var data=parser.DeserializeObject(json) as Dictionary<string,object>;
                if(data==null){Partial=true;return;}
                object value;
                if(data.TryGetValue("packageManager",out value) && value is string){
                    string manager=((string)value).Split('@')[0];
                    if(manager=="npm" || manager=="pnpm" || manager=="yarn" || manager=="bun")pm=manager;
                }
                // A declared custom entry must be a source file we already saw
                // under this package. Never follow paths supplied by a manifest.
                foreach(string field in new[]{"main","module"}){
                    if(!data.TryGetValue(field,out value) || !(value is string))continue;
                    string entry=(string)value;
                    if(entry.StartsWith("./",StringComparison.Ordinal))entry=entry.Substring(2);
                    if(paths.Contains(at+entry) && ScriptExt.Contains(Path.GetExtension(entry),Cmp))Add(entries,at+entry);
                }
                if(!data.TryGetValue("scripts",out value))return;
                var scripts=value as Dictionary<string,object>;
                if(scripts==null){Partial=true;return;}
                foreach(string script in CheckNames){
                    if(!scripts.TryGetValue(script,out value))continue;
                    string definition=value as string;
                    if(string.IsNullOrWhiteSpace(definition) ||
                        definition.IndexOf("no test specified",StringComparison.OrdinalIgnoreCase)>=0)continue;
                    Add(checks,Location(at)+pm+" run "+script);
                }
            }catch(IOException){Partial=true;}
            catch(UnauthorizedAccessException){Partial=true;}
            catch(System.Security.SecurityException){Partial=true;}
            catch(ArgumentException){Partial=true;}
            catch(InvalidOperationException){Partial=true;}
            catch(FormatException){Partial=true;}
            catch(OverflowException){Partial=true;}
        }

        static string Location(string at){return at.Length==0 ? "" : at+" · ";}

        static string[] Visible(List<string> list,int count,int budget){
            int used=0;
            return list.Take(count).TakeWhile(item=>(used+=item.Length)<=budget).ToArray();
        }

        void Scan(string root){
            var files=new List<string>();
            var dirs=new HashSet<string>(Cmp);
            int folders=0,items=0;
            bool usable=false;
            if(!string.IsNullOrWhiteSpace(root)){
                try{
                    if(LocalDirectory(root)){
                        usable=true;
                        // Prefer source, test and documentation folders across all modules
                        // before allowing a single asset subtree to consume the budget.
                        var primary=new Queue<string>();
                        var secondary=new Queue<string>();
                        primary.Enqueue("");
                        while(primary.Count+secondary.Count>0){
                            if(++folders>MaxFolders || items>=MaxItems){Partial=true;break;}
                            Visit(root,(primary.Count>0 ? primary : secondary).Dequeue(),files,dirs,primary,secondary,ref items);
                        }
                    }else Partial=true;
                }catch(IOException){Partial=true;}
                catch(ArgumentException){Partial=true;}
                catch(UnauthorizedAccessException){Partial=true;}
                catch(NotSupportedException){Partial=true;}
                catch(System.Security.SecurityException){Partial=true;}
            }

            var types=new List<string>();
            var entries=new List<string>();
            var docs=new List<string>();
            var tests=new List<string>();
            var checks=new List<string>();
            var hints=new List<string>();
            var sorted=files.OrderBy(s=>s.Count(ch=>ch=='/')).ThenBy(s=>s,Cmp).ToArray();
            var paths=new HashSet<string>(files,Cmp);
            bool unity=paths.Contains("ProjectSettings/ProjectVersion.txt") ||
                dirs.Contains("Assets") && dirs.Contains("ProjectSettings");
            if(unity)Add(types,"Unity");
            int packages=0;
            foreach(string path in sorted){
                string name=Path.GetFileName(path).ToLowerInvariant(),ext=Path.GetExtension(name);
                string at=path.Substring(0,path.Length-name.Length);
                string label=Location(at);
                bool test=IsTest(name,ext,at);
                if(test)Add(tests,path);
                if(IsDoc(name,at))Add(docs,path);
                if(!test && (MainFiles.Contains(name) || ScriptExt.Contains(ext) &&
                    ScriptFiles.Contains(Path.GetFileNameWithoutExtension(name)) ||
                    ext==".uproject" || ext==".unity" && unity || !unity && (ext==".sln" || ext==".slnx")))Add(entries,path);

                if(ext==".cs")Add(hints,"C#");
                else if(ext==".py")Add(hints,"Python");
                else if(ext==".go")Add(hints,"Go");
                else if(ext==".java")Add(hints,"Java");
                else if(ext==".kt")Add(hints,"Kotlin");
                else if(ext==".rb")Add(hints,"Ruby");
                else if(ext==".php")Add(hints,"PHP");
                else if(ext==".swift")Add(hints,"Swift");
                else if(ext==".rs")Add(hints,"Rust");
                else if(ext==".cpp" || ext==".c" || ext==".cc")Add(hints,"C/C++");
                else if(ext==".ts" || ext==".tsx")Add(hints,"TypeScript");
                else if(ScriptExt.Contains(ext))Add(hints,"JavaScript");
                else if(ext==".html")Add(hints,"HTML");
                else if(ext==".ps1")Add(hints,"PowerShell");

                if(name=="package.json"){
                    Add(types,"Node.js");
                    if(packages++<MaxPackages){
                        string manager=paths.Contains(at+"pnpm-lock.yaml") ? "pnpm" :
                            paths.Contains(at+"yarn.lock") ? "yarn" :
                            paths.Contains(at+"bun.lock") || paths.Contains(at+"bun.lockb") ? "bun" : "npm";
                        Package(Path.Combine(root,path),at,manager,paths,entries,checks);
                    }else Partial=true;
                }else if(name=="tsconfig.json")Add(types,"TypeScript");
                else if(name=="pyproject.toml" || name=="requirements.txt" || name=="setup.py" || name=="pytest.ini")
                    Add(types,"Python");
                else if(name=="go.mod"){
                    Add(types,"Go");Add(checks,label+"go test ./...");Add(checks,label+"go build ./...");
                }else if(name=="cargo.toml"){
                    Add(types,"Rust");Add(checks,label+"cargo check");Add(checks,label+"cargo test");
                }else if(name=="cmakelists.txt"){
                    Add(types,"CMake");
                    if(at==""){Add(checks,"cmake -S . -B build");Add(checks,"cmake --build build");}
                }else if(name=="pom.xml"){
                    Add(types,"Maven");Add(checks,label+"mvn test");
                }else if(name=="build.gradle" || name=="build.gradle.kts"){
                    Add(types,"Gradle");Add(checks,label+"gradle test");
                }else if(name=="pubspec.yaml"){
                    Add(types,"Dart");Add(checks,label+"dart analyze");
                }else if(name=="composer.json")Add(types,"PHP");
                else if(name=="gemfile")Add(types,"Ruby");
                else if(name=="project.godot")Add(types,"Godot");
                else if(ext==".uproject")Add(types,"Unreal Engine");
                else if(ext==".vcxproj")Add(types,"Visual C++");
                else if(!unity && (ext==".csproj" || ext==".fsproj" || ext==".vbproj")){
                    Add(types,".NET");
                    if(!test)Add(entries,path);
                    Add(checks,label+(test ? "dotnet test" : "dotnet build"));
                }else if(path.Equals("tests/Check.ps1",StringComparison.OrdinalIgnoreCase))
                    Add(checks,@"powershell -NoProfile -File .\tests\Check.ps1");
            }
            foreach(string path in tests.Where(p=>p.EndsWith(".py",StringComparison.OrdinalIgnoreCase))
                .Concat(sorted.Where(p=>Path.GetFileName(p).Equals("pytest.ini",StringComparison.OrdinalIgnoreCase)))){
                string at=path.Substring(0,path.LastIndexOf('/')+1);
                while(at.Length>0 && !paths.Contains(at+"pyproject.toml") && !paths.Contains(at+"pytest.ini") &&
                    !paths.Contains(at+"requirements.txt") && !paths.Contains(at+"setup.py"))
                    at=at.Substring(0,at.LastIndexOf('/',at.Length-2)+1);
                Add(checks,Location(at)+"python -m pytest");
            }
            foreach(string hint in hints)Add(types,hint);
            if(types.Count==0 && entries.Any(p=>Path.GetExtension(p).StartsWith(".sln",StringComparison.OrdinalIgnoreCase)))
                Add(types,"Visual Studio");

            Types=types.Take(6).ToArray();
            Entries=Visible(entries,5,240);
            Docs=Visible(docs,4,200);
            Tests=Visible(tests,5,240);
            Checks=Visible(checks,6,360);
            Summary=Types.Length>0 ? string.Join(" / ",Types) :
                string.IsNullOrWhiteSpace(root) ? L.Pick("未选择项目","No project selected") :
                !usable ? L.Pick("目录不可用","Folder unavailable") :
                files.Count==0 && dirs.Count==0 && !Partial ? L.Pick("空项目","Empty project") :
                L.Pick("未识别项目类型","Unrecognized project type");
        }
    }
}
