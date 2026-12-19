namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    internal sealed partial class Dashboard {
        readonly ListState people=new ListState(),jobs=new ListState(),reviews=new ListState();
        ListState CurrentList {get{return page==2?people:page==3?jobs:reviews;}}
        const int SplitAt=76;
        int ListWidth {get{return width<SplitAt?width:Math.Min(42,Math.Max(24,width*28/100));}}
        sealed class Row {
            public int Id,Color;
            public string Title,Subtitle;
        }
        void BuildTree(List<Row> rows,int lead,int depth){
            foreach(var p in c.Staff.Where(a=>a.Lead==lead)){
                var pad=new string(' ',Math.Min(10,depth*2));
                rows.Add(new Row{Id=p.Id,Title=pad+(depth==0?"":"└ ")+p.Name+"  /  "+p.Title,
                    Subtitle=pad+"#"+p.Id+"   "+p.Unit+"  →  "+c.Name(p.Lead),Color=c.Data.Manager==p.Id?UI.Accent:UI.Text});
                BuildTree(rows,p.Id,depth+1);
            }
        }
        Row[] Rows(){
            if(page==2){
                var rows=new List<Row>();BuildTree(rows,0,0);
                rows.AddRange(c.Data.People.Where(p=>!p.Active).Select(p=>new Row{Id=p.Id,Title=p.Name+L.T("   已离职"),Subtitle=p.Left,Color=UI.Dim}));
                return rows.ToArray();
            }
            return c.Data.Jobs.Where(j=>page==3 || j.State=="待老板" || j.State=="审批中" || j.State=="待上级")
                .OrderByDescending(j=>page==4 && j.State=="待老板").ThenByDescending(j=>j.Id)
                .Select(j=>new Row{Id=j.Id,Title="#"+j.Id+"  "+j.Title,Subtitle=L.T(j.State)+"   "+c.Name(j.Owner)+"  /  "+L.T(j.Kind)+(j.Pr?"  PR":""),
                    Color=UI.State(j.State)}).ToArray();
        }
        void ListKey(string k){
            var state=CurrentList;
            var rows=Rows();
            int[] ids=rows.Select(r=>r.Id).ToArray();
            if(ids.Length==0)return;
            if(k=="Tab"){state.Detail=!state.Detail;return;}
            if(k=="Left" || k=="Right"){state.Detail=k=="Right";return;}
            if(!state.Detail && (k=="Up" || k=="Down")){
                state.Pick(ids,k=="Up"?-1:1);return;
            }
            state.Pick(ids);
            if(k=="Enter" && width<SplitAt && !state.Detail){state.Detail=true;return;}
            state.Scroll=Scrolled(state.Scroll,k);
            if(page==2){
                int id=state.Id;
                if(k=="E" || k=="Enter")EmployeeForm(id);
                else if(k=="L")SwitchModel(id);
                else if(k=="C" || k=="M")OpenInbox(k=="M"?"邮件":"聊天",id);
                else if(k=="T"){var person=c.Live(id);Preview(person,person.Voice);}
                else if(k=="X")Depart(id);
                return;
            }
            var w=c.Job(state.Id);
            if(k=="Y")Copy(c.Report(w));
            if(k=="D"){
                string folder=Directory.Exists(w.Folder)?Path.GetDirectoryName(w.Folder):w.Project;
                Company.Require(Directory.Exists(folder),L.T("本单没有可查看的目录。"));
                Browse(folder,null);
            }
            if(k=="Enter"){state.Detail=!state.Detail;return;}
            if(w.State=="待老板"){
                if(k=="A")Decision(w,"approve");
                if(k=="R")Decision(w,"revise");
                if(k=="X")Decision(w,"reject");
                return;
            }
            if(!w.Closed){
                if(k=="R")c.Retry(w);
                if(k=="J" && !w.Social && !w.Proposal && !c.Running(w))HandOff(w);
                if(k=="X")Ask(L.T("取消任务"),L.T("确认取消 ")+w+L.T("？已有文件会保留。"),()=>c.Cancel(w));
            }
            if(k=="L" && w.Pr && w.State=="完成" && !w.Applied)
                Ask(L.T("应用已批准的 PR"),L.T("将补丁写入 ")+w.Project+L.T("，不提交或推送。"),()=>{c.ApplyPatch(w);Toast(L.T("已合入本地项目。"));});
        }
        void ListPage(){
            var state=CurrentList;
            var rows=Rows();
            int selected=state.Pick(rows.Select(r=>r.Id).ToArray());
            int left=ListWidth;
            bool split=left<width,detail=state.Detail && rows.Length!=0;
            string title=page==2?L.T("员工与组织"):page==3?L.T("任务中心"):L.T("审批台");
            if(split || !detail){
                b.Fill(0,top,left,end-top,UI.Panel);
                b.Heading(2,top,left-10,title);b.Right(left-9,top,7,rows.Length.ToString(),UI.Dim);
                b.Rule(2,top+1,left-4);
                int step=height<21?2:3,limit=Math.Max(1,(end-top-2)/step);
                state.Reveal(selected,limit,rows.Length);
                for(int n=0;n<limit && n+state.Top<rows.Length;n++){
                    var row=rows[n+state.Top];
                    int y=top+2+n*step;
                    bool active=row.Id==state.Id;
                    if(active){
                        b.Fill(1,y,left-2,2,detail?UI.Field:UI.Selected);
                        b.Fill(1,y,1,2,detail?UI.Dim:UI.Accent);
                    }
                    b.Text(3,y,left-5,row.Title,active?UI.Text:row.Color,-1,active);
                    b.Text(3,y+1,left-5,row.Subtitle,page==2?UI.Dim:row.Color);
                    b.Hot(1,y,left-2,2,()=>{state.Id=row.Id;state.Scroll=0;state.Detail=!split;});
                }
                b.Scroll(left-1,top+2,end-top-2,rows.Length*step,state.Top*step,index=>{state.Id=rows[index/step].Id;state.Scroll=0;});
            }
            if(rows.Length==0){
                int xx=split?left:0,ww=width-xx,cy=(top+end)/2;
                string empty=page==2?L.T("还没有员工"):page==3?L.T("还没有任务"):L.T("所有审批都处理完了");
                if(end-top>=13)b.Stamp(xx+ww/2-6,cy-4,page==4?UI.Success:UI.Accent);
                b.Center(xx,cy+1,ww,empty,UI.Text);
                if(page!=4)b.Tag(xx+ww/2-5,cy+3,page==2?L.T("H 招聘"):L.T("N 新建任务"),UI.Accent,UI.Canvas,page==2?"H":"N");
                Hints(page==2?"H":"N",page==2?L.T("招聘"):L.T("新建任务"),"S",L.T("拆解项目"),"Esc",L.T("返回"));return;
            }
            int x=split?left+2:1,w=width-x-2;
            if(!split && !detail){
                Hints("Enter",L.T("详情"),page==2?"H":"N",page==2?L.T("招聘"):L.T("派工"),"Esc",L.T("返回"));return;
            }
            if(page==2)PersonPage(c.Get(state.Id),x,w);
            else WorkPage(c.Job(state.Id),x,w,state);
        }
        void Lines(IEnumerable<string> items,ListState state,int x,int y,int w,int h){
            var lines=items.ToArray();
            state.Scroll=UI.Limit(state.Scroll,0,lines.Length-h);
            for(int i=0;i<h && i+state.Scroll<lines.Length;i++){
                var line=lines[i+state.Scroll];
                int color=line.StartsWith("◆ ")?UI.Accent:line.StartsWith("! ")?UI.Danger:UI.Text;
                b.Text(x,y+i,w-2,line,color);
            }
            b.Scroll(x+w-1,y,h,lines.Length,state.Scroll,index=>state.Scroll=index);
        }
        void PersonPage(Employee p,int x,int w){
            int h=end-top,art=h>=20?Math.Min(16,h-8):0;
            if(art>0)Desk(p,x,top,w,art,p.Id-1,people.Detail,false);
            var report=new[]{
                p.Name+"   /   "+p.Unit+"   /   "+p.Title+"    →    "+c.Name(p.Lead),
                L.T(p.Engine)+"  ·  "+p.Model+"  ·  humanizer-zh",
                p.Active?L.T("入职  ")+p.Joined+(p.Id==c.Data.Manager?(c.Data.Delegate?L.T("    总经理全权审批"):L.T("    总经理逐级上报")):""):L.T("已离职  ")+p.Left,
                L.T("◆ 性格   /   ")+L.T(p.Mood),p.Trait,L.T("◆ 岗位职责"),p.Duties,L.T("◆ 个人记忆"),p.Memory==""?L.T("尚未记录"):p.Memory};
            int first=top+art+(art>0?1:0);
            Lines(report.SelectMany(s=>UI.Wrap(s,w-3)),people,x+1,first,w-1,end-first);
            int modelRow=first+UI.Wrap(report[0],w-3).Count()-people.Scroll;
            if(p.Active && modelRow>=first && modelRow<end)b.Hot(x+1,modelRow,w-3,1,()=>SwitchModel(p.Id));
            b.Keys(x,end,w,UI.Canvas,"C",L.T("聊天"),"M",L.T("邮件"),"PgDn",L.T("更多"),"Tab",L.T("切换"),"T",L.T("试听"));
            if(!p.Active)Hints("H",L.T("招聘"),"G",L.T("任命"),"B",L.T("设计组织"),"Esc",L.T("返回"));
            else Hints("E",L.T("编辑"),"L",L.Pick("切换模型","Model"),"N",L.T("派工"),"H",L.T("招聘"),"G",L.T("任命"),"B",L.T("设计组织"),"X",L.T("解雇"),"Esc",L.T("返回"));
        }
        void WorkPage(Work job,int x,int w,ListState state){
            int tag=UI.Len(L.T(job.State))+2;
            b.Heading(x,top,w-tag-2,"#"+job.Id+"  "+job.Title);
            b.Tag(x+w-tag,top,L.T(job.State),UI.State(job.State),UI.Canvas);
            string progress=c.Progress(job);
            int reserved=Math.Min(w-14,UI.Len(progress)+2);
            b.Text(x,top+1,w-reserved,L.T(job.Kind)+"   /   "+c.Name(job.Owner)+(job.Reviewer!=0?"  →  "+c.Name(job.Reviewer):"")+"    "+job.LastModel,UI.Hint);
            b.Right(x+w-reserved,top+1,reserved,progress,UI.Accent);
            b.Line(x,top+2,w);
            string[] sections={L.T("工作结果"),L.T("请示"),L.T("流转记录"),L.T("运行提示")};
            var lines=new[]{job.Created}.Concat(c.Report(job).Replace("\r","").Split('\n').Skip(2))
                .SelectMany(s=>UI.Wrap(sections.Contains(s)?"◆ "+s:s,w-2));
            Lines(lines,state,x,top+3,w,end-top-3);
            b.Keys(x,end,w,UI.Canvas,"D",L.T("浏览目录"),"Y",L.T("复制报告"),"PgDn",L.T("更多"),"Tab",L.T("切换"));
            var keys=new List<string>();
            if(job.State=="待老板")keys.AddRange(new[]{"A",L.T("批准"),"R",L.T("退回"),"X",L.T("否决")});
            else if(!job.Closed){
                if(job.State=="失败" || job.State=="中断")keys.AddRange(new[]{"R",L.T("重试")});
                if(!job.Social && !job.Proposal && !c.Running(job))keys.AddRange(new[]{"J",L.T("交接")});
                keys.AddRange(new[]{"X",L.T("取消任务")});
            }
            if(job.Pr && job.State=="完成" && !job.Applied)keys.AddRange(new[]{"L",L.T("应用补丁")});
            if(c.Running(job))keys.AddRange(new[]{"Z",L.T("停止当前轮")});
            keys.AddRange(new[]{"N",L.T("新建任务"),"S",L.T("拆解项目"),"Esc",L.T("返回")});
            Hints(keys.ToArray());
        }
    }
}
