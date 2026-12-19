namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;

    internal sealed partial class Company {
        public Work NextAssignment(Work job){
            if(job.Id<=0 || !WorkKinds.Contains(job.Kind))return null;
            return Data.Jobs.FirstOrDefault(next=>next.After==job.Id && !next.Closed && ValidPredecessor(next,job));
        }
        public string NextStepLabel(Work next){
            return "#"+next.Id+"  "+L.T(next.Kind)+"  /  "+Name(next.Owner)+"  /  "+next.Title;
        }

        // Keep dependencies explicit in the final role instructions as well as
        // the context. A review must never wait on the step it has to release.
        void SequenceRule(StringBuilder b,Work w,bool review){
            var next=NextAssignment(w);
            if(next==null)return;
            b.AppendLine(L.Pick("【派工顺序】本单 #","[Dispatch order] This assignment #")+w.Id+
                L.Pick(" 的交付获批后才会解锁下一单 "," must be accepted before the following assignment can run: ")+NextStepLabel(next));
            if(review){
                b.AppendLine(L.Pick(
                    "只审本单范围。批准只认可本单。若本单符合要求，不能因下一单尚未执行而退回。下游独立验收须在批准之后进行，邮件与聊天不能代替验收。发现本单缺陷可退回，若确需改变执行顺序则用 up 请上级决定，不可要求员工先完成被本单阻塞的工作。",
                    "Review this delivery on its own merits. Approval covers only this assignment. A pending downstream check cannot justify a revision. Independent verification follows approval. Chat or mail cannot substitute for it. Return defects in this assignment for revision. If the sequence must change, use up to escalate."));
            }else{
                b.AppendLine(L.Pick(
                    "交付本单并注明下游尚未执行。不代办下游，不向同事索要下一单的命令或结果。若被要求等待下一单，请指出依赖并提交现有成果供审核。不得推测同事已经执行或收到未实际出现的建议。",
                    "Submit this work and state that the next step is pending. Never perform, request or claim downstream results. If asked to wait on that step, explain the dependency and submit the present evidence. Do not invent feedback or results from a teammate."));
            }
        }

        void InvitationContext(StringBuilder b,Work w){
            if(w.CollaborationId<=0 || w.Direct)return;
            var source=Job(w.CollaborationId);
            if(!SameProject(w,source) || !WorkKinds.Contains(source.Kind))return;
            b.AppendLine(L.Pick("【本单相关的内部讨论】只提供意见。能回答的建议要直接给出，明确区分设想和实测，不向同事要求 F6 派工。",
                "[Internal work conversation] Give actionable advice where possible. Distinguish suggestions from actual checks. Do not ask coworkers to create tasks with F6."));
            var next=NextAssignment(source);
            if(next!=null && next.Owner==w.Owner)b.AppendLine(L.Pick(
                "已另有排队工单，待前项通过后再实际执行。不要重复申请。","You already have a separate assignment waiting on its predecessor. Do not request it again. ")+NextStepLabel(next));
        }

        // Only the first response to a work request is on the review path.
        // Ordinary conversation and any further banter keep their normal priority.
        Work CollaboratorReply(Work next){
            if(next.Social || !WorkKinds.Contains(next.Kind))return null;
            return Data.Jobs.FirstOrDefault(reply=>reply.State=="排队" &&
                reply.CollaborationId==next.Id && reply.Peer==next.Owner && reply.Social &&
                SameProject(next,reply) && !running.Any(r=>r.Job.Thread==reply.Thread));
        }

        // Conversation notes follow the author, recipient and thread. A retry
        // cannot acquire memories written in response to later messages.
        void ConversationNotes(StringBuilder b,Work w,Employee p){
            if(!w.Social || w.Thread<=0 || w.Owner!=p.Id)return;
            int count=0;
            for(int i=Data.Jobs.Count-1;i>=0 && count<3;i--){
                var prior=Data.Jobs[i];
                if(prior.Id>=w.Id || prior.Owner!=p.Id || prior.Thread!=w.Thread || prior.Peer!=w.Peer ||
                    prior.Kind!=w.Kind || prior.State!="完成" || string.IsNullOrWhiteSpace(prior.ConversationNote) ||
                    !SameProject(w,prior))continue;
                if(count++==0)b.AppendLine(L.Pick("【本人在这段对话中的私记】仅供回忆。","[Personal notes for this conversation] Context only."));
                b.AppendLine(Cut(prior.ConversationNote,350));
            }
        }

        public Work[] Collaborators(Work w){
            if(w.Id<=0 || !WorkKinds.Contains(w.Kind))return new Work[0];
            var replies=new List<Work>();
            for(int i=Data.Jobs.Count-1;i>=0 && replies.Count<6;i--){
                var reply=Data.Jobs[i];
                if(reply.CollaborationId==w.Id && reply.Social && reply.Peer==w.Owner &&
                    reply.Owner!=w.Owner && SameProject(w,reply))replies.Add(reply);
            }
            return replies.ToArray();
        }
        void CollaborationSummary(StringBuilder b,Work w){
            var replies=Collaborators(w);
            if(replies.Length==0)return;
            b.AppendLine("\r\n"+L.Pick("同事协作","Team feedback"));
            foreach(var reply in replies){
                var post=Data.Posts.FirstOrDefault(m=>m.Id==reply.Thread && m.Job==w.Id &&
                    m.From==w.Owner && m.To==reply.Owner && m.Channel==reply.Kind);
                if(post!=null)b.AppendLine(L.Pick("已发给 ","Sent to ")+Name(reply.Owner)+"  ·  "+Cut(post.Subject,100)+"  "+Excerpt(post.Text,460));
                b.AppendLine(L.T(reply.Kind)+" #"+reply.Id+" · "+Name(reply.Owner)+"  /  "+L.T(reply.State));
                if(reply.State=="完成")b.AppendLine(Excerpt(reply.Result,700));
            }
        }
    }
}
