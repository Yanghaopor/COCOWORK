namespace Coco {
    using System;
    using System.IO;
    using System.Text;
    using System.Collections;
    using System.Linq;
    using Map=System.Collections.Generic.Dictionary<string,object>;

    // Accept the text fields of Character Card V1/V2/V3. No image decoder,
    // extension, executable macro, remote resource or system prompt is run.
    internal static class CharacterCard {
        const int MaxText=2*1024*1024,MaxPng=32*1024*1024;
        static readonly Encoding Utf8=new UTF8Encoding(false,true);
        static object Get(Map d,string key){
            object v;return d!=null && d.TryGetValue(key,out v)?v:null;
        }
        static string Text(Map d,string key){
            object o=Get(d,key);
            Company.Require(o==null || o is string,L.T("角色卡字段类型错误  /  ")+key);
            return UI.Clean((string)o,true).Trim();
        }
        static uint Big(byte[] data,int off){
            return ((uint)data[off]<<24)|((uint)data[off+1]<<16)|((uint)data[off+2]<<8)|data[off+3];
        }
        static uint Crc(byte[] data,int off,int length){
            uint c=0xFFFFFFFF;
            for(int i=off;i<off+length;i++){
                c^=data[i];
                for(int j=0;j<8;j++)c=(c>>1)^((c&1)==0?0:0xEDB88320);
            }
            return ~c;
        }
        static string PngText(byte[] bytes){
            Company.Require(bytes.Take(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),L.T("无效的 PNG 签名。"));
            string primary=null,legacy=null;
            for(int i=8;i<=bytes.Length-12;){
                uint size=Big(bytes,i);
                Company.Require(size<=bytes.Length-i-12,L.T("PNG 数据块不完整。"));
                string kind=Encoding.ASCII.GetString(bytes,i+4,4);
                int start=i+8,end=start+(int)size;
                if(kind=="IEND")break;
                if(kind=="tEXt" || kind=="iTXt"){
                    int cut=Array.IndexOf(bytes,(byte)0,start,(int)size);
                    if(cut>start && cut-start<=10){
                        string key=Encoding.ASCII.GetString(bytes,start,cut-start);
                        if(key=="chara" || key=="ccv3"){
                            Company.Require(size<=MaxText*2 && Big(bytes,end)==Crc(bytes,i+4,(int)size+4),L.T("角色卡数据过大或校验失败。"));
                            int pos=cut+1;
                            if(kind=="iTXt"){
                                Company.Require(pos+2<=end && bytes[pos]==0,L.T("不支持压缩的 iTXt 角色卡。"));
                                pos+=2;
                                for(int j=0;j<2;j++){
                                    pos=Array.IndexOf(bytes,(byte)0,pos,end-pos)+1;
                                    Company.Require(pos>0,L.T("iTXt 格式错误。"));
                                }
                            }
                            var payload=Encoding.ASCII.GetString(bytes,pos,end-pos);
                            if(key=="ccv3")primary=payload;else legacy=payload;
                        }
                    }
                }
                i=end+4;
            }
            Company.Require(primary!=null || legacy!=null,L.T("没有找到 chara 或 ccv3 角色数据。"));
            var json=Convert.FromBase64String(primary??legacy);
            Company.Require(json.Length<=MaxText,L.T("角色卡文本超过 2 MiB。"));
            return Utf8.GetString(json);
        }
        public static Role Read(string path){
            path=path.Trim().Trim('"');
            Company.Require(Path.IsPathRooted(path) && File.Exists(path),L.T("请输入本机角色卡文件的完整路径。"));
            var ext=Path.GetExtension(path).ToLowerInvariant();
            Company.Require(ext==".json" || ext==".png",L.T("请选择 JSON 或 PNG 角色卡。"));
            string json;
            using(var file=File.OpenRead(path)){
                Company.Require(file.Length>0 && file.Length<=(ext==".png"?MaxPng:MaxText),L.T("文件过大或为空。"));
                using(var reader=new BinaryReader(file)){
                    var bytes=reader.ReadBytes((int)file.Length);
                    json=ext==".png"?PngText(bytes):Utf8.GetString(bytes);
                }
            }
            var outer=Company.Json().DeserializeObject(json.TrimStart('\uFEFF')) as Map;
            var data=Get(outer,"data") as Map??outer;
            var role=new Role{Name=Text(data,"name"),Profile=Text(data,"description"),Trait=Text(data,"personality"),
                Scene=Text(data,"scenario"),Greeting=Text(data,"first_mes"),Examples=Text(data,"mes_example")};
            Company.Require(role.Name!="",L.T("缺少角色名称。"));
            var book=Get(data,"character_book") as Map;
            var entries=Get(book,"entries") as object[];
            if(entries!=null){
                Company.Require(entries.Length<=512,L.T("世界书最多支持 512 项。"));
                foreach(var item in entries){
                    var entry=item as Map;
                    if(entry==null || object.Equals(Get(entry,"enabled"),false))continue;
                    var keys=Get(entry,"keys") as object[]??new object[0];
                    var lore=new Lore{Text=Text(entry,"content"),Always=object.Equals(Get(entry,"constant"),true),
                        Keys=keys.OfType<string>().Where(s=>!string.IsNullOrWhiteSpace(s) && s.Length<128).Take(32).ToArray()};
                    if(lore.Text!="" && (lore.Always || lore.Keys.Length>0))role.Lore.Add(lore);
                }
            }
            return role;
        }
        public static string Export(string home,Role role){
            string dir=Directory.CreateDirectory(Path.Combine(home,"tavern","cards")).FullName;
            string path=Path.Combine(dir,"role-"+role.Id+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".json");
            var data=new {name=role.Name,description=role.Profile,personality=role.Trait,scenario=role.Scene,
                first_mes=role.Greeting,mes_example=role.Examples,creator_notes="",system_prompt="",post_history_instructions="",
                alternate_greetings=new string[0],tags=new string[0],creator="COCO",character_version="1.0",extensions=new Map(),
                character_book=new {extensions=new Map(),entries=role.Lore.Select((l,i)=>new {keys=l.Keys,content=l.Text,constant=l.Always,
                    extensions=new Map(),enabled=true,insertion_order=i}).ToArray()}};
            var json=Company.Json().Serialize(new {spec="chara_card_v2",spec_version="2.0",data=data});
            using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
            using(var w=new StreamWriter(f,Utf8))w.Write(json);
            return path;
        }
    }
}
