namespace Coco {
    using System;
    using System.Linq;
    using System.Collections.Generic;
    using System.Diagnostics;

    internal sealed partial class Dashboard {
        Tavern tavern;
        int roleScroll,roleMax,listenAt=-1;
        sealed class StageEntry {
            public Take Selection;
            public int Y;
            public StageLine[] Lines;
        }
        struct StageLine {
            public bool Action;
            public string Text;
        }
        readonly List<StageEntry> stage=new List<StageEntry>();
        Story staged;
        int stageWidth,stageRows;
        readonly Stopwatch turnTime=new Stopwatch();
        readonly Dictionary<int,string> drafts=new Dictionary<int,string>();
        public void EnterTavern(){
            if(page==9)return;
            Company.Require(!c.Busy,L.T("有员工正在执行任务。等本轮完成，或按 Z 停止后进入酒馆。"));
            if(tavern==null)tavern=new Tavern(c.Home,c.Catalog);
            page=9;NewScene();
        }
        void NewScene(){
            sound.Stop();roleScroll=roleMax=0;listenAt=-1;staged=null;stage.Clear();
        }
        void PlayTurn(Turn t,bool manual){
            if(t==null || t.Speaker==0 || Muted)return;
            var r=tavern.Room.Find(t.Speaker);
            if(r.Voice==VoiceFx.Names.Length-1){if(manual)Toast(L.T("该角色已静音。"));return;}
            string dialogue=t.Selected.Dialogue();
            if(dialogue==""){if(manual)Toast(L.T("这一条只有动作。"));return;}
            int n=tavern.Room.Turns.IndexOf(t);
            sound.Speak(r.Actor(t.Selected.Mood),new Posting{Text=dialogue,Channel="聊天",Thread=-1,Id=-1-n},c.Data.VoiceVolume,manual);
        }
        bool RoleTick(){
            bool was=tavern.Busy;
            var t=tavern.Tick();
            if(t!=null){
                roleScroll=0;listenAt=-1;turnTime.Restart();PlayTurn(t,false);
            }
            return t!=null || was!=tavern.Busy;
        }
        void RoleWrite(string k,string text){
            if(k=="Esc"){drafts[tavern.Book.Index]=writing.Value;writing=null;return;}
            if(AcceptKey(k)){
                tavern.Begin(writing.Value);turnTime.Restart();drafts.Remove(tavern.Book.Index);
                writing=null;roleScroll=0;listenAt=-1;sound.Stop();return;
            }
            writing.Key(k,text);
        }
        void RoleKey(string k){
            var s=tavern.Room;
            if(k=="Z"){tavern.Stop();sound.Stop();return;}
            if(k=="Esc"){Go(1);return;}
            if(k=="Y"){Copy(string.Join("\r\n\r\n",s.Turns.Select(t=>t.Name+"  "+t.Time+"\r\n"+t.Selected.Text)));return;}
            if(k=="Space" || k=="[" || k=="]"){
                if(k=="Space" && sound.Active){sound.Stop();return;}
                Company.Require(!Muted,L.T("已静音，按 0 开启。"));
                int index=listenAt<0?s.Turns.Count-1:listenAt;
                if(k=="[")index--;
                if(k=="]")index++;
                int step=k=="]"?1:-1;
                while(index>=0 && index<s.Turns.Count && s.Turns[index].Speaker==0)index+=step;
                Company.Require(index>=0 && index<s.Turns.Count,L.T("没有更多角色发言。"));
                listenAt=index;
                if(index<stage.Count)roleScroll=Math.Max(0,roleMax-stage[index].Y);
                PlayTurn(s.Turns[index],true);return;
            }
            if(k=="PgUp" || k=="PgDn" || k=="Home" || k=="End" || k=="WheelUp" || k=="WheelDown"){
                roleScroll=UI.Limit(roleMax-Scrolled(roleMax-roleScroll,k),0,roleMax);return;
            }
            if(k=="J"){Info(L.T("场景设定  /  ")+s.Title,s.World+"\n\n"+s.Direction+"\n\n"+s.Memo);return;}
            if(k=="!" && tavern.Problem!=""){Info(L.T("回话未完成"),tavern.Problem);return;}
            tavern.Idle();
            if(k=="N"){StoryForm(true);return;}
            if(k=="G"){StoryForm(false);return;}
            if(k=="B"){StoryForm(false,true);return;}
            if(k=="F"){SwitchStory();return;}
            if(k=="A"){RoleForm();return;}
            if(k=="I"){ImportCard();return;}
            if(k=="X"){CastForm();return;}
            if(k=="Left" || k=="Right"){
                tavern.Swipe(k=="Left"?-1:1);roleScroll=0;listenAt=-1;sound.Stop();PlayTurn(s.Last,false);return;
            }
            if(k=="R" || k=="K"){
                tavern.Begin(null,k=="R");sound.Stop();turnTime.Restart();roleScroll=0;listenAt=-1;return;
            }
            if(s.Current==null){if(k=="Enter")RoleForm();return;}
            if(k=="Up" || k=="Down" || k=="Tab"){
                var actors=s.OnStage.ToList();
                int i=(actors.IndexOf(s.Current)+(k=="Up"?-1:1)+actors.Count)%actors.Count;
                tavern.Select(actors[i].Id);return;
            }
            if(k=="Enter"){
                string draft;drafts.TryGetValue(tavern.Book.Index,out draft);
                writing=new EditBuffer(draft??"",true,12000);return;
            }
            if(k=="E")RoleForm(s.Current);
            if(k=="L")SwitchModel(s.Current.Id,s.Current);
            if(k=="T")Preview(s.Current.Actor(),s.Current.Voice);
            if(k=="O")Info(L.T("已导出 V2 角色卡  /  Y 复制路径"),CharacterCard.Export(c.Home,s.Current));
        }
        void RoleHelp(){
            Info(L.T("RP 酒馆   /   公司派工暂停中"),
                L.T("◆ 进入故事\nEnter 输入发言，Enter 换行，F2 或 Ctrl+Enter 发送。Tab 或上下键换人，输入 @角色名 可点名。K 让角色先接话，Z 停止当前轮。每位接话角色会调用一次模型。\n\n")+
                L.T("◆ 管理角色\nA 新建角色或参考一名员工    E 编辑角色、模型和音色    T 试听    X 上场或退场\n")+
                L.T("I 从 JSON / PNG 导入角色卡    O 导出当前角色的 V2 JSON 卡，排除私记与聊天内容。\n\n")+
                L.T("◆ 剧情与存档\nG 玩家人设、世界、导演提示词和接话人数    J 查看设定    N 新故事    F 换存档\n")+
                L.T("B 另存分支    R 重写最后一句角色发言    左右键切换这句的候选版本。继续剧情前选定，未选版本不进入后续上下文。\n\n")+
                L.T("◆ 阅读与声音\nPgUp / PgDn 翻页    Y 复制对话    空格 重听或停止    [ / ] 前后选听    0 静音    - / + 音量\n")+
                L.T("Esc 回到公司，恢复原派工状态。Q 退出并保留记录。"));
        }
        void RolePage(){
            var s=tavern.Room;
            int rail=width>=SplitAt?ListWidth:0;
            int x=rail+2,w=width-rail-4;
            if(rail!=0)CastPane(s,rail);
            int first=top+(height>=23?4:2);
            string title=s.Title;
            b.Text(x,top+1,w-13,title,UI.Accent);
            b.Right(x+w-13,top+1,13,L.T("RP  /  酒馆"),UI.Accent);
            b.Hot(x,top+1,w,first-top-1,()=>Input("G"));
            if(first==top+4){
                b.Text(x,top+2,w,s.World==""?L.T("G 设定世界、玩家与接话规则"):s.World,UI.Hint);
                b.Rule(x,top+3,w);
            }
            int pad=writing!=null?Math.Max(3,Math.Min(6,(end-first)/3)):height>=21?3:2;
            int stop=end-pad;
            Stage(s,x,first,w,Math.Max(1,stop-first));
            b.Fill(x,stop,w,pad,UI.Panel);
            if(writing!=null){
                b.ClearHits();
                b.Text(x+1,stop,w-16,s.Player+"  →  "+s.Current.Name,UI.Accent);
                b.Right(x+w-14,stop,13,writing.Value.Length+" / 12000",UI.Dim);
                writing.Draw(b,x+1,stop+1,w-2,pad-1,L.T("说点什么，或用 *星号* 描写动作…"));
                Hints("F2",L.T("发送"),"Enter",L.T("换行"),"Esc",L.T("暂存"),"Ctrl+V",L.T("粘贴"));return;
            }
            int ty=stop+(pad==3?1:0);
            if(tavern.Busy){
                b.Text(x+1,ty,w-14,tavern.Speaker.Name+L.T(" 正在接话")+new string('.',1+frame/4%3)+"   "+(int)turnTime.Elapsed.TotalSeconds+"s",UI.Success);
                b.Tag(x+w-11,ty,L.T("Z 停止"),UI.Alert,UI.Accent,"Z");
            }else if(s.Current==null){
                b.Tag(x+1,ty,L.Pick("A 添加角色","A Add role"),UI.Selected,UI.Accent,"A");
                b.Tag(x+w/2,ty,L.Pick("I 导入角色卡","I Import"),UI.Selected,UI.Accent,"I");
            }else{
                string mode=s.Replies>1 && w>=48?L.T("  ·  最多 ")+s.Replies+L.T(" 人"):"";
                b.Text(x+2,ty,w-19,s.Player+"  →  "+s.Current.Name+mode,UI.Hint);
                b.Tag(x+w-16,ty,L.T("Enter 发言"),UI.Red,UI.On,"Enter");
                b.Hot(x,stop,w,pad,()=>Input("Enter"));
            }
            if(tavern.Problem!=""){
                b.Tag(x,end,L.Pick("! 详情","! Details"),UI.Alert,UI.Danger,"!");
                b.Tag(x+12,end,L.Pick("K 接话","K Continue"),UI.Selected,UI.Accent,"K");
                b.Text(x+25,end,w-25,tavern.Problem,UI.Danger);
            }else if(s.Last!=null && s.Last.Takes.Count>1){
                b.Tag(x,end,"←",UI.Selected,UI.Success,"Left");
                b.Text(x+5,end,10,(s.Last.Choice+1)+" / "+s.Last.Takes.Count,UI.Success);
                b.Tag(x+16,end,"→",UI.Selected,UI.Success,"Right");
                b.Tag(x+21,end,L.Pick("R 重写","R Reroll"),UI.Selected,UI.Accent,"R");
            }else b.Keys(x,end,w,UI.Canvas,"Tab",L.Pick("换人","Next role"),"K",L.Pick("接话","Continue"),"R",L.Pick("重写","Reroll"),"Esc",L.Pick("返回公司","Office"));
            Hints("A",L.T("角色"),"E",L.T("编辑"),"I",L.T("导入"),"G",L.T("场景"),"N",L.T("新故事"),"F",L.T("存档"),"B",L.T("分支"),"Space",L.T("重听"),"Esc",L.T("返回"));
        }
        void ArrangeStage(Story s,int w){
            // Only the final turn can be swiped. Reflow that turn or append new
            // lines without touching older text on animation frames.
            if(staged!=s || stageWidth!=w || stage.Count>s.Turns.Count){
                stage.Clear();staged=s;stageWidth=w;stageRows=0;
            }
            int last=stage.Count-1;
            if(last>=0 && stage[last].Selection!=s.Turns[last].Selected){
                stageRows=stage[last].Y;stage.RemoveAt(last);
            }
            for(int i=stage.Count;i<s.Turns.Count;i++){
                var take=s.Turns[i].Selected;
                var lines=take.Parts().Select((part,index)=>new {text=part.Trim(),action=index%2==1})
                    .Where(p=>p.text.Length!=0)
                    .SelectMany(p=>UI.Wrap(p.text,w-5).Select(text=>new StageLine{Action=p.action,Text=text})).ToArray();
                stage.Add(new StageEntry{Selection=take,Lines=lines,Y=stageRows});
                stageRows+=lines.Length+2;
            }
        }
        void Stage(Story s,int x,int y,int w,int h){
            ArrangeStage(s,w);
            roleMax=Math.Max(0,stageRows-h);roleScroll=UI.Limit(roleScroll,0,roleMax);
            int skip=roleMax-roleScroll,lo=0,hi=stage.Count;
            while(lo<hi){
                int mid=lo+(hi-lo)/2;
                if(stage[mid].Y+stage[mid].Lines.Length<skip)lo=mid+1;else hi=mid;
            }
            for(int i=lo;i<stage.Count && stage[i].Y<skip+h;i++){
                int row=y+stage[i].Y-skip;
                var t=s.Turns[i];var lines=stage[i].Lines;
                if(row+1+lines.Length>y){
                    bool talking=sound.Active && sound.Message==-1-i;
                    int tone=UI.Tone(t.Speaker);
                    if(row>=y){
                        b.Text(x+2,row,w-19,t.Name+(t.Opening?L.T("    开场白"):""),tone);
                        string status=t.Speaker==0?L.T("我   ")+UI.Clock(t.Time):L.T(t.Selected.Mood)+"   "+UI.Clock(t.Time);
                        b.Right(x+w-16,row,14,talking?sound.Meter:status,talking?UI.Success:UI.Dim);
                    }
                    for(int j=Math.Max(0,y-row-1);j<lines.Length && row+1+j<y+h;j++){
                        int at=row+1+j;
                        b.Fill(x,at,1,1,tone);
                        var line=lines[j];
                        b.Text(x+2,at,w-5,line.Text,line.Action?UI.Hint:UI.Text);
                    }
                    int chosen=i;
                    if(t.Speaker!=0)b.Hot(x,Math.Max(y,row),w,Math.Min(row+lines.Length+1,y+h)-Math.Max(y,row),
                        ()=>{listenAt=chosen;PlayTurn(t,true);});
                }
            }
            if(s.Turns.Count==0)b.Center(x,y+h/2,w,s.Current==null?L.T("还没有角色，先邀请一位。"):L.T("按 Enter 开场，或按 K 让角色先说。"),UI.Hint);
            b.Scroll(x+w-1,y,h,stageRows,skip,index=>roleScroll=Math.Max(0,roleMax-index));
        }
        void CastPane(Story s,int w){
            int h=end-top;
            b.Fill(0,top,w,h,UI.Panel);
            b.Text(2,top+1,w-12,(w<30?L.T("酒馆  "):L.T("酒馆  /  "))+(tavern.Book.Index+1)+"/"+tavern.Book.Stories.Count,UI.Accent);
            b.Right(w-10,top+1,8,L.T("F 存档"),UI.Hint);
            b.Hot(0,top,w,2,()=>Input("F"));
            int first=top+3;
            if(h>=20){
                var actor=sound.Active && sound.Thread==-1?s.Find(sound.Speaker):tavern.Busy?tavern.Speaker:s.Current;
                NightBar(w,first,actor);first+=9;
            }
            int step=h>=15?3:2;
            int limit=Math.Max(1,(end-first-2)/step);
            var actors=s.OnStage.ToList();
            int start=UI.Limit(actors.IndexOf(s.Current)-limit/2,0,actors.Count-limit);
            for(int i=0;i<limit && start+i<actors.Count;i++){
                var r=actors[start+i];
                int y=first+i*step;
                if(r==s.Current){b.Fill(1,y,w-2,2,UI.Selected);b.Fill(1,y,1,2,UI.Tone(r.Id));}
                bool replying=tavern.Busy && tavern.Speaker==r;
                bool talking=sound.Active && sound.Thread==-1 && sound.Speaker==r.Id;
                b.Text(3,y,w-6,r.Name+(talking?"  "+sound.Meter:replying?L.T("   接话中"):""),UI.Tone(r.Id));
                b.Text(3,y+1,w-5,r.Model+"  /  "+VoiceFx.Names[VoiceFx.Select(r.Id,r.Voice)],UI.Dim);
                b.Hot(1,y,w-2,2,()=>tavern.Select(r.Id));
                b.Hot(2,y+1,w-3,1,()=>SwitchModel(r.Id,r));
            }
            b.Scroll(w-1,first,end-first-2,actors.Count*step,start*step,index=>tavern.Select(actors[index/step].Id));
            b.Text(2,end-1,w-4,L.T("公司派工已挂起"),UI.Dim);
        }
        void NightBar(int w,int y,Role role){
            b.Fill(1,y,w-2,8,0x261F2C);
            for(int row=0;row<2;row++){
                int sy=y*2+row*6+4;
                for(int i=2;i<w-2;i++)b.Pixel(i,sy,0x75504A);
                for(int i=3;i<w-3;i+=3){
                    int tint=new[]{0x4F7164,0xA2644F,0x725478,0x536581}[(i+row)%4];
                    b.Pixel(i,sy-3,tint);
                    for(int k=0;k<2;k++){b.Pixel(i+k,sy-2,tint);b.Pixel(i+k,sy-1,tint);}
                }
            }
            if(role!=null){
                var actor=c.Catalog.First(a=>a.Key.ToString()==role.Avatar);
                int rise=sound.Active?sound.Lift:tavern.Busy && frame/6%2!=0?1:0;
                b.Portrait(actor,w/2-8,y+2,false,rise);
            }
            for(int i=1;i<w-1;i++){b.Pixel(i,y*2+14,0xC38360);b.Pixel(i,y*2+15,0x5C3432);}
            int flame=frame/4%3;
            for(int j=0;j<2;j++){
                int x=j==0?3:w-5;
                b.Pixel(x,y*2+9+flame%2,UI.Accent);b.Pixel(x,y*2+10,UI.Accent);
                for(int i=11;i<14;i++){b.Pixel(x,y*2+i,0xE8B286);b.Pixel(x+1,y*2+i,0xA56648);}
            }
        }
    }
}
