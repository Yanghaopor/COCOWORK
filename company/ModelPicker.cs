namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    internal sealed partial class Dashboard {
        sealed class Picker {
            public readonly AgentRun Runner=new AgentRun();
            public Task<ModelCatalog> Loading;
            public string[] Options=new string[0];
            public string Source="";
            public int Selected;
        }
        Picker models;
        void SwitchModel(int id,Role role=null){
            if(role!=null)tavern.Idle();
            var person=role==null?c.Live(id):role.Actor();
            var d=new Sheet(L.Pick("切换模型  /  ","Switch model  /  ")+person.Name,L.T("保存"),
                L.Pick("只更改此人的执行器和模型，从下一次调用生效。","Only this person's harness and model change, starting with the next call."));
            var engine=d.Choice(L.T("执行器"),AgentRun.Engines,Array.IndexOf(AgentRun.Engines,person.Engine));
            var model=ModelField(d,engine,person.Model);
            d.Submit=()=>{
                if(role==null){
                    // A reply may have updated private notes while the picker was open.
                    var updated=CopyOf(c.Live(id));
                    updated.Engine=engine.Display;updated.Model=model.Text.Trim();c.Edit(updated);
                }else{
                    var updated=CopyOf(role);
                    updated.Engine=engine.Display;updated.Model=model.Text.Trim();tavern.AddRole(updated);
                }
                Toast(person.Name+"    /    "+L.T(engine.Display)+"    /    "+model.Text);
            };
            form=d;d.At=1;LoadModels();
        }
        static Field ModelField(Sheet sheet,Field engine,string initial){
            var field=sheet.Text(L.T("模型 ID"),initial,100,false,L.Pick(
                "点这里或按 Enter 读取执行器的模型列表，M 手动填写。保存后从下一次调用生效。",
                "Click or press Enter for this harness's models. M enters an ID. Changes take effect on the next call."));
            field.Engine=engine;
            var drafts=new Dictionary<string,string>();
            string previous=engine.Display;
            engine.Changed=()=>{
                drafts[previous]=field.Text;
                previous=engine.Display;
                string saved;
                field.Text=drafts.TryGetValue(previous,out saved)?saved:previous=="Codex"?"gpt-6-luna":"";
            };
            return field;
        }
        void LoadModels(){
            if(models!=null && models.Loading!=null)return;
            string engine=form.Active.Engine.Display;
            var list=new Picker();
            models=list;
            list.Loading=Task.Run(()=>ModelCatalog.Load(list.Runner,engine,c.Root));
        }
        void CloseModels(){
            var old=models;models=null;
            if(old==null || old.Loading==null)return;
            old.Runner.Cancel();
            old.Loading.ContinueWith(t=>System.Diagnostics.Debug.WriteLine(t.Exception.GetBaseException().GetType().Name),
                TaskContinuationOptions.OnlyOnFaulted);
        }
        bool FinishModels(){
            var list=models;
            if(list==null || list.Loading==null || !list.Loading.IsCompleted)return false;
            try{
                var result=list.Loading.GetAwaiter().GetResult();
                list.Options=result.Models;list.Source=result.Source;
                list.Selected=Math.Max(0,Array.IndexOf(list.Options,form.Active.Text));
            }catch(Exception ex){
                System.Diagnostics.Debug.WriteLine("Model list: "+ex.GetType().Name);
                list.Source=L.Pick("未能读取列表，请检查执行器设置。可按 M 输入 ID。","Can't load models. Check the harness or press M to enter an ID.");
            }finally{list.Loading=null;}
            return true;
        }
        void ModelKey(string k){
            if(k=="Esc"){CloseModels();return;}
            if(k=="M"){
                CloseModels();var field=form.Active;form.Edit=new EditBuffer(field.Text,false,field.Max);return;
            }
            if(k=="F5" || k=="R"){LoadModels();return;}
            if(models.Loading!=null)return;
            if(k=="Enter"){
                if(models.Options.Length==0){ModelKey("M");return;}
                form.Active.Text=models.Options[models.Selected];CloseModels();return;
            }
            models.Selected=UI.Limit(Scrolled(models.Selected,k),0,models.Options.Length-1);
        }
        void ShowModels(){
            var list=models;var field=form.Active;
            int w=Math.Min(width-4,86),x=(width-w)/2;
            int n=list.Options.Length;
            b.Heading(x+1,top,w-14,L.Pick("选择模型","Select model")+"  /  "+field.Engine.Caption,UI.Accent);
            if(n!=0)b.Right(x+w-12,top,11,(list.Selected+1)+" / "+n);
            b.Text(x+1,top+1,w-2,L.Pick("当前  ","Current  ")+(field.Text==""?"—":field.Text),UI.Hint);
            int y=top+3,h=Math.Max(1,end-y-1);
            int start=UI.Limit(list.Selected-h/2,0,n-h);
            b.Fill(x,y,w,n>0?Math.Min(h,n):h,UI.Panel);
            if(list.Loading!=null)b.Center(x,y+h/2,w,L.Pick("正在读取模型 ","Loading models ")+"|/-\\"[frame/3%4],UI.Success);
            else if(n==0){
                b.Center(x,y+h/2,w,L.Pick("无可选模型，点击手动填写","No models. Click to enter an ID."),UI.Accent);
                b.Hot(x,y,w,h,()=>ModelKey("M"));
            }else{
                for(int i=0;i<h && i+start<n;i++){
                    int j=start+i;
                    b.Option(x,y+i,w,j,list.Options[j],j==list.Selected,list.Options[j]==field.Text);
                    b.Hot(x,y+i,w,1,()=>{list.Selected=j;ModelKey("Enter");});
                }
                b.Scroll(x+w-1,y,h,n,start,index=>list.Selected=index);
            }
            b.Text(x+1,end-1,w-2,list.Source,n==0?UI.Danger:UI.Dim);
            if(n>0)b.Text(x+1,end,w-2,list.Options[list.Selected],UI.Success);
            Hints("Enter",L.T("选定"),"F5",L.Pick("刷新","Refresh"),"M",L.Pick("手动填写","Enter ID"),"Esc",L.T("返回"));
        }
    }
}
