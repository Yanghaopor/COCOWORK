namespace Coco {
    using System;

    internal sealed partial class Scene {
        static readonly string[] CrittersTabby = {
            "A.....A", "AAABAAA", "AABABAA",
            "AXAWAXA", "ARWWWWA", ".WWRWW."
        };

        void CrittersKitten(int t) {
            int u=c+13-Ramp(t,0,21,7)+Ramp(t,42,68,7);
            int paw=t/3%2,step=Wave(t,12,1);
            int v=d+(t>=18 && t<45 ? 1 : 0);
            CrittersFootprint(u+2,d+1,6);
            int bend=Wave(t,36,2);
            Line(u+6,v-2,u+9,v-4,Honey);
            Line(u+9,v-4,u+9+bend,v-7,Amber);
            Dot(u+9+bend,v-7,CrittersMilk);
            Box(u,v-3,8,3,Honey); Box(u+1,v-4,6,3,Amber);
            Box(u+1,v-2,5,2,CrittersMilk);
            Box(u+4,v-4,1,2,Honey); Dot(u+6,v-4,Honey);
            Box(u+6,v-1,2,2-paw,Amber);
            Box(u+3,v-1,2,1+paw,CrittersMilk);
            int top=Math.Max(d-6,v-6+step);
            CrittersPiece(u,top,CrittersTabby,Amber,Honey);
            if(t>=24 && t<30) {
                Box(u-3,top+3,2,1,Ink); Box(u+2,top+3,2,1,Ink);
            }
            Box(u-2,v-1,2,2-paw,CrittersMilk);
            int tip=u+9+bend;
            Dot(tip,v-7+Wave(t+4,18,1),CrittersMilk);
            if(t>=15 && t<46) {
                int z=(t-15)%9;
                int key=u+(z<4 ? -3 : 3);
                Box(key,d+1,2,1,Amber);
                Dot(key-1,d-z/3,CrittersGold); Dot(key+2,d-z/3,Paper);
            }
            CrittersHeart(u+5,d-6,t-40,Rose);
        }

        static readonly string[] CrittersBird = {
            ".AAAA..","AAABAA.","AXAAABB","WWWAABB",".WWWWB."
        };
        void CrittersSparrow(int t,int x,int y) {
            int perch=x+6+Ramp(t,3,16,2)-Ramp(t,51,67,2);
            int u=c+20-Ramp(t,0,18,7)+Ramp(t,49,71,7);
            int flap=Wave(t,8,2);
            bool flying=t<17 || t>51;
            int dip=Pulse(t,20,26,31,2)+Pulse(t,36,42,47,2);
            int v=d-8+Ramp(t,0,18,5)-Ramp(t,51,71,5);
            if(flying) v+=Wave(t,12,1);
            int hand=Math.Min(d,y+10);
            CrittersReach(x,y,perch,hand);
            Box(perch-1,hand,4,1,actor.Coat);
            int spill=t%24;
            if(t<46) Dot(perch+1+spill/10,hand-1+spill/6,Amber);
            if(t<43) Dot(perch,hand-1,CrittersGold);
            if(t<27) Dot(perch+2,hand-1,Amber);
            Line(u+2,v,u+5,v-1+(flying ? flap : Wave(t,18,1)),Blue);
            Line(u+2,v+1,u+5,v,0x5686CD);
            Box(u-1,v+2,1,2,Amber); Box(u+1,v+2,1,2,Amber);
            CrittersPiece(u,v-2+dip/2,CrittersBird,Blue,0x5389C9);
            Box(u-4,v+dip,2,1,Amber); Dot(u-3,v+1+dip,Peach);
            int wing=flying ? flap : 0;
            Line(u,v,u+3,v-1-wing,0x5389C9);
            Line(u,v-1,u+2,v-2-wing,Blue);
            Dot(u+3,v-1-wing,CrittersMilk);
            if((t>=27 && t<31) || (t>=43 && t<47)) Dot(u-4,v+dip-1,CrittersGold);
            if(t>=42 && t<69) {
                int beat=(t-42)%15;
                int note=Math.Max(2,v-3-Ramp(beat,0,15,3));
                int left=u-3-Ramp(beat,0,15,4);
                Box(left,note,2,1,Mint); Box(left+1,note-2,1,3,Mint); Dot(left+2,note-2,Mint);
            }
        }

        static readonly string[] CrittersHamster = {
            ".AAABB.", "AAWAABB", "AXWWAAB", "RWWWWBB", ".WWWWW."
        };
        static int CrittersSpin(int t) {
            return t+Ramp(t,4,67,216);
        }

        void CrittersWheel(int t,int x,int y) {
            int u=c+15,v=d-5,spin=CrittersSpin(t);
            CrittersFootprint(u,d+2,6);
            Line(u-4,d+1,u,v,Steel); Line(u+4,d+1,u,v,Steel);
            Box(u-5,d+1,11,1,0x8EB1CD);
            for(int i=0;i<4;i++) {
                int a=spin+i*18;
                Line(u,v,u+Wave(a,72,5),v+Wave(a+18,72,5),0x396582);
            }
            for(int i=0;i<48;i++) {
                int a=spin+i*3/2;
                Dot(u+Wave(a,72,6),v+Wave(a+18,72,6),i%6==0 ? Paper : 0x69CDBE);
            }
            int stride=Wave(spin,24,1);
            int head=u-1+stride,top=v-1-Math.Abs(stride);
            Box(head-2,top-1,2,2,Honey); Dot(head-2,top-1,CrittersPink);
            Box(head+1,top-1,2,2,Honey); Dot(head+1,top-1,CrittersPink);
            CrittersPiece(head,top,CrittersHamster,0xF5B86D,0xC0764F);
            Dot(head+4,top+3,Paper);
            Box(head-2+stride,top+5,2,1,CrittersPink);
            Box(head+1-stride,top+5,2,1,CrittersPink);
            Dot(head-2,top+3,CrittersPink);
            int hand=x+6,high=y+7+Wave(spin,24,1);
            CrittersReach(x,y,hand,high);
            Line(hand,high-1,hand+1,high-3,Amber); Dot(hand,high-2,Paper);
            if(t>=16 && t<53) {
                for(int i=0;i<3;i++) {
                    int r=(t+3*i)%9;
                    Box(u+3+r/3,v+i*2-2,2,1,0x91D9EE);
                }
            }
        }

        static readonly string[] CrittersShiba = {
            "A.....A","AA...AA","AAAAAAA","AWAABWA","AXAWAXA","WWWXWWW",".WWWWW."
        };
        void CrittersFetch(int t,int x,int y) {
            int hop=Pulse(t,17,25,35,4);
            int u=c+16-Pulse(t,13,25,35,2)-Pulse(t,32,50,66,4);
            int v=d-hop+Pulse(t,9,15,20,1);
            int wag=Wave(t,12,1);
            CrittersFootprint(u+1,d+1,5-hop/2);
            Line(u+3,v-2,u+5,v-5+wag,Honey);
            Box(u+4,v-6+wag,3,2,Amber);
            Dot(u+6,v-4+wag,CrittersMilk); Dot(u+4,v-5+wag,Honey);
            Box(u-1,v-4,6,4,0xDF8650); Box(u,v-4,4,3,Amber);
            Box(u+1,v-2,3,2,CrittersMilk);
            Box(u-2,v-1,2,2,CrittersMilk); Box(u+3,v-1-Math.Abs(wag),2,2,CrittersMilk);
            CrittersPiece(u-1,v-8,CrittersShiba,0xF4A04F,Honey);
            Box(u-3,v-2,5,1,0xD74456); Dot(u-1,v-2,CrittersGold);
            if(t<19 || t>=50) Box(u-1,v-3,1,1+(1+wag)/2,CrittersPink);
            int palm=x+6,hand=Math.Min(d-1,y+8);
            if(t<=11 || t>=45) CrittersReach(x,y,palm,hand);
            int bx=palm+1,by=hand-2;
            if(t>=11 && t<25) {
                bx=c+8+Ramp(t,11,25,4);
                by=d-4-Ramp(t,11,25,3)-Pulse(t,11,18,25,5);
            } else if(t>=25 && t<50) {
                bx=u-2; by=v-3;
            }
            Box(bx-1,by,3,1,Mint); Box(bx,by-1,1,3,Mint);
            Dot(bx+Wave(t,18,1),by,CrittersMilk);
            if(t>=12 && t<25) {
                Dot(bx-2,by+Wave(t,12,1),0x81BFBB);
                Dot(bx-3,by+1+Wave(t,9,1),Mint);
            }
            if(t>=31 && t<42) {
                int dust=Ramp(t,31,42,4);
                Dot(u+3+dust,d-1-Pulse(t,31,38,42,2),Paper);
                Dot(u+2+dust,d-2-Pulse(t,32,37,41,2),Amber);
            }
            CrittersHeart(u+3,d-7,t-48,Rose);
        }

        static readonly string[] CrittersBun = {
            ".WWWWW.", "WWWWWWW", "WXWWWXW", "WRWWWRW", ".WWRWW.", "..WWW.."
        };
        void CrittersRabbit(int t,int x,int y) {
            int u=c+18-Ramp(t,0,17,5)+Ramp(t,50,70,5);
            int hop=Pulse(t,0,8,17,3)+Pulse(t,50,59,70,3);
            int bite=t>=21 && t<45 ? (t-21)%8/4 : 0;
            int top=d-7-hop+bite;
            CrittersFootprint(u+1,d+1,5);
            Box(u-1,d-3-hop,6,3,CrittersMilk); Box(u+4,d-4-hop,2,2,Paper);
            Box(u-2,d-hop,2,1,0xD6C4C2); Box(u+2,d-hop,3,1,0xD6C4C2);
            int tilt=Wave(t,24,1)+Math.Min(hop,1);
            for(int i=-1;i<=1;i+=2) {
                int ear=u+2*i;
                int stretch=4+Wave(t+i*4,18,1);
                int high=Math.Max(0,top-stretch);
                Line(ear,top,ear+i*tilt,high,CrittersMilk);
                Line(ear+1,top,ear+1+i*tilt,high,CrittersMilk);
                Line(ear,top-1,ear+i*tilt,high+1,CrittersPink);
            }
            CrittersPiece(u,top,CrittersBun,Paper,Light);
            if(t>=46 && t<51) { Box(u-3,top+2,2,1,Ink); Box(u+1,top+2,2,1,Ink); }
            int start=x+4,tip=u-1;
            int stem=start+Ramp(t,20,45,5),v=d-3+bite;
            if(t<48) {
                int length=Math.Max(1,Math.Min(6,tip-stem));
                CrittersReach(x,y,stem,v+1);
                Box(stem,v,length,1,0xFF9644);
                Box(stem,v-1,(length+1)/2,1,Peach);
                Dot(stem-1,v-1,Mint); Dot(stem-2,v,Sea); Dot(stem-1,v+1,Mint);
                if(t>=21) Dot(tip-1,v+(t-21)%8/2,Amber);
            }
            // A leaf breaks loose on the last bite and drifts back to the desk.
            if(t>=37) {
                int leaf=c+9+Wave(t-37,36,3),high=d-5-Pulse(t,37,48,57,3)+Ramp(t,50,69,5);
                Dot(leaf,high,Sea); Dot(leaf+1,high+Wave(t,12,1),Mint);
            }
            CrittersHeart(u-5,d-7,t-44,Rose);
        }

        void CrittersButterfly(int t,int x,int y) {
            int flower=c+18;
            Line(flower,d,flower-1,d-5,Sea);
            Line(flower,d-1,flower+2,d-3,Mint); Line(flower,d-2,flower-3,d-3,Mint);
            Shine(flower-1,d-5,CrittersPink); Dot(flower-1,d-5,CrittersGold);
            int u=flower-1-Ramp(t,1,28,11)+Ramp(t,42,68,11);
            int v=d-7-Pulse(t,0,17,28,4)-Pulse(t,42,54,69,4);
            if(t>=28 && t<43) { u=x+6; v=y+4; }
            else v+=Wave(t,12,1);
            int spread=t>=29 && t<=40 ? 1+Math.Abs(Wave(t,12,1)) : 2+Wave(t,8,1);
            for(int side=-1;side<=1;side+=2) {
                int wing=u+side*spread;
                Line(u,v,wing,v-2,0xDE7463); Line(u,v-1,wing,v-3,CrittersGold);
                Box(wing-(side>0 ? 1 : 0),v-3,2,2,0xFB985E);
                Line(u,v,wing,v+1,CrittersPink);
                Dot(wing,v-2,CrittersGold); Dot(wing,v+1,Rose);
            }
            Box(u,v-2,1,3,Ink); Dot(u,v-1,Paper);
            if(t>=42 && t<54) {
                int puff=Ramp(t,42,54,4);
                Dot(x+7+puff,y+4-puff,Paper); Line(x+7+puff,y+5,x+8+puff,y+5,Blue);
                Dot(x+7+puff,y+6+puff/2,Paper);
            }
            for(int i=0;i<3;i++) {
                int phase=(t+24*i)%72;
                Dot(flower-4+Wave(phase,72,4),d-2-phase/9,(i==1 ? CrittersPink : Amber));
            }
        }

        static readonly string[] CrittersDuck = {
            "AAA..", "AXAA.", "AAAAA", "AAYBA", ".BBB."
        };
        void CrittersDucklings(int t,int x,int y) {
            // At the lip of the desk, even the lead duck stays below a small avatar's eyes.
            int leader=-5+(t*(w+24))/71;
            int food=x+Math.Max(-6,Math.Min(6,leader-x));
            if(t>=8 && t<49) {
                int high=y+9+Wave(t,12,1);
                if(food>=x+3) CrittersReach(x,y,food,high);
                for(int i=0;i<3;i++) {
                    int age=(t+4*i)%12;
                    Dot(food+i-1,high+age*(d+2-high)/11,Amber);
                }
            }
            for(int i=0;i<3;i++) {
                int u=leader-7*i,beat=t-3*i;
                int v=d+3+Math.Abs(Wave(beat,12,1));
                int leg=Wave(beat,6,1);
                CrittersFootprint(u,d+5,2);
                Box(u-1+leg,v,2,1,Peach);
                CrittersPiece(u,v-5,CrittersDuck,i==0 ? CrittersMilk : CrittersGold,Amber,true);
                Box(u+2,v-4,2,1,Peach);
                Line(u-2,v-2,u,v-2+leg,Amber);
                if(i==0) Box(u,v-3,2,1,0xD46070);
            }
        }

        void CrittersFireflies(int t,int x,int y) {
            int u=c+14,v=d-4;
            CrittersFootprint(u,d+1,4);
            Box(u-3,v,7,5,0x254955); Box(u-2,v-1,5,7,0x41677A);
            Box(u-2,v,5,5,0x203249);
            Box(u-3,v+1,1,3,Blue); Box(u+3,v+1,1,3,0x659BB0);
            Box(u-2,v-1,5,1,Light); Dot(u+2,v,Paper);
            int lid=u-Ramp(t,7,18,5)+Ramp(t,52,63,5);
            int height=v-2-Ramp(t,7,16,3)+Ramp(t,53,63,3);
            Box(lid-2,height,5,1,Honey); Box(lid-1,height-1,3,1,Amber);
            if(t>=5 && t<=66) CrittersReach(x,y,lid-2,height);
            for(int i=0;i<5;i++) {
                int rise=10+2*i,fall=54-2*i;
                int radius=Ramp(t,rise,rise+11,3+i)-Ramp(t,fall,fall+10,3+i);
                int drift=Ramp(t,rise,33+i,17)-Ramp(t,37+i,fall+9,17);
                int lift=Ramp(t,rise,rise+11,9+i%3)-Ramp(t,fall,fall+9,9+i%3);
                int px=u-2+i-drift+Wave(t+i*13,36,radius);
                int py=Math.Max(1,v+1+i%3-lift+Wave(t+i*7,24,radius/2));
                if(Math.Abs(px-x)<5) py=Math.Max(1,Math.Min(py,y+1));
                int glow=Wave(t+i*7,18,31);
                int color=0xCFDA5D+glow*0x010101;
                if(radius>1 && glow>18) Shine(px,py,color);
                else {
                    if(radius>0) Dot(px+1,py,0xA1AF5E);
                    Dot(px,py,color);
                }
            }
        }
    }
}
