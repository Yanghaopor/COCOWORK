namespace Coco {
    using System;

    internal sealed partial class Scene {
        // The miniature displays have their own rhythms and remain in the
        // monochrome monitor layer. No prop relies on the screen being visible.
        void CrittersMonitor(int n,int t,int x,int y) {
            switch(n) {
                case 0: {
                    // Good code turns into random keystrokes when the paws arrive.
                    int count=t<53 ? 4+Ramp(t,0,17,10)+Ramp(t,17,46,33) : 47-Ramp(t,53,70,43);
                    for(int i=0;i<count;i++) {
                        int col=i%12;
                        if((i+3)%7!=0) Dot(x+col+1,y+1+i/12*2,i<14 ? Blue : i%3==0 ? Amber : Paper);
                    }
                    Dot(x+1+count%12,y+1+count/12*2,(173+Wave(t,12,77))*0x010101);
                    break;
                }
                case 1:
                    for(int i=0;i<7;i++) {
                        int height=3+Wave(t+i*5,18,2)+Wave(t+i*3,24,1);
                        Box(x+2*i,y+7-height,1,height,Sea);
                        Dot(x+2*i,y+6-height,(178+Wave(t+4*i,24,72))*0x010101);
                    }
                    break;
                case 2: {
                    int speed=CrittersSpin(t);
                    for(int i=0;i<3;i++) {
                        int phase=speed+i*24;
                        Line(x+5,y+4,x+5+Wave(phase,72,3),y+4+Wave(phase+18,72,3),i==0 ? Paper : Slate);
                    }
                    Dot(x+5,y+4,Amber);
                    for(int i=0;i<3;i++) {
                        int high=2+Pulse(t,4,28+6*i,67,4);
                        Box(x+9+i*2,y+7-high,1,high,(154+Wave(t+4*i,18,84))*0x010101);
                    }
                    break;
                }
                case 3: {
                    for(int i=0;i<6;i++) {
                        int f=(t+72-i*2)%72;
                        Dot(x+1+Wave(f-18,72,5)+5,y+6-Math.Abs(Wave(f,72,5)),(245-35*i)*0x010101);
                    }
                    Box(x,y+7,14,1,Sea);
                    break;
                }
                case 4:
                    Box(x,y+5,14,3,Deep);
                    for(int i=0;i<3;i++) {
                        int u=x+2+i*4,v=y+5-(t/6+i)%2;
                        Box(u-1,v,3,1,Peach); Dot(u,v+1,Amber);
                        Line(u,v-1,u+Wave(t+i*5,24,1),v-2,Mint);
                        Dot(u-1,v-1,Sea); Dot(u+1,v-1,Sea);
                    }
                    CrittersDrift(x,y,t,4,false);
                    break;
                case 5:
                    for(int i=0;i<4;i++) {
                        int u=x+2+i*3,v=y+5+Wave(t+i*7,36,1);
                        Line(u,y+7,u,v,Sea);
                        Shine(u,v,(165+Wave(t+9*i,24,82))*0x010101);
                    }
                    CrittersDrift(x,y,t,3,true);
                    break;
                case 6: case 10: case 11: {
                    int level=n==11 ? 2 : n==10 ? 4 : 3;
                    for(int i=0;i<3;i++) {
                        int row=y+level+i;
                        for(int j=0;j<14;j++) {
                            int ripple=Wave(t+i*4+j*2,24,1);
                            Dot(x+j,row+ripple,(104+Wave(t+j*4+i*6,36,54))*0x010101);
                        }
                    }
                    if(n==6) {
                        for(int i=0;i<3;i++) {
                            int u=x+2+i*4,v=y+2+Wave(t+4*i,18,1);
                            Box(u-1,v,3,1,Paper); Dot(u+1,v-1,Amber);
                        }
                    } else if(n==10) {
                        Box(x+9,y,3,3,Amber); Dot(x+8,y+1,Peach); Dot(x+12,y+1,Peach);
                    } else {
                        Box(x+1,y+3,4,1,Mint); Box(x+6,y+5,3,1,Sea); Box(x+10,y+3,4,1,Mint);
                    }
                    break;
                }
                case 7:
                    Box(x+10,y+1,3,4,Paper); Box(x+9,y+2,2,2,Paper); Box(x+11,y+1,2,3,Display);
                    for(int i=0;i<7;i++) Dot(x+1+i,y+(i*5+2)%8,(139+Wave(t+i*7,36,100))*0x010101);
                    CrittersDrift(x,y,t,2,true);
                    break;
                case 8: {
                    int u=x+6+Wave(t+18,72,4),v=y+1+Wave(t,36,1);
                    for(int i=0;i<6;i++) Dot(x+2*i+1,y+6,(148+Wave(t+2*i,18,91))*0x010101);
                    Box(u-2,v,5,4,Paper); Line(u-2,v,u,v+2,Steel); Line(u,v+2,u+2,v,Steel);
                    break;
                }
                case 9: {
                    bool jumped=t>=23 && t<55;
                    int u=x+6+Wave(t,24,1),v=y+1+Wave(t,36,1);
                    if(!jumped) {
                        Box(u-1,v,3,1,Amber); Dot(u-2,v+1,Amber); Box(u+2,v+1,1,2,Amber);
                        Line(u+1,v+2,u,v+3,Amber);
                    } else Box(u,v,1,4,Paper);
                    Dot(u,v+5,(162+Wave(t,24,89))*0x010101);
                    if(jumped) { Dot(u-3,v+1,Amber); Dot(u+3,v+1,Amber); }
                    break;
                }
                case 12:
                    for(int i=0;i<4;i++) {
                        int u=x+1+i*3;
                        Box(u,y,1,8,i%2==0 ? Sea : Slate);
                        int v=y+2+(3*i)%4;
                        Dot(u,v,Mint); Line(u,v,u+2,v-1+Wave(t+i*3,24,1),Sea);
                    }
                    CrittersDrift(x,y,t,4,false);
                    break;
                case 13:
                    Box(x+6,y+2,1,5,Amber); Box(x+2,y+1,9,2,Mint); Box(x+4,y,5,4,Sea);
                    for(int i=0;i<3;i++) {
                        int f=(t+24*i)%72;
                        Dot(x+3+3*i,y+2+Ramp(f,26,54,5),(179+Wave(f,24,73))*0x010101);
                    }
                    break;
                case 14:
                    for(int i=0;i<11;i++) {
                        int heat=4-Math.Abs(5-i)/2+Wave(t+4*i,18,1);
                        Box(x+i+1,y+7-heat,1,heat,Peach);
                        Box(x+i+1,y+8-heat,1,heat-1,(170+Wave(t+i*3,24,71))*0x010101);
                    }
                    Box(x+1,y+7,11,1,Wood); CrittersDrift(x,y,t,3,true);
                    break;
                case 15:
                    Box(x,y+7,14,1,Blue);
                    Line(x,y+5,x+4,y+2,Slate); Line(x+4,y+2,x+8,y+5,Slate);
                    Line(x+6,y+6,x+11,y+1,Steel); Line(x+11,y+1,x+13,y+3,Steel);
                    CrittersDrift(x,y,t,8,false);
                    break;
            }
        }

        void CrittersDrift(int x,int y,int t,int count,bool up) {
            for(int i=0;i<count;i++) {
                int age=(t+i*13)%72;
                int px=(3*i+age/12)%14,py=age/(i%2==0 ? 3 : 6)%8;
                Dot(x+px,y+(up ? 7-py : py),(153+Wave(age,24,83))*0x010101);
            }
        }
    }
}
