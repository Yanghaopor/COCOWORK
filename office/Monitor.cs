namespace Coco {
    using System;

    internal sealed partial class Scene {
        void Monitor(int tick,int a) {
            layer=Layer.Monitor;
            int x=m+1,y=d-11,t=ClassicTime(tick);
            int pulse=Wave(tick,Cycle,65)+166;
            switch(a) {
                case 1: // Aquarium
                    Box(x,y,14,8,0x154368); Box(x,y+1,14,1,Blue);
                    Box(x,y+2,14,4,0x22688A);
                    Dot(x+2,y+6-(t/4)%5,Blue); Dot(x+11,y+6-((t/5+3)%5),Mint);
                    Line(x+1,y+7,x+2,y+5,Mint); Dot(x+12,y+6,Sea);
                    for(int i=0;i<3;i++){
                        int at=(tick+i*7)%18;
                        Dot(x+2+i*4+Wave(tick+i*6,24,1),y+7-at*4/9,(135+at*6)*0x010101);
                    }
                    break;
                case 2:
                    for(int i=0;i<3;i++) {
                        int j=y+i*2+1;
                        bool done=t>=10+i*10;
                        Box(x+1,j,2,1,done?Mint:(t>=i*10?Amber:Steel));
                        Box(x+4,j,done?8:Ramp(t,i*10,i*10+10,8),1,done?Sea:Blue);
                    }
                    if(t>=32 && t<46) { Box(x,y,14,8,0x135449); Tick(x+4,y+3); }
                    // Each suite has a separate active row with a travelling highlight.
                    if(t<32){
                        int j=tick%15,row=y+2*Math.Min(2,t/10)+2;
                        Box(x+4,row,Math.Min(8,1+j/2),1,Sea);
                        Dot(x+4+j/2,row,(115+9*j)*0x010101);
                    }else for(int i=0;i<3;i++)Dot(x+11+i,y+4+Wave(tick+i*3,18,2),Paper);
                    break;
                case 3:
                    for(int i=0;i<3;i++) {
                        int start=x+(i==1?5:1);
                        Box(start,y+1+2*i,Ramp(t,1+i*14,9+i*14,7),1,i==1?Peach:Blue);
                    }
                    for(int i=0;i<3;i++){
                        int v=Wave(tick+i*4,18,70);
                        Dot(x+9+2*i,y+6-(v>35?1:0),(v+168)*0x010101);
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
                    int scan=Wave(tick-6,36,6)+7;
                    Box(x+scan,y,1,8,(70+pulse/3)*0x010101);Dot(x+scan,y+tick%8,Paper);
                    break;
                case 5:
                    Box(x+2,y+3,7,4,Light);Box(x+3,y+3,5,3,Wood);
                    Box(x+9,y+3,3,1,Paper);Box(x+11,y+4,1,2,Paper);Box(x+9,y+6,2,1,Paper);
                    Box(x+1,y+7,11,1,Slate);
                    for(int i=0;i<3;i++){
                        int age=(tick+i*5)%12;
                        int u=x+3+2*i+Wave(tick+i*3,18,1);
                        Dot(u,y+2-age/4,(245-age*13)*0x010101);
                    }
                    break;
                case 6:
                    Box(x,y,14,8,0x1C213E); Box(x+6,y+1,4,5,Paper);
                    Box(x+7,y+1,4,3,0x1C213E); Dot(x+3,y+3,Amber);
                    Dot(x+11,y+2,pulse*0x010101);
                    for(int i=0;i<3;i++){
                        int phase=(tick+i*8)%24;
                        int u=phase/2;
                        Dot(x+u,y+1+i*2+u/6,(242-phase*6)*0x010101);
                        if(u>0)Dot(x+u-1,y+1+i*2+u/6,Slate);
                    }
                    break;
                case 7:
                    Box(x+1,y+1,12,2,0x672F45); Box(x+1,y+4,12,2,0x165452);
                    Box(x+2,y+1,4,1,Rose); Box(x+2,y+4,3+(t/4)%8,1,Mint);
                    int editRow=tick/18%2;
                    int pen=tick%18;
                    Box(x+2+pen/2,y+1+editRow*3,1,2,(125+pen*7)*0x010101);
                    Dot(x+12,y+1+editRow*3,pulse*0x010101);
                    break;
                case 8:
                    for(int i=0;i<3;i++){
                        int k=Wave(tick+i*9,Cycle,2);
                        int u=x+11+k/2,v=y+1+i*2;
                        Line(x+3,y+4,u,v,Slate);
                        int age=(tick+i*7)%18;
                        Dot(x+3+age*8/18,y+4+(v-y-4)*age/18,Paper);
                        Box(u,v,2,2,(144+Wave(tick+i*12,36,94))*0x010101);
                    }
                    Box(x+1,y+3,3,3,Amber);Dot(x+2,y+4,Paper);
                    break;
                case 9:
                    for(int i=0;i<6;i++) {
                        int z=(tick+i*5)%(i%2==0?18:12);
                        Dot(x+2*i+1,y+z*8/(i%2==0?18:12),(224-z*8)*0x010101);
                    }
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
                    int coin=x+12-tick%24/3;
                    int height=y+2+Wave(tick,24,1);
                    Box(coin,height,1+(tick/4)%2,2,(147+Wave(tick,18,85))*0x010101);
                    for(int i=0;i<3;i++)Dot(x+i*2,y,tick/24>=i?Paper:Slate);
                    int cloud=tick%36/3;
                    Box(x+11-cloud,y,3,1,(78+tick%36*3)*0x010101);
                    break;
                case 11:
                    Box(x+1,y+7,12,1,Sea);
                    for(int i=0;i<3;i++){
                        int k=x+3+i*4;
                        int tip=y+6-Pulse(tick,i*8,36+i*6,71,4);
                        Line(k,y+6,k,tip,Mint);Line(k,tip,k-1,tip-1,Light);
                        int drop=(tick+i*7)%18;
                        Dot(k+1,y+drop*(tip-y+1)/18,(248-drop*7)*0x010101);
                    }
                    break;
                case 12:
                    for(int i=0;i<12;i++) {
                        int amp=Math.Abs(Wave(tick+2*i,12+i%3*2,3));
                        Box(x+1+i,y+4-amp,1,amp*2+1,i<6?Mint:Blue);
                    }
                    break;
                case 13:
                    for(int i=0;i<12;i++){
                        int r=2+Wave(tick-8,36,1);
                        int px=x+6+Wave(i*6,Cycle,r+2),py=y+4+Wave(i*6+18,Cycle,r);
                        Dot(px,py,(140+Wave(tick+i*6,Cycle,90))*0x010101);
                    }
                    Box(x+5,y+3,3,2,pulse*0x010101);
                    break;
                case 14:
                    Box(x+2,y+4,10,2,Amber);Box(x+3,y+6,8,1,Peach);
                    Box(x+4,y+7,6,1,Light);
                    for(int i=0;i<4;i++){
                        int a0=(tick+i*7)%18;
                        int k=x+3+i*2+Wave(tick+i*5,24,1);
                        Dot(k,y+4-a0/4,(231-8*a0)*0x010101);
                        Dot(x+3+i*2,y+5,(130+Wave(tick+i*6,36,87))*0x010101);
                    }
                    break;
                case 16:
                    for(int i=0;i<3;i++) Box(x+1,y+1+2*i,9-i*2,1,Steel);
                    if(t>30) Tick(x+4,y+4);
                    else Line(x+2,y+6,x+11,y+1,Blue);
                    int route=tick%24;
                    Box(x+1+route/2,y+6-route/5,2,1,(245-route*5)*0x010101);
                    Dot(x+12,y+1,pulse*0x010101);
                    break;
                case 17:
                    Box(x+3,y+1,8,6,Light);
                    Box(x+4,y+2,6,1,Sea);
                    for(int i=0;i<2;i++) Box(x+4,y+4+i,5-i,1,Slate);
                    if(t<31) Box(x+2,y+1+Ramp(t,4,30,5),10,1,Mint);
                    for(int i=0;i<3;i++){
                        int age=(tick+6*i)%18;
                        Dot(x+1+i,y+age*8/18,(245-age*10)*0x010101);
                    }
                    break;
                case 15:
                    for(int j=0;j<2;j++){
                        int age=(tick+9*j)%24;
                        for(int i=0;i<7;i++){
                            int r=age/6;
                            int px=x+3+6*j+Wave(i*10+age/2,Cycle,r);
                            int py=y+3+Wave(i*10+18+age/2,Cycle,r)+age/19;
                            Dot(px,py,(245-age*7)*0x010101);
                        }
                    }
                    break;
                default:
                    Box(x,y,14,1,0x304866); Box(x+1,y,3,1,accent);
                    for(int i=0;i<3;i++) {
                        int length=3+((i*7+seed+t/12)%6);
                        int left=x+(i==1?4:1);
                        if (i==2 && a==0) length=1+Math.Min(9,t%24/2);
                        Box(left,y+2+i*2,length,1,i==1?Mint:Blue);
                        Box(left,y+2+i*2,2,1,i==1?Amber:Lilac);
                        if(i==2) Box(left+length+1,y+5,1,2,(145+Wave(tick,18,100))*0x010101);
                    }
                    break;
            }
        }
    }
}
