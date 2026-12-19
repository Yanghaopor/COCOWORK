namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    internal sealed partial class Company {
        bool RoleInUse(int id,Work except=null) {
            return running.Any(turn=>turn.Job!=except && (turn.EmployeeId==id || turn.Job.Owner==id));
        }

        static bool Stalled(Work w) {
            return w.State=="失败" || w.State=="中断" || w.State=="待交接";
        }

        static bool ValidPredecessor(Work w,Work prior) {
            return SameProject(w,prior) && w.Parent==prior.Parent &&
                WorkKinds.Contains(w.Kind) && WorkKinds.Contains(prior.Kind);
        }

        bool Ready(Work w) {
            if(w.After==0)return true;
            var prior=Job(w.After);
            return ValidPredecessor(w,prior) && prior.State=="完成";
        }

        static Work CopyDelivery(Work w) {
            return new Work{Id=w.Id,Pr=w.Pr,Branch=w.Branch,Project=w.Project,Folder=w.Folder,Base=w.Base,PatchHash=w.PatchHash};
        }

        Round CreateRound(Work w,Employee p,AgentRun run) {
            var turn=new Round{Job=w,Runner=run,EmployeeId=p.Id,
                Performer=(w.Reviewer==0?L.Pick("执行人","Worker"):L.Pick("审批人","Reviewer"))+" #"+p.Id+" "+p.Name};
            if(w.Reviewer==0 && WorkKinds.Contains(w.Kind))turn.Contacts=new HashSet<int>(Staff.Select(person=>person.Id));
            // The worker owns its PR metadata until the UI accepts the response.
            if(w.Pr)turn.Patch=CopyDelivery(w);
            return turn;
        }

        Work BindWorktree(Work w,ref string dir) {
            if(w.After!=0) {
                var prior=Job(w.After);
                Require(ValidPredecessor(w,prior) && prior.State=="完成",L.T("请先完成前置任务。"));
                if(prior.Pr || !string.IsNullOrEmpty(prior.Folder)) {
                    Require(Directory.Exists(prior.Folder),L.T("前序任务工作树已不存在。"));
                    w.Folder=prior.Folder;w.Branch=prior.Branch;w.Base=prior.Base;
                    dir=w.Folder;
                }
            }
            if(w.Pr) {
                // A request for direction may precede the first deliverable.
                if(w.Reviewer==0 || w.Request)return null;
                Require(Directory.Exists(w.Folder),L.T("前序任务工作树已不存在。"));
                dir=w.Folder;
                return CopyDelivery(w);
            }
            if(string.IsNullOrEmpty(w.Folder))return null;
            // Read-only checks can inherit the tree through other read-only
            // tasks. Only the originating development job owns its patch.
            var source=w;
            var seen=new HashSet<int>{w.Id};
            string missing=L.Pick("找不到对应的已批准交付，未启动核验。","No matching approved delivery. Review not started.");
            while(!source.Pr) {
                var prior=Job(source.After);
                Require(source.Kind!="开发" && ValidPredecessor(source,prior) && prior.State=="完成" && seen.Add(prior.Id),missing);
                source=prior;
            }
            Require(source.Kind=="开发" && string.Equals(dir,source.Folder,StringComparison.OrdinalIgnoreCase) &&
                source.Branch==w.Branch && source.Base==w.Base,missing);
            return CopyDelivery(source);
        }

        // A dependency never changes implicitly. Recoverable failures are distinct
        // from a cancellation or rejection that needs an explicit new assignment.
        void SyncDependencies() {
            if(!Data.Jobs.Any(w=>w.After!=0 && !w.Closed))return;
            var jobs=Data.Jobs.ToDictionary(w=>w.Id);
            foreach(var w in Data.Jobs) {
                if(w.After==0 || (w.State!="排队" && w.State!="前置终止" && w.State!="前置受阻"))continue;
                int id=w.After,blocker=0;
                string state="排队";
                var seen=new HashSet<int>{w.Id};
                while(id!=0) {
                    Work prior;
                    if(!seen.Add(id) || !jobs.TryGetValue(id,out prior) || !ValidPredecessor(w,prior)) {
                        blocker=id;state="前置受阻";break;
                    }
                    if(prior.State=="完成")break;
                    if(prior.Closed || Stalled(prior)) {
                        blocker=id;state=prior.Closed?"前置终止":"前置受阻";break;
                    }
                    id=prior.After;
                }
                if(w.BlockedBy==blocker && w.State==state)continue;
                w.BlockedBy=blocker;
                w.State=state;
                if(blocker==0)w.Record(L.Pick("上游已恢复，仍按原顺序执行。","Upstream resumed. Original order retained."));
                else w.Record(L.T(state)+" · #"+blocker);
            }
        }

        // Ledgers created before Reviewed existed only have the current reviewer.
        // Recover the prefix before changing any reporting lines.
        void RestoreReviews() {
            foreach(var w in Data.Jobs) {
                if(w.Reviewed==null)w.Reviewed=new List<int>();
                if(w.Closed || w.Reviewer==0 || w.Reviewed.Count!=0)continue;
                var owner=Get(w.Owner);
                if(owner==null || !owner.Active)continue;
                int superior=owner.Lead;
                var prefix=new List<int>();
                while(superior!=0 && superior!=w.Reviewer) {
                    prefix.Add(superior);
                    superior=Live(superior).Lead;
                }
                if(superior==w.Reviewer)w.Reviewed=prefix;
            }
        }

        int NextReviewer(Work w) {
            int id=Live(w.Owner).Lead;
            while(id!=0 && w.Reviewed.Contains(id))id=Live(id).Lead;
            return id;
        }

        void ReRoute() {
            // Never demote a submission already escalated to the boss. A failed
            // review stays stopped unless its assigned reviewer actually changed.
            foreach(var w in Data.Jobs.Where(j=>!j.Closed && !j.Social && j.Reviewer!=0 &&
                (j.State=="待上级" || Stalled(j)))) {
                int next=NextReviewer(w);
                if(next!=w.Reviewer) {
                    w.Error="";
                    Route(w,next);
                }
            }
        }

        void ValidateReply(Work w,Answer a) {
            Require(a!=null,L.Pick("未收到有效回复。","No valid answer received."));
            a.text=Needed(a.text,50000,L.T("回复"));
            Require(Ready(w),L.T("请先完成前置任务。"));
            if(w.Reviewer!=0) {
                Require((w.State=="待上级" || w.State=="审批中") && NextReviewer(w)==w.Reviewer,
                    L.Pick("审批人已变更，请按当前汇报线重新送审。","The reviewer changed. Follow the current reporting line."));
                Require(a.decision=="approve" || a.decision=="revise" || a.decision=="up",
                    L.T("审批结果应为 approve、revise 或 up。"));
                if(a.decision=="revise" && w.Revisions<2)Needed(a.text,10000,L.T("修改要求"));
                return;
            }
            Require(w.State=="排队" || w.State=="执行中",L.Pick("这项任务已不接受交付。","This job no longer accepts a submission."));
            if(w.Social || w.Proposal) {
                Require(string.IsNullOrEmpty(a.decision) || a.decision=="done",
                    L.Pick("这类回复不能代替审批。","This reply cannot grant approval."));
                if(w.Proposal)ValidateProposal(w,a);
                else if(w.Peer!=0)Live(w.Peer);
                return;
            }
            Require(a.decision=="done" || a.decision=="request",L.T("请让员工明确说明已完成或需请示。"));
            if(!string.IsNullOrWhiteSpace(a.mail) || !string.IsNullOrWhiteSpace(a.chat)) {
                Require(a.to>0 && a.to!=w.Owner,L.T("请选两位不同的同事。"));
                var recipient=Get(a.to);
                Require(recipient!=null && (recipient.Active || running.Any(turn=>turn.Job==w &&
                    turn.Contacts!=null && turn.Contacts.Contains(a.to))),L.T("请先选择在职员工。"));
                if(!string.IsNullOrWhiteSpace(a.mail) && !string.IsNullOrWhiteSpace(a.subject))
                    a.subject=Plain(a.subject,100,L.T("主题"));
            }
        }

        static string EvidenceSection(Round turn) {
            string detail=turn.Runner.EvidenceDetail;
            if(detail=="")return "";
            return turn.Performer+"  ·  "+turn.Job.LastModel+"\r\n"+detail;
        }

        static void ArchiveEvidence(Round turn) {
            string section=EvidenceSection(turn);
            if(section=="")return;
            var w=turn.Job;
            w.RunEvidence+=Now+"  "+section+"\r\n\r\n";
            w.Record(turn.Performer+"  ·  "+turn.Runner.EvidenceSummary);
        }
    }
}
