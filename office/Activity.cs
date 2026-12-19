namespace Coco {
    using System;

    internal sealed partial class Scene {
        public const int Cycle=48;
        public static readonly string[] Actions = {
            L.T("写代码"),L.T("摸鱼"),L.T("跑测试"),L.T("同事交流"),L.T("排查故障"),L.T("喝咖啡"),L.T("打瞌睡"),L.T("审文档"),
            L.T("想点子"),L.T("发布上线"),L.T("玩游戏"),L.T("浇花"),L.T("开语音会"),L.T("伸懒腰"),L.T("吃拉面"),L.T("庆祝"),L.T("传纸飞机"),L.T("打印报告")
        };
        bool Handless { get { return "4578C".IndexOf(actor.Key)>=0; } }

        void Monitor(int t,int a) {
            layer=Layer.Monitor;
            int x=m+1,y=d-11;
            switch(a) {
                case 1: // Aquarium
                    Box(x,y,14,8,0x154368); Box(x,y+1,14,1,Blue);
                    Box(x,y+2,14,4,0x22688A);
                    Dot(x+2,y+6-(t/4)%5,Blue); Dot(x+11,y+6-((t/5+3)%5),Mint);
                    Line(x+1,y+7,x+2,y+5,Mint); Dot(x+12,y+6,Sea);
                    break;
                case 2:
                    for(int i=0;i<3;i++) {
                        int j=y+i*2+1;
                        bool done=t>=10+i*10;
                        Box(x+1,j,2,1,done?Mint:(t>=i*10?Amber:Steel));
                        Box(x+4,j,done?8:Ramp(t,i*10,i*10+10,8),1,done?Sea:Blue);
                    }
                    if(t>=32 && t<46) { Box(x,y,14,8,0x135449); Tick(x+4,y+3); }
                    break;
                case 3:
                    for(int i=0;i<3;i++) {
                        int start=x+(i==1?5:1);
                        Box(start,y+1+2*i,Ramp(t,1+i*14,9+i*14,7),1,i==1?Peach:Blue);
                    }
                    break;
                case 4:
                    for(int i=0; i<3; i++) Box(x+1,y+1+2*i,11,1,Steel);
                    if(t<32) {
                        int bx=x+4+Wave(t,18,2);
                        Box(bx,y+2,3,4,Rose);
                        Box(bx-1,y+3,5,1,Peach);
                        Dot(bx-1,y+1,Rose); Dot(bx+3,y+1,Rose);
                    } else Tick(x+3,y+4);
                    break;
                case 6:
                    Box(x,y,14,8,0x1C213E); Box(x+6,y+1,4,5,Paper);
                    Box(x+7,y+1,4,3,0x1C213E); Dot(x+3,y+3,Amber);
                    Dot(x+11,y+2,Wave(t,20,1)==0?Light:Steel);
                    break;
                case 7:
                    Box(x+1,y+1,12,2,0x672F45); Box(x+1,y+4,12,2,0x165452);
                    Box(x+2,y+1,4,1,Rose); Box(x+2,y+4,3+(t/4)%8,1,Mint);
                    break;
                case 9:
                    for(int i=0;i<6;i++) Dot(x+2*i+1,y+(t/2+i*3)%8,Slate);
                    if(t>28) Tick(x+3,y+4);
                    break;
                case 10:
                    Box(x,y,14,8,0x413879); Box(x,y+7,14,1,Mint);
                    int jump=Math.Max(0,Wave(t-3,16,4));
                    Box(x+3,y+5-jump,2,2,Amber); Dot(x+4,y+5-jump,Paper);
                    for(int i=0;i<2;i++) {
                        int obstacle=(11-t%16+16)%16+i;
                        if(obstacle<14) Box(x+obstacle,y+6,1,1,Rose);
                    }
                    Dot(x+10,y+2,Paper); Dot(x+9,y+2,Lilac);
                    break;
                case 12:
                    for(int i=0;i<12;i++) {
                        int amp=Math.Abs(Wave(t+2*i,11+i%3,3));
                        Box(x+1+i,y+4-amp,1,amp*2+1,i<6?Mint:Blue);
                    }
                    break;
                case 16:
                    for(int i=0;i<3;i++) Box(x+1,y+1+2*i,9-i*2,1,Steel);
                    if(t>30) Tick(x+4,y+4);
                    else Line(x+2,y+6,x+11,y+1,Blue);
                    break;
                case 17:
                    Box(x+3,y+1,8,6,Light);
                    Box(x+4,y+2,6,1,Sea);
                    for(int i=0;i<2;i++) Box(x+4,y+4+i,5-i,1,Slate);
                    if(t<31) Box(x+2,y+1+Ramp(t,4,30,5),10,1,Mint);
                    break;
                case 15:
                    Shine(x+3,y+3,Tabs[(t/4)%6]); Shine(x+9,y+4,Tabs[(t/4+1)%6]);
                    break;
                default:
                    Box(x,y,14,1,0x304866); Box(x+1,y,3,1,accent);
                    for(int i=0;i<3;i++) {
                        int length=3+((i*7+seed+t/12)%6);
                        int left=x+(i==1?4:1);
                        if (i==2 && a==0) length=1+Math.Min(9,t%24/2);
                        Box(left,y+2+i*2,length,1,i==1?Mint:Blue);
                        Box(left,y+2+i*2,2,1,i==1?Amber:Lilac);
                        if(i==2 && t%8<5) Dot(left+length+1,y+6,Paper);
                    }
                    break;
            }
        }

        void Tick(int x,int y) {
            Line(x,y,x+2,y+2,Mint); Line(x+2,y+2,x+6,y-2,Mint);
            Line(x+2,y+3,x+6,y-1,Paper);
        }
        void Mug(int x,int y,int t) {
            Box(x-2,y-3,5,4,Deep);
            Box(x+2,y-2,2,2,Paper);
            Box(x-2,y-3,4,4,Paper); Box(x-2,y-1,4,2,accent);
            Box(x-1,y-3,2,1,Wood);
            for(int i=0;i<2;i++) {
                int p=(i*3+t/3)%6;
                if(p<5) Dot(x-1+Wave(p,6,1),y-4-p,Light);
            }
        }
        // Offset the two sides by half a beat. The wrists stay attached as the claws move.
        void Claws(int x,int y,int t,int a,bool asleep) {
            bool crab=actor.Key=='1';
            for(int side=-1;side<=1;side+=2) {
                int beat=t+(side>0?4:0);
                int drop=Wave(beat,16,1);
                switch(a) {
                    case 0: drop=t%24<19?Pulse(beat%8,0,3,7,2):0; break;
                    case 1: if(side>0) drop-=Pulse(t,21,29,39,2); break;
                    case 3: case 12: drop=Wave(beat,8,1)-1; break;
                    case 6: drop=asleep?2:0; break;
                    case 10: drop=1+Wave(beat,8,1); break;
                    case 13: drop=-Lift(t,3); break;
                    case 15: drop=-Pulse(t%16,0,6,14,3); break;
                    case 16: if(side>0) drop=Pulse(t,0,5,9,2)-Pulse(t,6,11,19,3); break;
                }
                if(crab) {
                    int wrist=x+(side<0?-7:6);
                    Box(wrist,y+4+drop,2,2,actor.Coat);
                    Line(wrist,y+4,wrist,y+4+drop,actor.Coat);
                    int leg=x+(side<0?-3:2);
                    int tap=a==0 || a==10 ? Math.Max(0,drop) : 0;
                    Box(leg,y+8,1,2+tap,actor.Coat);
                    Box(leg+2*side,y+8,1,2-(drop<0?1:0),actor.Coat);
                } else {
                    int top=Math.Max(0,y+drop),baseX=x+(side<0?-8:4);
                    int joint=baseX+(side<0?2:1);
                    Line(joint,y+4,joint,top+2,actor.Edge);
                    for(int v=0;v<4;v++) for(int u=0;u<4;u++) {
                        int tone=actor.Sprite[v,(side<0?0:12)+u];
                        if(tone>=0) Dot(baseX+u,top+v,tone);
                    }
                    if(asleep || drop>0 || beat%8<3)
                        Dot(joint,top,actor.Coat);
                }
            }
        }

        // The terminal prompt reads left to right even when the desk is mirrored.
        void Prompt(int x,int y,int t,int a,bool blink,bool talk) {
            int dir=mirror?-1:1,led=actor.Sprite[3,5];
            if(blink) {
                int left=x-(mirror?2:3);
                Box(left,y+4,2,1,led); Box(left+4,y+4,2,1,led);
            } else if(talk) {
                for(int i=0;i<4;i++) {
                    int height=1+(t/2+i*2)%3;
                    Box(x+(2*i-3)*dir,y+6-height,1,height,led);
                }
            } else if((a==2 && t>=32) || (a==9 && t>28) || a==15) {
                Line(x-2*dir,y+4,x-dir,y+5,led);
                Line(x-dir,y+5,x+2*dir,y+2,led);
            } else {
                int start=x-(a==0 && t%8<3?2:3)*dir;
                Dot(start,y+3,led); Dot(start+dir,y+4,led); Dot(start,y+5,led);
                if(t%12<8) Box(x+(mirror?-3:1),y+5,3,1,led);
            }
        }

        void RobotFace(int x,int y,int t,int a,int gaze,bool blink,bool talk) {
            bool cline=actor.Key=='A';
            int eye=actor.Sprite[5,cline?5:6];
            if(cline) {
                int swing=Wave(t+seed,16,1)+gaze;
                int top=y+(blink?1:0);
                Line(x-1,y+2,x-1+swing,top,actor.Edge);
                Box(x-1+swing,top,2,1,t%12<3?actor.Sprite[2,7]:eye);
            } else {
                int glint=(t+seed)%24/2;
                if(glint<3) {
                    Dot(x-4+glint,y+2,actor.Sprite[1,4]);
                    Dot(x+1+glint,y+2,actor.Sprite[1,4]);
                }
            }
            for(int side=-1;side<=1;side+=2) {
                int left=x+(side<0?-3:1);
                if(blink) Box(left,y+6,2,1,eye);
                else if(a==15) {
                    Dot(left,y+6,eye); Dot(left+1,y+5,eye); Dot(left+2,y+6,eye);
                } else if(cline) Box(left+gaze,y+5,2,2,eye);
                else Box(left+(gaze>0 || (gaze==0 && side<0)?1:0),y+5,1,2,eye);
            }
            if(talk && !blink) Box(x-1,y+7,2,1,eye);
        }

        void PiLegs(int x,int y,int t,int a,bool tapping) {
            int step=Wave(t+seed,tapping?8:16,1);
            int spread=a==13?Lift(t,2):a==15?Pulse(t%16,1,7,14,2):0;
            for(int side=-1;side<=1;side+=2) {
                int hip=x+(side<0?-3:1);
                int toe=hip+step+side*spread;
                int bottom=y+9+(step==side?-1:tapping?2:0);
                for(int j=0;j<2;j++) Line(hip+j,y+4,toe+j,bottom,actor.Coat);
                Box(toe,bottom,2,1,actor.Edge);
            }
        }

        void Face(int x,int y,int t,int a,int gaze,bool blink) {
            char key=actor.Key;
            int flap=Wave(t+seed,16,1);
            bool talk=(a==3 || a==12) && t/3%2!=0;
            bool asleep=a==6 && blink;
            bool tapping=(a==0 && t%24<19) || a==10;
            for(int v=0;v<10;v++) for(int u=0;u<16;u++) {
                int color=actor.Sprite[v,u];
                if(color<0) continue;
                int px=key=='4' || key=='B' ? 15-u : u,py=v;
                switch(key) {
                    case '1':
                        if(v>=8 || u<2 || u>13) continue;
                        color=actor.Coat;
                        break;
                    case '2':
                        if(mirror) px=15-u;
                        if(color==actor.Sprite[3,5]) color=actor.Sprite[3,4];
                        if(v==8 && (u==3 || u==13)) {
                            int tap=tapping?(t/2+u/8)%2:0;
                            Box(x+px-8,y+7,1,2+tap,actor.Coat);
                        }
                        if(v==9 && flap==(u<8?-1:1)) py--;
                        break;
                    case '3':
                        if(v==4 && (u==6 || u==9)) color=actor.Sprite[3,6];
                        if(v==6 && u<4) py+=a==0?t/2%2:0;
                        if(v==6 && u>11) py+=a==0?1-t/2%2:0;
                        break;
                    case '4':
                        if(u>=12 && v<6) py+=flap;
                        if(v==5 && u==2 && blink) color=actor.Coat;
                        break;
                    case '5':
                        if(color==0xF1FAFF) color=actor.Coat;
                        break;
                    case '6':
                        if(u>=13) py+=flap;
                        if((u==2 || u==12) && v==0 && (t+seed)%24<3) py++;
                        break;
                    case '7':
                        if(mirror) px=15-u;
                        if((v==5 || v==6) && (u==6 || u==9)) color=actor.Sprite[5,5];
                        if(v>=4 && (u<3 || u>12)) py+=talk?-1:flap;
                        break;
                    case '8':
                        if(u>=12 || v>6 && u<4) py+=flap;
                        break;
                    case '9':
                        if(v==4 && (u==5 || u==9)) color=actor.Sprite[3,6];
                        break;
                    case 'A':
                        if(v<2) continue;
                        if((v==5 || v==6) && u>=5 && u<=10) color=actor.Sprite[4,5];
                        if(v==9 && tapping && (t/2+u/8)%2==0)
                            Box(x+px-8,y+10,1,2,color);
                        break;
                    case 'B':
                        if(u<=3 && v==3 && talk) py++;
                        if(u>=12 && v<7) py+=flap;
                        break;
                    case 'C':
                        if(v==9 && flap<0) color=actor.Sprite[7,7];
                        if(v==9 && flap>0) py--;
                        if(v==4 && blink && (u==7 || u==8)) color=actor.Sprite[3,7];
                        break;
                    case 'D':
                        if(v<4 && (u<4 || u>=12)) continue;
                        if(v==0 && flap==(u<8?1:-1)) px+=flap;
                        if(v==4 && (u==4 || u==5 || u==10 || u==11)) {
                            if(blink) color=actor.Coat;
                            else if(gaze!=0) color=actor.Sprite[4,u%2==(gaze>0?1:0)?5:4];
                        }
                        break;
                    case 'E':
                        if((u<=2 || u>=13) && v<=3) py+=flap;
                        break;
                    case 'F':
                        if(v>=4) continue;
                        if(v<2) {
                            if(blink && v==0) continue;
                            if(gaze<0) px+=u%2==1?1:-1;
                        }
                        break;
                    case 'G':
                        if(v==6 && blink && (u==5 || u==10)) color=actor.Sprite[7,5];
                        break;
                }
                Dot(x+px-8,y+py,color);
            }
            // Keep eyes inside their original visor or face, including when looking down.
            if(key=='1' || key=='D') {
                Claws(x,y,t,a,asleep);
                int ink=actor.Sprite[key=='1'?2:4,4];
                if(key=='1') {
                    for(int side=-1;side<=1;side+=2) {
                        int eye=x+(side<0?-4:3)+gaze;
                        if(blink) Box(eye-(side>0?1:0),y+3,2,1,ink);
                        else Box(eye,y+2,1,2,ink);
                    }
                }
                if(talk && !blink) Box(x-1,y+6,2,1,ink);
            } else if(key=='2') Prompt(x,y,t,a,blink,talk);
            else if(key=='7' || key=='A') RobotFace(x,y,t,a,gaze,blink,talk);
            else if(key=='F') {
                PiLegs(x,y,t,a,tapping);
                if(talk) Box(x-1,y+3,2,1,actor.Sprite[0,6]);
            } else if(key=='3' || key=='9') {
                int eye=key=='3'?actor.Sprite[4,6]:actor.Sprite[4,5];
                int left=key=='3'?-2:-3;
                int row=blink?5:4;
                Dot(x+left+(gaze>0?1:0),y+row,eye);
                Dot(x+1+(gaze<0?-1:0),y+row,eye);
            } else if (key=='5') {
                int look=Math.Min(0,gaze),row=blink?4:3;
                Box(x-1+look,y+row,blink?2:1,blink?1:2,0xF1FAFF);
                Box(x+2+look,y+row,blink?2:1,blink?1:2,0xF1FAFF);
                Dot(x+look,y+5,0xF1FAFF);
                if(talk && !blink) Dot(x+look,y+6,0xF1FAFF);
            } else if(blink) {
                switch(key) {
                    case '4': Box(x+4,y+5,2,1,Light); break;
                    case '6': case '8': case 'E':
                        int row=key=='6'?4:5;
                        int tone=actor.Sprite[row,5];
                        Box(x-4,y+row,2,1,tone); Box(x+1,y+row,2,1,tone);
                        break;
                    case 'B': Box(x+1,y+1,2,1,actor.Sprite[1,5]); break;
                }
            }
        }

        static int Pulse(int t,int start,int peak,int end,int height) {
            return Ramp(t,start,peak,height)-Ramp(t,peak,end,height);
        }

        public void Draw(int action,int frame,int neighbor=-1,int neighborFrame=0,int clock=-1) {
            int t=frame%Cycle, other=neighborFrame%Cycle;
            Room(frame,action,false,clock); Monitor(t,action);
            int lean=0,rise=0;
            int beat=(t+seed)%16, floatY=Wave(beat,16,1);
            bool blink=(t+seed)%Cycle<2;
            switch(action) {
                case 0:
                    lean=Pulse(t%24,0,10,22,1);
                    rise=t%24>=18 && t%24<21?1:0;
                    break;
                case 1:
                    lean=Lift(t,2)-Pulse(t,21,28,39,4);
                    rise=Pulse(t,15,21,25,1)-Pulse(t,22,28,37,2);
                    break;
                case 2:
                    lean=Pulse(t,1,19,33,2);
                    rise=Pulse(t,26,30,33,1)-Pulse(t,30,35,41,2);
                    break;
                case 3:
                    lean=Pulse(t,1,10,18,2)+Pulse(t,29,37,46,1);
                    rise=Pulse(t,5,9,14,1)-Pulse(t,38,42,46,1);
                    break;
                case 4:
                    lean=Pulse(t,2,21,38,2);
                    rise=Pulse(t,10,24,31,1)-Pulse(t,31,35,39,1);
                    break;
                case 5:
                    lean=-Lift(t,Handless?2:1);
                    rise=Pulse(t,10,16,23,1)+Pulse(t,24,29,35,1);
                    blink|=t>=15 && t<=18 || t>=27 && t<=30;
                    break;
                case 6:
                    lean=Lift(t,2);
                    rise=Lift(t,2)+Pulse(t,15,21,26,1)-Pulse(t,36,40,45,2);
                    blink=t>=6 && t<37;
                    break;
                case 7:
                    lean=Pulse(t%24,1,13,22,2);
                    rise=Pulse(t%24,6,16,23,1);
                    break;
                case 8:
                    lean=-Pulse(t,1,12,22,1)+Pulse(t,21,27,39,1);
                    rise=Pulse(t,12,18,21,1)-Pulse(t,19,24,32,2);
                    break;
                case 9:
                    lean=Pulse(t,1,9,18,2)-Pulse(t,13,21,36,1);
                    rise=-Pulse(t,13,24,36,2);
                    break;
                case 10:
                    lean=Wave(t,16,1);
                    rise=-Pulse(t%16,3,8,13,2);
                    break;
                case 11:
                    lean=-Lift(t,2); rise=Pulse(t,8,17,23,1)-Pulse(t,28,33,38,1);
                    break;
                case 12:
                    lean=Lift(t,1); rise=Pulse(t%16,3,8,14,1);
                    break;
                case 13:
                    lean=-Pulse(t,8,16,26,2)+Pulse(t,22,31,40,2);
                    rise=Pulse(t,1,5,10,1)-Lift(t,Math.Min(3,d-12));
                    blink|=t>=11 && t<=34;
                    break;
                case 14:
                    lean=Lift(t,1); rise=Lift(t,1)+Pulse(t,15,22,29,1);
                    blink|=t>=20 && t<24;
                    break;
                case 15:
                    rise=-Pulse(t%16,1,7,14,Math.Min(3,d-12));
                    lean=Wave(t,24,1);
                    break;
                case 16:
                    lean=-Pulse(t,0,5,10,2)+Pulse(t,5,11,26,2);
                    rise=Pulse(t,0,5,11,1)-Pulse(t,6,11,18,1);
                    break;
                case 17:
                    lean=Lift(t,1); rise=-Pulse(t,9,26,38,1);
                    break;
            }
            bool exchange=action==3 || action==16;
            bool receiving=!exchange && (neighbor==3 || neighbor==16);
            int gaze=Math.Sign(lean);
            if(receiving && other>=19 && other<40) {
                gaze=1;
                int nod=neighbor==3?24:31;
                lean=Math.Min(2,lean+Pulse(other,nod-6,nod,nod+6,1));
                rise+=Pulse(other,nod-2,nod+1,nod+4,1);
            }
            if(Handless && action!=6 && action!=13 && action!=15) rise+=floatY;
            int x=c+lean, y=Math.Max(1,d-12+Math.Min(2,rise));
            if(actor.Key=='5') {
                y=Math.Min(d-11,y);
                int half=Math.Max(2,4+(y-d+12)/2);
                Box(x-half,d-2,2*half+1,1,0x3F4771);
                Box(x-half+1,d-2,2*half-1,1,0x213656);
            }
            layer=Layer.Character;
            Face(x,y,t,action,gaze,blink);
            layer=Layer.Action;
            Props(action,t,x,y);
            if(exchange) Exchange(t,action==16,false,neighbor>=0 && neighbor!=3 && neighbor!=16);
            if(receiving) Exchange(other,neighbor==16,true,true);
        }
    }
}
