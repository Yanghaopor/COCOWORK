namespace Coco {
    using System;

    internal sealed partial class Scene {
        static readonly string[] CrittersShell = {
            "..AAA..",".AAAAAB","AAWWWAB","AAWWAAB","AAWBAAB",".BAAAB.","..BBB.."
        };
        void CrittersSnail(int t,int x,int y) {
            int u=c+19-Ramp(t,0,28,7)+Ramp(t,43,71,7);
            int dir=t>40 && t<68 ? 1 : -1;
            int bob=Wave(t,18,1);
            int v=d-6+Math.Max(0,bob);
            int neck=u+dir*(4+bob);
            CrittersFootprint(u,d+2,5);
            // The little silver wake lingers after each push and dries away.
            int wake=Math.Min(w-c-1,23);
            for(int i=6;i<=wake;i++) {
                int age=dir<0 ? t-(23-i)*3 : t-38-(i-6)*2;
                if(age<0 || age>=29) continue;
                int blue=121+Wave(age,18,36);
                Dot(c+i,d+2,(blue/2<<16)+(blue<<8)+blue+24);
                if(age==4 || age==15) Dot(c+i,d+1,Paper);
            }
            Line(u-5*dir,d+1,neck,d+1,Sea);
            Line(u-3*dir,d,neck,d,Mint);
            Box(neck-1,d-2,3,3,Mint);
            for(int side=-1;side<=1;side+=2) {
                int tip=neck+side;
                Line(neck,d-1,tip,d-4+side*bob,Mint);
                Dot(tip,d-4+side*bob,Ink); Dot(tip,d-5+side*bob,Paper);
                Dot(tip+side,d-4+side*bob,Mint);
            }
            Dot(neck,d-2,CrittersPink);
            CrittersPiece(u,v,CrittersShell,0xF8A0AC,0xCE6376,dir>0);
            Box(u,v+2,2,1,0xB75676); Dot(u+1,v+3,0xB75676);
            Dot(u-2,v+1,CrittersMilk);
            int letter=u,high=v-3;
            if(t>=25 && t<60) {
                letter=u-Ramp(t,25,38,u-x-5);
                high+=Ramp(t,25,38,y+8-high);
                CrittersReach(x,y,letter-1,high+2);
            }
            if(t<60 || t>=67) {
                Box(letter-2,high,5,3,Paper);
                Line(letter-2,high,letter,high+2,Honey); Line(letter+2,high,letter,high+2,Honey);
                Dot(letter,high+1,Rose);
                if(t>=38 && t<53) {
                    Line(letter-2,high,letter,high-2,CrittersMilk);
                    Line(letter+2,high,letter,high-2,CrittersMilk);
                }
            }
            CrittersHeart(letter,high-1,t-39,Rose);
        }

        static readonly string[] CrittersTux = {
            "A.....A","AA...AA","AABABAA","AAAABAA","AYAWAYA","AAWWWAA",".WWRWW."
        };
        void CrittersPeek(int t,int x,int y) {
            int u=c+15,v=d-3;
            int shake=t>6 && t<24 ? Wave(t,6,1) : 0;
            int lift=Ramp(t,20,29,7)-Ramp(t,49,60,7);
            int flap=Ramp(t,12,23,4)-Ramp(t,54,64,4);
            CrittersFootprint(u,d+2,6);
            u+=shake;
            Box(u-5,v-1,11,5,0x774838);
            // A tail gives away the hiding place before the lid opens.
            int bend=Wave(t,18,2);
            int endV=v-4+Wave(t+4,24,1)+lift/2;
            int endU=u+6+Wave(t,36,2);
            Line(u+4,v-1,endU,endV,0x6C6A92);
            Line(endU,endV,endU+bend,endV-2,0x8982A6);
            Dot(endU+bend,endV-2,CrittersMilk);
            for(int side=-1;side<=1;side+=2) {
                int start=u+5*side,end=u+side*(flap*2);
                Line(start,v-1,end,v-1-flap/2,0xE29662);
                Line(start,v-2,end,v-2-flap/2,0xF5C071);
            }
            int top=v-lift;
            if(lift>0) {
                if(lift>4) Box(u-2,top+5,5,lift-4,0x5B5E80);
                CrittersPiece(u,top,CrittersTux,0x68658D,0x938DAB);
                if(t>=41 && t<46) {
                    Box(u-3,top+4,2,1,Ink); Box(u+1,top+4,2,1,Ink);
                }
            }
            Box(u-5,v,11,5,0xD78D58);
            Box(u-5,v,11,1,0xF8BE78); Box(u+4,v+1,2,4,0xB66949);
            Box(u,v,2,5,0xECAE6C);
            Box(u-4,v+2,3,2,Paper); Dot(u-3,v+2,Honey);
            if(t>=25 && t<56) {
                int paw=Pulse(t,34,43,53,4);
                Line(u-3,v,u-3-paw/2,v-paw,0x5E6081);
                Box(u-4-paw/2,v-paw,3,2,CrittersMilk);
                Box(u+2,v,2,2,CrittersMilk);
                if(paw>=2) {
                    CrittersReach(x,y,u-5-paw/2,v-paw+1);
                    if(paw==4) Shine(u-7,v-5,CrittersGold);
                }
            }
            if(t>=5 && t<22) {
                int tap=Pulse((t-5)%8,0,4,8,2);
                CrittersReach(x,y,u-5,v-4+tap);
            }
            CrittersHeart(u+5,v-5,t-45,CrittersPink);
        }

        static readonly string[] CrittersCetacean = {
            "..AAAA...",".AAAAAAA.","AAAAAAAAB","AXAAAAABB","ARWWWBB..",".WWWWW..."
        };
        void CrittersWhale(int t,int x,int y) {
            int tank=c+14;
            CrittersFootprint(tank,d+2,7);
            Box(tank-6,d-1,13,3,0x5486BF); Box(tank-7,d-2,15,2,Blue);
            int u=tank+Wave(t,72,2),v=d-5-Pulse(t,8,25,51,2)+Wave(t,24,1);
            int fin=Wave(t,12,1);
            Line(u+2,v+3,u+5,v+1+fin,0x609CD9);
            Line(u+5,v+1+fin,u+4,v-1+fin,Blue);
            Line(u+5,v+1+fin,u+7,v+fin,Blue);
            CrittersPiece(u,v,CrittersCetacean,Blue,0x5092D5);
            Line(u,v+3,u+2,v+4+fin,0x4178B1);
            for(int i=0;i<3;i++) {
                int k=t-20-3*i;
                if(k>=0 && k<=18) {
                    int px=u-1+Ramp(k,0,18,x+3-u),py=v-Pulse(k,0,8,18,5+i)+Ramp(k,8,18,y+2-v);
                    Dot(px,Math.Max(0,py),Paper);
                    Dot(px+1,Math.Max(0,py+1),Blue);
                    Dot(u-1+Ramp(k,0,18,5),Math.Max(0,v-Pulse(k,0,8,18,5)+Ramp(k,9,18,3)),Blue);
                }
            }
            if(t>=19 && t<37) {
                int spray=Pulse(t,19,26,37,4);
                Box(u-1,v-spray,1,spray,Blue); Dot(u-1,v-spray,CrittersMilk);
                if(spray>2) {
                    int flick=Wave(t,9,1);
                    Line(u-1,v-spray,u-3,v-spray-1+flick,Blue);
                    Line(u-1,v-spray,u+1,v-spray-1-flick,Blue);
                }
            }
            if(t>=36 && t<55) {
                int run=Ramp(t,36,55,8);
                Dot(x+4,y+2+run,Blue); Dot(x+5,y+run,Paper);
            }
            for(int i=0;i<4;i++) {
                int dx=tank-6+3*i;
                Box(dx,d-1+Wave(t+5*i,18,1),3,1,i%2==0 ? Mint : Paper);
            }
        }

        void CrittersFrog(int t,int x,int y) {
            int first=c+17,second=c+8;
            for(int i=0;i<4;i++) {
                int age=(t+18*i)%72;
                int left=c+6+age/5;
                Box(left,d+3,2,1,0x2A5C80);
                Dot(left+1,d+3,0x5182A4+Wave(age,24,33)*0x010101);
            }
            for(int i=0;i<2;i++) {
                int pad=i==0 ? first : second;
                int dip=i==0 ? Pulse(t,56,59,64,1) : Pulse(t,20,24,29,1);
                Box(pad-4,d+1+dip,9,1,Sea); Box(pad-3,d+dip,7,1,0x73D985);
                Dot(pad,d+dip,0x508C6B);
                Line(pad-3,d+2,pad+3,d+2,0x426084);
            }
            int lift=Pulse(t,9,15,23,6)+Pulse(t,44,51,59,6);
            int u=first-Ramp(t,9,23,9)+Ramp(t,44,59,9);
            int v=d-4-lift+Pulse(t,0,8,12,1)+Pulse(t,18,24,29,1)+Pulse(t,38,44,48,1);
            int feet=lift>2 ? 2 : 0;
            for(int side=-1;side<=1;side+=2) {
                int leg=u+3*side;
                Line(leg,v+2,leg+side,v+4+feet,0x52B06B);
                Box(leg+side-1,v+4+feet,3,1,0x90DF72);
                Box(u+2*side-1,v-1,3,3,0x76D064);
                Dot(u+2*side,v-1,CrittersMilk); Dot(u+2*side,v,Ink);
            }
            Box(u-3,v+1,7,3,0x87DC70); Box(u-2,v+3,5,1,CrittersMilk);
            Box(u-1,v+2,3,1,0x3D7046);
            Dot(u-3,v+2,CrittersPink); Dot(u+3,v+2,CrittersPink);
            int fly=x+5+Wave(t,24,1),ty=y+4+Wave(t,18,1);
            if(t<35 || t>61) {
                Dot(fly,ty,Ink); Dot(fly+1,ty-1,Paper); Dot(fly-1,ty-1,Paper);
            }
            if(t>=29 && t<=39) {
                int distance=Pulse(t,29,34,39,6);
                Line(u,v+2,u+(fly-u)*distance/6,v+2+(ty-v-2)*distance/6,CrittersPink);
            }
            if(t>=35 && t<43) Box(u-1,v+3,3,1,CrittersGold);
        }

        static readonly string[] CrittersPandaHead = {
            "AA.WWW.AA","AAWWWWWAA",".WWWWWWW.","WWAAWAAWW","WWAXWXAWW",".WWWRWWW.","..WWWWW.."
        };
        void CrittersPanda(int t,int x,int y) {
            int u=c+16+Wave(t,36,1);
            int v=d-8-Ramp(t,17,32,2)+Ramp(t,44,55,2);
            int stem=c+9+Ramp(t,1,18,4)-Ramp(t,47,66,4);
            int bend=Wave(t,24,1);
            CrittersFootprint(c+15,d+1,5);
            Box(u-3,v+5,7,4,Ink); Box(u-2,v+6,5,3,Paper);
            Box(u-3,v+8,2,2,0x424557); Box(u+1,v+8,2,2,0x424557);
            CrittersPiece(u,v,CrittersPandaHead,0x33394E,Ink);
            Line(stem-2,d,stem+bend,d-10,0x77CF74);
            Line(stem-1,d,stem+bend+1,d-10,0xAEE580);
            for(int i=0;i<3;i++) {
                int node=stem-2+(2+bend)*(i+1)/3;
                Box(node,d-3-3*i,2,1,Sea);
            }
            if(t<33 || t>52) Line(stem+bend,d-9,stem+bend+3,d-11,Mint);
            Line(stem+bend,d-8,stem+bend-3,d-10,0x77CE68);
            Dot(stem+bend-2,d-10,0xACE980);
            if(t<26 || t>=49) CrittersReach(x,y,stem-2,d-2);
            Line(u-3,v+6,stem-1,v+6,Ink); Box(stem-2,v+5,3,2,0x3A3B51);
            Line(u+2,v+7,stem,v+7,0x3A3B51);
            if(t>=30 && t<=48) {
                int bite=(t-30)%6;
                Line(u,v+5,u-2,v+4+bite/3,Mint);
                Dot(u-2,v+6+bite,0x76C868);
            }
            for(int i=0;i<2;i++) {
                int age=(t+36*i)%72;
                int leaf=stem-1+Wave(age,36,2)-age/24;
                int high=d-10+age/6;
                Dot(leaf,high,0x8DC970);
                Dot(leaf+1,high+Wave(age,18,1),0x5B9D53);
            }
            CrittersHeart(u+3,d-6,t-47,CrittersPink);
        }

        static readonly string[] CrittersQuills = {
            "...A.A.A...", "..ABAAABA.A", "..AABABABB.", ".WWWAAAAABA", "WWXWWBABAB.", "RWWWWWAABA.", "..WWWWWWW.."
        };
        void CrittersHedgehog(int t,int x,int y) {
            int u=c+17-Ramp(t,0,24,3)-Ramp(t,35,49,4)+Ramp(t,53,71,7);
            int bob=Wave(t,12,1),v=d-6+Pulse(t,25,28,34,1);
            CrittersFootprint(u,d+2,5);
            CrittersPiece(u,v,CrittersQuills,0xC77F56,0x794855);
            Box(u-3+bob,v+7,2,1,Honey); Box(u+2-bob,v+7,2,1,Honey);
            Dot(u-3,v+5,CrittersPink);
            for(int i=0;i<3;i++) Dot(u-1+2*i,v+1-Math.Abs(Wave(t+4*i,12,1)),Amber);
            int px=x+6,py=y+7;
            if(t<13) CrittersReach(x,y,px,py+2);
            if(t>=12 && t<26) {
                px=c+6+Ramp(t,12,26,9);
                py=d-5-Ramp(t,12,26,3)-Pulse(t,12,19,26,5);
            } else if(t>=26) {
                px=u+1; py=v-1-Pulse(t,28,32,36,2);
            }
            if(t>=59) {
                px+=Ramp(t,59,71,x+6-px);
                py+=Ramp(t,59,71,y+7-py)-Pulse(t,59,65,71,3);
            }
            Box(px-1,py-1,3,3,Rose); Box(px-2,py,5,1,0xF45E57);
            Dot(px,py-2,Wood); Dot(px+1,py-2,Mint); Dot(px-1,py-1,CrittersMilk);
            if(t>=28 && t<36) { Dot(u-3,v-2-bob,CrittersGold); Dot(u+4,v-2+bob,CrittersGold); }
            CrittersHeart(u-4,d-6,t-39,Rose);
        }

        void CrittersHatch(int t,int x,int y) {
            int fire=c+8,egg=c+16;
            CrittersFootprint(egg,d+1,5);
            Line(fire-3,d,fire+2,d-1,Honey); Line(fire-2,d-1,fire+3,d,Wood);
            for(int i=-2;i<=2;i++) {
                int heat=5-Math.Abs(i)+Wave(t+i*3,12,1);
                Box(fire+i,d-heat,1,heat-1,0xEF6747);
                Box(fire+i,d-heat+2,1,Math.Max(0,heat-3),CrittersGold);
            }
            for(int i=0;i<3;i++) {
                int age=(t+i*6)%18;
                Dot(fire+Wave(age,18,2),d-4-age/3,i==1 ? Peach : Amber);
            }
            if(t>=2 && t<26) {
                int tip=x+5+Wave(t,12,1);
                CrittersReach(x,y,tip,y+8);
                Line(tip,y+8,fire-1,d-2,Honey);
            }
            int u=egg+(t>14 && t<32 ? Wave(t,6,1) : 0);
            int rise=Ramp(t,27,36,5)-Ramp(t,53,64,5);
            int cap=d-7-rise;
            if(rise>0) {
                int wing=Wave(t,6,1);
                int face=d-3-rise;
                Box(u-2,face,5,5,CrittersGold); Box(u-3,face+1,7,3,CrittersGold);
                Dot(u-2,face+1,Ink); Dot(u+2,face+1,Ink); Box(u-1,face+2,3,1,Peach);
                Line(u-2,face+3,u-5,face+2+wing,Amber);
                Line(u+2,face+3,u+5,face+2+wing,Amber);
                Dot(u-2,face+2,CrittersPink); Dot(u+2,face+2,CrittersPink);
            }
            Box(u-2,cap+1,5,2,Paper); Box(u-1,cap,3,1,Paper);
            Box(u-3,cap+2,7,1,Paper);
            for(int i=-3;i<=3;i+=2) Dot(u+i,cap+3,CrittersMilk);
            Dot(u-1,cap+1,0xC8A9A4); Dot(u+1,cap+2,0xDDB599);
            Box(u-3,d-3,7,3,Paper); Box(u-2,d,5,1,CrittersMilk);
            for(int i=-2;i<=2;i+=2) Dot(u+i,d-4,CrittersMilk);
            Dot(u+2,d-2,Honey); Dot(u-2,d-1,0xC99E92);
            if(t>=18 && t<27) Line(u-2,d-4,u-2+Ramp(t,18,27,4),d-5,0x9E715B);
            CrittersHeart(u+5,d-6,t-39,Rose);
        }

        static readonly string[] CrittersPenguin = {
            ".AAAAA.","AAWWWAA","AWXWWXA","AWWWWWA","AAWWWAA",".AWWWA."
        };
        void CrittersSkate(int t,int x,int y) {
            int exit=c+17;
            int u=exit-Ramp(t,0,32,24)+Ramp(t,34,69,24);
            int jump=Pulse(t,24,31,38,Math.Min(c-8,3));
            int v=d-2-jump;
            bool right=t>=31 && t<68;
            int dir=right ? 1 : -1;
            Box(c-8,d+4,31,1,0x5286A7); Box(c-7,d+3,29,1,0xABDBEB);
            for(int i=0;i<3;i++) Dot(c-7+(i*10+t/2)%29,d+3,Paper);
            int scarf=Wave(t,12,1);
            Line(u,v+3,u-5*dir,v+2+scarf,Rose);
            Dot(u-6*dir,v+2+scarf,CrittersPink);
            CrittersPiece(u,v,CrittersPenguin,0x273A56,Ink,right);
            Box(u-3,v+3,7,1,0xE9576F);
            Box(u+(right ? 2 : -3),v+2,2,1,Amber);
            Line(u-2*dir,v+3,u-4*dir,v+4+scarf,0x43597C);
            int leg=Wave(t,12,1);
            Box(u-2,v+5,2,1,Amber); Box(u+1,v+5-Math.Abs(leg),2,1,Amber);
            if(jump==0) {
                for(int i=0;i<3;i++) Dot(u-dir*(3+i),d+2-(t+2*i)%6/2,Blue);
            } else { Dot(u+4,v-1,CrittersGold); Dot(u-4,v,Paper); }
            if(t>=42 && t<61) {
                int food=x+5+Ramp(t,46,57,u+2-x-5);
                int high=y+9-Pulse(t,46,52,58,3)+Ramp(t,49,59,v+2-y-9);
                if(t<49) CrittersReach(x,y,x+5,y+9);
                Box(food-1,high,3,2,Blue); Dot(food+1,high,Ink);
                Dot(food-2,high-1,Mint); Dot(food-2,high+1,Mint);
            }
        }
    }
}
