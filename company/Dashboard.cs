namespace Coco {
    using System;
    using System.Linq;
    using System.IO;
    using System.Collections.Generic;

    internal sealed partial class Dashboard : IDisposable, IConsoleView {
        public int Revision {get{return c.Revision;}}
        readonly Company c;
        public readonly ToolPanel Tools;
        public Action Review;
        readonly string[] pages={"",L.T("办公室"),L.T("员工"),L.T("任务"),L.T("审批"),L.T("聊天"),L.T("邮箱"),L.T("设置"),L.T("工具"),L.T("酒馆")};
        int page=1,frame,top,end,width,height;
        Board b;
        Office album;
        Sheet form;
        Browser browser;
        string question="",questionTitle="",notice="",document="",documentTitle="";
        Action yes;
        int documentScroll;
        bool error,halted;
        DateTime clearAt;
        public bool Done {get;private set;}
        bool Modal {get{return menu!=null || form!=null || question!="" || document!="" || browser!=null;}}
        public bool Animated {get{
            if(menu!=null)return false;
            if(moves!=null)return moves.Animated;
            if(album!=null)return album.Animated;
            bool desks=page==1 && brief==null && (!news || width>=110);
            bool portrait=page==2 && end-top>=20 && (width>=SplitAt || people.Detail);
            return sound.Active || models!=null && models.Loading!=null || !Modal && (desks || portrait || page==8 && Tools.Busy || page==9 || c.Busy);
        }}
        public int TickDelay {get{return sound.Pending?35:200;}}
        public Dashboard(Company company,IAudio output=null){
            c=company;
            savedMoves.UnionWith(c.Data.SavedMoves.Where(i=>i>=0 && i<Scene.Actions.Length));
            Tools=new ToolPanel(c.Root);posted=seenPosts=c.Data.Posts.Count;sound=new Speech(c.Root,output??new WaveOutput());
            if(c.Space!=null && c.Space.Created)
                Toast(L.T("项目已创建    7 填写项目要求    ")+(c.Staff.Any()?L.T("S 拆解项目    N 派工"):L.T("H 招聘第一位员工")));
        }
        public void Dispose(){CloseModels();sound.Dispose();if(tavern!=null)tavern.Dispose();Tools.Dispose();}
        public bool Tick(){
            bool dirty=Tools.FinishScan();
            if(dirty && page!=8 && !Modal && writing==null && Tools.Updates)Toast(L.T("8 查看更新   ")+Tools.Summary);
            dirty=FinishModels() || dirty;
            if(notice!="" && DateTime.UtcNow>=clearAt){notice="";dirty=true;}
            if(!Modal && page==9){
                try{dirty=RoleTick() || dirty;}
                catch(Exception ex){Info(L.T("酒馆回合未保存"),ex.Message);}
            }else if(page!=9 && !halted){
                try{c.Tick(!Modal);}
                catch(Exception ex){halted=true;Info(L.T("调度已停止，请核对账册后重启"),ex.Message);}
            }
            return UpdateAudio() || dirty;
        }
        void Toast(string text,bool failed=false){
            notice=UI.One(text);error=failed;clearAt=DateTime.UtcNow.AddSeconds(failed?8:4);
        }
        void Safe(Action action){
            try{action();}
            catch(Exception ex){
                if(UI.Len(ex.Message)>width-4)Info(L.T("操作未完成"),ex.Message);
                else Toast(ex.Message,true);
            }
        }
        void Ask(string title,string body,Action accept){
            questionTitle=title;question=body;yes=accept;
        }
        void Info(string title,string body){
            documentTitle=title;document=body==""?L.T("（空）"):body;documentScroll=0;
        }
        public void Click(Board view,int x,int y){
            Safe(()=>view.Click(x,y));
        }
        public void Wheel(int x,int delta){
            if((album!=null || moves!=null) && menu==null){Input(delta>0?"N":"P");return;}
            if(!Modal && page==1 && brief!=null){
                if(briefLeft>0)inspect=x>=briefLeft;
                Input(delta>0?"Down":"Up");return;
            }
            bool left=width>=SplitAt && x<ListWidth;
            if(!Modal && writing==null && page>=2 && page<=4 && left)CurrentList.Detail=false;
            if(!Modal && writing==null && page==1 && width>=110)news=x>=width-Math.Min(width/3,34)-2;
            bool list=page>=2 && page<=4 && !CurrentList.Detail || (page==5 || page==6) && !Box.State.Detail;
            if(Modal || writing!=null || page==1 || page==8 || left || (width<SplitAt && list))Input(delta>0?"Down":"Up");
            else Input(delta>0?"WheelDown":"WheelUp");
        }
        void Leave(){
            if(page==9 && tavern.Busy)Ask(L.T("退出酒馆"),L.T("将停止当前回话，已写下的剧情保留。"),()=>Done=true);
            else if(c.Busy)Ask(L.T("退出工作台"),L.T("当前轮次仍在运行。退出将停止本轮，保留已写入的文件。之后可在任务中心重试。"),()=>Done=true);
            else Done=true;
        }
        void Go(int target){
            brief=null;
            if(target==9){EnterTavern();return;}
            if(page==9){
                tavern.Idle();sound.Stop();page=1;
            }
            if(target==7){Settings();return;}
            page=target;
            if(page==8 && Tools.Empty)Tools.ScanVersions();
        }
        public void Input(string key,string text=""){Safe(()=>Handle(key,text));}
        void Handle(string k,string text){
            notice="";
            if(menu!=null){
                string action=menu.Key(k,height);
                if(action!=null){
                    menu=null;
                    if(k!="Esc" && k!="Ctrl+C")Handle(action,"");
                }
                return;
            }
            if(album!=null || moves!=null){
                if(album!=null){if(!album.Key(k))album=null;}else MoveKey(k);
                if(k=="S")SaveFavorites();
                return;
            }
            if(k=="Ctrl+C")k=Modal || writing!=null?"Esc":"Q";
            if(document!=""){
                if(k=="Esc" || k=="Enter" || k=="Q" || k=="?" || k=="F1")document="";
                else if(k=="Y")Copy(document);
                else documentScroll=Scrolled(documentScroll,k);
                return;
            }
            if(question!=""){
                if(k=="Y"){
                    var act=yes;yes=null;question="";act();
                }else if(k=="N" || k=="Esc" || k=="Q"){question="";yes=null;}
                return;
            }
            if(browser!=null){BrowserKey(k);return;}
            if(form!=null){FormKey(k,text);return;}
            if(writing!=null){
                if(page==9)RoleWrite(k,text);else WriteKey(k,text);
                return;
            }
            if(k=="Q"){Leave();return;}
            if(k=="Menu"){Navigate();return;}
            if(k=="F1" || k=="?"){if(page==9)RoleHelp();else Help();return;}
            if(k=="0" || k=="-" || k=="+" || k=="="){AudioKey(k);return;}
            if(k.Length==1 && k[0]>='1' && k[0]<='9'){Go(k[0]-'0');return;}
            if(page==9){RoleKey(k);return;}
            if(k=="P"){c.Data.Paused=!c.Data.Paused;c.Save();Toast(c.Data.Paused?L.T("已暂停新派工，当前轮次将继续。"):L.T("已恢复派工"));return;}
            if(k=="Z"){
                Work target=c.Current;
                if(page==5 || page==6){
                    Box.Update(c);
                    target=Box.Active==null?null:Box.Active.Pending;
                }else if(page==3 || page==4)target=c.Job(CurrentList.Id);
                else if(page==2)target=c.ActiveFor(people.Id);
                if(target!=null && c.Running(target))Ask(L.T("停止当前轮"),L.T("将中断 ")+target+L.T("，已有文件会保留。"),()=>c.Abort(target));
                else Toast(L.T("没有运行中的轮次。"));
                return;
            }
            if(k=="U" && page!=8){Go(8);return;}
            if(k=="V" || k=="W"){
                album=new Office(c.Root,Path.Combine(c.Home,"employees"),"team",k=="W",c,savedMoves);return;
            }
            if(height<14 || width<38)return;
            if(page==5 || page==6){InboxKey(k);return;}
            if(page==1 && brief!=null && k!="N" && k!="S"){BriefKey(k);return;}
            if(page==1 && k=="D"){OpenBrief();return;}
            if(k=="Esc"){
                if(page==1){Leave();return;}
                if(page>=2 && page<=4 && CurrentList.Detail){CurrentList.Detail=false;return;}
                Go(1);return;
            }
            if(page==8){Tools.Key(k,height,()=>{Company.Require(!c.Busy,L.T("请在没有员工运行时更新。"));Review();});return;}
            if(k=="H"){EmployeeForm(0);return;}
            if(k=="G"){Appoint();return;}
            if(k=="B"){Design();return;}
            if(k=="S"){NewTask(0,true);return;}
            if(k=="N"){
                var active=page==1 && !news?c.Staff.ElementAtOrDefault(seat):null;
                NewTask(active!=null?active.Id:page==2?people.Id:0);return;
            }
            if((page==1 || page==2) && (k=="I" || k=="F" || k=="K")){
                var selected=page==1?c.Staff.ElementAtOrDefault(seat):c.Get(people.Id);
                if(selected==null){if(k=="F"){Handle("V","");Handle("F","");}else Toast(L.T("请先招聘一位员工。"));return;}
                PickMove(selected.Id,k);return;
            }
            if(page==1 && k=="R"){EnterTavern();return;}
            if(page==1)OfficeKey(k);
            else ListKey(k);
        }
        int Scrolled(int start,string key){
            int delta=Math.Max(2,end-top-6);
            switch(key){
                case "Home":return 0;
                case "End":return int.MaxValue/2;
                case "Up":return Math.Max(0,start-1);
                case "Down":return start+1;
                case "WheelUp":return Math.Max(0,start-3);
                case "WheelDown":return start+3;
                case "PgUp":return Math.Max(0,start-delta);
                case "PgDn":return start+delta;
                default:return start;
            }
        }
        public Board Render(int cols,int rows,int tick){
            frame=tick;width=cols;height=rows;
            b=new Board(cols,rows,k=>Input(k),More);
            if(cols<38 || rows<14){
                b.Center(0,rows/2,cols,L.T("COCO   至少 39 x 14    Q 退出"),UI.Accent);
                b.Hot(0,rows/2,cols,1,()=>Input("Q"));return b;
            }
            if(menu!=null)return menu.Draw(cols,rows,k=>Input(k));
            if(moves!=null)return MoveView();
            if(album!=null){
                album.Tick(tick);
                return album.RenderView(cols,rows,k=>Input(k),More);
            }
            top=height>=25?4:2;end=height-(height>=25?3:2);
            Header();
            if(document!="")ReadDocument();
            else if(question!="")Confirmation();
            else if(browser!=null)ShowBrowser();
            else if(form!=null)ShowForm();
            else if(page==1 && brief!=null)BriefPage();
            else if(page==1)OfficePage();
            else if(page<=4)ListPage();
            else if(page<=6)InboxPage();
            else if(page==8)Tools.Draw(b,top,end,frame);
            else RolePage();
            if(notice!=""){
                b.Screen.Text.RemoveAll(l=>l.Y==end);
                b.Fill(0,end,width,1,error?UI.Alert:UI.Note);
                b.Text(2,end,width-4,notice,error?UI.Danger:UI.Success);
                b.Hot(0,end,width,1,()=>notice="");
            }
            return b;
        }
        void Header(){
            bool tall=top>=4;
            int y=tall?1:0;
            int origin=tall && width>=100?27:10;
            if(origin==27)b.Logo(1,0);
            else b.Tag(1,y,"COCO",UI.Red);
            if(Modal){
                string title=document!=""?documentTitle:question!=""?questionTitle:browser!=null?browser.Title:form.Title;
                b.Heading(origin,y,width-origin-10,title);
                b.Tag(width-7,y,"Esc",UI.Text,UI.Canvas,"Esc");
                if(tall)b.Line(origin,2,width-origin-2,UI.Text);
                return;
            }
            b.Hot(0,0,origin,top,()=>Input("Menu"));
            bool narrow=width<75;
            if(narrow){
                b.Heading(origin,y,width-origin-12,"0"+page+"  "+pages[page]);
                b.Tag(width-11,y,L.Pick("≡ 菜单","≡ Menu"),UI.Text,UI.Canvas,"Menu");
                if(tall)b.Line(origin,2,width-origin-2,UI.Red);
                return;
            }
            int free=width-origin-1;
            int tab=Math.Min(14,(free-(free>=91?10:0))/9);
            bool numbered=!tall && tab>=pages.Max(s=>UI.Len(s))+3;
            for(int n=1;n<pages.Length;n++){
                int x=origin+(n-1)*tab;
                int current=n;
                bool active=n==page;
                string label=pages[n];
                if(tall){
                    b.Text(x,0,tab,"0"+n,active?UI.Red:UI.Dim,-1,active);
                    b.Text(x,1,tab-1,label,active?UI.Accent:UI.Text,-1,true);
                    b.Line(x,2,tab-1,active?UI.Red:UI.Line);
                }else{
                    if(numbered)label=n+" "+label;
                    int bg=active?UI.Red:UI.Canvas;
                    b.Fill(x,y,tab-1,1,bg);
                    b.Text(x,y,tab-1,label,active?UI.On:UI.Text,bg,true);
                }
                b.Hot(x,0,tab,top,()=>Input(current.ToString()));
            }
            int rest=free-tab*9;
            if(rest>=8){
                string fx=sound.Active?sound.Meter:SoundLabel;
                b.Right(width-1-rest,y,rest,fx,Muted?UI.Dim:UI.Text);
                if(tall)b.Right(width-1-rest,0,rest,L.Pick("声音","SOUND"),UI.Dim);
                b.Hot(width-1-rest,0,rest,top,()=>Input("0"));
            }
        }
        void Hints(params string[] pairs){
            int y=height-1;
            b.Fill(0,y,width,1,UI.Panel);
            bool help=!Modal && writing==null;
            b.Keys(1,y,width-(help?11:2),UI.Panel,pairs.Concat(ExtraKeys()).ToArray());
            if(help)b.Tag(width-9,y,L.T("? 帮助"),UI.Panel,UI.Hint,"?");
        }
        void Confirmation(){
            int w=Math.Min(width-6,74),x=(width-w)/2;
            var body=UI.Wrap(question,w-6).ToArray();
            int h=Math.Min(end-top,body.Length+6),y=top+(end-top-h)/2;
            b.Fill(x,y,w,h,UI.Panel);b.Line(x,y,w,UI.Danger);
            b.Text(x+3,y+1,w-6,questionTitle,UI.Danger);
            for(int i=0;i<body.Length && i<h-4;i++)b.Text(x+3,y+3+i,w-6,body[i]);
            b.Tag(x+3,y+h-1,L.T("Y 确认"),UI.Red,UI.On,"Y");b.Tag(x+14,y+h-1,L.T("N 取消"),UI.Field,UI.Text,"N");
            Hints("Esc",L.T("取消"));
        }
        void ReadDocument(){
            int w=Math.Min(116,width-4),x=(width-w)/2;
            var lines=UI.Wrap(document,w-5).ToArray();
            int h=end-top;
            documentScroll=UI.Limit(documentScroll,0,lines.Length-h);
            b.Fill(x,top,w,h,UI.Panel);
            for(int i=0;i<h && i+documentScroll<lines.Length;i++){
                var s=lines[i+documentScroll];
                b.Text(x+2,top+i,w-5,s,s.StartsWith("◆ ")?UI.Accent:s.StartsWith("+")?UI.Success:s.StartsWith("-")?UI.Danger:UI.Text);
            }
            b.Scroll(x+w-1,top,h,lines.Length,documentScroll,index=>documentScroll=index);
            Hints("Esc",L.T("返回"),"PgUp",L.T("上页"),"PgDn",L.T("下页"),"Y",L.T("复制全文"));
        }
        void Help(){
            Info(L.T("操作指南   /   按 Esc 返回"),
                L.T("◆ 页面    1 办公室    2 员工    3 任务    4 审批    5 聊天    6 邮箱    7 设置    8 工具    9 RP 酒馆\n")+
                L.T("方向键选中，Enter 打开。窄屏用 Tab 切换列表与详情。PgUp / PgDn 翻页，Home / End 到头尾。\n")+
                L.Pick("点击 COCO 导航，点击底栏或更多操作。点模型名或按 L 切换模型，F5 刷新，M 手填 ID。\n",
                       "Click COCO to navigate. Use the bottom bar or More. Click a model or press L to switch, F5 to refresh, M for an ID.\n")+
                L.Pick("F 动作库    I 关怀    K 双人工位    O 打开飞来的消息    D 工作简报\n","F Moves    I Care    K Duo    O Open delivery    D Brief\n")+
                L.Pick("联动 Tab 换搭档，Enter 在本机玩。C 聊天，M 邮件，F2 发起。动作库 S 收藏。V 后按 T 连播。\n",
                       "Duo · Tab to change partner, Enter to play locally. C chat, M mail, F2 to start. S to save a move. V then T for the reel.\n")+
                L.Pick("简报 R 调研、T 验证，派工前按 F2 确认。任务页 F 筛选、O 上游、] 下游、T 验收开发交付。\n","Brief R assessment / T checks, F2 confirms. Tasks F filter, O upstream, ] downstream, T verify delivery.\n")+
                L.T("P 暂停或继续派工    Z 停止当前轮    V 动作演示    W 工位照    Q 退出工作台\n\n")+
                L.T("◆ 办公室与员工\nH 招聘    E 编辑档案    G 任命与授权    B 设计组织    X 解雇    C 聊天    M 邮件\n")+
                L.T("办公室用方向键选座，Tab 切换公司动态。员工页可按 Enter 编辑在职员工。\n\n")+
                L.T("◆ 任务与审批\nN 新建任务    S 拆解项目    A 批准    R 退回或重试    X 否决或取消    J 交接\n")+
                L.T("D 浏览项目或交付目录    Y 复制任务报告\n\n")+
                L.T("◆ 聊天与邮箱\nN 新消息    D 安排同事互发    Enter 回复    Tab 切换收件人    / 搜索    F 按员工筛选\n")+
                L.Pick("聊天不会调用工具。按 F6 将草稿或自己的消息转为任务，确认后执行。点自己发过的消息可以选定原文。\n",
                       "Chat does not run tools. F6 turns your draft or your own message into a task for review. Click a sent message to select it.\n")+
                L.T("I 只看未读    Y 复制会话    Esc 先清除筛选，再返回办公室。离职员工只能查阅历史。\n\n")+
                L.T("◆ 程序拟声\n0 静音或恢复    - / + 音量    空格重听或停止    [ / ] 上一句、下一句    编辑档案按 T 试听\n\n")+
                L.T("◆ 输入与保存\n表单用上下键选字段，左右键切换选项，Enter 编辑。目录字段可按 B 浏览本机。\n")+
                L.T("Ctrl+A 全选，Ctrl+V 粘贴。多行文本按 Enter 换行，F2 结束编辑，回到表单再按 F2 提交。\n")+
                L.T("聊天输入时按 F2 或 Ctrl+Enter 发送。Esc 取消，确认操作必须明确按 Y。"));
        }
    }
}
