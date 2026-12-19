namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    internal sealed partial class Company {
        // A follow-up stays bound to the approved delivery, including its worktree.
        // The reviewer cannot accidentally check a different project after a switch.
        public Work PendingCheck(Work prior){
            if(prior==null || prior.Kind!="开发" || prior.State!="完成")return null;
            return Data.Jobs.FirstOrDefault(w=>w.After==prior.Id && w.Kind=="验证" && !w.Closed && ValidPredecessor(w,prior));
        }
        public Work VerifyDelivery(int priorId,int owner,string title,string instructions){
            var prior=Job(priorId);
            Require(prior!=null && prior.State=="完成" && prior.Kind=="开发",
                L.Pick("请先完成并批准开发任务。","Approve the development task first."));
            Require(string.Equals(prior.Project,Data.Folder,StringComparison.OrdinalIgnoreCase),
                L.Pick("请切回原交付所在的项目。","Return to the project that received this delivery."));
            Require(string.IsNullOrEmpty(prior.Folder) || Directory.Exists(prior.Folder),L.T("前序任务工作树已不存在。"));
            Require(PendingCheck(prior)==null,
                L.Pick("这份交付已有验收任务在处理。","An open verification already covers this delivery."));
            var check=NewWork(owner,"验证",title,instructions);
            check.After=prior.Id;check.Parent=prior.Parent;
            check.Record(L.Pick("验收交付 #","Verify delivery #")+prior.Id);
            Save();return check;
        }
    }

    internal sealed partial class Dashboard {
        ProjectBrief brief;
        readonly ListState attention=new ListState(),clues=new ListState();
        bool inspect;
        int briefLeft;
        static bool NeedsHelp(Work w){
            switch(w.State){
                case "失败":case "中断":case "待交接":case "前置受阻":case "前置终止":return true;
                default:return false;
            }
        }
        static int Priority(Work w){
            if(w.State=="待老板")return 0;
            if(NeedsHelp(w))return w.BlockedBy==0?1:2;
            if(w.State=="执行中" || w.State=="审批中")return 3;
            return w.Closed?5:4;
        }
        int reviewRevision=-1;
        Work[] reviewItems;
        Work[] ToReview(){
            if(reviewRevision==c.Revision)return reviewItems;
            var pending=c.Data.Jobs.Where(w=>!w.Closed && (!w.Social || NeedsHelp(w))).OrderBy(Priority).ThenBy(w=>w.Id);
            var done=c.Data.Jobs.Where(w=>w.State=="完成" && !w.Social).OrderByDescending(w=>w.Id).Take(8);
            reviewItems=pending.Concat(done).ToArray();reviewRevision=c.Revision;
            return reviewItems;
        }
        void OpenBrief(){
            brief=ProjectBrief.Inspect(c.Data.Folder);
            clues.Scroll=0;inspect=false;
        }
        void InspectWork(Work w){
            int target=w.State=="待老板"?4:3;
            Go(target);
            if(target==3)taskFilter=0;
            CurrentList.Id=w.Id;CurrentList.Scroll=0;CurrentList.Detail=true;
        }
        void BriefKey(string k){
            if(k=="Esc" || k=="D"){brief=null;return;}
            if(k=="F5"){OpenBrief();return;}
            if(k=="Tab" || k=="Left" || k=="Right"){
                inspect=k=="Tab"?!inspect:k=="Right";return;
            }
            if(k=="T" || k=="R"){Preset(k=="T");return;}
            var work=ToReview();
            if(k=="Y"){
                var text=new[]{UI.One(c.Data.Folder),c.Data.Rules}.Concat(brief.Lines()).Concat(work.Select(w=>
                    "#"+w.Id+"  "+w.Title+"  /  "+L.T(w.State)+"  /  "+c.Name(w.Owner)+(w.BlockedBy>0?"  ←  #"+w.BlockedBy:"")));
                Copy(string.Join(Environment.NewLine,text));return;
            }
            if(inspect){clues.Scroll=Scrolled(clues.Scroll,k);return;}
            int delta=k=="Down"?1:k=="Up"?-1:k=="PgDn"?5:k=="PgUp"?-5:0;
            int item=attention.Pick(work.Select(w=>w.Id).ToArray(),delta);
            if(k=="Enter" && item<work.Length)InspectWork(work[item]);
        }
        void Preset(bool verify,Work prior=null){
            Company.Require(c.Staff.Any(),L.T("请先招聘一位员工。"));
            Company.Require(Directory.Exists(c.Data.Folder),L.T("请在项目设置中先选择工作目录。"));
            var person=c.Staff.FirstOrDefault(p=>verify && (prior==null || p.Id!=prior.Owner) &&
                new[]{"测试","验证","QA","Test","验收"}.Any(s=>p.Title.IndexOf(s,StringComparison.OrdinalIgnoreCase)>=0));
            if(person==null && prior!=null)person=c.Staff.FirstOrDefault(p=>p.Id!=prior.Owner);
            int owner=person==null?c.Data.Manager:person.Id;
            string title=prior!=null?L.Pick("验收 #","Verify #")+prior.Id+"  "+prior.Title:
                verify?L.Pick("项目验收检查","Project checks"):L.Pick("项目摸底与实施建议","Project assessment");
            string body=verify?L.Pick(
                "对照项目要求和已有交付，只读核验关键行为、改动范围和回归风险。先检查可用的本地测试，执行安全且无需写入的检查。逐项说明做了什么、证据、结果和未覆盖项。阻塞时写清原因及下一步。",
                "Check the requirements, scope and regression risks against the delivery. Inspect available tests and run safe, local, read-only checks. Report actions, evidence, results and unverified items. Explain blockers and next steps."):
                L.Pick("只读检查项目入口、模块边界、依赖和现有测试。结合项目要求，找出最影响交付的具体问题，列出文件位置、依据、建议分工与可验证的验收条件。",
                "Inspect entry points, module boundaries, dependencies and tests without changes. Identify the most important issues for this project with file locations, evidence, owners and testable acceptance criteria.");
            if(prior!=null)body+="\r\n"+L.Pick("原交付要求  ","Original assignment  ")+Company.Cut(prior.Brief,4000);
            NewTask(owner,false,body,Company.Cut(title,100),null,verify?"验证":"调研",prior);
        }
        void BriefPage(){
            int h=end-top-3,y=top+3;
            bool split=width>=90;
            int left=split?Math.Max(40,width*47/100):width-4;
            briefLeft=split?left+3:0;
            var work=ToReview();
            int decisions=work.Count(t=>t.State=="待老板"),stuck=work.Count(NeedsHelp);
            b.Tag(2,top,L.Pick("D 工作简报","D Brief"),UI.Red,UI.On,"D");
            b.Heading(15,top,width-26,c.Space!=null?c.Space.Name:Path.GetFileName(c.Data.Folder));
            b.Tag(width-10,top,L.Pick("F5 刷新","F5 Scan"),UI.Field,UI.Text,"F5");
            b.Text(2,top+1,width-4,L.Pick("待决定 ","Decide ")+decisions+"    "+L.Pick("受阻 ","Stuck ")+stuck+
                "    "+L.Pick("处理中 ","Active ")+work.Count(w=>c.Running(w))+"    "+L.Pick("排队 ","Queued ")+work.Count(w=>w.State=="排队"),
                decisions+stuck==0?UI.Hint:UI.Accent);
            if(!inspect || split){
                b.Fill(2,y,left,h,UI.Panel);
                b.Heading(4,y,left-9,L.Pick("优先处理与近期交付","Attention & recent deliveries"),inspect?UI.Dim:UI.Text);
                b.Hot(2,y,left,1,()=>BriefKey("Left"));
                if(work.Length==0)b.Text(4,y+2,left-4,L.Pick("没有待办，按 R 调研项目。","Nothing pending. R to assess."),UI.Dim);
                int step=h>=13?3:2,limit=Math.Max(1,(h-1)/step);
                int selected=attention.Pick(work.Select(j=>j.Id).ToArray());
                attention.Reveal(selected,limit,work.Length);
                for(int i=0;i<limit && i+attention.Top<work.Length;i++){
                    var item=work[i+attention.Top];int at=y+1+i*step;
                    bool active=item.Id==attention.Id && !inspect;
                    if(active){b.Fill(2,at,left-1,2,UI.Selected);b.Fill(2,at,1,2,UI.Red);}
                    b.Heading(4,at,left-5,"#"+item.Id+"   "+item.Title,active?UI.Text:UI.Hint);
                    string state=L.T(item.State)+"  /  "+c.Name(item.Owner);
                    if(item.BlockedBy>0)state+=L.Pick("   等待 #","   Blocked by #")+item.BlockedBy;
                    else if(c.Running(item))state+="  /  "+c.Progress(item);
                    b.Text(4,at+1,left-5,state,UI.State(item.State));
                    b.Hot(2,at,left-1,2,()=>InspectWork(item));
                }
                b.Scroll(1+left,y+1,h-1,work.Length*step,attention.Top*step,n=>{attention.Id=work[n/step].Id;inspect=false;});
            }
            if(split || inspect){
                int x=split?left+4:2,w=width-x-2;
                b.Heading(x,y,w,L.Pick("项目速览","Project overview"),inspect?UI.Accent:UI.Text);
                b.Hot(x,y,w,1,()=>BriefKey("Right"));
                var report=new[]{string.IsNullOrEmpty(c.Data.Folder)?L.T("尚未选择项目"):c.Data.Folder,"",
                    "◆ "+L.Pick("项目要求","Requirements"),string.IsNullOrWhiteSpace(c.Data.Rules)?L.Pick("按 7 填写项目要求","Set requirements with 7"):c.Data.Rules,""};
                var rows=report.Concat(brief.Lines(true));
                Lines(rows.SelectMany(s=>UI.Wrap(s,w-3)),clues,x,y+1,w,h-1);
            }
            b.Keys(2,end,width-4,UI.Canvas,"Tab",inspect?L.Pick("待办","Queue"):L.Pick("项目概览","Overview"),"Y",L.Pick("复制简报","Copy brief"),"7",L.T("项目设置"));
            Hints("Enter",L.T("查看"),"R",L.T("调研"),"T",L.T("验证"),"S",L.T("拆解项目"),"N",L.T("派工"),"Esc",L.T("返回"),"F5",L.Pick("刷新","Refresh"));
        }
    }
}
