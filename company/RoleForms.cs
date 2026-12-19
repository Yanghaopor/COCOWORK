namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Collections.Generic;

    internal sealed partial class Dashboard {
        static T CopyOf<T>(T data){return Company.Json().Deserialize<T>(Company.Json().Serialize(data));}
        void StoryForm(bool create,bool fork=false){
            tavern.Idle();
            var s=create?new Story():CopyOf(tavern.Room);
            string mode=create?L.T("新故事"):fork?L.T("另存剧情分支"):L.T("场景与 RP Harness");
            var d=new Sheet(mode,L.T("保存"),L.T("玩家和角色均为成年人。这里的资料不会进入公司或开发项目。"));
            var title=d.Text(L.T("故事名"),s.Title+(fork?L.T(" · 分支"):""),80);
            var player=d.Text(L.T("我的名字"),s.Player,40);
            var persona=d.Text(L.T("我的人设"),s.Persona,8000,true,L.T("例如旅店常客、外乡医生，或只用自己的名字。"));
            var world=d.Text(L.T("世界与场景"),s.World,20000,true,L.T("在这里定义地点、时代、人物关系和当前处境。"));
            var rules=d.Text(L.T("导演提示词"),s.Direction,12000,true,L.T("RP Harness 会将它与角色卡、世界书、记忆、近期对话一起交给当前角色。"));
            var memo=d.Text(L.T("剧情备忘"),s.Memo,12000,true,L.T("所有登场角色共享。可长期保留线索、约定和关系变化。"));
            var replies=d.Choice(L.T("每轮接话人数"),new[]{L.T("1 人"),L.T("2 人"),L.T("3 人"),L.T("4 人")},s.Replies-1,L.T("从选中的角色或 @提到的人开始，每人每轮只接一次，按实际出场人数封顶。"));
            d.Submit=()=>{
                s.Title=Company.Plain(title.Text,80,L.T("故事名"));s.Player=Company.Plain(player.Text,40,L.T("名字"));
                Company.Require(!s.OnStage.Any(r=>r.Name==s.Player),L.T("玩家和角色不能同名。"));
                s.Persona=persona.Text;s.World=world.Text;s.Direction=rules.Text;s.Memo=memo.Text;s.Replies=replies.Index+1;
                if(create || fork)tavern.AddStory(s);
                else{tavern.Book.Stories[tavern.Book.Index]=s;tavern.Save();}
                NewScene();Toast(create?L.T("按 A 自建角色，或按 I 导入角色卡。"):L.T("已保存  /  ")+s.Title);
            };
            form=d;
        }
        void SwitchStory(){
            tavern.Idle();
            var d=new Sheet(L.T("我的故事"),L.T("进入"),L.T("各存档独立保留剧情、角色、记忆和候选回话。"));
            var pick=d.Choice(L.T("选择故事"),tavern.Book.Stories.Select((s,i)=>(i+1)+"  "+s.Title+"   /   "+s.Turns.Count+L.T(" 条")).ToArray(),tavern.Book.Index);
            d.Submit=()=>{tavern.Switch(pick.Index);NewScene();};form=d;
        }
        void RoleForm(Role existing=null,bool imported=false){
            tavern.Idle();
            var role=existing==null?new Role():CopyOf(existing);
            var d=new Sheet(existing==null?L.T("添加角色"):imported?L.T("核对角色卡"):L.T("编辑角色  /  ")+role.Name,L.T("保存角色"),
                L.T("角色卡独立保存。按 T 试听音色。仅将场景信息交给角色，不派工。"));
            var staff=c.Staff.ToList();
            var source=existing==null && staff.Count>0?d.Choice(L.T("参考员工"),new[]{L.T("自定义")}.Concat(staff.Select(p=>p.ToString())).ToArray(),0,
                L.T("只复制姓名、形象、性格、职位、执行器、模型和音色，之后互不影响。")):null;
            var name=d.Text(L.T("姓名"),role.Name,40);
            var avatar=d.Choice(L.T("像素形象"),c.Catalog.Select(x=>x.Name).ToArray(),c.Catalog.FindIndex(a=>a.Key.ToString()==role.Avatar));
            var profile=d.Text(L.T("人物设定"),role.Profile,24000,true);
            var trait=d.Text(L.T("性格"),role.Trait,12000,true);
            var scene=d.Text(L.T("角色场景"),role.Scene,16000,true);
            var greet=d.Text(L.T("开场白"),role.Greeting,16000,true,L.T("角色首次入场时显示，支持 {{user}} 和 {{char}}。"));
            var examples=d.Text(L.T("对话示例"),role.Examples,24000,true);
            var notes=d.Text(L.T("角色私记"),role.Notes,12000,true,L.T("只对当前角色可见，导出卡片时不包含。"));
            var engine=d.Choice(L.T("执行器"),AgentRun.Engines,Array.IndexOf(AgentRun.Engines,role.Engine));
            var model=ModelField(d,engine,role.Model);
            var voice=d.Choice(L.T("说话音色"),VoiceFx.Names,role.Voice,L.T("左右切换，T 试听。"));
            d.Preview=()=>Preview(role.Actor(),voice.Index);
            if(source!=null)source.Changed=()=>{
                var member=source.Index==0?new Employee():staff[source.Index-1];
                name.Text=member.Name;profile.Text=member.Title;trait.Text=member.Trait;
                avatar.Index=c.Catalog.FindIndex(a=>a.Key.ToString()==member.Avatar);
                voice.Index=member.Voice;engine.Select(Array.IndexOf(AgentRun.Engines,member.Engine));model.Text=member.Model;
            };
            d.Submit=()=>{
                role.Name=name.Text;role.Profile=profile.Text;role.Trait=trait.Text;role.Scene=scene.Text;
                role.Greeting=greet.Text;role.Examples=examples.Text;role.Notes=notes.Text;
                role.Avatar=c.Catalog[avatar.Index].Key.ToString();role.Engine=engine.Display;role.Model=model.Text;role.Voice=voice.Index;
                bool first=role.Id==0;
                tavern.AddRole(role);roleScroll=0;listenAt=-1;
                if(first && !string.IsNullOrWhiteSpace(role.Greeting))PlayTurn(tavern.Room.Last,false);
                Toast(L.T("已保存角色  /  ")+role.Name);
            };
            form=d;
        }
        void ImportCard(){
            tavern.Idle();
            var d=new Sheet(L.T("导入角色卡"),L.T("预览"),L.T("选择本机 JSON 或 PNG。仅载入角色文本和世界书，原始文件保持不变。"));
            var path=d.Text(L.T("角色卡路径"),"",4096);path.File=true;
            d.Submit=()=>RoleForm(CharacterCard.Read(path.Text),true);form=d;
        }
        void CastForm(){
            tavern.Idle();
            var roles=tavern.Room.Cast;
            Company.Require(roles.Count>0,L.T("还没有角色。"));
            var d=new Sheet(L.T("安排出场"),L.T("确认"),L.T("退场只会停止该角色接话，先前的发言仍在。随时可以再次出场。"));
            var pick=d.Choice(L.T("选择角色"),roles.Select(r=>r.Name+(r.Away?L.T("  ·  已退场"):L.T("  ·  在场"))).ToArray(),roles.IndexOf(tavern.Room.Current));
            var active=d.Flag(L.T("出场"),!roles[pick.Index].Away);
            pick.Changed=()=>active.Index=roles[pick.Index].Away?0:1;
            d.Submit=()=>{
                var r=roles[pick.Index];
                Company.Require(!active.On || !roles.Any(other=>other!=r && !other.Away && other.Name==r.Name) && tavern.Room.Player!=r.Name,L.T("在场人员中有同名角色。"));
                r.Away=!active.On;
                if(active.On)tavern.Room.Selected=r.Id;
                tavern.Save();Toast(r.Name+(r.Away?L.T(" 已退场"):L.T(" 已出场")));
            };form=d;
        }
    }
}
