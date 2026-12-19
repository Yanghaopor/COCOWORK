namespace Coco {
    using System;

    internal sealed partial class Scene {
        static string[] CareNames(){
            return new[]{
                L.Pick("摸摸头","Head pats"),L.Pick("送一朵花","A flower"),
                L.Pick("隔空击掌","High five"),L.Pick("围上围巾","Cozy scarf"),
                L.Pick("拆福袋","Lucky pouch"),L.Pick("陪看星星","Stargazing")
            };
        }

        void CarePose(int n,int t,ref MotionPose p){
            switch(n){
                case 0:
                    p.Lean=Pulse(t,8,18,27,1)-Pulse(t,24,34,43,1)+Pulse(t,41,50,60,1);
                    p.Rise=Pulse(t,10,17,24,2)+Pulse(t,26,33,40,2)+Pulse(t,42,49,56,2)-Pulse(t,55,60,67,2);
                    p.Blink=t>11 && t<53 && (t-12)%16<11;
                    p.Act=t>52?15:-1;
                    break;
                case 1:
                    p.Lean=Pulse(t,4,26,50,2)-Pulse(t,46,51,59,1);
                    p.Gaze=1;p.Rise=Pulse(t,14,24,31,2)-Pulse(t,25,35,44,2)+Pulse(t,40,46,52,1);
                    p.Blink|=t>40 && t<49;
                    p.Act=t<26?11:t<52?8:3;
                    break;
                case 2:
                    p.Lean=-Pulse(t,3,13,26,2)+Pulse(t,17,26,38,3)-Pulse(t,29,35,43,2)+Pulse(t,39,47,58,2);
                    p.Rise=Pulse(t,7,16,21,2)-Pulse(t,20,26,34,3)-Pulse(t,42,47,53,2);
                    p.Blink|=t>=26 && t<=28 || t>=47 && t<=49;
                    p.Gaze=1;p.Act=t<16?8:t>55?3:16;
                    break;
                case 3:
                    p.Lean=Wave(t,18,1)-Pulse(t,35,46,61,1);
                    p.Rise=Pulse(t,0,9,15,1)-Pulse(t,17,26,35,2)+Pulse(t,30,44,58,1);
                    p.Blink=t>=31 && t<51;
                    p.Act=t<26?13:t>=51?3:-1;
                    break;
                case 4:
                    p.Lean=Pulse(t,1,14,21,2)+Pulse(t,20,27,34,2)-Pulse(t,29,37,54,2);
                    p.Rise=Pulse(t,8,15,22,1)+Pulse(t,21,27,33,2)-Pulse(t,29,37,45,3)-Pulse(t,48,52,57,2);
                    p.Blink|=t>=26 && t<32;p.Gaze=1;
                    p.Act=t<30?10:t<61?15:8;
                    break;
                case 5:
                    p.Lean=-Pulse(t,5,17,38,2)+Pulse(t,29,47,65,2);
                    p.Gaze=t<30?-1:1;p.Rise=-Pulse(t,2,26,54,1)+Pulse(t,55,61,67,1);
                    p.Blink=t>=53 && t<65;
                    p.Act=t<16?13:t<49?8:3;
                    break;
            }
        }

        void HeartAt(int x,int y,int size,int color){
            if(size<1)return;
            Box(x-size,y-size+1,size*2+1,size,color);
            Box(x-size+1,y-size,Math.Max(1,size-1),1,color);
            Box(x+1,y-size,Math.Max(1,size-1),1,color);
            for(int i=1;i<=size;i++) Box(x-size+i,y+i,(size-i)*2+1,1,color);
            if(size>1)Dot(x-size+1,y-size+1,Paper);
        }
        void CareMonitor(int n,int t,int x,int y){
            switch(n){
                case 0:
                    HeartAt(x+6,y+3,t<9 || t>58?1:2+Pulse((t+2)%16,0,4,13,1),Rose);
                    for(int i=0;i<3;i++){
                        int a=(t+8*i)%24;
                        int u=i>0?x+10+i:x+1;
                        Dot(u,y+7-a/3,(232-6*a)*0x010101);
                        if(t>17+i*16)Dot(x+10+i,y+6,Mint);
                    }
                    break;
                case 1:
                    for(int i=0;i<3;i++){
                        int k=x+2+4*i,top=y+6-Pulse(t,i*8,27+i*8,69,4);
                        Line(k,y+7,k,top,Mint);
                        if(top<y+5)Shine(k,top,i==0?Rose:i==1?Amber:Blue);
                    }
                    break;
                case 2:
                    for(int i=0;i<3;i++){
                        int off=Pulse(t,6+i*3,26,38,4)+Pulse(t,34+i*2,47,61,4);
                        Dot(x+off+i,y+2+i,Amber);Dot(x+off+i,y+6-i,Amber);
                        Dot(x+13-off-i,y+2+i,Blue);Dot(x+13-off-i,y+6-i,Blue);
                    }
                    if(t>=26 && t<=33 || t>=47 && t<=54) Shine(x+7,y+4,Paper);
                    break;
                case 3:
                    for(int i=0;i<3;i++){
                        int k=3+i*4;
                        int wave=Wave(t+i*5,24,1);
                        Line(x+k,y+6,x+k+wave,y+4,Peach);
                        Line(x+k+wave,y+4,x+k-wave,y+1,Amber);
                    }
                    break;
                case 4:
                    for(int i=0;i<3;i++){
                        int at=x+1+4*i,stop=30+7*i;
                        Box(at,y+1,3,6,Steel);
                        if(t<stop) Box(at,y+1+(t+i*2)%5,3,2,Light);
                        else {Box(at,y+2,3,3,Amber);Dot(at+1,y+3,Deep);}
                    }
                    break;
                case 5:
                    int last=0;
                    for(int i=0;i<5;i++){
                        int k=4+Wave(i*6,21,2);
                        if(i>0 && t>=i*9)Line(x+i*3-3,y+last,x+i*3,y+k,Blue);
                        Dot(x+i*3,y+k,t>=i*9?Paper:Slate);last=k;
                    }
                    break;
            }
        }

        void CareProps(int n,int t,int x,int y){
            layer=Layer.Character;
            switch(n){
                case 0: HeadPats(t,x,y);break;
                case 1: Blossom(t,x,y);break;
                case 2: HighFive(t,x,y);break;
                case 3: Scarf(t,x,y);break;
                case 4: Lucky(t,x,y);break;
                case 5: Stars(t,x,y);break;
            }
            layer=Layer.Action;
        }

        void HeadPats(int t,int x,int y){
            int slide=Ramp(t,0,12,9)-Ramp(t,52,66,9);
            int u=x+10-slide+Wave(t,32,2),v=y-11+slide+((t>11 && t<54)?Pulse((t+6)%16,1,7,14,2):0);
            if(y<5){
                u=x+17-slide+Wave(t+1,16,1);
                v=4+Wave(t+5,16,1);
            }
            if(t<=61){
                // Fingers trail the palm on the downstroke. The cuff stays above the hair.
                Box(u+2,v-5,4,4,0xBF392A);Box(u+2,v-5,4,1,Peach);
                Box(u-2,v-3,5,3,0xF5C598);Box(u-4,v-2,3,2,Paper);
                Box(u-3,v-3,5,2,Paper);Box(u+1,v-1,2,2,0xDB906E);
                Dot(u-2,v,0xF5C598);
            }
            for(int i=0;i<3;i++){
                int a=t-15-i*16;
                if(a<0 || a>21)continue;
                int px=x-7+Wave(a,22,1),py=Math.Max(2,y+2-a/3);
                HeartAt(px,py,a<4 || a>15?1:2,0xFF605C);
            }
        }

        void Blossom(int t,int x,int y){
            int ht=Ramp(t,1,26,10)-Ramp(t,54,71,10),u=x+10+Wave(t,36,1),v=d-2-Math.Min(ht,Math.Max(4,d-6));
            Line(x+8,d-1,u,v,Sea);
            if(ht>3) {Line(x+8,d-3,x+5,d-5,Mint);Line(x+8,d-4,x+11,d-6,Sea);}
            int r=Ramp(t,11,33,3)-Ramp(t,53,66,3);
            if(r==0)Box(u-1,v-1,3,3,0xFA755C);
            for(int i=0;i<5 && r>0;i++){
                int z=t/3+i*14;
                int px=u+Wave(z,Cycle,r),py=v+Wave(z+18,Cycle,r);
                Box(px-1,py-1,3,3,i%2==0?0xFF8B97:0xF25D7E);
                Dot(px,py-1,0xFFD8C7);
            }
            if(r>0){Box(u-1,v-1,3,3,Amber);Dot(u,v,Paper);}
            Box(x+6,d-3,3,2,actor.Edge);
            for(int i=0;i<3;i++){
                int a=t-33-i*6;
                if(a>0 && a<22){int px=u+4+a/4,py=v-2+a*a/46;Dot(px,py,Rose);Dot(px+1,py+Wave(t,12,1),Paper);}
            }
            if(t>=40 && t<57)HeartAt(x-6,Math.Max(2,y-2),2,0xFF6C6B);
        }

        void HighFive(int t,int x,int y){
            int meet=Pulse(t,12,26,36,7)+Pulse(t,37,47,57,7);
            int u=x+5+meet/2,v=y+8-meet;
            int hand=x+16-meet;
            Box(u-2,v+2,3,2,actor.Edge);Box(u-1,v-1,2,4,actor.Coat);Dot(u-1,v-2,actor.Coat);
            if(t>2 && t<65){
                int off=8-Ramp(t,3,12,8)+Ramp(t,55,65,8);
                int a=hand+off,b=v-2+meet/4;
                Box(a+2,b+2,4,2,0xD33524);Box(a+2,b+2,1,2,0xFF765A);
                Box(a,b,3,4,0xECA574);Box(a,b-1,2,4,Paper);Dot(a+1,b-2,Paper);
                Box(a+2,b,2,1,0xFFCCA2);
            }
            int since=t<40?t-26:t-47;
            if(since<0 || since>=10)return;
            for(int i=0;i<7;i++){
                int a=i*10;
                int px=x+9+Wave(a,Cycle,2+since),py=Math.Max(1,y+1+Wave(a+18,Cycle,2+since));
                if(i%3==0 && since>3)Shine(px,py,Amber);else Dot(px,py,Paper);
            }
        }

        void Scarf(int t,int x,int y){
            int wrap=Ramp(t,2,25,15)-Ramp(t,57,71,15);
            int left=x+7-wrap,right=x+7,baseY=y+8;
            for(int i=left;i<=right;i++){
                int py=baseY+((i-x)*(i-x)<20?1:0);
                Box(i,py,1,2,(right-i)%5==1?0xFFAA76:0xDA3329);
                Dot(i,py,(right-i)%5==1?Paper:0xFF675A);
            }
            if(wrap>=9){
                int tail=Math.Min(9,wrap-4);
                for(int i=0;i<tail;i++){
                    int v=baseY+2+Wave(t+i*2,27,1);
                    Box(left+2-i,v,1,3,i%4==1?0xFF9F72:0xDF4744);
                    if(i==tail-1) {Dot(left+1-i,v,Paper);Dot(left+1-i,v+2,Paper);}
                }
                Box(left+2,baseY,3,3,0xE8443F);Dot(left+2,baseY,Paper);
            }
            if(t<27 || t>53)return;
            for(int i=0;i<2;i++){
                int a=(t+i*9)%18;
                Dot(x+9+i*2+Wave(a,18,1),y+5-a/3,0xE7DBB6);
            }
        }

        void Lucky(int t,int x,int y){
            int shake=t<31?Wave(t,7,1):0;
            int u=x+9+shake,v=d-4-Pulse(t,1,14,28,2)+Pulse(t,20,29,34,1);
            Box(u-3,v-1,7,5,0xDE392A);Box(u-2,v-2,5,6,0xFA6044);Box(u-3,v+2,7,1,0xBD271B);
            Box(u-2,v-3,5,1,Amber);
            if(t<32) {Box(u-3,v-5,7,2,0xE23B29);Box(u-1,v-4,3,1,0xFF8465);}
            else Box(u-2,v-4,5,1,Deep);
            Box(u-1,v,3,2,Amber);Dot(u,v,Paper);
            for(int i=0;i<7;i++){
                int a=t-29-i*2;
                if(a<0 || a>=25)continue;
                int px=u+(i-3)*a/6,py=Math.Max(1,v-4-a*(24-a)/13);
                if(i%2==0){int r=1+Math.Abs(Wave(a,12,1));Box(px-r+1,py-1,r*2-1,3,Amber);Dot(px,py,Paper);}
                else Shine(px,py,i==1?Mint:Lilac);
            }
            if(t>49 && t<65)HeartAt(x-5,Math.Max(2,y-2),2,0xFF665B);
        }

        void Stars(int t,int x,int y){
            int top=Math.Max(2,y-8),range=Math.Max(1,y-top-1);
            for(int i=0;i<8;i++){
                int u=2+((seed+i*13)%(w-4)),v=top+(i*5+seed)%range;
                if(t<i*3 || t>69-i*2)continue;
                if((t+i*7)%21<5)Shine(u,v,i%2==0?Amber:Blue);
                else Dot(u,v,Paper);
            }
            for(int i=0;i<2;i++){
                int age=t-8-i*23;
                if(age<0 || age>31)continue;
                for(int j=7;j>=0;j--){
                    int a=age-j;
                    if(a<0 || a>24)continue;
                    int u=1+(w-3)*a/24,v=top+range*a/24+i*2;
                    if(j==0)Shine(u,v,Paper);
                    else Dot(u,v,j<3?0xFFCF81:j<6?0x8F9CC5:Steel);
                }
            }
            if(t>=48 && t<67)HeartAt(x+8,Math.Max(2,y+1-(t-48)/4),t<53?1:2,0xFC6971);
        }
    }
}
