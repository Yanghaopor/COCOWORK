namespace Coco {
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Map=System.Collections.Generic.Dictionary<string,object>;

    internal sealed class ModelCatalog {
        const int MaxRows=1000, MaxBytes=8*1024*1024;
        public readonly string[] Models;
        public readonly string Source;
        public ModelCatalog(IEnumerable<string> choices,string source){
            Models=choices.Where(Valid).Distinct(StringComparer.Ordinal).Take(MaxRows).ToArray();
            Source=source;
        }
        public static bool Valid(string id){
            return !string.IsNullOrEmpty(id) && id.Length<=100 &&
                Regex.IsMatch(id,@"\A[A-Za-z0-9][A-Za-z0-9_./:+@-]*(?:\[(?:1m|1M)\])?\z");
        }
        static object Get(Map map,string key){return AgentRun.Get(map,key);}
        static string Str(Map map,string key){return AgentRun.Value(map,key);}
        public static IEnumerable<string> Ids(object data){
            var table=data as Map;
            if(table!=null){
                foreach(string key in new[]{"models","data","items","entries","rows","options","result"})
                    if(table.ContainsKey(key))return Ids(table[key]);
                return Enumerable.Empty<string>();
            }
            if(data==null || data is string || !(data is IEnumerable))return Enumerable.Empty<string>();
            return ((IEnumerable)data).Cast<object>().Select(row=>{
                var item=row as Map;
                if(item==null)return row as string;
                string visibility=Str(item,"visibility");
                if(object.Equals(Get(item,"hidden"),true) || object.Equals(Get(item,"enabled"),false) ||
                   visibility!="" && visibility!="list" && visibility!="visible")return null;
                return new[]{"id","slug","model","value","name"}.Select(k=>Str(item,k)).FirstOrDefault(Valid);
            }).Where(Valid).Distinct(StringComparer.Ordinal).Take(MaxRows);
        }
        static object Read(string path){
            using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                Company.Require(stream.Length>0 && stream.Length<=MaxBytes,L.Pick("模型列表为空或超过 8 MiB。","Empty model list or file larger than 8 MiB."));
                using(var reader=new StreamReader(stream))return Company.Json().DeserializeObject(reader.ReadToEnd());
            }
        }
        static string Home(string variable,string folder){
            string dir=Environment.GetEnvironmentVariable(variable);
            return string.IsNullOrWhiteSpace(dir)?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),folder):dir;
        }
        internal static ModelCatalog Settings(string engine,Map config){
            var ids=new List<string>();
            if(engine=="Claude Code"){
                object allowed=Get(config,"availableModels");
                var picker=Get(config,"modelPicker") as Map;
                if(allowed!=null)ids.AddRange(Ids(allowed));
                else{
                    ids.AddRange(Ids(Get(config,"modelPicker")));
                    if(!object.Equals(Get(picker,"replace"),true)){
                        ids.Add(Str(config,"model"));
                        foreach(var name in new[]{"ANTHROPIC_MODEL","ANTHROPIC_CUSTOM_MODEL_OPTION","ANTHROPIC_DEFAULT_SONNET_MODEL",
                                                  "ANTHROPIC_DEFAULT_OPUS_MODEL","ANTHROPIC_DEFAULT_HAIKU_MODEL"}){
                            ids.Add(Environment.GetEnvironmentVariable(name));ids.Add(Str(Get(config,"env") as Map,name));
                        }
                        ids.AddRange(new[]{"sonnet","opus","haiku"});
                    }
                }
                ids.RemoveAll(Ids(Get(config,"deniedModels")).Contains);
            }else{
                ids.Add(Environment.GetEnvironmentVariable("GEMINI_MODEL"));
                ids.Add(Str(Get(config,"model") as Map,"name"));
                var models=Get(config,"modelConfigs") as Map;
                foreach(var key in new[]{"customAliases","aliases","modelDefinitions"}){
                    var entries=Get(models,key) as Map;
                    if(entries!=null)ids.AddRange(entries.Keys);
                }
                ids.AddRange(new[]{"auto","pro","flash","flash-lite"});
            }
            return new ModelCatalog(ids,engine+L.Pick(" · 本机设置和别名"," · settings and aliases"));
        }
        public static ModelCatalog Load(AgentRun run,string engine,string dir){
            if(engine=="Codex"){
                try{
                    var live=run.CodexModels(dir);
                    if(live.Length>0)return new ModelCatalog(live,"Codex · model/list");
                }catch(OperationCanceledException){throw;}
                catch(Exception ex){System.Diagnostics.Debug.WriteLine("Codex model/list: "+ex.GetType().Name);}
                var file=Path.Combine(Home("CODEX_HOME",".codex"),"models_cache.json");
                Company.Require(File.Exists(file),L.Pick("Codex 模型列表不可用，请检查安装与登录。","Codex catalog unavailable. Check your installation and sign-in."));
                return new ModelCatalog(Ids(Read(file)),L.Pick("Codex · 本机缓存，实时列表不可用","Codex · local cache, live list unavailable"));
            }
            if(engine=="Claude Code" || engine=="Gemini CLI"){
                var path=Path.Combine(engine=="Claude Code"?Home("CLAUDE_CONFIG_DIR",".claude"):
                    Path.Combine(Home("GEMINI_CLI_HOME",""),".gemini"),"settings.json");
                return Settings(engine,File.Exists(path)?Read(path) as Map:null);
            }
            Company.Require(engine==AgentRun.Engines[3],L.T("执行器不可用。"));
            var custom=Environment.GetEnvironmentVariable("COCO_HARNESS_MODELS");
            if(!string.IsNullOrWhiteSpace(custom)){
                Company.Require(Path.IsPathRooted(custom) && File.Exists(custom),L.Pick("请检查 COCO_HARNESS_MODELS 文件路径。","Check the COCO_HARNESS_MODELS file path."));
                return new ModelCatalog(Ids(Read(custom)),"Harness · "+Path.GetFileName(custom));
            }
            string exe=AgentRun.CustomExe();
            string reply=run.Run(exe,"--list-models",Path.GetDirectoryName(exe),"",10);
            return new ModelCatalog(Ids(Company.Json().DeserializeObject(reply)),"Harness · --list-models");
        }
    }
}
