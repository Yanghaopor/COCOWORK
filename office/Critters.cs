namespace Coco {
    using System;

    internal sealed partial class Scene {
        static string[] CrittersNames() {
            return new string[] {
                L.Pick("猫踩键盘","Keyboard kitten"), L.Pick("掌心喂雀","Hand-fed sparrow"),
                L.Pick("仓鼠飞轮","Hamster wheel"), L.Pick("柴犬接球","Shiba fetch"),
                L.Pick("小兔啃萝卜","Bunny bites"), L.Pick("蝴蝶吻鼻尖","Butterfly kiss"),
                L.Pick("小鸭列队","Duck parade"), L.Pick("放飞萤火虫","Firefly wishes"),
                L.Pick("蜗牛送信","Snail mail"), L.Pick("纸箱躲猫猫","Peekaboo cat"),
                L.Pick("小鲸喷泉","Whale fountain"), L.Pick("青蛙跳荷叶","Lily pad leap"),
                L.Pick("熊猫抱竹","Bamboo hug"), L.Pick("刺猬背苹果","Hedgehog harvest"),
                L.Pick("篝火孵蛋","Campfire hatch"), L.Pick("企鹅滑冰","Penguin on ice")
            };
        }

        // Each reaction is timed to a contact made in the corresponding foreground track.
        void CrittersPose(int n,int t,ref MotionPose p) {
            p.Gaze=1;
            switch(n) {
                case 0:
                    p.Act=t<17 || t>=60 ? 0 : t<37 ? 8 : 3;
                    p.Lean=Pulse(t,0,13,20,1)-Pulse(t,14,24,44,2)+Pulse(t,40,49,65,2);
                    p.Rise=-Pulse(t,16,22,32,2)+Pulse(t,34,40,48,2);
                    p.Blink|=t>=21 && t<24;
                    break;
                case 1:
                    p.Act=t<16 || t>54 ? 13 : 3;
                    p.Lean=Ramp(t,1,15,2)-Ramp(t,51,66,2);
                    p.Rise=Pulse(t,18,26,34,2)+Pulse(t,34,42,50,2)-Pulse(t,51,58,68,2);
                    p.Blink|=t>=43 && t<46;
                    break;
                case 2:
                    p.Act=t<15 || t>55 ? 8 : 10;
                    p.Lean=Pulse(t,0,16,30,2)+Wave(t,18,1);
                    p.Rise=t>=15 && t<56 ? Wave(t,9,1) : Pulse(t,54,60,68,2);
                    break;
                case 3:
                    p.Act=t<19 ? 16 : t<42 ? 15 : 10;
                    p.Lean=-Pulse(t,0,7,14,2)+Pulse(t,8,17,33,2)+Pulse(t,42,53,70,2);
                    p.Rise=Pulse(t,0,7,12,1)-Pulse(t,9,16,26,2)+Pulse(t,43,52,68,2);
                    p.Blink|=t>=29 && t<32;
                    break;
                case 4:
                    p.Act=t<48 ? 11 : 15;
                    p.Lean=Ramp(t,3,17,2)-Ramp(t,43,54,2);
                    p.Rise=Pulse(t,4,20,49,1)+(t>=22 && t<46 ? Pulse((t-22)%8,0,4,8,1) : 0);
                    p.Blink|=t>=47 && t<51;
                    break;
                case 5:
                    p.Act=t>=41 && t<53 ? 13 : 8;
                    p.Lean=Pulse(t,4,18,31,2)-Pulse(t,37,44,54,2);
                    p.Rise=-Pulse(t,10,22,37,1)+Pulse(t,39,45,54,2)-Pulse(t,46,51,62,2);
                    p.Blink|=(t>=31 && t<36) || (t>=42 && t<47);
                    break;
                case 6:
                    p.Gaze=t<23 ? -1 : t<30 ? 0 : 1;
                    p.Act=t<15 || t>54 ? 3 : 10;
                    p.Lean=-Pulse(t,0,13,27,2)+Pulse(t,23,45,70,2);
                    p.Rise=Pulse(t%18,0,7,16,1)+Pulse(t,26,34,46,1);
                    break;
                case 7:
                    p.Gaze=t>=29 && t<48 ? -1 : 1;
                    p.Act=t<18 || t>54 ? 11 : 8;
                    p.Lean=Pulse(t,0,11,22,2)-Pulse(t,25,38,50,2)+Pulse(t,49,60,71,2);
                    p.Rise=Pulse(t,3,11,18,2)-Pulse(t,15,35,52,2)+Pulse(t,54,60,69,1);
                    p.Blink|=t>=34 && t<37;
                    break;
                case 8:
                    p.Act=t>=32 && t<=55 ? 7 : 3;
                    p.Lean=Pulse(t,1,25,40,2)+Pulse(t,47,58,71,1);
                    p.Rise=Pulse(t,16,28,39,2)-Pulse(t,41,49,58,1);
                    p.Blink|=t>=49 && t<=52;
                    break;
                case 9:
                    p.Act=t<22 ? 4 : t<39 ? 8 : 15;
                    p.Lean=Pulse(t,0,17,24,2)-Pulse(t,21,28,37,2)+Pulse(t,35,44,57,2);
                    p.Rise=Pulse(t,2,17,24,2)-Pulse(t,21,27,36,2)-Pulse(t,39,45,52,1);
                    p.Blink|=t>=26 && t<30;
                    break;
                case 10:
                    p.Act=t<30 ? 1 : t<50 ? 13 : 3;
                    p.Lean=Pulse(t,2,20,33,2)-Pulse(t,29,38,55,2)+Pulse(t,55,63,71,1);
                    p.Rise=Pulse(t,1,18,26,2)-Pulse(t,26,32,39,2)+Pulse(t,34,41,54,2);
                    p.Blink|=t>=33 && t<44;
                    break;
                case 11:
                    p.Act=t<29 || t>=47 ? 10 : 8;
                    p.Lean=Pulse(t,0,9,19,2)-Pulse(t,13,20,30,2)+Pulse(t,34,44,59,2);
                    p.Rise=-Pulse(t,9,16,24,2)+Pulse(t,21,26,31,1)-Pulse(t,44,52,60,2);
                    p.Blink|=t>=32 && t<36;
                    break;
                case 12:
                    p.Act=t<22 || t>50 ? 11 : 3;
                    p.Lean=Ramp(t,2,17,2)-Ramp(t,46,62,2);
                    p.Rise=Pulse(t,1,12,22,1)-Pulse(t,20,31,41,2)+Pulse(t,45,51,63,2);
                    p.Blink|=t>=53 && t<57;
                    break;
                case 13:
                    p.Act=t<18 ? 16 : t<41 ? 8 : 3;
                    p.Lean=-Pulse(t,1,8,14,1)+Pulse(t,8,18,28,2)+Pulse(t,36,48,66,2);
                    p.Rise=-Pulse(t,9,18,26,2)+Pulse(t,23,28,34,2)+Pulse(t,41,50,59,1);
                    p.Blink|=t>=26 && t<29;
                    break;
                case 14:
                    p.Act=t<28 ? 11 : t<43 ? 8 : 15;
                    p.Lean=Pulse(t,0,21,30,2)-Pulse(t,27,33,43,2)+Pulse(t,44,55,69,2);
                    p.Rise=Pulse(t,4,18,28,2)-Pulse(t,27,33,42,2)+Pulse(t,43,54,68,1);
                    p.Blink|=t>=33 && t<36;
                    break;
                case 15:
                    p.Gaze=t>=26 && t<43 ? -1 : 1;
                    p.Act=t<26 || t>=44 ? 10 : 15;
                    p.Lean=Pulse(t,0,10,21,2)-Pulse(t,21,33,47,2)+Pulse(t,44,52,67,2);
                    p.Rise=Pulse(t,8,16,26,2)-Pulse(t,24,32,39,2)+Pulse(t,43,52,61,2);
                    p.Blink|=t>=34 && t<=36;
                    break;
            }
        }

        void CrittersProps(int n,int t,int x,int y) {
            Layer saved=layer;
            layer=Layer.Character;
            switch(n) {
                case 0: CrittersKitten(t); break;
                case 1: CrittersSparrow(t,x,y); break;
                case 2: CrittersWheel(t,x,y); break;
                case 3: CrittersFetch(t,x,y); break;
                case 4: CrittersRabbit(t,x,y); break;
                case 5: CrittersButterfly(t,x,y); break;
                case 6: CrittersDucklings(t,x,y); break;
                case 7: CrittersFireflies(t,x,y); break;
                case 8: CrittersSnail(t,x,y); break;
                case 9: CrittersPeek(t,x,y); break;
                case 10: CrittersWhale(t,x,y); break;
                case 11: CrittersFrog(t,x,y); break;
                case 12: CrittersPanda(t,x,y); break;
                case 13: CrittersHedgehog(t,x,y); break;
                case 14: CrittersHatch(t,x,y); break;
                case 15: CrittersSkate(t,x,y); break;
            }
            layer=saved;
        }

        // Pieces are drawn around their centre pixel. Paws, ears, wings and tails
        // are separate so that their hinges stay on the moving body.
        const int CrittersMilk=0xFFF5DE, CrittersPink=0xFF97A2, CrittersGold=0xFFD45F;
        void CrittersPiece(int x,int y,string[] art,int fur,int shadow,bool flip=false) {
            for(int row=0;row<art.Length;row++) {
                string strip=art[row];
                int mid=strip.Length/2;
                for(int i=0;i<strip.Length;i++) {
                    int color;
                    switch(strip[i]) {
                        case 'A': color=fur; break;
                        case 'B': color=shadow; break;
                        case 'W': color=CrittersMilk; break;
                        case 'X': color=Ink; break;
                        case 'R': color=CrittersPink; break;
                        case 'Y': color=CrittersGold; break;
                        case 'O': color=Peach; break;
                        default: continue;
                    }
                    Dot(x+(flip ? mid-i : i-mid),y+row,color);
                }
            }
        }

        void CrittersFootprint(int x,int y,int radius) {
            Box(x-radius,y,2*radius+1,1,Deep);
            Box(x-radius+1,y,2*radius-1,1,Ink);
        }

        void CrittersHeart(int x,int y,int beat,int color) {
            if(beat<0 || beat>17) return;
            int v=y-Ramp(beat,0,17,4);
            if(beat<2 || beat>15) { Dot(x,v,color); return; }
            if(beat<4 || beat>13) {
                Dot(x-1,v-1,color); Dot(x+1,v-1,color); Dot(x,v,color);
                return;
            }
            Box(x-2,v-2,2,1,color); Box(x+1,v-2,2,1,color);
            Box(x-2,v-1,5,1,color); Box(x-1,v,3,1,color); Dot(x,v+1,color);
            Dot(x-1,v-2,CrittersPink);
        }

        // The offered object stays attached to the hand, even on floating avatars.
        void CrittersReach(int x,int y,int tx,int ty) {
            if(!Handless) Line(x+5,y+8,tx,ty,actor.Edge);
            Box(tx-1,ty,3,1,actor.Coat); Dot(tx,ty-1,actor.Edge);
        }
    }
}
