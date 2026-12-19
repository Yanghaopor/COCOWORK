namespace Coco {
    using System;
    using System.Linq;
    using System.Collections.Generic;
    using System.Text;

    internal sealed partial class Company {
        static Employee Copy(Employee p){return Json().Deserialize<Employee>(Json().Serialize(p));}
        List<Employee> BuildChart(Work w,Answer a){
            Require(a.members!=null && a.members.Length>0,L.T("未列出组织成员。"));
            Require(a.members.All(x=>x!=null && x.id!=0) && a.members.Select(x=>x.id).Distinct().Count()==a.members.Length,L.T("方案中的工号无效或重复。"));
            if(w.Kind=="人设")Require(a.members.Length==1 && a.members[0].id==w.Owner,L.T("人设只能针对当前员工。"));
            else{
                Require(Data.Manager==w.Owner,L.T("总经理已变更，请重新安排。"));
                Require(Staff.All(p=>a.members.Any(x=>x.id==p.Id)),L.T("组织方案缺少现有员工，不能应用。"));
                Require(a.members.Count(x=>x.id<0)<=w.Limit,L.T("超过老板设定的增聘上限。"));
            }
            int next=NextId();
            var ids=new Dictionary<int,int>();
            foreach(var x in a.members){
                if(x.id>0){ids.Add(x.id,x.id);continue;}
                while(System.IO.Directory.Exists(PersonDir(next)))next++;
                ids.Add(x.id,next++);
            }
            var proposed=new List<Employee>();
            foreach(var x in a.members){
                var p=x.id>0?Copy(Live(x.id)):new Employee{Id=ids[x.id],Lead=w.Owner};
                if(w.Kind=="架构"){
                    Require(x.id==w.Owner?x.lead==0:ids.ContainsKey(x.lead),L.T("所有人须逐级向总经理汇报。"));
                    p.Lead=x.lead==0?0:ids[x.lead];
                }
                p.Name=x.name;p.Title=x.title;p.Unit=x.unit;p.Trait=x.trait;p.Duties=x.duties;
                ValidateEmployee(p);proposed.Add(p);
            }
            CheckTree(Staff.Where(p=>!ids.ContainsKey(p.Id)).Concat(proposed));
            return proposed;
        }
        void ValidateProposal(Work w,Answer a){
            if(w.Kind=="拆单"){
                Require(a.tasks!=null && a.tasks.Length>0 && a.tasks.Length<=12,L.T("拆单应返回 1–12 个任务。"));
                foreach(var t in a.tasks){
                    Require(t!=null && WorkKinds.Contains(t.kind),L.T("子任务类型错误。"));Live(t.owner);
                    Plain(t.title,100,L.T("标题"));Needed(t.brief,24000,L.T("任务说明"));
                }
            }else BuildChart(w,a);
        }
        void ApplyProposal(Work w){
            var a=Answer.Parse(w.Result,true);
            ValidateProposal(w,a);
            if(w.Kind=="拆单"){
                Require(Data.Folder==w.Project && Data.Rules==w.Rules && w.PrInstructions==Data.Harness && Data.Pr==w.PlanPr,L.T("项目、模式或要求已变化，请重新拆单。"));
                int last=0;
                foreach(var t in a.tasks){
                    var child=NewWork(t.owner,t.kind,t.title,t.brief);
                    child.Parent=w.Id;child.After=last;last=child.Id;
                }
            }else{
                var plan=BuildChart(w,a);
                Require(!plan.Any(p=>RoleInUse(p.Id,w)),
                    L.Pick("方案涉及正在工作的员工，请等当前轮次结束后批准。","Wait for affected employees to finish their current turns before approving."));
                int hires=plan.Count(p=>Get(p.Id)==null);
                if(hires>0)Require(Staff.Count()+hires<=Capacity(),L.T("当前资源不足，无法按方案增聘。请退回缩编或稍后批准。"));
                foreach(var p in plan){
                    var old=Get(p.Id);
                    if(old==null){Register(p);Data.People.Add(p);}
                    else Data.People[Data.People.IndexOf(old)]=p;
                }
                if(w.Kind=="架构")ReRoute();
            }
        }
        // Older ledgers may contain a malformed proposal saved before validation.
        static Answer ReadProposal(string result){
            try{return Answer.Parse(result,true);}
            catch(System.IO.InvalidDataException){return null;}
            catch(InvalidOperationException){return null;}
        }
        public string Report(Work w){
            var b=new StringBuilder();
            b.AppendLine(w+"   ·   "+L.T(w.State)+"   ·   "+Name(w.Owner));
            b.AppendLine(w.Created+"   "+w.LastModel);
            b.AppendLine(w.Project+(w.Pr?"   /   PR":""));
            var next=NextAssignment(w);
            if(next!=null)b.AppendLine(L.Pick("下游  ","Next  ")+NextStepLabel(next)+(w.Closed?"":L.Pick("   ·   本单批准后启动","   ·   Starts after this delivery is approved")));
            if(w.After>0){
                var prior=Job(w.After);
                string label=ValidPredecessor(w,prior)?prior+" · "+L.T(prior.State):
                    "#"+w.After+" · "+L.Pick("记录缺失或不属于本任务组","Missing or outside this task group");
                b.AppendLine(L.T("前置任务  ")+label);
            }
            if(w.BlockedBy>0 && (w.State=="前置终止" || w.State=="前置受阻")){
                var blocker=Job(w.BlockedBy);
                string hint=!ValidPredecessor(w,blocker)?
                    L.Pick("依赖记录异常，请核对任务链。","Check the task chain for a broken dependency."):
                    w.State=="前置终止"?L.Pick("请先处理已终止任务的下一单。","Reassign the first task after the stopped job."):
                    L.Pick("请先恢复上游任务。","Resume the upstream job first.");
                b.AppendLine(L.Pick("阻塞来源  #","Blocked by  #")+w.BlockedBy+"  "+hint);
            }
            b.AppendLine("\r\n"+w.Brief);
            if(w.Error!="")b.AppendLine(L.T("\r\n运行提示\r\n")+w.Error);
            if(!string.IsNullOrEmpty(w.Result) && w.Proposal){
                var a=ReadProposal(w.Result);
                if(a==null)b.AppendLine(L.Pick("原方案内容无效，无法展示。请退回重做。","The stored proposal cannot be displayed. Request a revision."));
                else{
                    b.AppendLine("\r\n"+a.text);
                    if(w.Kind=="拆单" && a.tasks!=null){
                        foreach(var t in a.tasks.Where(x=>x!=null))b.AppendLine("\r\n"+Name(t.owner)+" · "+t.title+"  "+L.T(t.kind)+"\r\n"+t.brief);
                    }else if(a.members!=null){
                        foreach(var x in a.members.Where(x=>x!=null)){
                            var lead=a.members.FirstOrDefault(m=>m!=null && m.id==x.lead);
                            b.AppendLine("\r\n"+(x.id<0?L.T("[增聘] "):"")+x.name+"  ·  "+x.unit+" / "+x.title+"  →  "+(lead==null?L.T("老板"):lead.name));
                            b.AppendLine(x.trait+"\r\n"+x.duties);
                        }
                    }
                }
            }else if(!string.IsNullOrEmpty(w.Result))b.AppendLine("\r\n"+(w.Request?L.T("请示"):L.T("工作结果"))+"\r\n"+w.Result);
            CollaborationSummary(b,w);
            var current=running.FirstOrDefault(r=>r.Job==w);
            if(current!=null){
                string live=EvidenceSection(current);
                if(live!="")b.AppendLine("\r\n"+L.Pick("本轮执行记录","Current run")+"\r\n"+live);
            }
            if(!string.IsNullOrEmpty(w.RunEvidence))b.AppendLine("\r\n"+L.Pick("执行记录","Run history")+"\r\n"+w.RunEvidence.TrimEnd());
            if(w.Evidence!="")b.AppendLine("\r\n"+w.Evidence);
            b.AppendLine(L.T("\r\n流转记录\r\n")+w.Log);
            return b.ToString();
        }
    }
}
