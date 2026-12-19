namespace Coco {
    using System;

    internal sealed partial class Scene {
        void StudioCells(int x,int y,int t) {
            Box(x,y,14,8,Deep);
            int divide=Ramp(t,17,48,4)-Ramp(t,57,71,4);
            for(int s=-1;s<=1;s+=2) {
                int cx=x+6+divide*s,cy=y+3+Wave(t+9*s,36,1);
                int rim=2+Pulse(t,4,18,33,1);
                for(int j=-2;j<=2;j++) {
                    int half=Math.Abs(j)==2?rim-1:rim;
                    Box(cx-half,cy+j,2*half+1,1,Steel);
                    if(Math.Abs(j)<2) Box(cx-half+1,cy+j,2*half-1,1,Deep);
                }
                Dot(cx+Wave(t+4*s,18,1),cy+Wave(t+4*s+5,18,1),Paper);
                Dot(cx-1,cy-1,Light);
            }
            for(int i=0;i<3;i++) Dot(x+(2+4*i+t/3)%14,y+(2*i+t/4)%8,Light);
        }

        void StudioLens(int t,int x,int y) {
            int u=c+12,v=d;
            int focus=Wave(t,18,1)-Pulse(t,32,48,58,1);
            int eyeX=u-5,eyeY=v-7+focus;
            Box(u-4,v,10,1,Light); Box(u-3,v-1,7,1,Steel);
            Box(u+3,v-7,2,7,Slate);
            Line(u+3,v-7,u,v-8,Light);
            Line(u+2,v-7,u-1,v-8,Light);
            Box(u+2,v-6,3,3,Light); Box(u+3,v-5,2,1,Deep);
            Dot(u+3+Wave(t,16,1),v-5+Wave(t+4,16,1),Paper);
            Box(u-4,v-2,8,1,Paper);
            int slide=u-7+Ramp(t,0,14,6)-Ramp(t,56,70,6);
            Box(slide-2,v-3,5,1,Light); StudioTint(slide,v-3,0x53D9C2);
            int eyepiece=eyeY-Pulse(t,13,29,51,1);
            for(int i=0;i<3;i++) Line(eyeX+i,eyepiece-1,u+i-1,eyepiece+2,i==1?Paper:Slate);
            Line(eyeX-1,eyepiece,eyeX+1,eyepiece-2,Ink);
            Line(eyeX-1,eyepiece+1,eyeX+1,eyepiece-1,Paper);
            Box(u-1,eyepiece+2,2,2,Steel);
            StudioTint(u-1,eyepiece+3,t>=13 && t<54?Blue:Sea,2);
            if(t>=14 && t<54) {
                int beam=50+Wave(t,17,38);
                StudioTint(u-1,v-3,StudioMix(Blue,Paper,beam));
            }
            if(t<=14 || t>=54) StudioGrip(x,y,slide-2,v-2,t);
            else StudioGrip(x,y,u-4,v-2+Wave(t,18,1),t);
        }

        void StudioBoard(int x,int y,int t) {
            for(int i=0;i<3;i++) {
                int row=y+1+2*i;
                int age=t-16*i-8;
                if(t>=69-i*2) age=-1;
                int reach=Ramp(age,0,10,8);
                Box(x+1,row,2,2,age<0?Steel:Light);
                Box(x+3,row,8,1,Steel);
                Box(x+3,row,reach,1,Light);
                if(age>0) Dot(x+3+age%8,row,Paper);
                Box(x+11,row,2,2,reach<8?Steel:Paper);
            }
        }

        void StudioIron(int t,int x,int y) {
            int u=c+7,v=d;
            Box(u-1,v-3,16,6,Ink); Box(u,v-2,14,4,Steel);
            Box(u+1,v-1,12,1,Deep);
            for(int j=0;j<3;j++) {
                int lead=u+2+4*j,dt=t-16*j-8;
                Box(lead-1,v-2,3,1,Light);
                Box(lead-1,v,3,1,Light);
                Box(lead-1,v-1,3,1,Deep);
                StudioTint(lead,v-1,dt<0 || t>=69-j*2?Sea:Mint);
                if(dt>=0 && dt<13) {
                    int puff=v-2-dt/2;
                    Dot(lead+Wave(dt,10,1),puff,StudioMix(Paper,Steel,dt*8));
                    if(dt<5) {
                        Dot(lead+1+dt,puff-dt/2,Paper);
                        StudioTint(lead-1-dt,puff-dt,Amber);
                    }
                }
            }
            int step=t/16,phase=t%16;
            int px=u+2+4*Math.Min(2,step),py=v-1;
            if(t<48) {
                px+=step==2?0:Ramp(phase,10,16,4);
                py-=4-Ramp(phase,0,6,4)+Ramp(phase,8,15,4);
            } else {
                px+=Ramp(t,48,60,4)-Ramp(t,63,71,12);
                py+=Ramp(t,48,60,2)-4-Ramp(t,63,71,2);
            }
            int iron=px-4,grip=py-2;
            Line(px-3,py-1,px,py,Light);
            Line(iron-1,grip-1,px-2,py-1,Slate);
            Line(iron-1,grip,px-3,py,Steel);
            StudioTint(px,py,t<48 && phase>=6 && phase<=10?0xFFF59A:Peach);
            Box(c-5,d-2,4,4,Deep);
            Box(c-4,d-2,2,4,Light);
            Line(c-3,d-2,c+4,d,Slate);
            Line(c+4,d,iron-1,grip,Light);
            StudioGrip(x,y,iron,grip,t);
            if(t>=48 && t<66) {
                int lit=50+Wave(t,12,50);
                StudioTint(u+12,v-2,StudioMix(Mint,Paper,lit),2,2);
                if(t<58) Shine(u+13,v-4-Pulse(t,48,54,58,2),Light);
            }
        }

        void StudioLinks(int x,int y,int t) {
            int mx=x+6;
            for(int i=0;i<2;i++) {
                int row=y+1+4*i;
                Line(x+2,y+3,mx,row,Slate);
                Line(mx,row,x+11,y+3,Slate);
                Box(mx-1,row,3,2,t>17*(1+i)?Light:Steel);
                int travel=(t+9*i)%20;
                int px=x+2+travel/2;
                int py=y+3+(i==0?-1:1)*(travel<10?travel:20-travel)/4;
                Dot(px,py,Paper);
            }
            Box(x+1,y+3,2,2,Paper); Box(x+11,y+3,2,2,t>=54?Paper:Steel);
        }

        static readonly int[] StudioNodeX={1,6,6,11};
        static readonly int[] StudioNodeY={3,1,5,3};

        void StudioCard(int x,int y,int color) {
            Box(x-1,y,3,3,Slate);
            StudioTint(x-1,y-1,color,3,2);
            Dot(x,y,Paper);
        }

        void StudioChart(int t,int x,int y) {
            int u=c+7,v=d-5;
            Box(u-1,v-1,15,10,Ink);
            Box(u,v,13,8,Light);
            Box(u+4,v-1,5,1,Slate);
            for(int i=0;i<2;i++) {
                int branch=v+1+4*i;
                int length=Ramp(t,13+i*14,27+i*14,3);
                int end=Ramp(t,43,54,3);
                Line(u+2,v+3,u+2,v+3+(branch-v-3)*length/3,Steel);
                Box(u+2,branch,length,1,Steel);
                if(end>0) {
                    Box(u+8,branch,end,1,Steel);
                    Line(u+10,branch,u+10,branch+(v+3-branch)*end/3,Steel);
                }
            }
            for(int i=0;i<4;i++) {
                int age=t-14*i;
                if(age<0) break;
                int px=c+3+Ramp(age,0,11,4+StudioNodeX[i]);
                int py=d-Ramp(age,0,11,5-StudioNodeY[i])-Pulse(age,0,6,12,4);
                StudioCard(px,py,Tabs[(i+1)%6]);
                if(age<12) StudioGrip(x,y,px-2,py+1,t);
            }
            if(t>=54) {
                int path=Ramp(t,54,68,10);
                int py=v+3-Pulse(t,54,61,68,2);
                StudioTint(u+1+path,py,0xFF5733);
                if(t>=65) Shine(u+12,v+1-Pulse(t,65,68,72,2),Paper);
            }
            if(t>=65) {
                int wipe=Ramp(t,65,71,13);
                Box(u+13-wipe,v,wipe,8,Light);
                if(wipe>0 && wipe<13) Box(u+13-wipe,v,1,8,Paper);
                if(t>=69) {
                    StudioCard(c+3,d,Tabs[1]);
                    StudioGrip(x,y,c+1,d+1,t);
                }
            }
        }

        void StudioFolders(int x,int y,int t) {
            for(int i=0;i<3;i++) {
                int age=t-18*i;
                int row=y+1+2*i;
                int position=Ramp(age,0,13,7);
                Box(x+1,row,3,1,age>=13?Light:Steel);
                Dot(x+1,row-1,age>=13?Paper:Slate);
                Box(x+5,row,position,1,age>=13?Slate:Light);
                if(age>=0 && age<18) Dot(x+5+position,row-1,Paper);
            }
        }

        void StudioArchive(int t,int x,int y) {
            int u=c+12,v=d+1;
            int open=Ramp(t,0,10,4)-Ramp(t,55,64,4);
            Box(u-5,v-6,11,7,Ink); Box(u-4,v-5,9,5,Slate);
            Box(u-4,v-5,9,open,Deep);
            int stack=c-3;
            Box(stack-2,v,8,1,Steel);
            for(int i=0;i<3;i++) {
                int age=(t>=66?0:t)-18*i;
                int px=stack+Ramp(age,0,10,u-stack);
                if(t>=66) px-=3-Ramp(t,66,71,3);
                int height=Pulse(age,6,11,17,5);
                int py=v-2-height;
                if(age>=11) py-=Ramp(age,11,17,2);
                int tint=Tabs[(i+2)%6];
                if(age>=17) {
                    if(open>1) {
                        Box(u-4,v-5+i,9,1,Light);
                        StudioTint(u-4+3*i,v-6+i,tint,3);
                    }
                } else {
                    Box(px-2,py-2,6,4,Paper);
                    Box(px-1,py-1,4,1,Slate); Box(px-1,py,2,1,Slate);
                    StudioTint(px-2,py-3,tint,3);
                    if(age>=0) StudioGrip(x,y,px-2,py,t);
                }
            }
            int front=v-5+open;
            Box(u-5,front,11,5,Steel); Box(u-4,front+1,9,3,Slate);
            Box(u-2,front+1,5,2,Ink); Box(u-1,front+1,3,1,Paper);
            if(t>=54 && t<66) StudioGrip(x,y,u-3,front+2,t);
            if(t>=62 && t<70) {
                StudioTint(u+3,front+2,Mint);
                if(t<=69) Shine(u+5,front-Pulse(t,62,66,69,3),Light);
            }
        }
    }
}
