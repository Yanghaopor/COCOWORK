namespace Coco {
    using System;

    internal sealed partial class Scene {
        static string[] BreaktimeNames() {
            return new[] {
                L.Pick("翻松饼","Pancake flip"),L.Pick("爆米花","Popcorn"),
                L.Pick("啃西瓜","Watermelon"),L.Pick("叠冰淇淋","Triple scoop"),
                L.Pick("吸珍珠","Bubble tea"),L.Pick("烤吐司","Toast"),
                L.Pick("吹蜡烛","Birthday wish"),L.Pick("削苹果","Peeling an apple"),
                L.Pick("跳绳","Jump rope"),L.Pick("投篮","Hoops"),
                L.Pick("溜溜球","Yo-yo"),L.Pick("练拳击","Boxing"),
                L.Pick("敲架子鼓","Drum solo"),L.Pick("尤克里里","Ukulele"),
                L.Pick("弹钢琴","Piano"),L.Pick("打碟","DJ set")
            };
        }

        static int BreaktimeArc(int age,int length,int height) {
            if(age<=0 || age>=length) return 0;
            return (int)Math.Round(4.0*age*(length-age)*height/(length*length));
        }

        void BreaktimePose(int n,int t,ref MotionPose p) {
            p.Gaze=1;
            switch(n) {
                case 0: // Wind up, flick the wrist, brace for the catch.
                    p.Lean=Pulse(t,0,9,16,2)-Pulse(t,10,19,34,2)+Pulse(t,32,47,60,2);
                    p.Rise=Pulse(t,1,10,15,2)-Pulse(t,11,19,29,2)+Pulse(t,36,44,52,2);
                    p.Act=t<25?16:t>49?15:-1;
                    p.Blink|=t==44 || t==45;
                    break;
                case 1:
                    p.Lean=Pulse(t,1,13,23,2)-Pulse(t,16,24,38,2)+Pulse(t,38,50,66,2);
                    p.Rise=Pulse(t,4,13,20,1)-BreaktimeArc(t-18,9,2)-BreaktimeArc(t-31,7,1)+Pulse(t,48,56,66,1);
                    p.Act=t>=47 && t<61?3:10;
                    p.Blink|=t==20 || t==21 || t==33;
                    break;
                case 2: {
                    int bite=t%22;
                    p.Lean=Wave(t,72,1)+Pulse(bite,1,9,19,1);
                    p.Rise=Pulse(bite,1,10,14,2)-Pulse(bite,11,15,20,1);
                    p.Blink|=bite>=9 && bite<12;
                    p.Act=bite<15?3:0;
                    p.Gaze=t<26?1:t<46?0:-1;
                    break;
                }
                case 3:
                    p.Lean=Wave(t+1,36,2);
                    p.Rise=Pulse(t%18,6,12,16,1)-Pulse(t,51,58,69,2);
                    p.Act=t>=56?15:10;
                    p.Blink|=t==53 || t==54;
                    break;
                case 4:
                    p.Lean=Pulse(t,0,15,59,2)+Pulse(t,27,35,47,1)-Pulse(t,50,58,68,2);
                    p.Rise=Pulse(t,3,16,57,1)+Pulse(t,19,32,45,1)-Pulse(t,49,57,64,2);
                    p.Blink|=t>=43 && t<51;
                    p.Act=t<51?3:15;
                    break;
                case 5:
                    p.Lean=Ramp(t,1,27,2)-Ramp(t,27,33,4)+Ramp(t,35,54,3)-Ramp(t,58,71,1);
                    p.Rise=Ramp(t,6,27,2)-Ramp(t,28,34,4)+Ramp(t,39,50,3)-Ramp(t,54,66,1);
                    p.Blink|=t>=30 && t<34;
                    p.Act=t>=29 && t<=48?15:0;
                    break;
                case 6:
                    p.Lean=-Pulse(t,4,16,28,2)+Pulse(t,19,32,54,2);
                    p.Rise=-Pulse(t,1,16,23,1)+Pulse(t,20,30,52,2)-Pulse(t,50,57,68,1);
                    p.Blink|=t>=9 && t<22;
                    p.Act=t<22?-1:t<=40?12:15;
                    break;
                case 7:
                    p.Lean=Wave(t,24,1)+Pulse(t,7,25,56,1);
                    p.Rise=Pulse(t%12,1,5,10,1)-Pulse(t,50,59,67,2);
                    p.Gaze=t<54?1:0;
                    p.Act=t<54?0:15;
                    break;
                case 8: {
                    int hop=t%18;
                    p.Rise=Pulse(hop,0,3,5,2)-BreaktimeArc(hop-4,10,t>=36?4:3)+Pulse(hop,13,15,18,1);
                    p.Lean=Wave(t,36,1);
                    p.Act=hop>=5 && hop<14?13:10;
                    p.Blink|=hop==15;
                    p.Gaze=Math.Sign(Wave(t+9,36,2));
                    break;
                }
                case 9:
                    p.Lean=Pulse(t%10,0,4,9,t<20?1:0)-Pulse(t,18,25,32,2)+Pulse(t,26,36,56,2);
                    p.Rise=Pulse(t%10,0,5,10,t<20?1:0)+Pulse(t,18,25,30,2)-BreaktimeArc(t-28,14,3)+Pulse(t,42,45,50,1);
                    p.Act=t<27?0:t<42?16:t>50?15:-1;
                    p.Blink|=t==45;
                    break;
                case 10:
                    p.Lean=Wave(t,36,1)-Pulse(t,19,34,48,2)+Pulse(t,46,56,69,1);
                    p.Rise=Wave(t,24,1)-Pulse(t,50,58,68,1);
                    p.Act=t<19?16:t>55?15:-1;
                    break;
                case 11: {
                    int jab=t%18;
                    p.Lean=-Pulse(jab,0,4,8,1)+Pulse(jab,5,9,16,2);
                    p.Rise=Pulse(jab,0,5,10,1)-Pulse(jab,7,10,14,t>53?2:1);
                    p.Blink|=jab==10;
                    p.Act=10;
                    break;
                }
                case 12:
                    p.Lean=Wave(t,24,1);
                    p.Rise=Pulse(t%9,1,5,9,1)-Pulse(t,57,64,70,2);
                    p.Gaze=t>52?1:Math.Sign(p.Lean);
                    p.Act=t>58?15:10;
                    break;
                case 13:
                    p.Lean=Wave(t,36,2);
                    p.Rise=Wave(t+2,18,1);
                    p.Gaze=t<45?1:0;
                    p.Blink|=t>=38 && t<43 || t>=55 && t<61;
                    p.Act=3;
                    break;
                case 14:
                    p.Lean=Wave(t,72,2);
                    p.Rise=-Pulse(t,47,56,62,2)+Pulse(t%12,1,6,11,1);
                    p.Gaze=Math.Sign(Wave(t,24,2));
                    p.Blink|=t>=47 && t<54;
                    p.Act=0;
                    break;
                case 15:
                    p.Lean=Wave(t+3,36,2);
                    p.Rise=Wave(t+4,9,1);
                    p.Gaze=Math.Sign(Wave(t,36,2));
                    p.Act=t>58?15:10;
                    break;
            }
        }

        void BreaktimeMonitor(int n,int t,int x,int y) {
            switch(n) {
                case 0: // A stack of pancakes and a pat of butter.
                    for(int i=0;i<3;i++) {
                        int b=y+6-2*i;
                        Box(x+1,b,8,1,Honey); Box(x+2,b-1,6,1,Amber);
                        Dot(x+2+(t/3+i*2)%6,b-1,Paper);
                    }
                    Box(x+4,y+1-BreaktimeArc(t-14,30,1),3,1,Paper);
                    for(int i=0;i<2;i++) {
                        int age=(t+9*i)%18;
                        Dot(x+11+i+Wave(age,18,1),y+7-age*4/9,age>12?Slate:Light);
                    }
                    break;
                case 1: // Film moving through a projector.
                    Box(x,y+1,14,6,Steel);
                    for(int i=0;i<14;i++) {
                        if((t/2+i)%3==0) { Dot(x+i,y,Paper); Dot(x+i,y+7,Paper); }
                        if((t/2+i)%9==0) Box(x+i,y+1,1,6,Ink);
                    }
                    Box(x+5,y+2,1,4,Paper); Box(x+6,y+3,2,2,Paper);
                    break;
                case 2: {
                    int boat=(t/3)%18-3, bob=Wave(t,18,1);
                    Box(x,y+5,14,3,Sea); Box(x+10,y+1,2,2,Amber);
                    for(int i=0;i<14;i++) {
                        if((t/2+i)%5==0) Dot(x+i,y+6+(i%2),Light);
                        int u=i-boat;
                        if(u>=0 && u<5) Dot(x+i,y+4+bob,Paper);
                        if(u>=1 && u<=3) Box(x+i,y+4+bob-u,1,u,Light);
                    }
                    break;
                }
                case 3:
                    for(int i=0;i<6;i++) {
                        int a=(t+12*i)%72;
                        Line(x+7,y+3,x+7+Wave(a,72,5),y+3+Wave(a+18,72,3),Light);
                    }
                    Dot(x+7,y+3,Paper);
                    for(int i=0;i<4;i++) Dot(x+(3*i+1+t/18)%14,y+(t/3+5*i)%8,Blue);
                    break;
                case 4:
                    Box(x,y+3,14,5,Sea);
                    for(int i=0;i<5;i++) {
                        int a=(t+7*i)%24;
                        int bx=x+1+2*i+Wave(a,24,1),by=y+7-a/3;
                        Dot(bx,by,Paper);
                        if(i%2!=0 && by>y) {
                            Dot(bx+1,by-1,Light); Dot(bx+2,by,Light);
                            if(by<y+7) Dot(bx+1,by+1,Light);
                        }
                    }
                    break;
                case 5: {
                    int sun=y+6-Pulse(t,2,31,71,4);
                    Box(x+7,sun-1,3,3,Amber); Box(x+6,sun,5,1,Paper);
                    for(int i=0;i<14;i++) Box(x+i,y+6+Wave(i,8,1),1,2-Wave(i,8,1),Steel);
                    Box(x+1+(t/4)%9,y+1,3,1,Light); Dot(x+2+(t/4)%9,y,Light);
                    break;
                }
                case 6:
                    for(int i=0;i<7;i++) {
                        int height=1+Wave(i+2,12,1);
                        Box(x+2*i,y+2-height,2,1,Light);
                        Dot(x+2*i+(t/6+i)%2,y+3-height,Amber);
                    }
                    for(int i=0;i<5;i++) Dot(x+(i*3+t/9)%14,y+4+(t/3+i)%4,i%2==0?Slate:Light);
                    break;
                case 7:
                    Box(x+5,y+1,4,6,Paper); Box(x+4,y+2,6,4,Peach);
                    Box(x+4,y+2,Math.Min(6,t/9),4,Amber); Dot(x+6,y+4,Ink); Dot(x+8,y+3,Ink);
                    Line(x+7,y+1,x+8,y,Mint);
                    for(int i=0;i<3;i++) Dot(x+11+i,y+(i*2+t/3)%8,Light);
                    break;
                case 8:
                    for(int i=0;i<14;i++) {
                        int j=(t+14-i)%18,dy=0;
                        if(j>=4 && j<=10) dy=(j<7?1:-1)*BreaktimeArc((j-4)%3,3,3);
                        Dot(x+i,y+4+dy,i<10?Mint:Paper);
                    }
                    for(int i=0;i<4;i++) Box(x+1+3*i,y,2,1,t>8+18*i?Paper:Steel);
                    break;
                case 9: {
                    int elapsed=t<51?13-t/4:0;
                    Box(x,y,elapsed,1,Amber);
                    Box(x+1,y+2,3,1,Paper); Box(x+1,y+6,3,1,Paper);
                    if(t<51) {
                        Box(x+1,y+3,1,3,Paper); Box(x+3,y+3,1,3,Paper);
                    } else {
                        Box(x+1,y+4,3,1,Paper);
                        Dot(x+(mirror?1:3),y+3,Paper); Dot(x+(mirror?3:1),y+5,Paper);
                    }
                    if(t>=51) Shine(x+7,y+3+Wave(t,12,1),Amber);
                    else Box(x+6,y+6,2,1,Steel);
                    break;
                }
                case 10:
                    for(int i=0;i<22;i++) {
                        int a=t-i;
                        Dot(x+7+Wave(a,36,5),y+4+Wave(2*a,36,3),i<3?Paper:i<10?Blue:Steel);
                    }
                    break;
                case 11: {
                    int hit=(t+9)%18,tx=x+8+Pulse(hit,0,3,13,2);
                    Box(tx-3,y+1,7,6,Slate); Box(tx-2,y+2,5,4,Ink);
                    Box(tx-1,y+3,3,2,hit<4?Paper:Rose);
                    for(int i=0;i<4;i++) Box(x+1,y+7-2*i,2,1,t>8+i*18?Paper:Steel);
                    int reach=t%18;
                    Box(x+13,y+7-reach/3,1,1+reach/3,reach<9?Slate:Light);
                    break;
                }
                case 12:
                    Box(x+1,y,1,8,Light);
                    for(int i=0;i<4;i++) {
                        int k=(i*5+17-t%18)%18;
                        if(k<13) Box(x+k,y+2*i,2,1,k<3?Paper:Blue);
                    }
                    break;
                case 13:
                    for(int i=0;i<4;i++) {
                        int k=(i*i+t/18)%4;
                        Box(x+2,y+2*i+1,10,1,Steel);
                        Box(x+3+2*k,y+2*i+1,2,1,Paper);
                    }
                    Box(x+1+(t/2)%9,y,1,8,Amber);
                    break;
                case 14:
                    for(int i=0;i<3;i++) Box(x,y+2*i+2,14,1,Steel);
                    for(int i=0;i<3;i++) {
                        int rx=(17+i*6-t/2%18)%18,ry=4+(t/12+i*2)%4;
                        if(rx>0 && rx<14) {
                            Box(x+rx-1,y+ry,2,1,Paper);
                            Box(x+rx,y+ry-3,1,3,Light);
                        }
                    }
                    break;
                case 15:
                    for(int i=0;i<7;i++) {
                        int a=2+Math.Abs(Wave(t+3*i,12+i,4));
                        Box(x+2*i,y+8-a,1,a,i<5?Blue:Mint);
                        Dot(x+2*i,y+6-a,Paper);
                    }
                    break;
            }
        }

        void BreaktimeProps(int n,int t,int x,int y) {
            switch(n) {
                case 0: BreaktimePan(t,x,y); break;
                case 1: BreaktimePopcorn(t,x,y); break;
                case 2: BreaktimeMelon(t,x,y); break;
                case 3: BreaktimeIceCream(t,x,y); break;
                case 4: BreaktimeBoba(t,x,y); break;
                case 5: BreaktimeToast(t,x,y); break;
                case 6: BreaktimeCake(t,x,y); break;
                case 7: BreaktimeApple(t,x,y); break;
                case 8: BreaktimeRope(t,x,y); break;
                case 9: BreaktimeHoops(t,x,y); break;
                case 10: BreaktimeYoYo(t,x,y); break;
                case 11: BreaktimeBoxing(t,x,y); break;
                case 12: BreaktimeDrums(t,x,y); break;
                case 13: BreaktimeUke(t,x,y); break;
                case 14: BreaktimePiano(t,x,y); break;
                case 15: BreaktimeDj(t,x,y); break;
            }
        }
    }
}
