namespace Coco {
    using System;

    internal sealed partial class Scene {
        static string[] StudioNames() {
            return new[] {
                L.Pick("画日出","Painting dawn"), L.Pick("盖爪印","Paw stamps"),
                L.Pick("剪窗花","Paper cutting"), L.Pick("折纸鹤","Origami crane"),
                L.Pick("绣爱心","Heart stitch"), L.Pick("拉陶坯","Throwing clay"),
                L.Pick("拍立得","Instant photo"), L.Pick("录唱片","Studio take"),
                L.Pick("调颜料","Mixing paint"), L.Pick("画墨竹","Ink bamboo"),
                L.Pick("搭城堡","Block castle"), L.Pick("装机器人","Building a bot"),
                L.Pick("看显微镜","Microscopy"), L.Pick("焊电路","Soldering"),
                L.Pick("排流程","Flowchart"), L.Pick("归档案","Filing")
            };
        }

        // Follow the working end of each tool. The matching props use desk coordinates
        // for fixed surfaces and actor coordinates for hands and carried objects.
        void StudioPose(int n,int t,ref MotionPose p) {
            p.Gaze=1;
            switch(n) {
                case 0:
                    p.Lean=Pulse(t,4,21,38,2)+Pulse(t,38,46,58,2)-Pulse(t,55,61,71,1);
                    p.Rise=Pulse(t,0,5,12,1)-Pulse(t,23,33,40,1)+Pulse(t,44,51,56,1);
                    p.Act=t<51?0:t<62?15:-1;
                    break;
                case 1:
                    int press=t%28;
                    p.Lean=Pulse(t,22,42,62,2);
                    p.Rise=t<56?Pulse(press,11,15,20,2)-Pulse(press,17,21,27,1):0;
                    p.Blink|=t<56 && press>=14 && press<=16;
                    p.Act=t>=56?15:press<17?10:16;
                    break;
                case 2:
                    p.Lean=Ramp(t,4,39,2)-Ramp(t,46,59,3)+Ramp(t,63,71,1);
                    p.Rise=t<42?Pulse(t%10,2,6,9,1):-Pulse(t,47,56,65,2);
                    p.Act=t<42?0:t<60?13:15;
                    break;
                case 3:
                    p.Lean=Pulse(t,0,21,38,2)+Pulse(t,40,57,71,1);
                    p.Rise=Pulse(t,6,14,21,1)+Pulse(t,23,31,36,2)-Pulse(t,35,46,65,2);
                    p.Act=t<33?0:t<45?16:15;
                    break;
                case 4:
                    p.Lean=Pulse(t,4,18,29,1)+Pulse(t,31,43,58,2);
                    p.Rise=t<55?Pulse(t%10,4,7,10,1):-Pulse(t,55,60,70,1);
                    p.Act=t<55?0:15;
                    break;
                case 5:
                    p.Lean=Pulse(t,1,15,40,2)+Pulse(t,42,50,63,1);
                    p.Rise=Pulse(t,2,13,26,2)-Pulse(t,25,43,54,2)+Pulse(t,53,62,69,1);
                    p.Act=t<46?10:t<60?15:-1;
                    break;
                case 6:
                    p.Lean=-Pulse(t,1,15,26,1)+Pulse(t,26,41,54,2)-Pulse(t,54,61,69,1);
                    p.Rise=-Pulse(t,5,16,23,1)+Pulse(t,20,23,30,2)-Pulse(t,46,56,66,1);
                    p.Gaze=t<28?0:1;
                    p.Blink|=t>=21 && t<=24;
                    p.Act=t<20 || t>=50?15:-1;
                    break;
                case 7:
                    p.Lean=Pulse(t,0,8,17,1)+Pulse(t,16,38,62,2);
                    p.Rise=t<60?Wave(t,12,1)-Pulse(t,32,38,50,1):Pulse(t,60,65,71,1);
                    p.Blink|=t>=31 && t<=40;
                    p.Act=t<8?0:t<60?12:15;
                    break;
                case 8:
                    p.Lean=-Pulse(t,0,9,20,1)+Pulse(t,17,26,35,2)+Pulse(t,36,46,57,1);
                    p.Rise=Pulse(t,6,13,20,1)+Pulse(t,24,31,38,1)-Pulse(t,48,58,69,1);
                    p.Gaze=t<15?-1:1;
                    p.Act=t>=54?15:0;
                    break;
                case 9:
                    p.Lean=Pulse(t,2,22,33,1)+Pulse(t,33,46,58,2);
                    p.Rise=Pulse(t,0,8,15,1)-Pulse(t,15,28,35,2)+Pulse(t,48,54,60,1);
                    p.Act=t<51?16:t<59?10:-1;
                    break;
                case 10:
                    int block=t%10;
                    p.Lean=t<60?Pulse(block,1,6,10,1)+(t/10%2):0;
                    p.Rise=t<60?-Pulse(block,0,4,9,t<30?1:2):Pulse(t,60,66,71,1);
                    p.Act=t<60?16:15;
                    break;
                case 11:
                    p.Lean=Pulse(t,0,17,30,2)+Pulse(t,29,39,49,1)-Pulse(t,47,57,68,1);
                    p.Rise=Pulse(t,6,12,21,1)+Pulse(t,29,33,38,1)-Pulse(t,42,49,58,2);
                    p.Act=t<40?0:t<57?15:3;
                    break;
                case 12:
                    p.Lean=Ramp(t,1,15,2)-Ramp(t,49,59,2)+Pulse(t,57,61,69,1);
                    p.Rise=Ramp(t,5,16,1)-Ramp(t,43,53,2)+Ramp(t,58,70,1);
                    p.Blink|=t>=13 && t<16;
                    p.Act=t<16?16:t>=50?15:-1;
                    break;
                case 13:
                    int fuse=t%16;
                    p.Lean=Pulse(t,10,42,60,2);
                    p.Rise=t<48?Pulse(fuse,1,6,9,1)-Pulse(fuse,8,10,14,1):-Pulse(t,49,57,68,1);
                    p.Blink|=t<48 && (fuse==8 || fuse==9);
                    p.Act=t<48?0:15;
                    break;
                case 14:
                    p.Lean=Pulse(t,2,13,22,1)+Pulse(t,21,39,58,2);
                    p.Rise=Pulse(t,10,16,21,1)-Pulse(t,26,35,46,1)+Pulse(t,47,53,61,1);
                    p.Act=t<55?16:15;
                    break;
                case 15:
                    int file=t%18;
                    p.Lean=t<54?Pulse(file,3,12,18,2):Pulse(t,54,62,70,1);
                    p.Rise=t<54?-Pulse(file,1,8,14,1)+Pulse(file,12,15,18,1):Pulse(t,56,61,66,2);
                    p.Gaze=t<54 && file<=4?-1:1;
                    p.Act=t<54?0:t<64?10:15;
                    break;
            }
        }

