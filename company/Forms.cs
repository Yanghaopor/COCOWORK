namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Collections.Generic;

    internal sealed partial class Dashboard {
        IEnumerable<Employee> Leaders(int except=0){
            return new[]{new Employee{Id=0,Name=L.T("老板")}}.Concat(c.Staff.Where(p=>p.Id!=except));
        }
        void EmployeeForm(int id){
            var p=id==0?new Employee{Title=L.T("研发工程师"),Trait=L.T("细心，讲话直白"),Duties=L.T("交付可运行的功能，复查边界情况，向上级说明测试结果。"),Lead=c.Data.Manager}:
                CopyOf(c.Live(id));
            var d=new Sheet(id==0?L.T("招聘员工"):L.T("编辑员工  /  ")+p.Name,id==0?L.T("确认招聘"):L.T("保存"),L.T("默认加载 humanizer-zh。模型变更从下一次调用生效。"));
            var avatar=id==0?d.Choice(L.T("原型"),c.Catalog.Select(x=>x.Key+"  "+x.Name).ToArray(),1,L.T("工位形象与执行器可以独立选择。")):null;
            var name=d.Text(L.T("姓名"),p.Name,24);
            var ai=d.Flag(L.T("AI 自拟档案"),false,L.T("交给 AI 设计姓名、性格和岗位说明，逐级审批后生效。"));
            var title=d.Text(L.T("职位"),p.Title,36);
            var unit=d.Text(L.T("部门"),p.Unit,36);
            var lead=id!=0 && id==c.Data.Manager?null:d.Person(L.T("直属上级"),Leaders(id),p.Lead);
            var engine=d.Choice(L.T("执行器"),AgentRun.Engines,Array.IndexOf(AgentRun.Engines,p.Engine));
            var model=ModelField(d,engine,p.Model);
            var voice=d.Choice(L.T("说话音色"),VoiceFx.Names,p.Voice,L.T("左右切换音色，按 T 试听。默认根据工号分配，不随模型改变。"));
            d.Preview=()=>Preview(p,voice.Index);
            var trait=d.Text(L.T("性格"),p.Trait,1200,true);
            var duties=d.Text(L.T("岗位提示词"),p.Duties,6000,true);
            var memory=d.Text(L.T("个人记忆"),p.Memory,12000,true,L.T("该员工独享，只用于本人的上下文。"));
            var initial=CopyOf(p);
            d.Submit=()=>{
                if(id!=0){
                    var live=c.Live(id);
                    // Preserve changes from replies and approved proposals received during editing.
                    if(name.Text==initial.Name)name.Text=live.Name;
                    if(title.Text==initial.Title)title.Text=live.Title;
                    if(unit.Text==initial.Unit)unit.Text=live.Unit;
                    if(trait.Text==initial.Trait)trait.Text=live.Trait;
                    if(duties.Text==initial.Duties)duties.Text=live.Duties;
                    if(memory.Text==initial.Memory)memory.Text=live.Memory;
                    else if(live.Memory!=initial.Memory && live.Memory.StartsWith(initial.Memory,StringComparison.Ordinal)){
                        var added=live.Memory.Substring(initial.Memory.Length).Trim();
                        if(!memory.Text.Contains(added))memory.Text=(memory.Text+"\r\n"+added).Trim();
                    }
                    p.Mood=live.Mood;p.Stress=live.Stress;
                    if(lead==null || lead.Id==initial.Lead)p.Lead=live.Lead;
                }
                if(avatar!=null)p.Avatar=avatar.Display.Substring(0,1);
                if(lead!=null && (id==0 || lead.Id!=initial.Lead))p.Lead=lead.Id;
                p.Name=ai.On && name.Text.Trim()==""?L.T("新同事")+(c.Data.People.Count+1):name.Text;
                p.Title=title.Text;p.Unit=unit.Text;p.Trait=trait.Text;p.Duties=duties.Text;p.Memory=memory.Text;
                p.Engine=engine.Display;p.Model=model.Text;p.Voice=voice.Index;
                c.Edit(p);
                if(ai.On)c.Assign(p.Id,"人设",L.T("自拟档案 · ")+p.Name,L.T("保留部门和岗位方向，拟定自然的中文名、具体的个性与工作方法。"));
                ShowPerson(p.Id);Toast(ai.On?L.Pick("自拟档案已排队，完成后请按 4 查看审批。","Profile queued. Press 4 to review it when ready."):L.T("已保存 ")+p.Name+L.T(" 的档案。"));
            };
            form=d;
        }
        void Appoint(){
            var d=new Sheet(L.T("任命与授权"),L.T("确认任命"),L.T("各部门负责人改向总经理汇报。选老板可收回任命。"));
            var lead=d.Person(L.T("最高负责人"),Leaders(),c.Data.Manager);
            var delegated=d.Flag(L.T("授权终审"),c.Data.Delegate,L.T("开启后总经理能终审下属成果、执行组织和分工方案。本人开发交付和例外请示仍由老板决定。"));
            d.Submit=()=>{c.Appoint(lead.Id,delegated.On);Toast(L.T("最高负责人  /  ")+c.Name(lead.Id));};
            form=d;
        }
        void Design(){
            Company.Require(c.Data.Manager!=0,L.T("请先按 G 任命总经理。"));
            var d=new Sheet(L.T("设计组织  /  ")+c.Name(c.Data.Manager),L.T("提交构想"),
                c.Data.Delegate?L.T("总经理已获授权，方案校验通过后自动执行。"):L.T("总经理将提交方案，审批通过后执行。"));
            var text=d.Text(L.T("公司构想"),c.Data.Charter,24000,true,L.T("描述业务、部门、人数、职责和边界。现有员工不会被自动解雇。"));
            var count=d.Text(L.T("增聘上限"),"0",2,false,L.T("0 至 20 人。新员工使用 Codex，默认 gpt-6-luna。"));
            d.Submit=()=>{
                int n;Company.Require(int.TryParse(count.Text,out n),L.T("请输入人数。"));
                ShowWork(c.Assign(c.Data.Manager,"架构",L.T("设计公司架构"),text.Text,n));
            };
            form=d;
        }
        void Depart(int id){
            var p=c.Live(id);
            int children=c.Staff.Count(a=>a.Lead==id);
            int pending=c.Data.Jobs.Count(w=>w.Owner==id && !w.Closed && !w.Social && !w.Proposal);
            Ask(L.T("解雇  /  ")+p.Name,children+L.T(" 名下属和 ")+pending+L.T(" 项工作将交给")+c.Name(p.Lead)+
                L.T("。相关运行会停止，已有文件、个人档案、历史消息和审批记录保留。"),()=>{
                    c.Fire(id);people.Id=0;people.Detail=false;Toast(p.Name+L.T(" 已离职。"));
                });
        }
        void ShowWork(Work w){taskFilter=0;jobs.Id=w.Id;jobs.Scroll=0;jobs.Detail=true;Go(3);Toast(L.T("已派给 ")+c.Name(w.Owner)+"  /  "+w);}
        static string MessageTitle(string subject,string message){
            if(!string.IsNullOrWhiteSpace(subject))return UI.Fit(UI.One(subject),100);
            string line=message.Trim().Split(new[]{'\r','\n'},2)[0];
            int stop=line.IndexOfAny(new[]{'，','。','！','？','：',',','!','?'});
            if(stop>=6)line=line.Substring(0,stop);
            return UI.Fit(UI.One(line),42);
        }
        void NewTask(int owner=0,bool split=false,string message=null,string subject="",Action submitted=null,string preset="",Work prior=null){
            if(owner!=0)c.Live(owner);
            bool convert=message!=null && preset=="",prepared=preset!="";
            var d=new Sheet(prepared?L.Pick("确认派工","Review assignment"):convert?L.Pick("转为任务","Create task"):split?L.T("拆解项目"):L.T("新建任务"),L.T("加入队列"),
                split?L.T("负责人提交分工计划，审批通过后依次派工。"):c.Data.Pr?L.T("开发在独立工作树执行。"):L.T("开发可直接修改项目文件。审批针对交付结果。调研和验证只读。"));
            var who=d.Person(L.T("负责人"),c.Staff,owner==0?c.Data.Manager:owner);
            var kind=split?null:d.Choice(L.T("任务类型"),prepared?new[]{L.T(preset)}:Company.WorkKinds,convert?Array.IndexOf(Company.WorkKinds,"调研"):0);
            var title=d.Text(L.T("任务名称"),prepared?subject:convert?MessageTitle(subject,message):"",100);
            var brief=d.Text(L.T("任务提示词"),message??"",24000,true,L.T("工作目录  ")+(c.Data.Folder==""?L.T("未选择，请先按 7 设置项目"):c.Data.Folder));
            if(convert){
                d.Parent=form;d.At=1;
                d.Note=L.Pick("调研、验证只读。开发可写入项目。请核对任务内容，按 F2 才会派工，Esc 返回会话。",
                    "Research and verification are read-only. Development can write files. F2 queues this task. Esc returns to the conversation.");
            }
            if(prepared)d.Note=L.Pick("只读任务。按 F2 确认派工，Esc 取消。","Read-only task. F2 to assign, Esc to cancel.");
            d.Submit=()=>{
                var job=prior==null?c.Assign(who.Id,split?"拆单":prepared?preset:kind.Display,title.Text,brief.Text):
                    c.VerifyDelivery(prior.Id,who.Id,title.Text,brief.Text);
                if(submitted!=null)submitted();
                ShowWork(job);
            };
            form=d;
        }
        void Settings(){
            bool local=c.Space!=null;
            var d=new Sheet(local?L.T("项目设置  /  ")+c.Space.Name:L.T("项目与运行设置"),L.T("保存设置"),L.T("项目要求只影响新任务。模型调用会消耗额度。"));
            Field dir=null;
            if(!local){
                dir=d.Text(L.T("项目目录"),c.Data.Folder,4096,false,L.T("B 浏览本机目录，或按 Enter 输入绝对路径。只处理人事、沟通时可留空。"));
                dir.Folder=true;
            }
            string context=local?L.T("当前目录  ")+c.Space.Folder+L.T("\n切换项目请到另一目录运行 coco。\n"):"";
            var rules=d.Text(L.T("全员项目要求"),c.Data.Rules,32000,true,context+L.T("全体员工共享的目标、代码规范、测试命令、禁改范围。"));
            var legacy=c.Data.Pr?d.Flag(L.T("保留旧交付方式"),true,L.T("此账册曾开启 Git 工作树隔离。关闭后新开发任务将直接写入项目。")):null;
            var social=d.Flag(L.T("主动聊天"),c.Data.Social,L.T("空闲时每半小时最多一组，每天最多四组。实际调用模型，会消耗额度。"));
            var audio=d.Choice(L.T("程序拟声"),VoiceFx.Modes,UI.Limit(c.Data.VoiceMode,0,2),L.T("按拼音和声调生成短音节。按 0 随时静音，员工档案里可单独换音色。"));
            var volume=d.Choice(L.T("拟声音量"),Enumerable.Range(0,11).Select(n=>n*10+"%").ToArray(),UI.Limit(c.Data.VoiceVolume/10,0,10),L.T("仅改变 COCO 的声音，不改系统音量。"));
            d.Submit=()=>{
                c.Project(local?c.Space.Folder:dir.Text.Trim().Trim('"'),rules.Text,legacy!=null && legacy.On,c.Data.Harness,social.On);
                c.Data.VoiceMode=audio.Index;c.Data.VoiceVolume=volume.Index*10;c.Save();
                sound.Stop();Toast(L.T("设置已保存。"));
            };
            form=d;
        }
        void Decision(Work w,string action){
            string caption=action=="revise"?L.T("退回修改"):action=="approve"?w.Request?L.T("同意请示"):L.T("批准交付"):L.T("否决");
            var d=new Sheet(caption+"  /  "+w,caption,
                w.Kind=="架构"?L.T("批准后立即执行组织方案，包括增聘。"):w.Kind=="拆单"?L.T("批准后子任务依次执行，开发任务可写文件。"):w.Request?L.T("仅在原有权限内重试，不会提升系统权限。"):L.T("提交后将通过内部邮件告知员工。"));
            var next=c.NextAssignment(w);
            if(action=="approve" && !w.Request && next!=null)d.Note=
                L.Pick("批准本单将解锁下一项  ","Approval will release the next assignment  ")+c.NextStepLabel(next);
            var note=d.Text(action=="revise"?L.T("修改要求"):L.T("批注"),"",5000,true);
            d.Submit=()=>{c.Decide(w,action,note.Text);Toast(L.T("已处理 ")+w);};form=d;
        }
        void HandOff(Work w){
            var previous=w.After>0?c.Job(w.After):null;
            var d=new Sheet(L.T("安排交接  /  ")+w,L.T("重新派工"),
                previous!=null && (previous.State=="取消" || previous.State=="否决")?L.T("前置任务终止后重新派工，将解除这条依赖。"):L.T("原任务的项目目录和要求保留。"));
            var who=d.Person(L.T("新负责人"),c.Staff,w.Owner);
            var note=d.Text(L.T("交接说明"),w.Feedback,6000,true);
            d.Submit=()=>{c.Reassign(w,who.Id,note.Text);Toast(L.T("已重新指派。"));};form=d;
        }
    }
}
