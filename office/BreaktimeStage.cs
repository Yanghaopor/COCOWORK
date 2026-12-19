namespace Coco {
    using System;

    internal sealed partial class Scene {
        void BreaktimeRope(int t,int x,int y) {
            int hop=t/18,phase=t%18;
            int turn=hop==3?phase*2%18:phase;
            int hy=y+6+Wave(turn-4,18,1);
            int span=Math.Min(x,8+Math.Abs(Wave(turn,18,hop%2+1)));
            bool back=turn>=14 || turn<=4;
            int reach=back?hy-Math.Max(0,y-3):d+2-hy;
            int arc=Wave(turn-4,18,reach);
            int last=hy;
            // Only the front arc passes in front of the sprite. A double-under
            // finishes the routine, with both rotations inside one long jump.
            for(int i=-span;i<=span;i++) {
                int v=hy+(int)Math.Round(arc*Math.Sqrt(1-i*i/(double)(span*span)));
                int rx=x+i;
                if(!back || Math.Abs(i)>=7 || (v<y && last<y)) {
                    Line(rx-1,last,rx,v,back?Light:Paper);
                    if(Math.Abs(i)==span-1 || i==0) {
                        layer=Layer.Character; Dot(rx,v,hop<2?Mint:Amber); layer=Layer.Action;
                    }
                }
                last=v;
            }
            for(int side=-1;side<=1;side+=2) {
                int handle=x+side*span;
                Line(x+side*6,hy+1,handle,hy,Paper);
                BreaktimeGrip(x+side*6,hy);
                if(phase>=14 && phase<18) {
                    int age=phase-14;
                    Dot(x+side*(3+age),d-2-age/2,Paper);
                    Dot(x+side*(5+age),d-1,Light);
                }
            }
            if(t>=36 && phase>5 && phase<12) Shine(x+8,y+2,Amber);
        }

        void BreaktimeHoops(int t,int x,int y) {
            int hoop=c+17,rim=d-7;
            int net=Pulse(t,49,54,61,2);
            Box(hoop+3,rim-4,2,7,Light); Box(hoop+3,rim-3,1,3,Steel);
            for(int i=-2;i<=2;i++) {
                Line(hoop+i,rim+1,hoop+i/2,rim+3+net,i%2==0?Light:Steel);
                Dot(hoop+i/2,rim+3+net,Paper);
            }
            int bx=x+6,by=y+7;
            if(t<20) by=d-5+BreaktimeArc(t%10,10,5);
            else if(t<=30) by=d-5-Ramp(t,20,30,3);
            else if(t<=51) {
                int age=t-30;
                bx=c+6+(int)Math.Round((hoop-c-6)*age/21.0);
                by=rim-1+Ramp(age,0,21,1)-BreaktimeArc(age,21,Math.Min(10,d-11));
            } else {
                bx=hoop-Ramp(t,53,71,hoop-x-6);
                by=rim+Ramp(t,51,58,7)-BreaktimeArc(t-58,13,3)-Ramp(t,58,71,5);
            }
            if(t<31 || t>67) BreaktimeGrip(bx-2,by+1);
            layer=Layer.Character;
            Box(bx-1,by-2,3,5,Honey); Box(bx-2,by-1,5,3,Peach);
            Box(bx-1,by-1,3,3,Amber);
            Line(bx-2,by,bx+2,by,Wood);
            Line(bx+Wave(t,12,1),by-2,bx-Wave(t,12,1),by+2,Wood);
            Dot(bx-1,by-1,Paper);
            Box(hoop-3,rim,7,1,Peach);
            layer=Layer.Action;
            if(t>=50 && t<62) {
                int age=t-50;
                for(int side=-1;side<=1;side+=2) {
                    int spark=hoop+side*(2+age/3);
                    Dot(spark,rim-1-BreaktimeArc(age,12,3),Paper);
                    Dot(spark,rim+1+age/4,Light);
                }
            }
        }

        void BreaktimeYoYo(int t,int x,int y) {
            int grip=x+5,gy=y+6+Wave(t+4,24,1);
            int bx=grip+3,by=gy+1;
            if(t<19) {
                bx+=BreaktimeArc(t,18,4);
                by+=Ramp(t,1,15,d+2-by);
            } else if(t<41) {
                bx+=Ramp(t,18,31,10)-Ramp(t,32,41,5);
                by=d+2-BreaktimeArc(t-18,23,1);
                for(int j=0;j<3;j++) Dot(bx-3-j,d+3-(t+j)%3,Light);
            } else if(t<62) {
                int a=t-41;
                bx+=5+Wave(2*a,42,4);
                by=d+2-BreaktimeArc(a,21,Math.Min(13,d));
            } else {
                bx+=5-Ramp(t,62,71,5);
                by=d+2-Ramp(t,62,71,d+1-gy);
            }
            if(t>=26 && t<55) {
                int knot=grip+3,ky=gy+2+Wave(t,12,2);
                Line(grip,gy,knot,ky,Light); Line(knot,ky,bx,by,Paper);
            } else Line(grip,gy,bx,by,Paper);
            BreaktimeGrip(grip,gy);
            Box(bx-2,by-1,5,3,Ink); Box(bx-1,by-2,3,5,Steel);
            layer=Layer.Character;
            Box(bx-1,by-1,3,3,Lilac); Dot(bx,by,Ink);
            Dot(bx+Wave(t,9,1),by+Wave(t+2,9,1),Paper);
            layer=Layer.Action;
            if(t>=44 && t<57) {
                Dot(bx+3,by+1,Light); Dot(bx+2,by+2,Paper);
            }
        }

        void BreaktimeGlove(int gx,int gy,int tone) {
            Box(gx-2,gy-1,5,3,Ink); Box(gx-1,gy-2,3,5,Ink);
            layer=Layer.Character;
            Box(gx-1,gy-1,3,3,tone); Dot(gx+2,gy,tone);
            Dot(gx-1,gy-1,Paper); Dot(gx-2,gy+1,Light);
            layer=Layer.Action;
        }

        void BreaktimeBoxing(int t,int x,int y) {
            int phase=t%18,combo=t/18;
            int swing=Pulse(phase,9,12,18,2+combo);
            int bx=c+12+swing,by=d-7-swing/3;
            int hook=Math.Max(0,d-18);
            Line(c+12,hook,bx-1,by-4,Slate); Line(c+12,hook,bx+1,by-4,Light);
            Box(bx-2,by-4,5,9,Ink); Box(bx-3,by-3,7,7,Steel);
            Box(bx-2,by-3,4,7,Slate); Box(bx-2,by-2,1,4,Light);
            Box(bx-2,by+2,5,1,Paper); Box(bx-2,by-3,5,1,Deep);
            int punch=Pulse(phase,4,9,15,4);
            int gx=x+3+punch,gy=y+7;
            if(combo==0) gy-=punch/2;
            if(combo==1) gy-=punch;
            if(combo==2) gy+=Wave(t,18,1);
            if(combo==3) gy+=2-punch;
            layer=Layer.Character;
            Box(bx-2,by-3+combo,5,1,phase>=9 && phase<=11?Amber:Wood);
            layer=Layer.Action;
            Line(x+2,y+8,gx,gy,Light);
            if(phase>=6 && phase<10) {
                Line(gx-3,gy-1,gx-5,gy,Paper);
                Dot(gx-4,gy+1,Light);
            }
            BreaktimeGlove(x-3,y+7+Wave(t+combo,9,1),Peach);
            BreaktimeGlove(gx,gy,Rose);
            if(phase>=9 && phase<15) {
                int age=phase-9,edge=bx-4;
                if(age<3) Shine(edge,gy,Paper);
                for(int side=-1;side<=1;side+=2) {
                    Dot(edge+age/2,gy+side*(2+age/2),Paper);
                    Dot(edge-age/2-1,gy+side*(1+age/2),Light);
                }
            }
        }

        void BreaktimeNote(int x,int y,int tone,bool pair) {
            Box(x,y-3,1,3,Light);
            if(pair) {
                Box(x,y-3,4,1,Light); Box(x+3,y-3,1,3,Light);
            } else Dot(x+1,y-2,Paper);
            layer=Layer.Character;
            Box(x-1,y,2,1,tone);
            if(pair) Box(x+2,y,2,1,tone);
            layer=Layer.Action;
        }

        void BreaktimeDrums(int t,int x,int y) {
            int kick=Pulse(t%18,1,4,9,1),cy=d-7+Wave(t,9,1);
            Line(c+10,cy,c+10,d+2,Light);
            Line(c+8,d+3,c+10,d+1,Light); Line(c+12,d+3,c+10,d+1,Light);
            Box(c+6,cy,9,1,Amber); Box(c+8,cy-1,5,1,Paper); Dot(c+10,cy-2,Honey);
            for(int side=-1;side<=1;side+=2) {
                int beat=(t+(side<0?4:0))%9,drum=c+side*5;
                int tilt=Pulse(beat,0,4,8,1);
                Box(drum-3,d-3+tilt,7,4,Deep); Box(drum-2,d-2+tilt,5,3,Slate);
                Box(drum-3,d-3+tilt,7,1,Paper); Box(drum-3,d+1+tilt,7,1,Light);
                Box(drum-2,d-2+tilt,1,3,Light); Box(drum+2,d-2+tilt,1,3,Light);
                int gx=x+side*3,gy=y+8-tilt;
                bool crash=side>0 && (t>=24 && t<34 || t>=54);
                int tx=crash?c+8:drum+side;
                int ty=(crash?cy:d-3+tilt)-3+Pulse(beat,0,4,8,3);
                Line(gx,gy,tx,ty,Amber); BreaktimeGrip(gx,gy); Dot(tx,ty,Paper);
                if(beat==4 || beat==5) {
                    Dot(tx+1,ty-2,Paper); Dot(tx-1,ty-2,Light);
                }
            }
            Box(c-3,d-1,7,5,Ink); Box(c-2,d-2,5,7,Paper); Box(c-3,d,7,3,Light);
            Box(c-2,d-1,5,5,Deep); Box(c-1,d,3,3,Steel);
            layer=Layer.Character;
            Box(c-1-kick,d+1,3+2*kick,1,Peach); Box(c,d-kick,1,3+2*kick,Amber);
            layer=Layer.Action;
            if(t>=24) BreaktimeNote(c+14+Wave(t,18,2),d-4-(t%24)/3,Mint,t>=54);
        }

        void BreaktimeUke(int t,int x,int y) {
            int bx=x-1,by=y+10,neck=by-3+Wave(t,36,1);
            Line(bx+2,by,bx+12,neck,Wood); Line(bx+2,by-1,bx+12,neck-1,Paper);
            Line(bx+2,by+1,bx+12,neck+1,Honey);
            Box(bx+11,neck-1,4,3,Honey); Dot(bx+14,neck,Paper);
            for(int j=0;j<2;j++) { Dot(bx+12+2*j,neck-2,Paper); Dot(bx+11+2*j,neck+2,Paper); }
            for(int side=-1;side<=1;side+=2) {
                int r=side<0?3:2,center=bx+2*side;
                Box(center-r,by-r+1,2*r+1,2*r-1,Honey);
                Box(center-r+1,by-r,2*r-1,2*r+1,Amber);
            }
            layer=Layer.Character;
            Box(bx-4,by-2,6,1,Honey); Box(bx-4,by+2,6,1,Honey);
            Dot(bx-5,by-1,Amber); Dot(bx-4,by-1,Paper);
            layer=Layer.Action;
            Box(bx,by-1,3,3,Ink); Box(bx-4,by-1,1,3,Deep);
            Line(bx-4,by,bx+10,neck,Light);
            int fret=5+t/18,fy=by+(neck-by)*fret/12;
            BreaktimeGrip(bx+fret,fy);
            int strum=Wave(t,9,2);
            BreaktimeGrip(bx-1,by+strum);
            layer=Layer.Character;
            Dot(bx,by+strum,Peach); Dot(bx+13,neck,Amber);
            layer=Layer.Action;
            int age=t%24;
            BreaktimeNote(c+14+Wave(t,24,2),d-2-age/3,t<36?Mint:Lilac,t>=24 && t<48);
        }

        void BreaktimePiano(int t,int x,int y) {
            int left=c-8,right=c+12;
            Box(left-1,d-3,right-left+3,6,Ink);
            Box(left,d-3,right-left+1,1,Slate);
            for(int i=0;i<10;i++) {
                int key=left+2*i;
                int beat=t/3,first=(beat+beat/4)%5,second=5+(beat*2+beat/3)%5;
                bool press=i==first || i==second;
                Box(key,d-2,2,4,press?Light:Paper); Dot(key,d+1,Steel);
                if(i!=2 && i!=6 && i!=9) Box(key+1,d-2,1,2,Ink);
                if(press) {
                    int gx=x+(i<5?-3:3),gy=y+8;
                    int down=t%3==1?1:0;
                    if(!Handless) Line(gx,gy,key,d-2+down,Light);
                    BreaktimeGrip(key,d-2+down);
                    layer=Layer.Character;
                    Box(key,d+1,2,1,i<5?Mint:Lilac);
                    layer=Layer.Action;
                }
            }
            for(int i=0;i<2;i++) {
                int age=(t+18*i)%36;
                BreaktimeNote(c+8+age/4,d-4-age/5+Wave(age,18,1),i==0?Blue:Amber,i==1);
            }
        }

        void BreaktimeDj(int t,int x,int y) {
            int head=Math.Max(0,y-1);
            Box(x-5,head,11,1,Steel);
            for(int side=-1;side<=1;side+=2) {
                int ear=x+side*6;
                Line(x+side*5,head,ear,y+3,Light);
                Box(ear-1,y+3,3,4,Ink); Box(ear,y+3,1,4,Light);
            }
            Box(c-8,d-3,21,7,Ink); Box(c-7,d-2,19,5,Slate);
            for(int side=-1;side<=1;side+=2) {
                int center=c+2+side*6;
                int spin=side<0?2*Wave(t,18,4):t;
                Box(center-3,d-1,7,3,Deep); Box(center-2,d-2,5,5,Ink);
                Dot(center+Wave(spin,18,2),d+Wave(spin+4,18,1),Paper);
                layer=Layer.Character;
                Box(center-1,d,3,1,side<0?Rose:Mint); Dot(center,d,Paper);
                layer=Layer.Action;
                Line(center+3*side,d-2,center+side,d-1,Light);
                int gripX=center+Wave(t+(side>0?9:0),18,2);
                if(side>0 && t>30 && t<59) gripX=c+2;
                BreaktimeGrip(gripX,d-2+Wave(t,12,1));
            }
            Box(c+1,d-2,3,5,Ink);
            for(int i=0;i<3;i++) Dot(c+1+i,d-2+(i+t/3)%2,Paper);
            Box(c+1,d+1,3,1,Light); Dot(c+2+Wave(t,18,1),d+1,Ink);
            if(t>=54) BreaktimeNote(c+14+Wave(t,18,1),d-4-(t-54)/3,Rose,true);
        }
    }
}
