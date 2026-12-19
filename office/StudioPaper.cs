namespace Coco {
    using System;

    internal sealed partial class Scene {
        void StudioHorizon(int x,int y,int t) {
            int dawn=Pulse(t,0,48,76,100);
            Box(x,y,14,5,StudioMix(Deep,Slate,dawn));
            Box(x,y+3,14,2,StudioMix(Slate,Light,dawn));
            int top=y+4-Pulse(t,0,48,76,4);
            Box(x+8,top,2,4,Paper);
            Box(x+7,top+1,4,2,Paper);
            Box(x,y+5,14,3,Steel);
            for(int i=0;i<3;i++) {
                int col=(t/2+3*i)%12;
                Box(x+col,y+5+i,2,1,Light);
                Box(x+7+Wave(t+5*i,22,1),y+5+i,3-i,1,StudioMix(Slate,Paper,dawn));
            }
        }

        void StudioEasel(int t,int x,int y) {
            int u=c+7,v=d-6;
            Line(u+3,v+5,u+1,v+8,Wood);
            Line(u+9,v+5,u+11,v+8,Wood);
            Box(u+5,v-2,3,2,Honey);
            Box(u-1,v-1,15,9,Ink);
            Box(u,v,13,7,Paper);
            Box(u-1,v+7,15,1,Honey);
            int sky=Ramp(t,4,20,13), land=Ramp(t,21,37,13);
            Box(u,v,sky,4,Light);
            Box(u,v+4,sky,3,Slate);
            for(int i=0;i<land;i++) {
                int peak=Math.Max(0,3-Math.Abs(i-3));
                Box(u+i,v+4-peak,1,peak+1,Steel);
            }
            int sun=Ramp(t,38,47,3), light=Pulse(t,40,55,72,80);
            if(sun>0) {
                int gold=StudioMix(Peach,0xFFDA75,light);
                StudioTint(u+8,v+4-sun,gold,3,sun);
                Dot(u+8,v+4-sun,Light); Dot(u+10,v+4-sun,Light);
                StudioTint(u+8,v+4,gold,3);
                if(t>=47) StudioTint(u+9+Wave(t,14,1),v+5,Amber,2);
                if(t>=51) StudioTint(u+9,v+6,gold);
            }
            int wet=Ramp(t,61,71,7);
            if(wet>0) Box(u,v,13,wet,Paper);
            Box(c-3,d,8,2,Light);
            StudioTint(c-2,d,Blue,2); StudioTint(c+1,d,Peach,2);
            int bx=u+sky-1,by=v+3;
            if(t<4) {bx=c-1+Ramp(t,0,4,7); by=d-Ramp(t,0,4,3);}
            else if(t>=21 && t<=37) {bx=u+13-land; by=v+4-Math.Max(0,3-Math.Abs(bx-u-3));}
            else if(t>37) {
                bx=u+Ramp(t,37,43,9)-Ramp(t,51,65,15)-Ramp(t,65,71,2);
                by=v+4-sun+Ramp(t,45,52,4)+Ramp(t,54,64,1)-Pulse(t,54,59,64,2);
            }
            int gx=bx-5,gy=by+2;
            Line(gx-1,gy+1,bx,by,Wood); Box(bx-2,by+1,2,1,Paper);
            StudioTint(bx,by,t<21 || t>=69?Blue:t<38?Deep:Peach,2);
            StudioGrip(x,y,gx,gy,t);
            if(t>=53 && t<=60) Shine(u+12,v+2-Pulse(t,53,57,62,2),Paper);
        }

        void StudioPaw(int x,int y,int tone) {
            Dot(x-2,y+1,tone); Dot(x+2,y+1,tone);
            Dot(x-1,y,tone); Dot(x+1,y,tone);
            Dot(x,y+2,tone); Box(x-1,y+3,3,1,tone);
        }

        void StudioSeal(int x,int y,int t) {
            for(int i=0;i<2;i++) {
                int dt=t-28*i;
                int slide=Ramp(dt,-4,10,4)-Ramp(t,58+3*i,71,2);
                Box(x+1+7*i,y+5-slide,5,1,Light);
                if(dt>=15) StudioPaw(x+3+7*i,y+6-slide,StudioMix(Paper,Slate,Ramp(dt,15,55,92)));
                else Box(x+1+7*i,y+6-slide,3,1,Slate);
            }
        }

        void StudioStamp(int t,int x,int y) {
            int u=c+4,v=d-3,phase=t%28;
            Box(u-1,v+1,16,7,Ink); Box(u,v,15,7,Paper);
            Box(u+1,v+1,13,1,Slate); Box(u+7,v+2,1,4,Light);
            Box(c-6,d+1,6,2,Deep); StudioTint(c-5,d+1,0xBD4056,4);
            for(int i=0;i<2;i++) {
                int dt=t-15-i*28;
                if(dt<0) continue;
                int middle=u+3+i*8;
                Layer before=layer; layer=Layer.Character;
                StudioPaw(middle,v+2,StudioMix(0xFF6047,0xB82954,Ramp(dt,0,39,100)));
                layer=before;
                if(dt<9) for(int s=-1;s<=1;s+=2) {
                    Dot(middle+s*(3+dt/3),v+1-Pulse(dt,0,4,9,3),Paper);
                    Dot(middle+s*(4+dt/4),v+3-Pulse(dt,0,5,9,2),Rose);
                }
            }
            int sx=c-3+Ramp(t,0,8,10)+Ramp(t,22,39,8)-Ramp(t,51,67,18);
            int sy=v+1-Pulse(phase,1,7,15,3)-Pulse(phase,15,21,28,3);
            if(t<10) sy=d+1-Ramp(t,6,10,6);
            if(t>=50) sy=v-2+Ramp(t,50,59,6);
            int squash=t<50?Pulse(phase,12,15,18,1):0;
            Box(sx-3,sy,7,2,Ink);
            Box(sx-2,sy-1,5,1,Peach); Box(sx-1,sy-3+squash,3,3-squash,Wood);
            Box(sx-2,sy-5+squash,5,2,Peach);
            StudioTint(sx-1,sy-6+squash,0xEE6956,3);
            Dot(sx-1,sy-5+squash,Paper); StudioTint(sx-2,sy+1,0xC13647,5);
            StudioGrip(x,y,sx-2,sy-2+squash,t);
            if(t>=63) {
                int sheet=Ramp(t,63,71,7);
                Box(u,v,15,sheet,Paper);
                if(sheet>=2) Box(u+1,v+1,13,1,Slate);
                if(sheet>=3) Box(u+7,v+2,1,sheet-3,Light);
            }
        }

        void StudioPattern(int x,int y,int t) {
            int head=Ramp(t,0,42,12);
            for(int i=0;i<12;i++) {
                int r=Math.Abs(i%4-2);
                int guide=StudioMix(Steel,Slate,50+Wave(t-2*i,27,50));
                Dot(x+1+i,y+1+r,i<head?Paper:guide);
                Dot(x+1+i,y+6-r,i<head?guide:Light);
            }
            if(t<=42) Box(x+head,y+3,2,2,Paper);
            else {
                int wing=Pulse(t,42,54,71,5);
                Line(x+6-wing,y+4,x+6+wing,y+4,Light);
                Box(x+6,y+1,1,6,Light);
            }
        }

        void StudioScissors(int t,int x,int y) {
            int u=c+5,v=d-3;
            int cut=Ramp(t,0,40,10);
            if(t<=43 || t>=64) {
                int height=t<=43?6:Ramp(t,64,71,6);
                Box(u,v+2-height/2,12,height,Peach);
                if(height>0) Box(u,v+2-height/2,12,1,Light);
                for(int i=0;t<=43 && i<4;i++) {
                    int age=t-6-i*10;
                    if(age>=0) {
                        Box(u+1+i*3,v+2,1,3,Deep); Box(u+i*3,v+3,3,1,Ink);
                        if(age<=12) {
                            int chip=u+1+i*3+Wave(age,11,1);
                            StudioTint(chip,v+3+age*age/24,Rose,1+age%2);
                        }
                    }
                }
            }
            if(t>43 && t<69) {
                int r=Ramp(t,43,56,4)-Ramp(t,63,69,4);
                int mid=u+6,cy=v+1;
                for(int s=-1;s<=1;s+=2) {
                    for(int i=0;i<=r;i++) {
                        int half=5-i;
                        Box(mid-half,cy+s*i,half*2+1,1,Wood);
                        StudioTint(mid-half,cy+s*i,0xF45C4C);
                        StudioTint(mid+half,cy+s*i,0xF45C4C);
                    }
                }
                for(int s=-1;s<=1;s+=2) {
                    if(r>=2) {
                        StudioTint(mid+3*s,cy-1,0xF44638,1,3);
                        StudioTint(mid-1,cy+s*2,0xF44638,3);
                    }
                    if(r>=3) {
                        Dot(mid-1,cy+s,Paper); Dot(mid+1,cy+s,Paper);
                        StudioTint(mid,cy+s*3,Amber);
                        StudioTint(mid-2,cy+s,0xFF7545); StudioTint(mid+2,cy+s,0xFF7545);
                    }
                }
                StudioTint(mid,cy,0xFFEEA8);
                if(t>=53 && t<63) Shine(mid+6,cy-2-Pulse(t,53,58,63,2),Paper);
                StudioGrip(x,y,mid-6,cy+1,t);
            }
            int hinge=u-3+cut-Ramp(t,40,54,10),sy=v+2+Ramp(t,40,55,2)-Ramp(t,64,71,2);
            int jaw=t<40?2-Pulse(t%10,1,6,10,2):Ramp(t,64,71,2);
            for(int s=-1;s<=1;s+=2) {
                Line(hinge-3,sy+s,hinge+4,sy-s*jaw,s>0?Light:Paper);
                Box(hinge-4,sy+(s<0?-2:0),3,3,Steel);
                StudioTint(hinge-3,sy+s,Blue);
            }
            Dot(hinge,sy,Ink);
            if(t<=44 || t>=69) StudioGrip(x,y,hinge-4,sy,t);
        }

        void StudioClouds(int x,int y,int t) {
            int sun=45+Wave(t,72,45);
            Box(x,y,14,8,StudioMix(Steel,Slate,sun));
            for(int i=0;i<14;i++) {
                int k=(i+18-t/4)%18;
                if(k<=4) Dot(x+i,y+2,StudioMix(Light,Paper,sun));
                if(k==1 || k==2) Dot(x+i,y+1,Paper);
                if(k>=9 && k<=12) Dot(x+i,y+3,Light);
                int rise=Math.Max(0,4-Math.Abs(i-9));
                Box(x+i,y+7-rise,1,rise+1,Deep);
                if(rise>=3) Dot(x+i,y+7-rise,Paper);
            }
        }

        void StudioCrane(int t,int x,int y) {
            int u=c+7,v=d-1;
            if(t<25 || t>=67) {
                int fold=Ramp(t,5,19,5)-Ramp(t,66,71,5);
                for(int i=0;i<6;i++) {
                    int inset=i*fold/5;
                    Box(u-5+inset,v-3+i,11-2*inset,1,i<2?Paper:Light);
                }
                Line(u-5,v+2-fold,u+5,v-3+fold,Slate);
                Line(u-5,v-3,u,v+2-fold,Paper);
                StudioGrip(x,y,u-5+fold,v+2-fold,t);
                return;
            }
            int dx=Ramp(t,32,44,2)+Ramp(t,36,57,8)-Ramp(t,57,67,10);
            int cy=v-Pulse(t,34,52,67,Math.Min(11,d-6));
            int cx=u+dx;
            int wing=Ramp(t,25,37,5);
            if(t>37) wing=1+Wave(t-34,14,4);
            int neck=Ramp(t,26,35,4);
            // Folded back wing, tail, body, then the wing nearest the viewer.
            Line(cx-2,cy,cx+2,cy-wing,Slate);
            Line(cx+2,cy-wing,cx+1,cy,Light);
            Line(cx-6,cy-2,cx-1,cy+1,Paper);
            Line(cx-4,cy-1,cx,cy,Light);
            Box(cx-3,cy,6,1,Light); Box(cx-1,cy+1,3,1,Slate);
            Line(cx+1,cy+1,cx+4,cy-neck,Paper);
            Box(cx+3,cy-neck,2,1,Paper);
            StudioTint(cx+5,cy-neck+1,Peach);
            for(int i=0;i<5;i++) {
                int dy=wing*(5-i)/5;
                Line(cx-2+i,cy,cx-3+i,cy-dy,Paper);
            }
            Line(cx-3,cy-wing,cx+2,cy,Light);
            Dot(cx,cy+1,StudioMix(Slate,Light,50+Wave(t,24,50)));
            if(t<38 || t>63) StudioGrip(x,y,cx-4,cy+2,t);
            if(t>=40 && t<63) for(int i=0;i<3;i++) {
                int a=(t+4*i)%14;
                int px=Math.Max(x+5,cx-5-a/2),py=cy+1+a/3;
                if(a==3) Shine(px,py,Light);
                else Dot(px,py,StudioMix(Paper,Slate,a*7));
            }
        }
    }
}
