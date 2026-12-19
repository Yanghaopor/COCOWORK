namespace Coco {
    using System;

    internal sealed partial class Scene {
        // An unbroken running stitch, starting at the cleft of the heart.
        static readonly int[] StudioHeartX={0,1,2,3,3,2,1,0,-1,-2,-3,-3,-2,-1};
        static readonly int[] StudioHeartY={-1,-2,-2,-1,0,1,2,3,2,1,0,-1,-2,-2};

        void StudioSampler(int x,int y,int t) {
            for(int i=0;i<StudioHeartX.Length;i++) {
                int tone=i<t/4?Paper:i==t/4?Light:Slate;
                Dot(x+7+StudioHeartX[i],y+3+StudioHeartY[i],tone);
            }
            int slide=(t/2)%8;
            for(int i=0;i<8;i++) {
                Dot(x+1,y+i,(i+slide)%3==0?Paper:Steel);
                Dot(x+12,y+i,(i+slide)%3==0?Steel:Light);
            }
        }

        void StudioHoop(int t,int x,int y) {
            int cx=c+11,cy=d-2-Pulse(t,54,61,70,1);
            for(int j=-5;j<=5;j++) {
                int edge=Math.Abs(j),half=edge==5?2:edge==4?3:edge==3?4:5;
                Box(cx-half,cy+j,2*half+1,1,Wood);
                if(edge<5) Box(cx-half+1,cy+j,2*half-1,1,Paper);
            }
            Box(cx-1,cy-6,3,1,Slate); Dot(cx,cy-6,Light);
            int feed=Math.Min(StudioHeartX.Length,t/4);
            int k=feed%StudioHeartX.Length;
            int nx=cx+StudioHeartX[k],ny=cy+StudioHeartY[k];
            int bob=t<56?Pulse(t%4,0,2,4,3):Pulse(t,56,61,69,1);
            int sx=c-4,sy=d-1;
            Box(sx-1,sy-2,5,5,Wood);
            StudioTint(sx,sy-1,Rose,3,3); StudioTint(sx+(t/2)%3,sy-1,0xFFD2DB,1,3);
            int ptr=Math.Max(x+5,nx-2)-Pulse(t,56,65,71,8),high=ny-bob+Pulse(t,56,65,71,5);
            int loop=Math.Max(x+5,ptr-2);
            Line(sx+2,sy,loop,d-2,Rose); Line(loop,d-2,ptr,high,Light);
            if(t<57 || t>=69) Line(ptr,high,nx,ny,Steel);
            else Line(ptr,high,ptr+3,high-1,Paper);
            int wipe=Ramp(t,64,71,7);
            for(int i=0;i<feed;i++) {
                if(StudioHeartX[i]+3<wipe) continue;
                int hue=StudioMix(0xC92355,0xFF6D89,50+Wave(t+i*2,32,49));
                StudioTint(cx+StudioHeartX[i],cy+StudioHeartY[i],hue);
            }
            if(t>=55 && t<=66) {
                int lift=Ramp(t,55,65,4);
                Shine(cx+5,cy-2-lift,Light);
                StudioTint(cx,cy,0xFF6386,1,2);
            }
            StudioGrip(x,y,ptr,high,t);
        }

        static int StudioHeight(int t) {
            return 3+Ramp(t,7,35,7)-Ramp(t,61,72,7);
        }

        static int StudioRadius(int t,int j,int height) {
            if(j==0) return 2;
            int bend=Pulse(t,11,41,72,2);
            if(j==height-1) return 4-bend;
            if(j>=height-3) return 3-bend;
            return j<3?3:4;
        }

        void StudioProfile(int x,int y,int t) {
            int height=StudioHeight(t);
            for(int i=0;i<7;i++) {
                int radius=StudioRadius(t,i*(height-1)/6,height);
                Dot(x+7-radius,y+6-i,Light); Dot(x+7+radius,y+6-i,Light);
                Dot(x+7,y+6-i,Steel);
            }
            int ruler=(t/3)%7;
            Box(x+1,y+ruler,12,1,Slate);
            Dot(x+2,y+ruler,Paper); Dot(x+11,y+ruler,Paper);
        }

        void StudioWheel(int t,int x,int y) {
            int cx=c+10,baseY=d+1;
            Box(cx-6,baseY,13,2,Steel);
            Box(cx-4,baseY+2,9,1,Deep);
            Box(cx-5,baseY,11,1,Paper);
            for(int j=0;j<3;j++) Dot(cx-5+(t*11/12+4*j)%11,baseY,Slate);
            int height=StudioHeight(t);
            for(int j=0;j<height;j++) {
                int r=StudioRadius(t,j,height);
                int row=baseY-1-j;
                Box(cx-r,row,2*r+1,1,Honey);
                Box(cx-r,row,r,1,Wood);
                int glaze=Wave(t+j,24,r);
                Dot(cx+glaze,row,Light);
                if(j==height-1) {
                    Box(cx-r,row,2*r+1,1,Paper);
                    Box(cx-r+1,row,2*r-1,1,Deep);
                    if(t>=34 && t<=64) {
                        StudioTint(cx-r,row,Mint); StudioTint(cx+r,row,Mint);
                    }
                } else if(t>=34 && t<66 && j==3) {
                    int coat=Ramp(t,34,47,2*r+1);
                    StudioTint(cx-r,row,Sea,coat);
                    if(glaze+r<coat) StudioTint(cx+glaze,row,Mint);
                }
            }
            int level=Math.Max(1,height-2-Pulse(t,38,54,65,4));
            int radius=StudioRadius(t,level,height);
            int contact=cx-radius-1-Pulse(t,49,57,68,2);
            StudioGrip(x,y,contact,baseY-1-level,t);
            if(t>=47 && t<59) Shine(cx+3,baseY-height+1-Pulse(t,47,53,59,2),Paper);
            if(t<40) {
                int water=t%13;
                StudioTint(cx+radius+1,baseY-height+1+water*height/14,Blue);
            }
        }

        static readonly int[,] StudioNumbers={{2,6,2,2,7},{7,1,7,4,7},{7,1,7,1,7}};

        void StudioViewfinder(int x,int y,int t) {
            for(int s=0;s<2;s++) for(int r=0;r<2;r++) {
                int px=x+13*s,py=y+7*r;
                Line(px,py,px+2-4*s,py,Light); Dot(px,py+1-2*r,Light);
            }
            if(t<21) {
                int numeral=2-t/7;
                int brightness=StudioMix(Paper,Steel,t%7*12);
                for(int j=0;j<5;j++) for(int i=0;i<3;i++) {
                    if((StudioNumbers[numeral,j]&(4>>i))!=0)
                        Dot(x+5+(mirror?2-i:i),y+1+j,brightness);
                }
            } else if(t<27) {
                Box(x,y,14,8,StudioMix(Paper,Slate,(t-21)*19));
            } else {
                int scan=Ramp(t,26,55,7);
                for(int j=0;j<scan;j++) for(int i=0;i<10;i++) {
                    int rgb=StudioPortrait(i+3,j*9/7);
                    if(rgb>=0) Dot(x+2+i,y+1+j,rgb);
                }
                if(scan<7) Box(x+1,y+1+scan,12,1,Paper);
            }
        }

        int StudioPortrait(int u,int v) {
            bool flip=actor.Key=='4' || actor.Key=='B' || (actor.Key=='2' && mirror);
            return actor.Sprite[v,flip?15-u:u];
        }

        void StudioCamera(int t,int x,int y) {
            int cx=c+9,cy=d-2-Pulse(t,1,18,31,1);
            int px=cx+Ramp(t,33,51,5)-Ramp(t,62,71,5);
            int py=cy+2+Ramp(t,24,35,3)-Ramp(t,35,52,7)+Ramp(t,59,71,4);
            // A white frame develops into the actual sitter's portrait.
            if(t>=24) {
                int reveal=Ramp(t,24,35,8)-Ramp(t,62,71,8);
                Box(px-4,py+1-reveal,9,reveal,Paper);
                int develop=Ramp(t,33,54,100);
                for(int i=0;i<7;i++) for(int j=0;j<5;j++) {
                    int rgb=StudioPortrait(2*i+1,2*j+1);
                    if(rgb<0) rgb=Deep;
                    if(j>=reveal-1) continue;
                    StudioTint(px-3+i,py+2-reveal+j,StudioMix(Light,rgb,develop));
                }
            }
            Box(cx-5,cy-2,11,6,Ink);
            Box(cx-4,cy-3,9,6,Paper); Box(cx-4,cy+1,9,2,Slate);
            Box(cx-2,cy-4,4,1,Light); Box(cx-3,cy+2,7,1,Ink);
            Box(cx-2,cy-1,5,2,Deep); Box(cx-1,cy-2,3,4,Deep);
            Box(cx-1,cy-1,3,2,Steel);
            Dot(cx+Wave(t,16,1),cy-1,StudioMix(Paper,Light,50+Wave(t,19,48)));
            StudioTint(cx-3,cy-2,t<21?StudioMix(Rose,Amber,50+Wave(t,7,48)):Mint);
            Box(cx+2,cy-2,2,1,Steel);
            if(t>=19 && t<=25) {
                int ray=Pulse(t,19,21,26,4);
                for(int i=-1;i<=1;i++) {
                    Line(cx+3,cy-2,cx+3+ray,cy-2+ray*i,Paper);
                    Line(cx+3,cy-2,cx+3+ray*i,cy-2-ray,Paper);
                }
                StudioTint(cx+2,cy-2,0xFFF6D4,2);
            }
            bool holding=t>=36 && t<69;
            StudioGrip(x,y,holding?px-4:cx-4,holding?py-2:cy+1,t);
            if(t>50 && t<63) Shine(px+5,py-5-Pulse(t,50,56,63,2),Paper);
        }

        void StudioReels(int x,int y,int t) {
            for(int i=0;i<2;i++) {
                int cx=x+3+7*i,cy=y+2;
                int amount=Ramp(t,5,60,2);
                int radius=i==0?3-amount:1+amount;
                Box(cx-radius,cy-1,2*radius+1,3,Slate);
                Box(cx-1,cy-2,3,5,Slate);
                Dot(cx,cy,Deep);
                int dt=t+3*i;
                Dot(cx+Wave(dt,12,2),cy+Wave(dt+3,12,2),Paper);
                Dot(cx-Wave(dt,12,2),cy-Wave(dt+3,12,2),Light);
            }
            for(int i=0;i<2;i++) {
                int level=2+Pulse(t,0,32,70,6)+Math.Abs(Wave(t+i*3,11,4));
                Box(x+1,y+6+i,level,1,i==0?Paper:Slate);
            }
        }

        void StudioMic(int t,int x,int y) {
            int cx=c+9,cy=d-6+Wave(t,24,1);
            int voice=MouthRow(y);
            Line(cx,d-3,cx,d,Light);
            Box(cx-3,d,7,1,Steel); Box(cx-2,d-1,5,1,Light);
            Line(cx+2,d,cx+5,d+2,Ink); Box(cx+5,d+2,5,1,Ink);
            Box(cx-3,cy,1,3,Light); Box(cx+3,cy,1,3,Light);
            Box(cx-2,cy+3,5,1,Light);
            Box(cx-2,cy-2,5,4,Steel); Box(cx-1,cy-3,3,6,Light);
            for(int j=0;j<3;j++) Box(cx-1,cy-2+j*2,3,1,Deep);
            StudioTint(cx+2,cy,t>=8 && t<=60?Rose:Sea);
            StudioGrip(x,y,cx-1,d-2,t);
            for(int i=0;i<3;i++) {
                int age=t-6-16*i;
                if(age<0 || age>=27) continue;
                int mx=Math.Min(w-5,cx+4+age/4+Wave(age,17,1));
                int my=Math.Max(4,cy+3-age/3);
                int tone=StudioMix(Tabs[(i+2)%6],Light,age*3);
                StudioTint(mx,my,tone,2);
                StudioTint(mx+1,my-3,tone,1,3);
                StudioTint(mx+2,my-3,tone,2);
                if(i==1) {
                    StudioTint(mx+3,my-2,tone,1,3);
                    StudioTint(mx+2,my+1,tone,2);
                }
            }
            if(t>=8 && t<60 && cx-x>=8) {
                int wave=t%6;
                Dot(x+4+wave/3,voice+(cy-voice)*wave/6,Paper);
                if(wave>2) Dot(x+5,voice+1,Light);
            }
        }
    }
}
