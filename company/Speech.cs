namespace Coco {
    using System;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Runtime.InteropServices;

    internal interface IAudio {
        void Start(byte[] wav);
        void Stop();
    }
    internal sealed class WaveOutput : IAudio {
        [DllImport("winmm.dll",EntryPoint="PlaySoundW")]
        static extern bool PlaySound(IntPtr address,IntPtr module,uint flags);
        const uint Async=1,NoDefault=2,Memory=4;
        GCHandle buffer;
        public void Start(byte[] wav){
            Stop();
            buffer=GCHandle.Alloc(wav,GCHandleType.Pinned);
            if(!PlaySound(buffer.AddrOfPinnedObject(),IntPtr.Zero,Async|NoDefault|Memory)){
                buffer.Free();throw new InvalidOperationException(L.T("无法播放拟声，请检查音频输出设备。"));
            }
        }
        public void Stop(){
            if(!buffer.IsAllocated)return;
            // WinMM requires a live buffer until playback is stopped.
            PlaySound(IntPtr.Zero,IntPtr.Zero,0);buffer.Free();
        }
    }

    internal sealed class Speech : IDisposable {
        readonly IAudio output;
        readonly Lazy<VoiceFx> synth;
        readonly Queue<Line> queue=new Queue<Line>();
        readonly Stopwatch clock=new Stopwatch();
        CancellationTokenSource cancel;
        Task<VoiceFx.Clip> generating;
        VoiceFx.Clip clip;
        sealed class Line {
            public string Name,Text,Mood;
            public int Id,Voice,Message,Thread,Volume,Limit;
        }
        public int Message,Thread,Speaker;
        public string Name;
        public bool Active {get{return clip!=null;}}
        public bool Pending {get{return Active || generating!=null || queue.Count>0;}}
        int peakUnit;
        int Level(int index){
            return !Active || index<0 || index>=clip.Peaks.Length?0:Math.Min(7,clip.Peaks[index]/peakUnit);
        }
        public int Lift {get{return Level((int)(clock.ElapsedMilliseconds/40))/3;}}
        public string Meter {get{
            if(!Active)return "";
            int time=(int)(clock.ElapsedMilliseconds/40);
            var b=new StringBuilder();
            for(int i=time-4;i<=time;i++)b.Append("▁▂▃▄▅▆▇█"[Level(i)]);
            return b.ToString();
        }}
        public Speech(string root,IAudio device){
            output=device;synth=new Lazy<VoiceFx>(()=>new VoiceFx(root));
        }
        public void Speak(Employee p,Posting m,int level,bool explicitPlay,int style=-1){
            int voice=style<0?p.Voice:style;
            if(explicitPlay)Stop();
            if(voice==VoiceFx.Names.Length-1 || level==0 || !p.Active && !explicitPlay)return;
            if(queue.Count>=3)queue.Dequeue();
            queue.Enqueue(new Line{Id=p.Id,Name=p.Name,Voice=voice,Text=m.Text,Mood=string.IsNullOrEmpty(m.Mood)?p.Mood:m.Mood,Thread=m.Thread,Message=m.Id,
                Volume=level,Limit=explicitPlay?35:m.Channel=="邮件"?5:9});
        }
        public void Stop(){
            queue.Clear();output.Stop();clip=null;Message=Thread=Speaker=0;clock.Reset();
            if(cancel!=null)cancel.Cancel();
        }
        public bool Pump(){
            bool changed=false;
            if(clip!=null){
                if(clock.ElapsedMilliseconds<clip.Duration)return false;
                output.Stop();clock.Stop();clip=null;changed=true;
            }
            if(generating!=null){
                if(!generating.IsCompleted)return changed;
                try{
                    var ready=generating.GetAwaiter().GetResult();
                    if(!cancel.IsCancellationRequested && ready!=null){
                        peakUnit=Math.Max(1,ready.Peaks.Max()/7);
                        output.Start(ready.Wav);clip=ready;clock.Restart();return true;
                    }
                }catch(OperationCanceledException){changed=true;}
                finally{cancel.Dispose();cancel=null;generating=null;}
            }
            if(queue.Count>0){
                var item=queue.Dequeue();
                Message=item.Message;Thread=item.Thread;Speaker=item.Id;Name=item.Name;
                cancel=new CancellationTokenSource();
                var token=cancel.Token;
                generating=Task.Run(()=>synth.Value.Render(item.Id,item.Voice,item.Mood,item.Text,item.Volume,item.Limit,token),token);
            }
            return changed;
        }
        public void Dispose(){
            Stop();
            if(generating==null)return;
            try{generating.GetAwaiter().GetResult();}
            catch(OperationCanceledException ex){Debug.WriteLine(ex.Message);}
            finally{cancel.Dispose();}
        }
    }

    internal sealed partial class Dashboard {
        readonly Speech sound;
        int posted,previousMode=1;
        bool Muted {get{return c.Data.VoiceMode==0 || c.Data.VoiceVolume<=0;}}
        string SoundLabel {get{return Muted?L.T("已静音"):"FX "+c.Data.VoiceVolume+"%";}}
        bool UpdateAudio(){
            try{
                while(posted<c.Data.Posts.Count){
                    var m=c.Data.Posts[posted++];
                    if(Muted || m.From==0 || m.Channel=="邮件" && c.Data.VoiceMode<2)continue;
                    var p=c.Get(m.From);
                    if(p!=null)sound.Speak(p,m,c.Data.VoiceVolume,false);
                }
                return sound.Pump();
            }catch(Exception ex){sound.Stop();Toast(L.T("拟声未播放  /  ")+ex.Message,true);return true;}
        }
        void AudioKey(string k){
            if(k=="0"){
                if(Muted){
                    if(c.Data.VoiceMode==0)c.Data.VoiceMode=previousMode;
                    if(c.Data.VoiceVolume==0)c.Data.VoiceVolume=40;
                }else{previousMode=c.Data.VoiceMode;c.Data.VoiceMode=0;}
            }else c.Data.VoiceVolume=UI.Limit(c.Data.VoiceVolume+(k=="-"?-10:10),0,100);
            sound.Stop();c.Save();Toast(L.T("程序拟声  /  ")+SoundLabel);
        }
        void Preview(Employee p,int style){
            Company.Require(!Muted,L.T("当前已静音，请先在工作台按 0 开启拟声。"));
            Company.Require(style!=VoiceFx.Names.Length-1,L.T("当前员工已静音。"));
            if(p.Id==0)p=new Employee{Id=page==9?tavern.Room.NextId:c.NextId(),Name=L.T("试听")};
            var text=page==9?L.T("外面的雨还没停。要来碗热汤吗？"):L.T("老板，早上好！今天先做什么呀？");
            sound.Speak(p,new Posting{Text=text},c.Data.VoiceVolume,true,style);
            Toast(VoiceFx.Names[VoiceFx.Select(p.Id,style)]+"   /   "+text);
        }
        void Listen(string key){
            var box=Box;var t=box.Active;
            if(t==null)return;
            if(key=="Space" && sound.Active && sound.Thread==t.Id){sound.Stop();return;}
            var lines=t.Posts.Where(m=>m.From!=0).ToArray();
            Company.Require(lines.Length>0,L.T("还没有员工发言。"));
            int index=Array.FindIndex(lines,m=>m.Id==box.Spoken);
            if(index<0)index=lines.Length-1;
            index=UI.Limit(index+(key=="["?-1:key=="]"?1:0),0,lines.Length-1);
            var entry=lines[index];box.Spoken=entry.Id;
            var item=bubbles.FirstOrDefault(a=>a.Post==entry);
            if(item!=null)box.State.Scroll=UI.Limit(total-cachedHeight-item.Y+1,0,historyMax);
            Company.Require(!Muted,L.T("已静音，按 0 开启。"));
            var p=c.Get(entry.From);
            Company.Require(p.Voice!=VoiceFx.Names.Length-1,L.T("该员工已静音。"));
            sound.Speak(p,entry,c.Data.VoiceVolume,true);
        }
    }
}
