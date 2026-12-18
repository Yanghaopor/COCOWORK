namespace Coco {
    using System;
    internal sealed partial class Scene {
        void Bubble(int t,bool smile) {
            int x=c+6,y=Math.Max(0,d-20);
            int color=smile?Mint:Paper;
            Box(x,y+1,11,5,Ink); Box(x+1,y,9,7,Ink);
            Box(x+1,y+1,9,5,color);
            Dot(x+3,y+6,color); Dot(x+2,y+7,color);
            if(smile) {
                Dot(x+3,y+2,Deep); Dot(x+7,y+2,Deep);
                Dot(x+3,y+3,Deep); Dot(x+7,y+3,Deep); Box(x+4,y+4,3,1,Deep);
            } else {
                for(int i=0;i<3;i++) Dot(x+3+2*i,y+3-(t/2%3==i?1:0),Deep);
            }
        }

        // The two desks use the same trajectory, clipped to opposite halves at the seam.
        void Exchange(int t,bool plane,bool receiver,bool paired) {
            int start=plane?8:11, land=plane?32:23;
            int origin=m+2, target=paired?2*w-1-origin:m+12;
            int height=Math.Max(0,d-16),arc=Math.Min(height,plane?10:6);
            if(!plane) {
                if(!receiver && t>=2 && t<start) Bubble(t,false);
                if((receiver || !paired) && t>=land && t<32) Bubble(t,true);
                if(!receiver && t>=43 && t<47) Shine(origin,height+1,Mint);
            } else {
                if(!receiver && t>=2 && t<start) {
                    Box(origin-2,d-14,4,1,Light); Box(origin-1,d-15,3,1,Paper);
                }
                if((receiver || !paired) && t>=land && t<44) {
                    int bx=paired?origin:target;
                    Box(bx-2,d-14,5,2,Light); Box(bx-1,d-14,3,1,Paper);
                    if(t<39) Shine(bx+2,Math.Max(1,d-17-Pulse(t,32,36,40,2)),Amber);
                }
            }
            bool returning=!plane && t>=32 && t<43;
            if(!returning && (t<start || t>=land)) return;
            if(returning) { start=32; land=43; }
            double p=(t-start)/(double)(land-start);
            int distance=(int)Math.Round((target-origin)*p);
            int tx=returning?target-distance:origin+distance;
            int ty=Math.Max(plane?3:2,d-15-(int)Math.Round(4*arc*p*(1-p)));
            int sign=returning?-1:1;
            if(receiver) { tx=2*w-1-tx; sign=-sign; }
            if(plane) {
                int tilt=p<0.32?-1:p>0.68?1:0;
                for(int j=1;j<=3;j++) Dot(tx-sign*(2+j*3),ty-tilt*j,j==1?Light:Slate);
                Line(tx-sign*3,ty-1-tilt,tx+sign*3,ty+tilt,Paper);
                Line(tx-sign*2,ty+1-tilt,tx+sign*2,ty+tilt,Blue);
                Box(tx-1,ty,3,1,Paper); Dot(tx-sign,ty+1,Light);
                Dot(tx-sign*2,ty+2-tilt,Blue);
            } else {
                Box(tx-2,ty-1,5,3,returning?Mint:Amber);
                Dot(tx-1,ty-1,Ink); Dot(tx,ty,Ink); Dot(tx+1,ty-1,Ink);
                Dot(tx-sign*4,ty,Light);
            }
        }

        void Fishing(int t) {
            int pull=Pulse(t,21,30,44,Math.Min(8,d-7));
            int fx=m+8+Wave(t,16,1)-pull/3;
            int water=d-10, fy=d-7+Pulse(t,17,21,24,1)-pull;
            int top=Math.Max(0,d-14-pull/2), step=Ramp(t,0,8,3)-Ramp(t,39,47,3);
            int handle=m+1;
            Box(handle-1,d-2,3,3,Deep); Box(handle-1,d-2,3,1,Steel);
            Line(handle,d-3,handle+1,d-8,Wood);
            Line(handle+1,d-8,fx-3,top+3-step,Amber);
            Line(fx-3,top+3-step,fx,top+4-step,Peach);
            Line(fx,top+4-step,fx,fy-1,Light);
            int fish=t<21?fx+Ramp(21-t,0,20,4):fx;
            Dot(fx,fy-1,Rose); Dot(fx,fy-2,Paper);
            Box(fish-1,fy,3,2,Amber); Dot(fish-1,fy,Ink);
            Dot(fish+2,fy+t/3%2,Peach); Dot(fish+3,fy,Peach);
            int burst=t<34?t-23:t-37;
            if(burst>=0 && burst<7) {
                for(int dir=-1;dir<=1;dir+=2) {
                    Dot(fx+dir*(1+burst/2),water-Pulse(burst,0,3,7,3),Blue);
                    Dot(fx+dir*(2+burst/2),water-1-Pulse(burst,0,3,7,1),Paper);
                }
            }
        }

        int MouthRow(int y) {
            switch(actor.Key) {
                case 'F': return y+3;
                case '5': return y+5;
                case '7': case 'A': return y+7;
                default: return y+6;
            }
        }

        void Drink(int t,int x,int y) {
            int home=c>=17?c-10:c-7;
            bool lowCup=actor.Key=='A' || actor.Key=='D' || actor.Key=='2';
            int bx=home+Lift(t,Handless?0:c-(lowCup?7:5)-home);
            int by=d-Lift(t,Handless?0:lowCup?2:3);
            if(!Handless && by<d) {
                Line(home,d-1,bx,by,Steel);
                Line(home,d,bx,by+1,Deep);
            }
            Mug(bx,by,t);
            int tip=x-1, lip=MouthRow(y);
            if(actor.Key=='G') lip=y+7;
            if(actor.Key=='B') {tip=x+4; lip=y+3;}
            if(actor.Key=='4') {tip=x+5; lip=y+7;}
            int bend=by-4-Lift(t,Handless && actor.Key!='7'?2:0);
            int reach=Ramp(t,7,15,tip-bx)-Ramp(t,32,40,tip-bx);
            int outY=bend+Ramp(t,7,15,lip-bend)-Ramp(t,32,40,lip-bend);
            Line(bx,by-3,bx,bend,Peach);
            Line(bx,bend,bx+reach,outY,Paper);
            if(t>=15 && t<33) {
                int p=(t-15)%9;
                if(p<4) Dot(bx,by-3+Ramp(p,0,4,bend-by+3),Amber);
                else Dot(bx+Ramp(p,4,9,reach),bend+Ramp(p,4,9,lip-bend),Honey);
            }
        }

        void Document(int t) {
            int bx=c+4,by=d-5;
            Box(bx-2,by+1,10,5,Wood);
            Box(bx-2,by,9,5,Paper);
            for(int k=0;k<2;k++) Box(bx-1,by+1+2*k,6-k,1,Slate);
            int turn=t%24;
            if(turn<16) {
                int tip=bx-1+Ramp(turn%8,0,7,5),row=by+1+turn/8*2;
                Line(tip+4,row-3,tip+1,row,Peach); Dot(tip,row,Ink);
                Box(bx-1,row+1,tip-bx+2,1,Sea);
            } else {
                int fold=Ramp(turn,16,23,8);
                Box(bx-2,by,8-fold,5,Light);
                Box(bx+6-fold,by-1,1,5,Paper);
                Dot(bx+5-fold,by-1,Slate);
            }
        }

        void Water(int t,int plant) {
            int bx=plant-4,top=d-4-Lift(t,Math.Min(10,d-5));
            Box(bx,d-1,3,2,Deep);
            Box(bx,top,1,d-top-1,Slate);
            Box(bx,top,3,4,Sea); Box(bx,top+1,2,2,Mint);
            int nozzle=bx+1+Lift(t,3);
            Line(bx,top+1,nozzle,top,Sea); Dot(nozzle,top,Mint);
            if(t>=13 && t<35) {
                int step=(t-13)%6;
                Dot(nozzle,top+1+step/2,Blue);
                if(step>2) Dot(nozzle+1,top+step/2,Paper);
            }
        }

        void Printer(int t) {
            int bx=m+10;
            int height=Ramp(t,4,31,9)-Ramp(t,39,47,9);
            int top=d-4-height;
            Box(bx-5,d-5,11,6,Deep); Box(bx-4,d-5,9,4,Slate);
            Box(bx-3,d-5,7,1,Ink);
            if(height>0) {
                Box(bx-3,top,7,height,Paper);
                for(int j=0;j<3;j++) if(height>2+j*2)
                    Box(bx-2,top+1+j*2,j==0?5:4-j,1,j==0?Sea:Steel);
                if(height==9) { Dot(bx+1,top+6,Sea); Dot(bx+2,top+5,Sea); }
            }
            Dot(bx+2,d-3,t>30?Mint:t%6<3?Amber:Peach);
            Box(bx-3,d-2,5,1,Ink); Box(bx-3,d,7,1,Light);
        }

        void Props(int a,int t,int x,int y) {
            switch(a) {
                case 0: {
                    int beat=t%24, k=c-3+(beat/2*5+seed)%12;
                    if(beat<19) {
                        Box(k-1,d-1,3,1,Sea); Dot(k,d,Paper); Dot(k,d+1,Mint);
                        if(beat%2==0) Dot(k,d-2,Blue);
                    } else Box(c+7,d,3,1,Amber);
                    break;
                }
                case 1: Fishing(t); break;
                case 2: {
                    int press=t<30 && t%10<3?1:0;
                    Box(c+10,d-1,4,2,Deep);
                    Box(c+10,d-2+press,4,1,t>=30?Mint:Amber);
                    if(t>=32 && t<43) Shine(m+13,Math.Max(1,d-14-Pulse(t,32,36,43,3)),Mint);
                    break;
                }
                case 4: {
                    int bx=m+5+Wave(t,16,2),by=d-8+Wave(t,24,1);
                    int lift=Lift(t,by-d+4);
                    by=d-4+lift;
                    Line(m+1,d-1,bx-2,by+2,Amber);
                    Box(m,d-1,3,2,Deep); Dot(m+1,d-1,Peach);
                    Box(bx-2,by-3,5,1,Paper); Box(bx-2,by+3,5,1,Paper);
                    Box(bx-3,by-2,1,5,Paper); Box(bx+3,by-2,1,5,Paper);
                    Dot(bx-2,by-2,Blue);
                    break;
                }
                case 5: Drink(t,x,y); break;
                case 6: {
                    if(t<6 || t>=39) break;
                    int p=(t-6)%17,zx=x+5+p/5,zy=Math.Max(0,y-1-p/3);
                    Box(zx,zy,4,1,Paper); Line(zx+3,zy,zx,zy+3,Paper); Box(zx,zy+3,4,1,Paper);
                    if(p>7) { Dot(zx-3,zy+4,Light); Dot(zx-2,zy+3,Light); }
                    break;
                }
                case 7: Document(t); break;
                case 8: {
                    if(t<20) {
                        for(int j=0;j<=t/7;j++) Dot(x+5+j*2,y-1-j,Light);
                    } else if(t<44) {
                        int bx=x+7,by=Math.Max(y-4,2);
                        Box(bx-2,by-1,5,3,Amber); Box(bx-1,by-2,3,5,Amber);
                        Box(bx-1,by-1,2,2,Paper); Box(bx-1,by+3,3,1,Slate);
                        if(t/4%2==1) {Dot(bx-4,by,Amber); Dot(bx+4,by,Amber); Dot(bx,by-4,Amber);}
                    }
                    break;
                }
                case 9: {
                    int bx=m+8,by=d-6-Ramp(t,9,30,d-2);
                    if(t<=30) {
                        Box(bx-1,by-2,3,5,Paper); Dot(bx,by-3,Rose); Dot(bx,by-1,Blue);
                        Dot(bx-2,by+2,Rose); Dot(bx+2,by+2,Rose);
                        if(t>6) { Box(bx-1,by+3,3,1,Peach); Box(bx,by+4,1,1+t%3,Amber); }
                    }
                    if(t>12&&t<30) Shine(bx+3,by+6,Paper);
                    break;
                }
                case 10: {
                    int pad=c+1+Wave(t,16,1);
                    Box(pad-4,d-3,9,4,Ink); Box(pad-3,d-2,7,2,Steel);
                    Box(pad-3,d-2,3,1,Paper); Dot(pad-2,d-1,Paper);
                    Dot(pad+2,d-1,t%16<5?Rose:Amber); Dot(pad+3,d-2,Mint);
                    if(t%16>=3 && t%16<6) Dot(pad+2,d-3,Amber);
                    break;
                }
                case 11: Water(t,Math.Max(5,c-15)); break;
                case 12:
                    Box(x-6,y-1,13,1,Slate);
                    for (int side=-1;side<=1;side+=2) {
                        Line(x+side*6,y,x+side*7,y+5,Slate);
                        Box(x+side*7-1,y+4,3,4,Ink); Box(x+side*7,y+4,1,3,accent);
                    }
                    Line(x+7,y+6,x+3,y+8,Ink); Dot(x+3,y+8,Mint);
                    for(int j=0;j<3;j++) Box(x-11+2*j,y+4,1,1+Math.Abs(Wave(t+j,12,3)),Mint);
                    break;
                case 13:
                    if(t>=8 && t<40) for(int side=-1;side<=1;side+=2) {
                        int r=6+Lift(t,3);
                        Line(x+side*r,y+1,x+side*(r+1),y-1,Paper);
                        Dot(x+side*(r+2),y+1,Amber);
                    }
                    if(t>=16 && t<31) Shine(x,Math.Max(1,y-3),Amber);
                    break;
                case 14: {
                    int bx=c+2, lip=MouthRow(y);
                    int up=d-3-Lift(t,Math.Max(0,d-3-lip));
                    Box(bx-4,d-3,9,1,Paper); Box(bx-3,d-2,7,2,Peach); Box(bx-2,d,5,1,Paper);
                    Box(bx-3,d-3,7,1,Honey);
                    for(int j=0;j<2;j++) Line(bx+j,d-3,bx+j-1,up,Amber);
                    Line(bx+7,up-2,bx+1,up,Paper); Line(bx+7,up-1,bx+2,up+1,Paper);
                    Dot(bx+4,d-4-(t/3)%4,Light);
                    break;
                }
                case 15:
                    for(int j=0;j<24;j++) {
                        int age=t-3-j%8;
                        if(age<0 || age>=34) continue;
                        int dx=(j*13+seed)%35-17;
                        int dy=(int)Math.Round(age*(age-31)*0.066);
                        int px=c+Ramp(age,0,23,dx)+Wave(age+j,12,1),py=d-3+dy-j%5;
                        if(py<y || Math.Abs(px-x)>7) {
                            Dot(px,py,Tabs[j%6]);
                            if((j+age)%7<2) Dot(px+1,py,Paper);
                        }
                    }
                    break;
                case 17: Printer(t); break;
            }
        }
    }
}
