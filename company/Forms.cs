namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Collections.Generic;

    internal sealed partial class Dashboard {
        IEnumerable<Employee> Leaders(int except=0){
            return new[]{new Employee{Id=0,Name="老板"}}.Concat(c.Staff.Where(p=>p.Id!=except));
        }
        void EmployeeForm(int id){
            var p=id==0?new Employee{Title="研发工程师",Trait="细心，讲话直白",Duties="交付可运行的功能，复查边界情况，向上级说明测试结果。",Lead=c.Data.Manager}:
                Company.Json().Deserialize<Employee>(Company.Json().Serialize(c.Live(id)));
            var d=new Sheet(id==0?"招聘员工":"编辑员工  /  "+p.Name,id==0?"确认招聘":"保存","默认加载 humanizer-zh。模型变更从下一次调用生效。");
            var avatar=id==0?d.Choice("原型",c.Catalog.Select(x=>x.Key+"  "+x.Name).ToArray(),1,"工位形象与执行器可以独立选择。"):null;
            var name=d.Text("姓名",p.Name,24);
            var ai=d.Flag("AI 自拟档案",false,"交给 AI 设计姓名、性格和岗位说明，逐级审批后生效。");
            var title=d.Text("职位",p.Title,36);
            var unit=d.Text("部门",p.Unit,36);
            var lead=id!=0 && id==c.Data.Manager?null:d.Person("直属上级",Leaders(id),p.Lead);
            var engine=d.Choice("执行器",AgentRun.Engines,Array.IndexOf(AgentRun.Engines,p.Engine));
            var model=d.Text("模型 ID",p.Model,100,false,"填写当前执行器支持的模型 ID，例如 gpt-6-luna、gpt-6.2-sol。");
            engine.Changed=()=>{model.Text=engine.Display==p.Engine?p.Model:engine.Display=="Codex"?"gpt-6-luna":"";};
            var voice=d.Choice("说话音色",VoiceFx.Names,p.Voice,"左右切换音色，按 T 试听。默认根据工号分配，不随模型改变。");
            d.Preview=()=>Preview(p,voice.Index);
            var trait=d.Text("性格",p.Trait,1200,true);
            var duties=d.Text("岗位提示词",p.Duties,6000,true);
            var memory=d.Text("个人记忆",p.Memory,12000,true,"该员工独享，只用于本人的上下文。");
            d.Submit=()=>{
                if(avatar!=null)p.Avatar=avatar.Display.Substring(0,1);
                if(lead!=null)p.Lead=lead.Id;
                p.Name=ai.On && name.Text.Trim()==""?"新同事"+(c.Data.People.Count+1):name.Text;
                p.Title=title.Text;p.Unit=unit.Text;p.Trait=trait.Text;p.Duties=duties.Text;p.Memory=memory.Text;
                p.Engine=engine.Display;p.Model=model.Text;p.Voice=voice.Index;
                c.Edit(p);
                if(ai.On)c.Assign(p.Id,"人设","自拟档案 · "+p.Name,"保留部门和岗位方向，拟定自然的中文名、具体的个性与工作方法。");
                ShowPerson(p.Id);Toast(ai.On?"已提交自拟档案任务。":"已保存 "+p.Name+" 的档案。");
            };
            form=d;
        }
        void Appoint(){
            var d=new Sheet("任命与授权","确认任命","各部门负责人改向总经理汇报。选老板可收回任命。");
            var lead=d.Person("最高负责人",Leaders(),c.Data.Manager);
            var delegated=d.Flag("授权终审",c.Data.Delegate,"开启后总经理能终审下属成果、执行组织和分工方案。本人开发交付和例外请示仍由老板决定。");
            d.Submit=()=>{c.Appoint(lead.Id,delegated.On);Toast("最高负责人  /  "+c.Name(lead.Id));};
            form=d;
        }
        void Design(){
            Company.Require(c.Data.Manager!=0,"请先按 G 任命总经理。");
            var d=new Sheet("设计组织  /  "+c.Name(c.Data.Manager),"提交构想",
                c.Data.Delegate?"总经理已获授权，方案校验通过后自动执行。":"总经理将提交方案，审批通过后执行。");
            var text=d.Text("公司构想",c.Data.Charter,24000,true,"描述业务、部门、人数、职责和边界。现有员工不会被自动解雇。");
            var count=d.Text("增聘上限","0",2,false,"0 至 20 人。新员工使用 Codex，默认 gpt-6-luna。");
            d.Submit=()=>{
                int n;Company.Require(int.TryParse(count.Text,out n),"请输入人数。");
                ShowWork(c.Assign(c.Data.Manager,"架构","设计公司架构",text.Text,n));
            };
            form=d;
        }
        void Depart(int id){
            var p=c.Live(id);
            int children=c.Staff.Count(a=>a.Lead==id);
            int pending=c.Data.Jobs.Count(w=>w.Owner==id && !w.Closed && !w.Social && !w.Proposal);
            Ask("解雇  /  "+p.Name,children+" 名下属和 "+pending+" 项工作将交给"+c.Name(p.Lead)+
                "。相关运行会停止，已有文件、个人档案、历史消息和审批记录保留。",()=>{
                    c.Fire(id);people.Id=0;people.Detail=false;Toast(p.Name+" 已离职。");
                });
        }
        void ShowWork(Work w){jobs.Id=w.Id;jobs.Scroll=0;jobs.Detail=true;Go(3);Toast("已派给 "+c.Name(w.Owner)+"  /  "+w);}
        void NewTask(int owner=0,bool split=false){
            var d=new Sheet(split?"拆解项目":"新建任务","加入队列",
                split?"负责人提交分工计划，审批通过后依次派工。":c.Data.Pr?"开发在独立工作树执行。":"开发可直接修改项目文件。审批针对交付结果。调研和验证只读。");
            var who=d.Person("负责人",c.Staff,owner==0?c.Data.Manager:owner);
            var kind=split?null:d.Choice("任务类型",Company.WorkKinds);
            var title=d.Text("任务名称","",100);
            var brief=d.Text("任务提示词","",24000,true,"工作目录  "+(c.Data.Folder==""?"未选择，请先按 7 设置项目":c.Data.Folder));
            d.Submit=()=>ShowWork(c.Assign(who.Id,split?"拆单":kind.Display,title.Text,brief.Text));
            form=d;
        }
        void Settings(){
            bool local=c.Space!=null;
            var d=new Sheet(local?"项目设置  /  "+c.Space.Name:"项目与运行设置","保存设置","项目要求只影响新任务。模型调用会消耗额度。");
            Field dir=null;
            if(!local){
                dir=d.Text("项目目录",c.Data.Folder,4096,false,"B 浏览本机目录，或按 Enter 输入绝对路径。只处理人事、沟通时可留空。");
                dir.Folder=true;
            }
            string context=local?"当前目录  "+c.Space.Folder+"\n切换项目请到另一目录运行 coco。\n":"";
            var rules=d.Text("全员项目要求",c.Data.Rules,32000,true,context+"全体员工共享的目标、代码规范、测试命令、禁改范围。");
            var legacy=c.Data.Pr?d.Flag("保留旧交付方式",true,"此账册曾开启 Git 工作树隔离。关闭后新开发任务将直接写入项目。"):null;
            var social=d.Flag("主动聊天",c.Data.Social,"空闲时每半小时最多一组，每天最多四组。实际调用模型，会消耗额度。");
            var audio=d.Choice("程序拟声",VoiceFx.Modes,UI.Limit(c.Data.VoiceMode,0,2),"按拼音和声调生成短音节。按 0 随时静音，员工档案里可单独换音色。");
            var volume=d.Choice("拟声音量",Enumerable.Range(0,11).Select(n=>n*10+"%").ToArray(),UI.Limit(c.Data.VoiceVolume/10,0,10),"仅改变 COCO 的声音，不改系统音量。");
            d.Submit=()=>{
                c.Project(local?c.Space.Folder:dir.Text.Trim().Trim('"'),rules.Text,legacy!=null && legacy.On,c.Data.Harness,social.On);
                c.Data.VoiceMode=audio.Index;c.Data.VoiceVolume=volume.Index*10;c.Save();
                sound.Stop();Toast("设置已保存。");
            };
            form=d;
        }
        void Decision(Work w,string action){
            string caption=action=="revise"?"退回修改":action=="approve"?w.Request?"同意请示":"批准交付":"否决";
            var d=new Sheet(caption+"  /  "+w,caption,
                w.Kind=="架构"?"批准后立即执行组织方案，包括增聘。":w.Kind=="拆单"?"批准后子任务依次执行，开发任务可写文件。":w.Request?"仅在原有权限内重试，不会提升系统权限。":"提交后将通过内部邮件告知员工。");
            var note=d.Text(action=="revise"?"修改要求":"批注","",5000,true);
            d.Submit=()=>{c.Decide(w,action,note.Text);Toast("已处理 "+w);};form=d;
        }
        void HandOff(Work w){
            var d=new Sheet("安排交接  /  "+w,"重新派工",
                w.After>0 && c.Job(w.After).State!="完成"?"前置任务终止后重新派工，将解除这条依赖。":"原任务的项目目录和要求保留。");
            var who=d.Person("新负责人",c.Staff,w.Owner);
            var note=d.Text("交接说明",w.Feedback,6000,true);
            d.Submit=()=>{c.Reassign(w,who.Id,note.Text);Toast("已重新指派。");};form=d;
        }
    }
}
