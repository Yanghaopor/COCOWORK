namespace Coco {
    using System;

    internal sealed partial class Scene {
        void StudioSwatches(int x,int y,int t) {
            int mix=Pulse(t,20,47,70,6);
            Box(x+1,y+1,4+mix,3,Slate);
            Box(x+9-mix,y+4,4+mix,3,Light);
            for(int i=0;i<mix;i++) {
                int tone=StudioMix(Steel,Paper,50+Wave(t+3*i,18,45));
                Box(x+4+i,y+2,1,4,tone);
            }
            Dot(x+2+Ramp(t,7,27,9)-Ramp(t,28,38,4),y,Paper);
        }

        void StudioPalette(int t,int x,int y) {
            int u=c+8,v=d;
            Box(u-8,v-1,17,4,Wood); Box(u-7,v-2,15,6,Light); Box(u-5,v-3,11,8,Light);
            Box(u-2,v+2,4,2,Deep); Box(u-1,v+4,3,1,Steel);
            StudioTint(u-6,v-1,0xFC637B,3,2); StudioTint(u+4,v-1,0x62BDFF,3,2);
            StudioTint(u-6,v+1,Amber,2); StudioTint(u+4,v+1,Mint,2);
            int mix=Ramp(t,33,54,100);
            int violet=StudioMix(StudioMix(0xFC637B,0x8677FC,mix),Light,Ramp(t,63,71,100));
            if(t>=16) {
                StudioTint(u-1,v-1,violet,3,2);
                StudioTint(u-2,v,StudioMix(Paper,violet,60),1);
            }
            if(t>=33 && t<69) {
                StudioTint(u+1,v,StudioMix(0x62BDFF,violet,mix),2,1);
                StudioTint(u+Wave(t,12,1),v-1+Wave(t+3,12,1),0xFCE2FF);
            }
            int tip=u-5+Ramp(t,8,16,5)+Ramp(t,17,25,5)-Ramp(t,25,33,5);
            int ty=v-Ramp(t,0,7,1)-Pulse(t,8,12,16,3)-Pulse(t,17,21,25,2)-Pulse(t,25,29,33,3);
            int pigment=t<24 || t>=68?0xFC637B:t<33?0x62BDFF:violet;
            if(t>=33 && t<55) {
                tip+=Wave(t-33,11,2);
                ty+=Wave(t-30,11,1);
            } else if(t>=55) {
                tip+=Pulse(t,55,61,68,5)-Ramp(t,62,71,5);
                ty+=Ramp(t,67,71,1)-Pulse(t,55,61,69,5);
                int drop=t-58;
                if(drop>=0 && drop<10) StudioTint(u+5,v-4+drop*drop/15,violet);
            }
            int handle=u+Wave(t,24,2);
            Line(handle,ty-5,tip,ty,Paper);
            Line(handle,ty-4,tip-1,ty-1,Steel);
            StudioTint(tip-1,ty-1,pigment,2); StudioTint(tip,ty,pigment);
            StudioGrip(x,y,handle,ty-4,t);
        }

        void StudioMoon(int x,int y,int t) {
            Box(x,y,14,8,Deep);
            int moon=x+8+Wave(t,72,2);
            Box(moon-1,y+1,3,5,Light); Box(moon-2,y+2,5,3,Paper);
            Box(moon-2,y+1,3,3,Deep); Dot(moon-2,y+4,Deep);
            for(int i=0;i<14;i++) {
                int top=3-Math.Abs(4-i);
                if(top>=0) Box(x+i,y+7-top,1,top+1,Steel);
                if((i+t/3)%10<4) Dot(x+i,y+5,Slate);
                if((i+t/4)%13<3) Dot(x+i,y+2,Slate);
            }
        }

        void StudioScroll(int t,int x,int y) {
            int u=c+12,v=d+1;
            int h=Ramp(t,0,8,10)-Ramp(t,60,71,10);
            Box(u-5,v-h,11,h+1,Paper);
            for(int i=0;i<2;i++) {
                int roller=v+1-i*(h+2);
                Box(u-6,roller,13,1,Wood);
                Dot(u-6,roller,Amber); Dot(u+6,roller,Amber);
            }
            int stalk=Ramp(t,10,28,9);
            for(int j=0;j<stalk && j<h;j++) {
                int px=u-2+j/4;
                Dot(px,v-j,Ink);
                if(j%4==0) Dot(px+1,v-j,Steel);
            }
            int tip=u-2+stalk/4,ty=v-stalk;
            for(int i=0;i<4;i++) {
                int dt=t-27-i*6;
                if(dt<0) break;
                int dir=i%2==0?1:-1;
                int j=i<2?7:3;
                int bx=u-2+j/4,by=v-j;
                int reach=Ramp(dt,0,5,3);
                if(j+1<h) {
                    int turn=i==0 || i==3?-1:1;
                    Line(bx,by,bx+dir*reach,by+turn,Ink);
                    if(reach>=2) Dot(bx+2*dir,by+turn*2,Steel);
                    if(reach>=3 && turn<0) Line(bx+2*dir,by-1,bx+dir*4,by+1,Ink);
                }
                tip=bx+dir*reach; ty=by-1;
            }
            int well=c+1;
            Box(well-1,v-2,5,3,Slate); Box(well,v-2,3,2,Ink);
            if(t<10) {
                tip=well+1+Ramp(t,4,10,8); ty=v-2-Pulse(t,3,7,10,3);
            } else if(t>=51) {
                tip-=Ramp(t,51,59,tip-well-1);
                ty+=Ramp(t,51,59,v-ty-2)-Pulse(t,52,56,59,2);
                if(t>=54 && h>=3) {
                    StudioTint(u+3,v-2,0xD9473A,2,2); Dot(u+4,v-1,Paper);
                }
            }
            Line(tip-6,ty+3,tip-1,ty,Wood);
            Line(tip-6,ty+4,tip-2,ty+1,Honey);
            Box(tip-2,ty,2,1,Light); Dot(tip,ty,Ink);
            StudioGrip(x,y,tip-4,ty+2,t);
        }

        static readonly int[] StudioBlockX={-4,4,0,-4,4,0};
        static readonly int[] StudioBlockY={0,0,-3,-3,-3,-5};

        void StudioPlan(int x,int y,int t) {
            for(int i=0;i<6;i++) {
                int px=x+6+StudioBlockX[i],py=y+6+StudioBlockY[i];
                int tint=StudioMix(Steel,Paper,Ramp(t,10*i,10*i+9,100)-Ramp(t,67-i,71-i,100));
                Box(px-1,py-1,3,2,tint);
            }
            for(int i=0;i<14;i+=2) Dot(x+i,y+7,Slate);
        }

        void StudioCastle(int t,int x,int y) {
            int cx=c+12,v=d+1;
            Box(cx-7,v,15,1,Steel);
            for(int i=0;i<6;i++) {
                int age=t-10*i;
                if(age<0) break;
                int target=cx+StudioBlockX[i],ty=v+StudioBlockY[i]-1;
                int bx=c+7+Ramp(age,0,7,target-c-7);
                int by=v-1-Ramp(age,0,7,v-ty-1)-Pulse(age,0,4,9,3);
                int color=Tabs[(i+2)%6];
                // Unstack from the top; the bottom brick returns to the hand.
                int stow=t-69+i;
                if(i==0) bx-=Ramp(t,68,71,target-c-7);
                else if(stow>0) {
                    if(stow<=2) Shine(bx,by-stow,Light);
                    continue;
                }
                if(i==5) {
                    for(int row=0;row<3;row++) StudioTint(bx-row,by-2+row,color,2*row+1);
                } else {
                    int half=i==2?2:1;
                    int height=i<2?3:i==2?2:4;
                    Box(bx-half,by-height+1,half*2+1,height,Light);
                    StudioTint(bx-half,by-height+1,color,2*half+1);
                    if(i==3 || i==4) {
                        StudioTint(bx-1,by-4,color); StudioTint(bx+1,by-4,color);
                        Box(bx,by-2,1,2,Ink);
                    }
                    if(i<2) Dot(bx,by-1,Steel);
                    if(i==2) {
                        Box(bx-2,by+1,1,3,Light); Box(bx+2,by+1,1,3,Light);
                        Dot(bx-1,by+1,Slate); Dot(bx+1,by+1,Slate);
                    }
                }
                if(age<=9 || (i==0 && t>=69)) StudioGrip(x,y,bx-2,by-1,t);
            }
            if(t>=56) {
                int flag=Ramp(t,56,63,3)-Ramp(t,63,65,3);
                Box(cx,v-8-flag,1,flag,Paper);
                if(flag>0) {
                    StudioTint(cx+1,v-8-flag,Rose,3);
                    StudioTint(cx+3,v-8-flag+Wave(t,9,1),Peach,2);
                }
                if(t>=62 && t<=69) Shine(cx+6,v-6-Pulse(t,62,66,69,2),Paper);
            }
        }

        void StudioGears(int x,int y,int t) {
            for(int i=0;i<2;i++) {
                int u=x+3+i*7,v=y+3+i;
                Box(u-2,v-1,5,3,Slate); Box(u-1,v-2,3,5,Slate);
                for(int j=0;j<6;j++) {
                    int phase=(i==0?t:2-t)+j*6;
                    int dx=Wave(phase,36,3),dy=Wave(phase+9,36,3);
                    Line(u+dx*2/3,v+dy*2/3,u+dx,v+dy,j==0?Paper:Light);
                }
                Box(u-1,v-1,3,3,Deep); Dot(u,v,Paper);
            }
        }

        void StudioRobot(int t,int x,int y) {
            int u=c+10+Pulse(t,43,60,71,4),v=d+1;
            int bounce=Pulse(t,39,46,53,3)+Pulse(t,53,58,64,2);
            int feet=v-bounce;
            for(int s=-1;s<=1;s+=2) {
                int step=t>=46 && t<66 && Wave(t,9,1)==s?1:0;
                Box(u+2*s-1,feet-1-step,2,2,Slate);
                Dot(u+2*s-1,feet-step,Paper);
            }
            Box(u-2,feet-4,5,3,Steel); Box(u-1,feet-4,3,3,Light);
            if(t>=36 && t<67) StudioTint(u,feet-3,Rose);
            int head=u-2+Ramp(t,0,16,2)-Ramp(t,65,71,2);
            int top=feet-3-Ramp(t,0,14,5)-Pulse(t,3,9,17,2)+Pulse(t,15,17,21,1)+Ramp(t,65,71,5);
            Box(head-3,top,7,4,Light); Box(head-2,top-1,5,1,Paper);
            Box(head-2,top+1,5,2,Ink); Box(head-4,top+1,1,2,Slate);
            Box(head+3,top+1,1,2,Slate);
            if(t>=18 && t<68) {
                int rod=Ramp(t,18,26,2)-Ramp(t,64,68,2);
                Box(head,top-1-rod,1,rod,Light);
                StudioTint(head,top-1-rod,t>36?Mint:Amber);
            }
            if(t>=36 && t<66) {
                int lid=t>=49 && t<=51?1:2;
                StudioTint(head-1,top+1,Mint,1,lid); StudioTint(head+1,top+1,Mint,1,lid);
                int wave=Wave(t,10,1);
                Line(u+2,feet-3,u+4,feet-3-wave,Light);
                Line(u-2,feet-3,u-4,feet-4+wave,Light);
                if(t<=45) Shine(head+5,top+1-Pulse(t,36,40,45,2),Paper);
                if(t>=49 && t<=64) {
                    int py=top-Pulse(t,49,58,64,2);
                    StudioTint(u+4,py,Rose); StudioTint(u+6,py,Rose);
                    StudioTint(u+4,py+1,Rose,3); StudioTint(u+5,py+2,Rose);
                }
            }
            if(t<=17 || t>=66) StudioGrip(x,y,head-3,top+2,t);
            else if(t<36) {
                int swing=Wave(t,10,2);
                Line(head-1,top,head-4,top-1+swing,Paper);
                Box(head-1,top-1,2,2,Slate); Dot(head,top-1,Deep);
                StudioGrip(x,y,head-4,top-1+swing,t);
            }
        }
    }
}
