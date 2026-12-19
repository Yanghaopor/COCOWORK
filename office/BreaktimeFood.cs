namespace Coco {
    using System;

    internal sealed partial class Scene {
        // A fin, a beak and a terminal cursor don't all eat at the same place.
        void BreaktimeLips(int x,int y,out int lipX,out int lipY) {
            lipX=x+1; lipY=MouthRow(y);
            switch(actor.Key) {
                case 'B': lipX=x+5; lipY=y+3; break;
                case '4': lipX=x+5; lipY=y+7; break;
                case 'G': lipY=y+7; break;
                case '5': lipY=y+6; break;
                case 'F': lipX=x+2; break;
            }
        }

        void BreaktimeGrip(int x,int y) {
            layer=Layer.Character;
            if(Handless) {
                Dot(x-1,y,Light); Dot(x,y-1,actor.Coat); Dot(x+1,y,actor.Edge);
            } else {
                Box(x-1,y,3,2,actor.Edge); Box(x-1,y,2,1,actor.Coat);
            }
            layer=Layer.Action;
        }

        void BreaktimeHeart(int x,int y) {
            layer=Layer.Character;
            Box(x-2,y-1,2,1,Rose); Box(x+1,y-1,2,1,Rose);
            Box(x-2,y,5,1,Rose); Box(x-1,y+1,3,1,Rose);
            Dot(x,y+2,Peach); Dot(x-1,y-1,Paper);
            layer=Layer.Action;
        }

        void BreaktimePan(int t,int x,int y) {
            int px=c+10+Pulse(t,3,13,24,2)-Pulse(t,22,33,45,2)+Pulse(t,50,59,70,1);
            int py=d-2+Pulse(t,1,9,13,1)-Pulse(t,9,15,27,3)+Pulse(t,39,44,50,1);
            int end=x+3,hand=y+8+Wave(t,24,1);
            Line(end,hand+1,px-4,py+1,Ink); Line(end,hand,px-4,py,Light);
            BreaktimeGrip(end,hand);
            Box(px-5,py,11,1,Paper); Box(px-4,py+1,9,1,Steel);
            Box(px-3,py+2,7,1,Ink); Box(px-3,py+1,3,1,Light);
            int ax=px,ay=py-1,twist=0;
            if(t>=14 && t<43) {
                int age=t-14;
                ax=c+12-Ramp(age,0,29,2)+BreaktimeArc(age,29,3);
                ay=d-6+Ramp(age,0,29,4)-BreaktimeArc(age,29,Math.Min(9,d-7));
                twist=Wave(age,29,3);
            }
            ay=Math.Max(2+Math.Abs(twist),ay);
            int span=4-Math.Abs(twist);
            Line(ax-span,ay-twist,ax+span,ay+twist,Paper);
            layer=Layer.Character;
            Line(ax-span,ay-twist-1,ax+span,ay+twist-1,t<29?Amber:Honey);
            Dot(ax,ay-1,Amber); Dot(ax-1,ay-1,Paper);
            layer=Layer.Action;
            for(int i=0;i<3;i++) {
                int q=(t+8*i)%24;
                int sx=px+4+i+Wave(q+i,16,1);
                Dot(sx,py-1-q/3,q<12?Paper:Light);
                if(q<9) Dot(sx-1,py-q/3,Honey);
            }
            if(t>41 && t<52) {
                int drop=t-42;
                for(int s=-1;s<=1;s+=2)
                    Dot(px+s*(4+drop/2),py-1-BreaktimeArc(drop,9,3),Paper);
            }
            if(t>50 && t<68) Shine(px-1+Wave(t,18,2),py-4,Amber);
        }

        void BreaktimeKernel(int x,int y,int beat) {
            Box(x-1,y,3,1,Paper); Dot(x+beat%2,y-1,Paper);
            layer=Layer.Character; Dot(x,y,Amber); layer=Layer.Action;
        }

        void BreaktimePopcorn(int t,int x,int y) {
            int lip,top;
            BreaktimeLips(x,y,out lip,out top);
            int bx=c+9+Wave(t,18,1),by=d-5+Wave(t+2,12,1);
            Box(bx-4,by,9,4,Paper); Box(bx-3,by+4,7,2,Paper);
            layer=Layer.Character;
            for(int i=-3;i<=3;i+=3) {
                Box(bx+i,by+1,1,3,Peach); Box(bx+i*2/3,by+4,1,2,Peach);
            }
            layer=Layer.Action;
            Box(bx-4,by-1,9,1,Light); Box(bx-3,by+6,7,1,Ink);
            BreaktimeGrip(bx-4,by+2);
            for(int i=0;i<3;i++)
                BreaktimeKernel(bx-3+3*i,by-1-Math.Abs(Wave(t+4*i,18,1)),(t/3+i)%2);
            for(int i=0;i<3;i++) {
                int age=(t+8*i)%24;
                if(age>20) continue;
                int kx=bx+(i-1)*(1+age/3),ky=by-1-BreaktimeArc(age,20,Math.Min(4+i,d-7));
                if(age<4 || age>=16) Dot(kx,ky,Amber);
                else if(age<7) Shine(kx,ky,Paper);
                else BreaktimeKernel(kx,ky,age/2);
            }
            if(t>=33 && t<=55) {
                int kx=c+8+Ramp(t,33,55,lip-c-8);
                int ky=d-6+Ramp(t,33,55,top+6-d)-BreaktimeArc(t-33,22,Math.Min(7,d-8));
                BreaktimeKernel(kx,ky,t/4);
            }
            if(t>=57 && t<69) Shine(x+6,y+4-(t-57)/3,Amber);
        }

        void BreaktimeMelon(int t,int x,int y) {
            int lip,top;
            BreaktimeLips(x,y,out lip,out top);
            int shift=lip+3-c-7;
            int bx=c+7+Ramp(t,1,10,shift)-Ramp(t,10,54,6)+Ramp(t,56,71,6-shift);
            int by=d-3+Pulse(t,0,10,20,top+3-d)+Pulse(t,20,32,43,top+3-d)+Pulse(t,43,54,65,top+3-d);
            by=Math.Max(top,by);
            layer=Layer.Character;
            for(int i=-5;i<=5;i++) {
                int curve=Math.Abs(i)/2;
                int eaten=0;
                for(int bite=0;bite<3;bite++) {
                    int dx=Math.Abs(i+3-bite*3);
                    if(dx<2) eaten=Math.Max(eaten,Ramp(t,8+bite*22,12+bite*22,3-dx));
                }
                int rind=by+4-curve;
                Box(bx+i,by+eaten,1,Math.Max(0,rind-by-eaten),Rose);
                if(eaten<2 && i%3==0) Dot(bx+i,by+1,Ink);
                Dot(bx+i,rind,Paper); Dot(bx+i,rind+1,Mint);
            }
            layer=Layer.Action;
            BreaktimeGrip(bx-4,by+3); BreaktimeGrip(bx+4,by+3);
            int age=t%22-11;
            if(age>=0) {
                int px=lip+1+age,py=top+age/4-BreaktimeArc(age,11,3);
                Dot(px,py,Paper); Dot(px+1,py,Ink);
                if(age<8) Dot(lip+age/2,top-1-age/2,Light);
            }
            if(t>=58 && t<70) BreaktimeHeart(x+7,Math.Max(1,y+4-(t-58)/3));
        }

        void BreaktimeIceCream(int t,int x,int y) {
            int bx=x+6,tip=d+1-Pulse(t,49,60,70,1);
            for(int i=0;i<6;i++) {
                Box(bx-i/2,tip-i,1+2*(i/2),1,Honey);
                Dot(bx-i/2+i%2,tip-i,Paper);
                if(i>=3) Dot(bx+i/2,tip-i,Amber);
            }
            BreaktimeGrip(bx-2,tip-2);
            int crown=tip-5;
            for(int i=0;i<3;i++) {
                int age=t-18*i;
                if(age<0) break;
                int bottom=crown-2*i;
                int sx=c+16+Ramp(age,0,12,bx-c-16);
                int sy=bottom-BreaktimeArc(age,12,Math.Min(3,Math.Max(0,bottom-3)));
                if(age>=12) {
                    sx=bx+Wave(t+2*i,18,i==0?0:1);
                    sy+=Pulse(age,12,14,17,1);
                }
                if(age<17) {
                    int spoon=sx+Ramp(age,12,17,6);
                    Line(spoon+1,sy-2,spoon+5,sy-3,Paper); Box(spoon-2,sy-2,5,1,Light);
                }
                int size=3-i/2;
                Box(sx-size,sy-1,2*size+1,2,Light);
                Box(sx-size+1,sy-2,2*size-1,2,Paper);
                layer=Layer.Character;
                Box(sx-size+1,sy-1,2*size-1,1,i==0?Mint:i==1?Rose:Amber);
                Dot(sx-1,sy-2,Paper); Dot(sx+1,sy,Peach);
                layer=Layer.Action;
            }
            if(t>=51) {
                int tx=c+15+Ramp(t,51,61,bx-c-15);
                int ty=Math.Max(1,crown-7-BreaktimeArc(t-51,10,3));
                layer=Layer.Character;
                Box(tx-1,ty,2,2,Rose); Dot(tx,ty-1,Mint);
                layer=Layer.Action;
                if(t>=60) Shine(bx+5,tip-7+Wave(t,12,2),Paper);
            }
        }

        void BreaktimeBoba(int t,int x,int y) {
            int lip,top;
            BreaktimeLips(x,y,out lip,out top);
            int bx=c+8-Pulse(t,2,17,61,2),by=d+1-Pulse(t,5,17,57,1);
            Box(bx-3,by-6,7,5,Paper); Box(bx-2,by-1,5,2,Light);
            int level=by-5+Ramp(t,10,57,3);
            Box(bx-2,level,5,by-level,Honey);
            layer=Layer.Character;
            Box(bx-2,level,5,1,Amber);
            layer=Layer.Action;
            Box(bx-4,by-6,9,1,Paper); Box(bx-3,by-7,7,1,Light);
            for(int i=0;i<5;i++) if(t<15+i*11)
                Dot(bx-2+i,by-1-(i%2),Ink);
            BreaktimeGrip(bx+3,by-3);
            int bend=by-8+Wave(t,24,1);
            int tip=bx+Ramp(t,0,10,lip-bx)-Ramp(t,56,68,lip-bx);
            int tipY=bend+Ramp(t,0,10,top-bend)-Ramp(t,56,68,top-bend);
            Line(bx,by-2,bx,bend,Paper); Line(bx,bend,tip,tipY,Paper);
            layer=Layer.Character;
            Box(bx-3,by-5,1,3,Mint); Box(bx+2,by-6,2,1,Mint);
            for(int i=0;i<3;i++) {
                int age=t-3-14*i;
                if(age<0 || age>21) continue;
                int progress=i==2?Ramp(age,8,20,10):Ramp(age,7,20,10);
                int px=bx+(tip-bx)*progress/10;
                int py=by-1+Ramp(age,0,7,bend-by+1)+(tipY-bend)*progress/10;
                if(i==2 && age>9 && age<=17) {
                    Box(px-1,py,3,1,Ink); Box(px,py-1,1,3,Ink); Dot(px,py,Lilac);
                } else Dot(px,py,Ink);
            }
            layer=Layer.Action;
            if(t>=53 && t<=65) BreaktimeHeart(x+6,Math.Max(1,y+5-(t-53)/2));
        }

        void BreaktimeSlice(int t,int tx,int ty) {
            Box(tx-3,ty,7,6,Wood); Box(tx-4,ty+1,9,2,Honey);
            Box(tx-2,ty,5,1,Amber); Box(tx-3,ty+1,7,2,Amber);
            Box(tx-2,ty+1,5,4,t<28?Paper:Amber);
            if(t>=28) {
                Dot(tx-1,ty+2,Ink); Dot(tx+1,ty+2,Ink); Dot(tx,ty+3,Honey);
                layer=Layer.Character;
                Dot(tx-2,ty+3,Rose); Dot(tx+2,ty+3,Rose);
                layer=Layer.Action;
            }
        }

        void BreaktimeToast(int t,int x,int y) {
            int body=c+10,slot=d-4,age=t-28;
            int press=Ramp(t,0,11,3)-Ramp(t,26,30,3);
            int tx=body-Ramp(t,37,51,5);
            int ty=slot-3+press-BreaktimeArc(age,23,Math.Min(9,d-8))+Ramp(t,45,51,1);
            Box(body-5,slot-1,11,6,Ink); Box(body-4,slot-1,9,1,Steel);
            if(t<28) BreaktimeSlice(t,tx,ty);
            Box(body-5,slot,11,4,Light); Box(body-4,slot+4,9,1,Steel);
            Box(body-3,slot+1,6,2,Steel); Box(body-3,slot+1,Math.Min(6,t/5),1,Paper);
            Box(body+4,slot,1,4,Ink); Box(body+4,slot+press,3,1,Paper);
            layer=Layer.Character;
            Dot(body+3,slot+2,t>=28?Mint:Peach);
            layer=Layer.Action;
            if(t>=28) BreaktimeSlice(t,tx,ty);
            if(t>=43) BreaktimeGrip(tx-3,ty+4);
            else BreaktimeGrip(body-5,slot+press);
            for(int i=0;i<3;i++) {
                int u=(t+i*6)%18;
                if(t<30 || t>49)
                    Dot(body-2+2*i+Wave(u,18,1),slot-1-u/3,u<9?Paper:Light);
                else Dot(body-4+4*i,slot-1-BreaktimeArc(age-i*2,16,4+i),Paper);
            }
            if(t>51) {
                int butter=tx-4+Ramp(t,51,65,5);
                layer=Layer.Character;
                Box(butter,ty+1,2,1,Paper);
                layer=Layer.Action;
                if(t<67) Line(butter-1,ty+1,butter-4,ty-1,Light);
            }
        }

        void BreaktimeCake(int t,int x,int y) {
            int lip,top;
            BreaktimeLips(x,y,out lip,out top);
            int bx=c+10,icing=d-4;
            Box(bx-6,d+1,13,1,Paper); Box(bx-5,icing,11,5,Honey);
            Box(bx-5,icing+2,11,1,Paper); Box(bx-5,icing,11,1,Paper);
            for(int i=-4;i<=4;i+=2) Dot(bx+i,icing+1,Paper);
            for(int i=0;i<3;i++) {
                int wick=bx-3+3*i,age=t-29-5*i;
                layer=Layer.Character;
                Box(wick,icing-3,1,3,i==0?Rose:i==1?Mint:Lilac);
                Dot(wick,icing-2,Paper); Dot(wick,icing+3,Rose);
                if(age<0) {
                    int flicker=Wave(t+4*i,9,1),blow=Ramp(age,-7,0,2);
                    Dot(wick+blow,icing-4,Amber); Dot(wick+blow+flicker,icing-5,Peach);
                }
                layer=Layer.Action;
                if(age>=0 && age<23) {
                    int trail=wick+age/5+Wave(age,12,1);
                    Dot(trail,icing-4-age/4,age<12?Paper:Slate);
                    Dot(trail-1,icing-4-age/5,Light);
                }
            }
            if(t>=20 && t<42) {
                for(int i=0;i<3;i++) {
                    int age=(t+4*i)%12;
                    Dot(lip+Ramp(age,0,12,bx+4-lip),top+Ramp(age,0,12,icing-4-top)+i-1,Paper);
                }
            }
            if(t>=45) {
                int hy=Math.Max(1,icing-4-Ramp(t,45,69,5));
                BreaktimeHeart(bx+Wave(t,24,2),hy);
                if(t%12<7) Shine(bx+6,hy+Wave(t,12,1),Amber);
            }
        }

        void BreaktimeApple(int t,int x,int y) {
            int bx=x+8,by=d-5+Wave(t,18,1)-Pulse(t,51,59,70,2);
            int peeled=Ramp(t,4,52,7);
            int blade=by-3+Math.Min(6,peeled),dy=t%12;
            layer=Layer.Character;
            for(int i=0;i<7;i++) {
                int r=i==0 || i==6?2:3;
                Box(bx-r,by-3+i,2*r+1,1,i<peeled?Paper:Peach);
                if(i<peeled) Dot(bx+r,by-3+i,Amber);
            }
            Box(bx+1,by-4,2,1,Mint);
            layer=Layer.Action;
            Dot(bx,by-4,Wood); Dot(bx,by-5,Honey); Dot(bx-2,by-1,Paper);
            BreaktimeGrip(bx-4,by+1);
            if(t<55) {
                int edge=bx+2+Wave(dy,12,2);
                Line(edge,blade,edge+4,blade-2,Paper);
                Line(edge+4,blade-2,edge+6,blade-3,Steel);
                int loops=Ramp(t,2,50,13);
                layer=Layer.Character;
                int lastX=bx+3,lastY=blade;
                for(int i=0;i<loops;i++) {
                    int rx=bx+5+Wave(t-2*i,12,2);
                    int ry=Math.Min(d+3,blade+i/2);
                    Line(lastX,lastY,rx,ry,i%3==0?Rose:Peach);
                    lastX=rx; lastY=ry;
                }
                layer=Layer.Action;
            } else {
                BreaktimeHeart(bx+7,by+4-Ramp(t,55,68,5));
                if(t<67) Shine(bx-2,by-3+Wave(t,12,1),Amber);
            }
        }
    }
}