        void StudioMonitor(int n,int t,int x,int y) {
            switch(n) {
                case 0: StudioHorizon(x,y,t); break;
                case 1: StudioSeal(x,y,t); break;
                case 2: StudioPattern(x,y,t); break;
                case 3: StudioClouds(x,y,t); break;
                case 4: StudioSampler(x,y,t); break;
                case 5: StudioProfile(x,y,t); break;
                case 6: StudioViewfinder(x,y,t); break;
                case 7: StudioReels(x,y,t); break;
                case 8: StudioSwatches(x,y,t); break;
                case 9: StudioMoon(x,y,t); break;
                case 10: StudioPlan(x,y,t); break;
                case 11: StudioGears(x,y,t); break;
                case 12: StudioCells(x,y,t); break;
                case 13: StudioBoard(x,y,t); break;
                case 14: StudioLinks(x,y,t); break;
                case 15: StudioFolders(x,y,t); break;
            }
        }

        void StudioProps(int n,int t,int x,int y) {
            switch(n) {
                case 0: StudioEasel(t,x,y); break;
                case 1: StudioStamp(t,x,y); break;
                case 2: StudioScissors(t,x,y); break;
                case 3: StudioCrane(t,x,y); break;
                case 4: StudioHoop(t,x,y); break;
                case 5: StudioWheel(t,x,y); break;
                case 6: StudioCamera(t,x,y); break;
                case 7: StudioMic(t,x,y); break;
                case 8: StudioPalette(t,x,y); break;
                case 9: StudioScroll(t,x,y); break;
                case 10: StudioCastle(t,x,y); break;
                case 11: StudioRobot(t,x,y); break;
                case 12: StudioLens(t,x,y); break;
                case 13: StudioIron(t,x,y); break;
                case 14: StudioChart(t,x,y); break;
                case 15: StudioArchive(t,x,y); break;
            }
        }

        // Only enamel, pigments and the actor's hands escape the room's grey tones.
        void StudioTint(int x,int y,int rgb,int width=1,int height=1) {
            Layer before=layer;
            layer=Layer.Character;
            Box(x,y,width,height,rgb);
            layer=before;
        }

        void StudioGrip(int x,int y,int tx,int ty,int t) {
            Layer before=layer;
            layer=Layer.Character;
            int side=tx<x?-1:1, sx=x+side*5,sy=y+7;
            // Keep the mitten outside the eyes on short desks.
            if(ty<sy && Math.Abs(tx-x)<5) tx=sx;
            if(Handless) {
                // Three moving sparks indicate a levitating implement.
                for(int i=0;i<3;i++) {
                    int k=(t+i*4)%12;
                    Dot(sx+(tx-sx)*k/12,sy+(ty-sy)*k/12+Wave(k,12,1),k<4?actor.Edge:actor.Coat);
                }
                Dot(tx,ty,Paper);
            } else {
                if(Math.Abs(tx-sx)<=6) {
                    int elbow=(sx+tx)/2;
                    Line(sx,sy,elbow,sy+1,actor.Edge);
                    Line(elbow,sy+1,tx,ty,actor.Edge);
                } else {
                    Dot(tx-2*side,ty+1,actor.Edge);
                }
                Box(tx-1,ty,3,1,actor.Edge);
                Box(tx-1,ty-1,2,1,actor.Coat);
                Dot(tx,ty,actor.Coat);
            }
            layer=before;
        }

        static int StudioMix(int a,int b,int pct) {
            int q=100-pct;
            return ((((a>>16)*q+(b>>16)*pct)/100)<<16) |
                (((((a>>8)&255)*q+((b>>8)&255)*pct)/100)<<8) |
                (((a&255)*q+(b&255)*pct)/100);
        }
    }
}
