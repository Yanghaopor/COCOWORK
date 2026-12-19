namespace Coco {
    using System;

    // One path for two seats, also used by the live office across rows and gutters.
    // Coordinates are terminal half-cells. The object leaves and returns to a hand.
    internal static class Flight {
        public const int Paper=0, Mail=1, Message=2, Coffee=3, Heart=4, Plane=5;
        public const int Launch=10, Arrive=32, Reply=42, Return=64;
        const int White=0xFFF5DB, Shade=0xB0BCC8, Ink=0x262435, Red=0xF94332, Coral=0xFF866D,
            Honey=0xFFBD68, Mint=0x71E2C1, Blue=0x83C7FF;
        public static string[] Names(){
            return new[]{
                L.Pick("纸团大战","Paper toss"),L.Pick("飞鸽传书","Pigeon post"),
                L.Pick("表情接龙","Emoji relay"),L.Pick("滑板咖啡","Coffee express"),
                L.Pick("接力比心","Heart relay"),L.Pick("回旋纸飞机","Boomerang plane")
            };
        }
        public static void Draw(Action<int,int,int> pixel,int kind,int t,int x,int y,int toX,int toY,int ceiling=0){
            bool back=t>=Reply;
            if(back){int a=x;x=toX;toX=a;a=y;y=toY;toY=a;}
            int sign=toX>=x?1:-1,age=t-(back?Reply:Launch);
            double u=Math.Min(1,Math.Max(0,age/(double)(Arrive-Launch)));
            double arc=4*u*(1-u);
            int clearance=kind==Mail?6:kind==Plane || kind==Coffee?5:4;
            int span=Math.Abs(toX-x),room=Math.Max(0,Math.Min(y,toY)-ceiling-clearance);
            int lift=Math.Min(room,Math.Min(15,5+span/8+(kind==Plane && back?3:0)));
            if(kind==Coffee)lift=Math.Min(room,2);
            int px=x+(int)Math.Round((toX-x)*u);
            int py=y+(int)Math.Round((toY-y)*u-lift*arc);
            int tilt=age<7?-1:age>15?1:0;
            bool flying=age>0 && age<Arrive-Launch;
            if(!flying){
                int k=age<0?-age:age-(Arrive-Launch);
                py+=k>1 && k<6?1:0;
                px-=sign*(k>2 && k<9?1:0);
                tilt=0;
            }
            if(flying && span<10)px+=(int)Math.Round(arc*4)*sign;
            if(flying && kind!=Coffee){
                for(int i=0;i<3;i++){
                    int n=5+i*3+(age%2);
                    pixel(px-n*sign,py-tilt*(i+1),i==0?Shade:i==1?0x808997:0x565863);
                }
            }
            var sprite=new Parcel(pixel,px,py,sign);
            switch(kind){
                case Paper: sprite.Ball(t,flying);break;
                case Mail: sprite.Pigeon(t,flying,back);break;
                case Message: sprite.Bubble(t,back);break;
                case Coffee: sprite.Cup(t,back);break;
                case Heart: sprite.Love(t,back);break;
                case Plane: sprite.Glider(tilt,back);break;
            }
            if(age>=Arrive-Launch && age<Arrive-Launch+6){
                int r=3+(age-Arrive+Launch);
                sprite.Point(r,-3,White);sprite.Point(-r,-3,Honey);
                sprite.Point(2,-r,Mint);sprite.Point(-2,-r,White);
            }
        }

        // On narrow consoles, crop the scenery instead of dropping the second actor.
        public static void Compact(Board b,int x,int y,int width,int rows,Actor from,Actor to,int action,int t){
            int height=Math.Min(40,rows*2),pixels=Math.Max(20,height);
            int pane=width/2,sw=Math.Max(34,pane),top=y*2+(rows*2-height)/2;
            int face=sw/2-7,cut=Math.Max(0,face-pane/2),deskY=top+Math.Min(height-3,pixels-14);
            for(int i=0;i<2;i++){
                var s=new Scene(sw,pixels,i==0?from:to,i,i==1,true);
                s.Draw(i==0?action:8,t,i==0?8:action,t,t,true);
                for(int row=0;row<height;row++)for(int col=0;col<pane;col++){
                    int u=i==0?cut+col:sw-1-cut-col;
                    b.Pixel(i==0?x+col:x+width-1-col,top+row,s.Image[row,u]);
                }
            }
            int hand=Math.Min(pane-4,face-cut+6);
            Draw((u,v,color)=>{
                if(u>=x && u<x+width && v>=top && v<top+height)b.Pixel(u,v,color);
            },action-Scene.LinkStart,t,x+hand,deskY,x+width-1-hand,deskY,top);
        }

        struct Parcel {
            readonly Action<int,int,int> paint;
            readonly int x,y,s;
            public Parcel(Action<int,int,int> pixel,int px,int py,int dir){paint=pixel;x=px;y=py;s=dir;}
            public void Point(int a,int b,int color){paint(x+s*a,y+b,color);}
            void Bar(int left,int row,int count,int color){
                for(int i=0;i<count;i++)Point(left+i,row,color);
            }
            public void Ball(int t,bool flying){
                int turn=t/2%4;
                Bar(-1,-2,3,White);Bar(-2,-1,5,White);Bar(-2,0,5,White);
                Bar(-2,1,5,Shade);Bar(-1,2,3,Shade);
                Point(turn-2,0,0x7987A3);Point(0,1-turn%3,Red);
                Point(-1,1,White);Point(1,turn%3-1,0xE5D6C6);
                if(!flying && t%4<2)Point(2,2,White);
            }
            static readonly int[] wings={-2,-1,0,1,1,0,-1,-2};
            public void Pigeon(int t,bool flying,bool back){
                if(flying){
                    int wing=wings[t%8];
                    Bar(-3,-1,6,Shade);Bar(-2,0,5,White);Bar(-4,-2,3,White);
                    Bar(1,-3,3,White);Bar(1,-2,3,White);Point(3,-2,Ink);Point(4,-1,Honey);
                    Bar(-1,-2+wing,3,White);Bar(-2,-2+wing*2,3,Shade);Point(-3,-2+wing*2,White);
                    Point(0,1,Honey);
                }
                int h=flying?3:0;
                Bar(-3,h-1,7,White);Bar(-3,h,7,White);Bar(-3,h+1,7,Shade);Bar(-3,h+2,7,Shade);
                for(int i=-2;i<=2;i++)Point(i,h+1-Math.Abs(i),Ink);
                Point(0,h+1,back?Mint:Red);
            }
            public void Bubble(int t,bool back){
                int color=back?Mint:White;
                for(int i=-2;i<=2;i++)Bar(-4,i,9,color);
                Bar(-3,-3,7,color);Bar(-3,3,7,color);Bar(-3,4,2,color);Point(-3,5,color);
                if(!back){
                    for(int i=0;i<3;i++)Point(i*2-2,t/3%3==i?-1:0,Ink);
                }else{
                    Point(-2,-1,Ink);Point(2,-1,Ink);Point(-2,1,Ink);Point(2,1,Ink);Bar(-1,2,3,Ink);
                }
            }
            public void Cup(int t,bool back){
                Bar(-4,2,9,Shade);Bar(-3,3,2,Coral);Bar(2,3,2,Coral);
                Bar(2,-2,3,Honey);Bar(2,0,3,Honey);Point(4,-1,Honey);
                for(int i=-2;i<=1;i++)Bar(-2,i,5,back?Shade:White);
                Bar(-2,-3,5,White);Bar(-1,-3,3,back?Shade:0x8D492F);
                Point(0,-1,Red);
                if(!back)for(int i=0;i<2;i++){
                    int age=(t+6*i)%13;
                    Point(i*2-age/4,-4-age/4,age>8?Shade:White);
                }
            }
            public void Love(int t,bool back){
                int tone=back?Mint:Red,beat=t%14<6?1:0;
                Bar(-3,-3,3,tone);Bar(1,-3,3,tone);
                for(int i=-2;i<1;i++)Bar(-3-beat,i,7+beat*2,tone);
                Bar(-2,1,5,tone);Bar(-1,2,3,tone);Point(0,3,tone);
                Bar(-2,-2,2,White);Point(-3,-1,White);
                if(beat!=0){Point(5,-3,Honey);Point(4,-4,White);}
            }
            public void Glider(int tilt,bool back){
                for(int i=-5;i<=4;i++){
                    int rise=(i+3)*tilt/3;
                    int height=(5-i)/3;
                    for(int j=-height;j<=height;j++)Point(i,j+rise,j<=0?White:back?Coral:Blue);
                    Point(i,rise,Shade);
                }
                Point(-5,0,Ink);Point(-4,0,Ink);Point(-1,2-tilt,White);Point(5,tilt*2,White);
            }
        }
    }

    internal sealed partial class Scene {
        void LinkCue(int n,int t,int x,int y,ref MotionPose p){
            p.Gaze=1;
            p.Lean=-Pulse(t,0,6,11,2)+Pulse(t,6,12,21,2)+Pulse(t,50,60,65,2)-Pulse(t,62,66,71,1);
            p.Rise=Pulse(t,1,6,10,1)-Pulse(t,7,13,21,2)+Pulse(t,60,65,70,2);
            p.Act=t<20?16:t<40?8:t<60?3:15;
            p.Blink|=t>63 && t<67;
            if(n==Flight.Coffee){p.Act=t<45?0:5;p.Rise=Pulse(t,5,14,22,1);}
            if(n==Flight.Heart){p.Act=t<11 || t>58?15:13;p.Lean+=Wave(t,24,1);}
            if(n==Flight.Plane)p.Rise-=Pulse(t,43,51,58,2);
            if(n==Flight.Paper)p.Rise+=Pulse(t,38,45,53,2);
            if(n==Flight.Message)p.Act=3;
            // Small radar. Track the parcel and highlight the receiving end.
            int distance=Ramp(t,Flight.Launch,Flight.Arrive,9)-Ramp(t,Flight.Reply,Flight.Return,9);
            Box(x+1,y+5,12,1,Steel);
            Box(x+1,y+4,2,2,distance==0?Mint:Light);
            Box(x+11,y+4,2,2,distance==9?Mint:Light);
            int track=distance*(9-distance)/8;
            Box(x+2+distance,y+3-track,2,2,Tabs[n]);
        }
        static void CatchCue(int t,ref int lean,ref int rise,ref int gaze,ref bool blink){
            gaze=1;
            lean+=Pulse(t,20,29,33,2)-Pulse(t,30,34,40,2)+Pulse(t,37,43,50,2);
            rise+=Pulse(t,29,33,38,2)-Pulse(t,39,43,49,2);
            blink|=t>=32 && t<35;
        }
    }
}
