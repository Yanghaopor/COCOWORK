namespace Coco {
    using System;
    using System.Linq;
    using System.IO;
    using System.Collections.Generic;

    internal sealed partial class Dashboard : IDisposable {
        readonly Company c;
        readonly string[] pages={"","办公室","员工","任务","审批","聊天","邮箱","设置","工具","酒馆"};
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
        bool Modal {get{return form!=null || question!="" || document!="" || browser!=null;}}
        public bool Animated {get{return sound.Active || album!=null || !Modal && (page<=2 || page==8 && scan!=null || page==9 || c.Busy);}}
        public int TickDelay {get{return sound.Pending?35:200;}}
        public Dashboard(Company company,IAudio output=null){
            c=company;posted=c.Data.Posts.Count;sound=new Speech(c.Root,output??new WaveOutput());
            if(c.Space!=null && c.Space.Created)
                Toast("项目已创建    7 填写项目要求    "+(c.Staff.Any()?"S 拆解项目    N 派工":"H 招聘第一位员工"));
        }
        public void Dispose(){sound.Dispose();if(tavern!=null)tavern.Dispose();StopScan();}
        public bool Tick(){
            bool dirty=FinishScan();
            if(notice!="" && DateTime.UtcNow>=clearAt){notice="";dirty=true;}
            if(!Modal && page==9){
                try{dirty=RoleTick() || dirty;}
                catch(Exception ex){Info("酒馆回合未保存",ex.Message);}
            }else if(!Modal && !halted){
                try{c.Tick();}
                catch(Exception ex){halted=true;Info("调度已停止，请核对账册后重启",ex.Message);}
            }
            return UpdateAudio() || dirty;
        }
        void Toast(string text,bool failed=false){
            notice=UI.One(text);error=failed;clearAt=DateTime.UtcNow.AddSeconds(failed?8:4);
        }
        void Safe(Action action){
            try{action();}
            catch(Exception ex){
                if(UI.Len(ex.Message)>width-4)Info("操作未完成",ex.Message);
                else Toast(ex.Message,true);
            }
        }
        void Ask(string title,string body,Action accept){
            questionTitle=title;question=body;yes=accept;
        }
        void Info(string title,string body){
            documentTitle=title;document=body==""?"（空）":body;documentScroll=0;
        }
        public void Click(Board view,int x,int y){
            if(album==null && (writing==null || y==height-1))Safe(()=>view.Click(x,y));
        }
        public void Wheel(int x,int delta){
            if(Modal || album!=null || page==1 || page==8 || (width>=SplitAt && x<ListWidth))
                Input(delta>0?"Down":"Up");
            else Input(delta>0?"WheelDown":"WheelUp");
        }
        void Leave(){
            if(page==9 && tavern.Busy)Ask("退出酒馆","将停止当前回话，已写下的剧情保留。",()=>Done=true);
            else if(c.Busy)Ask("退出工作台","当前轮次仍在运行。退出将停止本轮，保留已写入的文件。之后可在任务中心重试。",()=>Done=true);
            else Done=true;
        }
        void Go(int target){
            if(target==9){EnterTavern();return;}
            if(page==9){
                tavern.Idle();sound.Stop();page=1;
            }
            if(target==7){Settings();return;}
            page=target;
            if(page==8 && scan==null && inventory==null)ScanVersions();
        }
        public void Input(string key,string text=""){Safe(()=>Handle(key,text));}
        void Handle(string k,string text){
            notice="";
            if(album!=null){
                if(k=="Esc" || k=="Q" || k=="Ctrl+C"){album=null;return;}
                ConsoleKey code;
                string name=k=="Space"?"Spacebar":k=="."?"OemPeriod":k=="Left"||k=="Right"||k=="Up"||k=="Down"?k+"Arrow":
                    k.Length==1 && char.IsDigit(k[0])?"D"+k:k;
                if(Enum.TryParse(name,true,out code) && !album.Input(code))album=null;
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
            if(k=="F1" || k=="?"){if(page==9)RoleHelp();else Help();return;}
            if(k=="0" || k=="-" || k=="+" || k=="="){AudioKey(k);return;}
            if(k.Length==1 && k[0]>='1' && k[0]<='9'){Go(k[0]-'0');return;}
            if(page==9){RoleKey(k);return;}
            if(k=="P"){c.Data.Paused=!c.Data.Paused;c.Save();Toast(c.Data.Paused?"已暂停新派工，当前轮次将继续。":"已恢复派工");return;}
            if(k=="Z"){
                if(c.Busy)Ask("停止当前轮","将中断 "+c.Current+"，已有文件会保留。",()=>c.Abort());
                else Toast("没有运行中的轮次。");
                return;
            }
            if(k=="U" && page!=8){Go(8);return;}
            if(k=="V" || k=="W"){
                album=new Office(c.Root,Path.Combine(c.Home,"employees"),"team",k=="W");return;
            }
            if(height<14 || width<38)return;
            if(page==5 || page==6){InboxKey(k);return;}
            if(k=="Esc"){
                if(page==1){Leave();return;}
                if(page>=2 && page<=4 && CurrentList.Detail){CurrentList.Detail=false;return;}
                Go(1);return;
            }
            if(page==8){VersionKey(k);return;}
            if(k=="H"){EmployeeForm(0);return;}
            if(k=="G"){Appoint();return;}
            if(k=="B"){Design();return;}
            if(k=="S"){NewTask(0,true);return;}
            if(k=="N"){NewTask(page==2?people.Id:0);return;}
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
            b=new Board(cols,rows,k=>Input(k));
            if(cols<38 || rows<14){
                b.Center(0,rows/2,cols,"COCO   至少 39 x 14    Q 退出",UI.Peach);return b;
            }
            if(album!=null){
                if(!album.IsAlbum)album.Tick();
                return new Board(album.Render(cols,rows));
            }
            top=height>=25?3:2;end=height-(height>=25?3:2);
            Header();
            if(document!="")ReadDocument();
            else if(question!="")Confirmation();
            else if(browser!=null)ShowBrowser();
            else if(form!=null)ShowForm();
            else if(page==1)OfficePage();
            else if(page<=4)ListPage();
            else if(page<=6)InboxPage();
            else if(page==8)VersionPage();
            else RolePage();
            if(notice!=""){
                b.Screen.Text.RemoveAll(l=>l.Y==end);
                b.Fill(0,end,width,1,error?UI.Warm:UI.Cool);
                b.Text(2,end,width-4,notice,error?UI.Rose:UI.Mint);
            }
            return b;
        }
        void Header(){
            b.Fill(0,0,width,top,UI.Side);
            int y=top==3?1:0;
            if(Modal){
                b.Tag(1,y,"COCO",UI.Peach);
                string title=document!=""?documentTitle:question!=""?questionTitle:browser!=null?browser.Title:form.Title;
                b.Text(9,y,width-18,"/   "+title,UI.Text);
                b.Tag(width-7,y,"Esc",UI.Block,UI.Hint,"Esc");return;
            }
            int origin=width>=113 && top==3?20:9;
            if(origin==20)b.Logo(2,0);else b.Tag(1,y,"COCO",UI.Peach);
            int tab=width>=120?10:width>=96?9:width>=82?8:7;
            if(width<73){
                b.Text(9,y,width-22,page+"  "+pages[page],UI.Text);
                b.Tag(width-12,y,"? 导航",UI.Block,UI.Hint,"?");
            }else for(int n=1;n<pages.Length;n++){
                int x=origin+(n-1)*tab;
                int current=n;
                string label=n+" "+(n==1 && tab<=8?"办公":pages[n]);
                int bg=n==page?UI.Warm:UI.Side;
                b.Fill(x,y,tab-1,1,bg);
                b.Center(x,y,tab-1,label,n==page?UI.Peach:UI.Hint,bg);
                if(n==page)b.Rule(x,y+1,tab-1,UI.Peach);
                b.Hot(x,y,tab,2,()=>Input(current.ToString()));
            }
            int free=width-origin-tab*9;
            if(free>=10){
                string mode=page==9?"RP":c.Data.Paused?"已暂停":c.Busy?c.Activity:"公司";
                if(free>=19)mode+="  "+SoundLabel;
                else if(page==9 || !c.Busy && !c.Data.Paused)mode=SoundLabel;
                if(sound.Active)mode=sound.Meter;
                b.Right(width-free,y,free-1,mode,page!=9 && c.Data.Paused?UI.Gold:UI.Mint);
                b.Hot(width-free,y,free,1,()=>Input("0"));
            }
        }
        void Hints(params string[] pairs){
            int y=height-1;
            b.Fill(0,y,width,1,UI.Side);
            bool help=!Modal && writing==null;
            b.Keys(1,y,width-(help?11:2),UI.Side,pairs);
            if(help)b.Tag(width-9,y,"? 帮助",UI.Block,UI.Hint,"?");
        }
        void Confirmation(){
            int w=Math.Min(width-6,74),x=(width-w)/2;
            var body=UI.Wrap(question,w-6).ToArray();
            int h=Math.Min(end-top,body.Length+6),y=top+(end-top-h)/2;
            b.Fill(x,y,w,h,UI.Side);b.Line(x,y,w,UI.Rose);
            b.Text(x+3,y+1,w-6,questionTitle,UI.Rose);
            for(int i=0;i<body.Length && i<h-4;i++)b.Text(x+3,y+3+i,w-6,body[i]);
            b.Tag(x+3,y+h-1,"Y 确认",UI.Rose,UI.On,"Y");b.Tag(x+14,y+h-1,"N 取消",UI.Block,UI.Text,"N");
            Hints("Esc","取消");
        }
        void ReadDocument(){
            int w=Math.Min(116,width-4),x=(width-w)/2;
            var lines=UI.Wrap(document,w-5).ToArray();
            int h=end-top;
            documentScroll=UI.Limit(documentScroll,0,lines.Length-h);
            b.Fill(x,top,w,h,UI.Side);
            for(int i=0;i<h && i+documentScroll<lines.Length;i++){
                var s=lines[i+documentScroll];
                b.Text(x+2,top+i,w-5,s,s.StartsWith("◆ ")?UI.Peach:s.StartsWith("+")?UI.Mint:s.StartsWith("-")?UI.Rose:UI.Text);
            }
            b.Scroll(x+w-1,top,h,lines.Length,documentScroll);
            Hints("Esc","返回","PgUp","上页","PgDn","下页","Y","复制全文");
        }
        void Help(){
            Info("操作指南   /   按 Esc 返回",
                "◆ 页面    1 办公室    2 员工    3 任务    4 审批    5 聊天    6 邮箱    7 设置    8 工具    9 RP 酒馆\n"+
                "方向键选中，Enter 打开。窄屏用 Tab 切换列表与详情。PgUp / PgDn 翻页，Home / End 到头尾。\n"+
                "P 暂停或继续派工    Z 停止当前轮    V 动作演示    W 工位照    Q 退出工作台\n\n"+
                "◆ 办公室与员工\nH 招聘    E 编辑档案    G 任命与授权    B 设计组织    X 解雇    C 聊天    M 邮件\n"+
                "办公室用方向键选座，Tab 切换公司动态。员工页可按 Enter 编辑在职员工。\n\n"+
                "◆ 任务与审批\nN 新建任务    S 拆解项目    A 批准    R 退回或重试    X 否决或取消    J 交接\n"+
                "D 浏览项目或交付目录    Y 复制任务报告\n\n"+
                "◆ 聊天与邮箱\nN 新消息    D 安排同事互发    Enter 回复    Tab 切换收件人    / 搜索    F 按员工筛选\n"+
                "I 只看未读    Y 复制会话    Esc 先清除筛选，再返回办公室。离职员工只能查阅历史。\n\n"+
                "◆ 程序拟声\n0 静音或恢复    - / + 音量    空格重听或停止    [ / ] 上一句、下一句    编辑档案按 T 试听\n\n"+
                "◆ 输入与保存\n表单用上下键选字段，左右键切换选项，Enter 编辑。目录字段可按 B 浏览本机。\n"+
                "Ctrl+A 全选，Ctrl+V 粘贴。多行文本按 Enter 换行，F2 结束编辑，回到表单再按 F2 提交。\n"+
                "聊天输入时按 F2 或 Ctrl+Enter 发送。Esc 取消，确认操作必须明确按 Y。");
        }
    }
}
