namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.IO;

    internal sealed partial class Dashboard {
        int seat,seats=1,columns=1;
        readonly ListState feed=new ListState();
        bool news;
        static readonly int[] idle={5,11,13,8,10,1,14,7};
        int Status(Employee p,out string state,out string line){
            var job=c.ActiveFor(p.Id);
            var recent=c.Data.Posts.LastOrDefault(m=>m.From==p.Id);
            line=recent==null?p.Unit+"  /  "+p.Title:UI.One(recent.Text);
            if(!p.Active){state=L.T("已离职");line=L.T("交接完成   ")+p.Left;return 16;}
            if(sound.Active && sound.Speaker==p.Id){state=L.T("说话 ")+sound.Meter;return 3;}
            if(job!=null && (job.Reviewer==0?job.Owner:job.Reviewer)==p.Id){
                state=job.State;line=job.Title+"  /  "+c.Progress(job);
                if(c.Progress(job,false).StartsWith(L.T("等待重连"))){state=c.Progress(job,false);return 4;}
                if(job.Reviewer!=0){state=L.T("审批中");return 7;}
                state=L.English?L.T(job.Kind):job.Kind+"中";
                switch(job.Kind){
                    case "开发":return frame/Scene.Cycle%2==0?0:4;
                    case "架构":case "人设":case "拆单":return 8;
                    case "验证":return 2;
                    case "调研":return 7;
                    case "聊天":return 3;
                    case "邮件":return 17;
                }
            }
            var w=c.Data.Jobs.LastOrDefault(x=>!x.Closed && x.Owner==p.Id);
            if(w!=null){
                state=L.T(w.State);line=w.Title+"  /  "+(w.State=="待上级"?c.Name(w.Reviewer):state);
                if(w.State=="失败")return 4;
                if(w.State=="待上级"||w.State=="待老板"||w.State=="审批中")return 16;
                if(w.State=="中断")return 6;
                if(w.State=="待交接")return 17;
                return 8;
            }
            if(p.Mood=="不爽"||p.Mood=="生气"){state=L.T(p.Mood);return 12;}
            if(p.Mood=="开心" && frame/Scene.Cycle%4==0){state=L.T("庆祝");return 15;}
            if(p.Mood=="疲惫"){state=L.T("打盹");return 6;}
            int action=idle[(frame/(Scene.Cycle*2)+p.Id)%idle.Length];
            state=Scene.Actions[action];return action;
        }
        void Desk(Employee p,int x,int y,int w,int h,int index,bool selected,bool caption){
            string state,line;
            int action=Status(p,out state,out line);
            int bg=selected?UI.Selected:UI.Panel;
            int footer=caption && h>=14?2:0;
            int slotHeight=h-1-footer;
            bool angry=p.Mood=="生气"||p.Mood=="不爽";
            int scale=Math.Max(1,Math.Min(w/52,slotHeight/14));
            int sw=Math.Min(90,w/scale),sh=Math.Min(42,slotHeight*2/scale);
            b.Fill(x,y,w,h,bg);
            b.Tag(x,y,"#"+p.Id,selected?UI.Red:UI.Field,selected?UI.On:UI.Hint);
            int start=5+p.Id.ToString().Length,tag=UI.Len(state)+3;
            b.Heading(x+start,y,w-start-tag,p.Name+(w>42?"   /   "+p.Title:""));
            b.Right(x+w-tag,y,tag-1,state,angry?UI.Danger:UI.Success);
            b.Fill(x,y+1,w,slotHeight,0x161616);
            if(sh>=20 && sw>=34){
                var scene=new Scene(sw,sh,c.Sprite(p),index,index%2==1);
                scene.Draw(action,frame);
                if(angry)scene.Tempers(frame);
                b.Screen.Blit(scene,x+(w-sw*scale)/2,y+1+(slotHeight-sh*scale/2)/2,scale);
            }else if(slotHeight>=5)b.Face(c,p.Id,x+w/2-8,y+1+(slotHeight-5)/2);
            if(footer!=0){
                b.Text(x+2,y+h-2,w-4,line,UI.Hint);
                string mood=L.T(p.Mood);
                b.Text(x+2,y+h-1,w-6-UI.Len(mood),L.T(p.Engine)+" / "+p.Model,UI.Dim);
                b.Right(x+2,y+h-1,w-4,mood,angry?UI.Danger:UI.Dim);
                b.Hot(x,y+h-1,w,1,()=>SwitchModel(p.Id));
            }
        }
        sealed class Event {
            public int Id,Target,Thread,Color;
            public string Title,Preview,Channel;
        }
        List<Event> Events(){
            return c.Data.Jobs.Where(j=>!j.Social).Select(j=>new Event{Id=j.Id,Title=j.Title,Target=j.Id,
                Preview=c.Name(j.Owner)+"  /  "+L.T(j.State),Color=UI.State(j.State)})
              .Concat(c.Data.Posts.Where(m=>m.From>0).Select(m=>new Event{Id=m.Id,Target=m.From,Thread=m.Thread,
                Title=c.Name(m.From)+" → "+c.Name(m.To),Channel=m.Channel,Preview=m.Subject==""?m.Text:m.Subject,
                Color=!m.Read?UI.Accent:m.Channel=="邮件"?UI.Bright:UI.Success}))
              .OrderByDescending(e=>e.Id).Take(40).ToList();
        }
        void OpenEvent(Event item){
            if(item.Thread!=0)OpenInbox(item.Channel,0,item.Thread);
            else{jobs.Id=item.Target;jobs.Scroll=0;jobs.Detail=true;Go(3);}
        }
        void ShowPerson(int id){
            people.Id=id;people.Scroll=0;people.Detail=true;Go(2);
        }
        void OfficeKey(string k){
            var crew=c.Staff.ToArray();
            if(k=="Tab" && crew.Length>0){news=!news;return;}
            if(news){
                var events=Events();
                int i=feed.Pick(events.Select(x=>x.Id).ToArray(),k=="Down"?1:k=="Up"?-1:0);
                if(k=="Enter" && i<events.Count)OpenEvent(events[i]);
                if(k=="Left" || k=="Right")news=false;
                return;
            }
            if(crew.Length==0){if(k=="Enter")EmployeeForm(0);return;}
            int step=k=="Right"?1:k=="Left"?-1:k=="Up"?-columns:k=="Down"?columns:k=="PgDn"?seats:k=="PgUp"?-seats:0;
            seat=UI.Limit(seat+step,0,crew.Length-1);
            if(k=="Enter")ShowPerson(crew[seat].Id);
            if(k=="L")SwitchModel(crew[seat].Id);
            if(k=="C"||k=="M")OpenInbox(k=="C"?"聊天":"邮件",crew[seat].Id);
        }
        void Activity(int x,int y,int w,int h){
            b.Fill(x,y,w,h,UI.Panel);
            b.Heading(x+2,y,w-4,L.T("公司动态"),news?UI.Accent:UI.Text);
            b.Right(x+w-10,y,9,"Tab",UI.Dim);
            b.Hot(x,y,w,1,()=>Input("Tab"));
            var events=Events();
            int rows=Math.Max(1,(h-5)/3);
            if(!news)feed.Id=0;
            int focus=feed.Pick(events.Select(e=>e.Id).ToArray());
            feed.Reveal(focus,rows,events.Count);
            if(events.Count==0){
                b.Text(x+2,y+2,w-4,L.T("暂时没有新动态"),UI.Dim);
                if(h>9)b.Tag(x+2,y+4,c.Data.Folder==""?L.T("7 设置项目"):L.T("S 拆解项目"),UI.Field,UI.Success,c.Data.Folder==""?"7":"S");
            }
            for(int i=0;i<rows && i+feed.Top<events.Count;i++){
                var entry=events[i+feed.Top];
                int at=y+2+i*3;
                if(news && feed.Id==entry.Id)b.Fill(x,at,w,2,UI.Selected);
                b.Heading(x+2,at,w-4,entry.Title,entry.Color);
                b.Text(x+2,at+1,w-4,entry.Preview,UI.Dim);
                b.Hot(x,at,w,2,()=>OpenEvent(entry));
            }
            if(h<7)return;
            b.Rule(x+1,y+h-3,w-2);
            b.Text(x+2,y+h-2,w-4,c.Data.Manager==0?L.T("总经理待任命"):L.T("总经理   ")+c.Name(c.Data.Manager),UI.Hint);
            b.Tag(x+2,y+h-1,c.Data.Manager==0?L.T("G 任命总经理"):L.T("B 设计组织"),UI.Field,UI.Accent,c.Data.Manager==0?"G":"B");
        }
        void OfficePage(){
            var crew=c.Staff.ToArray();
            int n=crew.Length;
            int wait=c.Data.Jobs.Count(x=>x.State=="待老板"),unread=c.Data.Posts.Count(m=>!m.Read);
            string project=c.Space!=null?c.Space.Name:c.Data.Folder==""?L.T("尚未选择项目"):Path.GetFileName(c.Data.Folder);
            int left=width>=100?32:width>=75?22:width-4;
            b.Heading(2,top,left,project);
            b.Hot(1,top,left,1,Settings);
            if(width>=75){
                int cell=(width-left-20)/4;
                var facts=new[]{L.T("在职 ")+n,L.T("排队 ")+c.Data.Jobs.Count(j=>j.State=="排队"),L.T("审批 ")+wait,L.T("未读 ")+unread};
                for(int i=0;i<facts.Length;i++){
                    int at=left+3+i*cell,target=i==3 && c.Data.Posts.Any(m=>!m.Read && m.Channel=="邮件")?6:i+2;
                    bool pending=i==2 && wait>0 || i==3 && unread>0;
                    b.Text(at,top,cell-1,facts[i],pending?UI.Accent:UI.Hint,-1,pending);
                    b.Hot(at,top,cell,1,()=>Go(target));
                }
                b.Right(width-17,top,15,Tools.VersionStatus(),UI.Accent);
                b.Hot(width-17,top,16,1,()=>Go(8));
            }
            int y=top+2,h=end-y;
            if(n==0){
                news=false;
                if(h>=14){
                    var coffee=new Scene(Math.Min(64,width-4),22,1,true,false);
                    coffee.BreakRoom(frame,true);
                    b.Screen.Blit(coffee,(width-coffee.Image.GetLength(1))/2,y+(h-14)/2,1);
                }
                int at=y+(h>=14?(h-14)/2+11:h/2-1);
                b.Center(0,at,width,L.T("办公室还没有人"),UI.Text);
                b.Center(0,at+1,width,L.T("先招聘一位员工，再让总经理设计团队。"),UI.Hint);
                b.Tag(width/2-7,at+2,L.T("H 招聘员工"),UI.Red,UI.On,"H");
                Hints("H",L.T("招聘"),"7",L.T("项目设置"),"V",L.T("看动画"),"8",L.T("版本"),"Q",L.T("退出"));return;
            }
            int rail=width>=110?Math.Min(width/3,34):0;
            if(news && rail==0){
                Activity(2,y,width-4,h);
                Hints("Tab",L.T("返回工位"),"Enter",L.T("查看"),"Q",L.T("退出"));return;
            }
            int area=width-4-(rail==0?0:rail+2);
            columns=area>=75 && n>=2?2:1;
            int levels=h>=25 && n>columns?2:1;
            seats=levels*columns;
            seat=UI.Limit(seat,0,n-1);
            int first=seat/seats*seats,cw=(area-columns+1)/columns,ch=(h-levels+1)/levels;
            for(int i=0;i<seats;i++){
                int index=first+i,x=2+i%columns*(cw+1),ty=y+i/columns*(ch+1);
                if(index<n){
                    var p=crew[index];
                    b.Hot(x,ty,cw,ch,()=>{seat=index;ShowPerson(p.Id);});
                    Desk(p,x,ty,cw,ch,index,index==seat&&!news,true);
                }else{
                    bool cafe=i%2!=0;
                    int sw=Math.Min(cw,80),sh=Math.Min(40,(ch-1)*2);
                    var empty=new Scene(sw,sh,index,cafe,false);empty.BreakRoom(frame,cafe);
                    b.Fill(x,ty,cw,ch,UI.Panel);
                    b.Text(x+2,ty,cw-4,cafe?L.T("咖啡角    /    聊天"):L.T("休息区    /    邮箱"),UI.Dim);
                    b.Screen.Blit(empty,x+(cw-sw)/2,ty+1+(ch-1-sh/2)/2,1);
                    b.Hot(x,ty,cw,ch,()=>Go(cafe?5:6));
                }
            }
            if(rail>0)Activity(width-rail-2,y,rail,h);
            string summary=c.Busy?c.Name(c.Current.Reviewer==0?c.Current.Owner:c.Current.Reviewer)+"  /  "+c.Progress(c.Current):
                c.Data.Paused?L.T("已暂停派工"):L.T("工位  ")+(seat+1)+" / "+n+L.T("    方向键选座");
            b.Text(2,end,width-4,summary,UI.Dim);
            Hints("Enter",news?L.T("查看动态"):L.T("员工档案"),"H",L.T("招聘"),"N",L.T("派工"),"G",L.T("任命"),"Tab",L.T("动态"),"P",c.Data.Paused?L.T("继续"):L.T("暂停"),"V",L.T("动画"),"Q",L.T("退出"));
        }
    }
    internal sealed partial class Scene {
        public void Tempers(int t){
            int x=c-6,y=Math.Max(2,d-17+Wave(t,12,1));
            layer=Layer.Character;
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                Dot(x+i,y+j,0xFF866D);Dot(x+i*2,y+j,0xFF866D);Dot(x+i,y+j*2,0xFF866D);
            }
            for(int i=0;i<2;i++)Dot(c+6+i,y+2-(t/2+i*2)%5,0xE5E5E5);
        }
    }
}
