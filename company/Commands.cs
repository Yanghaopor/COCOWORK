namespace Coco {
    using System;
    using System.Linq;
    using System.Collections.Generic;

    // Rows and the labels on the bottom bar dispatch the same key as the keyboard.
    internal sealed class Commands {
        readonly string[] pairs;
        readonly string title;
        int at;
        public Commands(string caption,string[] actions){
            title=caption;pairs=actions;
        }
        public string Key(string k,int height){
            if(k=="Esc" || k=="Ctrl+C")return "Esc";
            if(k=="Enter")return pairs[at*2];
            int distance=Math.Max(1,height-6);
            int delta=k=="Down" || k=="Tab"?1:k=="Up" || k=="Shift+Tab"?-1:k=="PgUp"?-distance:k=="PgDn"?distance:0;
            at=UI.Limit(at+delta,0,pairs.Length/2-1);
            if(k=="Home")at=0;
            if(k=="End")at=pairs.Length/2-1;
            if(delta==0 && k!="Home" && k!="End")
                for(int i=0;i<pairs.Length;i+=2)if(k==pairs[i])return k;
            return null;
        }
        public Board Draw(int width,int height,Action<string> key){
            var b=new Board(width,height,key);
            int w=Math.Min(width-4,62),x=(width-w)/2;
            int count=pairs.Length/2,h=Math.Min(count,height-6);
            int y=(height-h-4)/2;
            b.Fill(x,y,w,h+3,UI.Panel);
            b.Text(x+2,y+1,w-13,title,UI.Accent);
            b.Tag(x+w-7,y+1,"Esc",UI.Field,UI.Hint,"Esc");
            int first=UI.Limit(at-h/2,0,count-h);
            for(int i=0;i<h;i++){
                int j=first+i,row=y+3+i;
                if(j==at)b.Fill(x,row,w-1,1,UI.Selected);
                string action=pairs[j*2];
                b.Text(x+2,row,10,action,UI.Accent);
                b.Text(x+13,row,w-15,pairs[j*2+1],j==at?UI.Text:UI.Hint);
                b.Hot(x,row,w-1,1,()=>{at=j;key("Enter");});
            }
            b.Scroll(x+w-1,y+3,h,count,first,index=>at=index);
            b.Text(x+1,y+h+3,w-11,(at+1)+" / "+count,UI.Dim);
            if(count>h){
                b.Tag(x+w-10,y+h+3,"↑",UI.Field,UI.Hint,"PgUp");
                b.Tag(x+w-5,y+h+3,"↓",UI.Field,UI.Hint,"PgDn");
            }
            return b;
        }
    }

    internal sealed partial class Dashboard {
        Commands menu;
        void More(string[] pairs){menu=new Commands(L.Pick("更多操作","More actions"),pairs);}
        void Navigate(){
            var items=new List<string>();
            for(int i=1;i<pages.Length;i++){items.Add(i.ToString());items.Add(pages[i]);}
            if(page!=9)items.AddRange(new[]{"V",L.Pick("动作演示","Animation"),"W",L.Pick("工位照","Desk photos"),
                "P",c.Data.Paused?L.Pick("继续派工","Resume dispatch"):L.Pick("暂停派工","Pause dispatch"),
                "Z",L.Pick("停止当前轮","Stop current turn")});
            items.AddRange(new[]{"0",L.Pick("静音 / 恢复","Toggle voice"),"-",L.Pick("降低音量","Volume down"),
                "+",L.Pick("提高音量","Volume up"),"?",L.Pick("帮助","Help"),"Q",L.Pick("退出","Quit")});
            menu=new Commands(L.Pick("COCO  /  导航","COCO  /  Menu"),items.ToArray());
        }
        string[] ExtraKeys(){
            if(form!=null && document=="" && browser==null && form.Edit==null && !form.Picking && form.CreateTask!=null)
                return new[]{"F6",L.Pick("转为任务","Create task")};
            if(form!=null && document=="" && browser==null && form.Edit==null && !form.Picking && models==null && form.Preview!=null)
                return new[]{"T",L.Pick("试听","Preview voice")};
            if(Modal || writing!=null)return new string[0];
            if(page==1 && c.Staff.Any() && !news)return new[]{"L",L.Pick("切换模型","Switch model"),"C",L.Pick("聊天","Chat"),"M",L.Pick("邮件","Mail"),"S",L.Pick("拆解项目","Plan"),"B",L.Pick("设计组织","Organize")};
            if(page==5 || page==6)return new[]{"[",L.Pick("上一句","Previous"),"]",L.Pick("下一句","Next"),"Tab",L.Pick("切换","Switch"),"L",L.Pick("切换模型","Switch model")};
            if(page==9)return new[]{"L",L.Pick("切换模型","Switch model"),"K",L.Pick("接话","Continue"),"R",L.Pick("重写","Reroll"),"X",L.Pick("安排出场","Cast"),
                "Tab",L.Pick("换人","Next role"),"J",L.Pick("设定","Scenario"),"O",L.Pick("导出","Export"),
                "T",L.Pick("试听","Preview voice"),"Y",L.Pick("复制剧情","Copy story"),"[",L.Pick("上一句","Previous line"),"]",L.Pick("下一句","Next line"),
                "Left",L.Pick("上一候选","Previous take"),"Right",L.Pick("下一候选","Next take")};
            return new string[0];
        }
    }
}
