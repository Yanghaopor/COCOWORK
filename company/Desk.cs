namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.IO;

    internal sealed partial class Dashboard {
        int seat,seats=1,columns=1;
        readonly ListState feed=new ListState();
        bool news;
        static readonly int[] idle=new[]{5,11,13,8,10,1,14,7}.Concat(
            Enumerable.Range(Scene.StudioStart,Scene.LinkStart-Scene.StudioStart)).ToArray();
        static readonly int[] design={8,Scene.StudioStart+14,7};
        static readonly int[] dev={0,4,Scene.StudioStart+13,0,Scene.StudioStart+11};
        static readonly int[] check={2,Scene.StudioStart+12,7};
        static int WorkMove(int[] choices,int time){return choices[time/Scene.Cycle%choices.Length];}
        int Status(Employee p,out string state,out string line){
            var job=c.ActiveFor(p.Id);
            Digest();
            Posting recent;latestPost.TryGetValue(p.Id,out recent);
            line=recent==null?p.Unit+"  /  "+p.Title:UI.One(recent.Text);
            if(!p.Active){state=L.T("已离职");line=L.T("交接完成   ")+p.Left;return 16;}
            if(sound.Active && sound.Speaker==p.Id){state=L.T("说话 ")+sound.Meter;return 3;}
            if(job!=null && (job.Reviewer==0?job.Owner:job.Reviewer)==p.Id){
                state=job.State;line=job.Title+"  /  "+c.Progress(job);
                if(c.Progress(job,false).StartsWith(L.T("等待重连"))){state=c.Progress(job,false);return 4;}
                if(job.Reviewer!=0){state=L.T("审批中");return 7;}
                state=L.English?L.T(job.Kind):job.Kind+"中";
                switch(job.Kind){
                    case "开发":return WorkMove(dev,frame);
                    case "架构":case "人设":case "拆单":return WorkMove(design,frame);
                    case "验证":return WorkMove(check,frame);
                    case "调研":return 7;
                    case "聊天":return 3;
                    case "邮件":return 17;
                }
            }
            Work w;pendingJobs.TryGetValue(p.Id,out w);
            if(w!=null){
                state=L.T(w.State);line=w.Title+"  /  "+(w.State=="待上级"?c.Name(w.Reviewer):state);
                if(w.BlockedBy>0 || w.State=="前置受阻" || w.State=="前置终止"){
                    line=w.Title+L.Pick("   等待 #","   Waiting on #")+(w.BlockedBy>0?w.BlockedBy:w.After);return 7;
                }
                if(w.State=="失败")return 4;
                if(w.State=="待上级"||w.State=="待老板"||w.State=="审批中")return 16;
                if(w.State=="中断")return 6;
                if(w.State=="待交接")return 17;
                return 8;
            }
            if(p.Mood=="不爽"||p.Mood=="生气"){
                state=L.T(p.Mood);return frame/Scene.Cycle%2==0?Scene.BreaktimeStart+11:12;
            }
            if(p.Mood=="开心" && frame/Scene.Cycle%4==0){state=L.T("庆祝");return 15;}
            if(p.Mood=="疲惫"){state=L.T("疲惫");return frame/Scene.Cycle%3==0?5:6;}
            // Coprime strides keep neighboring desks on different activities.
            int action=idle[(frame/(Scene.Cycle*2)*13+p.Id*17)%idle.Length];
            state=Scene.Actions[action];return action;
        }
        void Desk(Employee p,int x,int y,int w,int h,int index,bool selected,bool caption){
            string state,line;
            int action=Status(p,out state,out line);
            bool show=caption && moment!=null && (moment.From==p.Id || moment.To==p.Id);
            bool busy=show && c.ActiveFor(p.Id)!=null,linked=show && moment.Pair;
            int local=show?frame-moment.Start:frame,neighbor=-1,elapsed=frame;
            if(show && p.Id==moment.From && (!busy || moment.Manual)){
                action=moment.Action;elapsed=local;
                if(!busy)state=(moment.Manual && !linked && !moment.Care?L.Pick("预览 ","Preview "):"")+Scene.Actions[action];
            }else if(linked && !busy && p.Id==moment.To){
                neighbor=moment.Action;action=8;elapsed=local;
                state=local<Flight.Arrive?L.Pick("准备接住","Ready"):local<Flight.Reply?L.Pick("接住啦","Caught!"):L.Pick("回传","Returning");
            }
            int bg=selected?UI.Selected:UI.Panel;
            int footer=caption && h>=14?2:0;
            int slotHeight=h-1-footer;
            bool angry=p.Mood=="生气"||p.Mood=="不爽";
            int scale=Math.Max(1,Math.Min(w/52,slotHeight/14));
            int sw=Math.Min(90,w/scale),sh=Math.Min(42,slotHeight*2/scale);
            b.Fill(x,y,w,h,bg);
            b.Tag(x,y,"#"+p.Id,selected?UI.Red:UI.Field,selected?UI.On:UI.Hint);
            int start=5+p.Id.ToString().Length,tag=Math.Min(UI.Len(state)+3,Math.Max(6,w-start-5));
            b.Heading(x+start,y,w-start-tag,p.Name+(w>42?"   /   "+p.Title:""));
            b.Right(x+w-tag,y,tag-1,state,angry?UI.Danger:UI.Success);
            b.Fill(x,y+1,w,slotHeight,UI.Panel);
            if(slotHeight>=4 && w>=26){
                bool flip=index%2==1;
                int pixels=Math.Max(20,sh);
                var scene=new Scene(sw,pixels,c.Sprite(p),index,flip);
                scene.Draw(action,elapsed,neighbor,local,frame,linked);
                if(!(show && moment.Care))scene.Expression(p.Mood,frame);
                int left=x+(w-sw*scale)/2,topRow=(y+1)*2+(slotHeight*2-sh*scale)/2;
                if(sh==pixels)b.Screen.Blit(scene,left,topRow/2,scale);
                else{
                    // Retain the face and the held prop even in an 80 x 14 terminal.
                    for(int ay=0;ay<sh;ay++)for(int ax=0;ax<sw;ax++)
                        b.Pixel(left+ax,topRow+ay,scene.Image[ay+1,ax]);
                }
                if(caption){
                    int hand=sw/2;
                    hands[p.Id]=new Hand(left+(flip?sw-1-hand:hand)*scale,topRow+Math.Min(sh-2,pixels-14)*scale,topRow);
                }
            }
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
            public string Title,Preview,Channel,Time;
        }
        int digestRevision=-1,activityRevision=-1;
        int approvals,queued,newPosts;
        bool unreadMail;
        readonly Dictionary<int,Posting> latestPost=new Dictionary<int,Posting>();
        readonly Dictionary<int,Work> pendingJobs=new Dictionary<int,Work>();
        readonly List<Event> activity=new List<Event>(40);

        // State changes are committed through Company.Save. Repainting a sprite
        // does not need to traverse the ledger or sort every conversation again.
        void Digest(){
            if(digestRevision==c.Revision)return;
            digestRevision=c.Revision;
            approvals=queued=newPosts=0;unreadMail=false;
            latestPost.Clear();pendingJobs.Clear();
            foreach(var m in c.Data.Posts){
                if(m.From>0)latestPost[m.From]=m;
                if(!m.Read){newPosts++;unreadMail|=m.Channel=="邮件";}
            }
            foreach(var j in c.Data.Jobs){
                if(j.State=="待老板")approvals++;
                if(j.State=="排队")queued++;
                if(j.Closed || j.Social && (j.State=="失败" || j.State=="中断"))continue;
                Work previous;
                if(!j.Social || !pendingJobs.TryGetValue(j.Owner,out previous) || previous.Social)
                    pendingJobs[j.Owner]=j;
            }
        }

        List<Event> Events(){
            if(activityRevision==c.Revision)return activity;
            activityRevision=c.Revision;activity.Clear();
            int jobs=c.Data.Jobs.Count-1,posts=c.Data.Posts.Count-1;
            while(activity.Count<40){
                while(jobs>=0 && c.Data.Jobs[jobs].Social)jobs--;
                while(posts>=0 && c.Data.Posts[posts].From<=0)posts--;
                if(jobs<0 && posts<0)break;
                if(posts<0 || jobs>=0 && c.Data.Jobs[jobs].Id>c.Data.Posts[posts].Id){
                    var job=c.Data.Jobs[jobs--];
                    activity.Add(new Event{Id=job.Id,Title=job.Title,Target=job.Id,Time=UI.Clock(job.Created),
                        Preview=c.Name(job.Owner)+"  /  "+L.T(job.State),Color=UI.State(job.State)});
                }else{
                    var m=c.Data.Posts[posts--];
                    activity.Add(new Event{Id=m.Id,Target=m.From,Thread=m.Thread,Time=UI.Clock(m.Time),
                        Title=c.Name(m.From)+" → "+c.Name(m.To),Channel=m.Channel,Preview=m.Subject==""?m.Text:m.Subject,
                        Color=!m.Read?UI.Accent:m.Channel=="邮件"?UI.Bright:UI.Success});
                }
            }
            return activity;
        }
        void OpenEvent(Event item){
            if(item.Thread!=0)OpenInbox(item.Channel,0,item.Thread);
            else{var job=c.Job(item.Target);if(job!=null)InspectWork(job);}
        }
        void ShowPerson(int id){
            if(moment!=null && moment.Manual)moment=null;
            people.Id=id;people.Scroll=0;people.Detail=true;Go(2);
        }
        void OfficeKey(string k){
            if(k=="O" && moment!=null && moment.Message!=null){Follow(moment.Message);return;}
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
            if(step!=0 && moment!=null && moment.Manual)moment=null;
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
                string mark=entry.Thread==0?"#":entry.Channel=="邮件"?"M":"C";
                b.Tag(x+1,at,mark,entry.Color==UI.Accent?UI.Red:UI.Field,entry.Color==UI.Accent?UI.On:UI.Hint);
                b.Heading(x+5,at,w-13,entry.Title);
                b.Right(x+w-8,at,6,entry.Time,UI.Dim);
                b.Text(x+5,at+1,w-7,entry.Preview,entry.Thread==0?entry.Color:UI.Dim);
                b.Hot(x,at,w,2,()=>OpenEvent(entry));
            }
            if(h<7)return;
            b.Scroll(x+w-1,y+2,rows*3,events.Count*3,feed.Top*3,i=>{feed.Id=events[i/3].Id;news=true;});
            b.Rule(x+1,y+h-3,w-2);
            b.Text(x+2,y+h-2,w-4,c.Data.Manager==0?L.T("总经理待任命"):L.T("总经理   ")+c.Name(c.Data.Manager),UI.Hint);
            b.Tag(x+2,y+h-1,c.Data.Manager==0?L.T("G 任命总经理"):L.T("B 设计组织"),UI.Field,UI.Accent,c.Data.Manager==0?"G":"B");
            b.Tag(x+w-11,y+h-1,L.Pick("D 简报","D Brief"),UI.Field,UI.Text,"D");
        }
        void OfficePage(){
            var crew=c.Staff.ToArray();
            int n=crew.Length;
            Digest();
            int wait=approvals,unread=newPosts;
            string project=c.Space!=null?c.Space.Name:c.Data.Folder==""?L.T("尚未选择项目"):Path.GetFileName(c.Data.Folder);
            int left=width>=100?32:width>=75?22:width-4;
            b.Heading(2,top,left,project);
            b.Hot(1,top,left,1,Settings);
            if(width>=75){
                int cell=(width-left-20)/4;
                var facts=new[]{L.T("在职 ")+n,L.T("排队 ")+queued,L.T("审批 ")+wait,L.T("未读 ")+unread};
                for(int i=0;i<facts.Length;i++){
                    int at=left+3+i*cell,target=i==3 && unreadMail?6:i+2;
                    bool pending=i==2 && wait>0 || i==3 && unread>0;
                    b.Text(at,top,cell-1,facts[i],pending?UI.Accent:UI.Hint,-1,pending);
                    b.Hot(at,top,cell,1,()=>{if(target==3)taskFilter=0;Go(target);});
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
            columns=area>=69 && n>=2?2:1;
            int levels=h>=25 && n>columns?2:1;
            seats=levels*columns;
            seat=UI.Limit(seat,0,n-1);
            int first=seat/seats*seats,cw=(area-columns+1)/columns,ch=(h-levels+1)/levels;
            StartMoments(crew,first);
            bool spotlight=moment!=null && moment.Pair && moment.Manual;
            int swap=-1,guest=-1;
            if(spotlight && columns==2){
                int origin=Array.FindIndex(crew,p=>p.Id==moment.From);
                guest=Array.FindIndex(crew,p=>p.Id==moment.To);
                swap=origin^1;
            }
            bool closeUp=spotlight && columns==1;
            if(closeUp){
                var owner=c.Live(moment.From);
                var peer=c.Live(moment.To);
                b.Fill(2,y,area,h,UI.Panel);
                b.Heading(3,y,area/2-2,owner.Name);
                b.Right(3+area/2,y,area/2-2,peer.Name,UI.Text);
                Flight.Compact(b,2,y+1,area,h-1,c.Sprite(owner),c.Sprite(peer),moment.Action,frame-moment.Start);
                b.Hot(2,y,area/2,h,()=>ShowPerson(owner.Id));
                b.Hot(2+area/2,y,area/2,h,()=>ShowPerson(peer.Id));
            }
            for(int i=0;i<seats && !closeUp;i++){
                int slot=first+i,index=slot==swap?guest:slot==guest?swap:slot;
                int x=2+i%columns*(cw+1),ty=y+i/columns*(ch+1);
                if(index<n){
                    var p=crew[index];
                    b.Hot(x,ty,cw,ch,()=>{seat=index;ShowPerson(p.Id);});
                    Desk(p,x,ty,cw,ch,slot,index==seat&&!news,true);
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
            if(moment!=null)MomentOverlay(2,y,area,h);
            else if(width>=90 && !news){
                b.Text(2,end,width-29,summary,UI.Dim);
                b.Tag(width-24,end,L.Pick("C 聊天","C Chat"),UI.Field,UI.Text,"C");
                b.Tag(width-12,end,L.Pick("M 邮件","M Mail"),UI.Field,UI.Text,"M");
            }else b.Text(2,end,width-4,summary,UI.Dim);
            Hints("N",L.T("派工"),"Enter",news?L.T("查看动态"):L.T("员工档案"),"I",L.Pick("关怀","Care"),"K",L.Pick("联动","Duo"),
                "F",L.Pick("动作库","Moves"),"D",L.Pick("简报","Brief"),"H",L.T("招聘"),"G",L.T("任命"),"Tab",L.T("动态"),
                "C",L.T("聊天"),"M",L.T("邮件"),"P",c.Data.Paused?L.T("继续"):L.T("暂停"),"V",L.T("动画"),"Q",L.T("退出"));
        }
    }
    internal sealed partial class Scene {
        public void Expression(string mood,int tick){
            int t=(tick+seed)%Scene.Cycle;
            int x=c-6,y=Math.Max(2,d-17+Wave(t,18,1));
            layer=Layer.Character;
            if(mood=="开心" && t<29){
                int u=c-7+Wave(t,24,1),v=Math.Max(2,d-12-t/4);
                if(t<18)HeartAt(u,v,t>=4 && t<13?2:1,0xFF6454);
                else if(t<24){Dot(u-2,v,Paper);Dot(u+2,v-1,Peach);Dot(u,v+2,Rose);}
                return;
            }
            if(mood=="专注" && t<24){
                for(int i=0;i<3;i++)if(t>i*5)Dot(x-1+i*2,y-(t-5*i<3?1:0),Light);
                return;
            }
            if(mood!="生气" && mood!="不爽")return;
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                Dot(x+i,y+j,0xFF866D);Dot(x+i*2,y+j,0xFF866D);Dot(x+i,y+j*2,0xFF866D);
            }
            for(int i=0;i<2;i++)Dot(c+6+i,y+2-(t/2+i*2)%5,0xE5E5E5);
        }
    }
}
