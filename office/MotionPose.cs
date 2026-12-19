namespace Coco {
    using System;
    using System.Linq;

    // A cue describes the actor independently of the room and foreground props.
    internal struct MotionPose {
        public int Lean,Rise,Gaze,Act;
        public bool Blink;
        public MotionPose(bool blink){
            Lean=Rise=Gaze=0;
            Act=-1;Blink=blink;
        }
    }

    internal sealed partial class Scene {
        public const int CareStart=18, StudioStart=24, CrittersStart=40, BreaktimeStart=56, LinkStart=72;
        public static readonly string[] Actions=ClassicNames().Concat(CareNames()).Concat(StudioNames())
            .Concat(CrittersNames()).Concat(BreaktimeNames()).Concat(Flight.Names()).ToArray();

        // Keep original key poses, blinks and cross-desk handoffs in sync with the
        // longer tracks. The room clock remains continuous across a change of cue.
        static int ClassicTime(int frame){return frame%Cycle*ClassicTicks/Cycle;}
        void Cue(int action,int tick,ref MotionPose pose){
            layer=Layer.Monitor;
            int x=m+1,y=d-11;
            if(action<StudioStart) {
                CarePose(action-CareStart,tick,ref pose);
                CareMonitor(action-CareStart,tick,x,y);
            }else if(action<CrittersStart) {
                StudioPose(action-StudioStart,tick,ref pose);
                StudioMonitor(action-StudioStart,tick,x,y);
            }else if(action<BreaktimeStart) {
                CrittersPose(action-CrittersStart,tick,ref pose);
                CrittersMonitor(action-CrittersStart,tick,x,y);
            }else if(action<LinkStart){
                BreaktimePose(action-BreaktimeStart,tick,ref pose);
                BreaktimeMonitor(action-BreaktimeStart,tick,x,y);
            }else{
                LinkCue(action-LinkStart,tick,x,y,ref pose);
            }
        }
        void Foreground(int action,int tick,int x,int y){
            if(action<StudioStart)CareProps(action-CareStart,tick,x,y);
            else if(action<CrittersStart)StudioProps(action-StudioStart,tick,x,y);
            else if(action<BreaktimeStart)CrittersProps(action-CrittersStart,tick,x,y);
            else if(action<LinkStart)BreaktimeProps(action-BreaktimeStart,tick,x,y);
        }
    }
}
