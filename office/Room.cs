namespace Coco {
    using System;

    internal sealed partial class Scene {
        const int Ink=0x151828, Deep=0x28283F, Steel=0x485070, Slate=0x6D7793,
            Light=0xC0D1DA, Paper=0xFFF1D3, Amber=0xFFBD68, Peach=0xF78365,
            Rose=0xFD7191, Mint=0x63DFBB, Sea=0x308C85, Blue=0x6BCBFF,
            Lilac=0xC8A2FF, Wood=0xAE5C48, Honey=0xDF8C5B;
        static readonly int[] Tabs={Peach,Blue,Mint,Lilac,Amber,Rose};
        const int Display=0x0C1B30;
        readonly int w,h,c,d,m,seed,accent,place;
        readonly bool paired;
        bool Night {get {return place/2%2==1;}}
        readonly Actor actor;
        readonly bool mirror;
        public readonly int[,] Image;

        public Scene(int width,int height,Actor who,int place,bool flipped,bool adjacent=false)
            :this(width,height,place,flipped,adjacent) {
            actor=who;
            seed=place+who.Style*3+who.Key;
            accent=Tabs[who.Style];
        }

        public Scene(int width,int height,int place,bool flipped,bool adjacent) {
            w=width; h=height; mirror=flipped;
            this.place=place; paired=adjacent;
            seed=place; accent=Tabs[place%Tabs.Length];
            c=w/2-7; d=h-8; m=c+8;
            Image=new int[h,w];
        }

        // Tone-map each depth separately. A sprite can share a colour with a prop.
        enum Layer { Window, Wall, Desk, Monitor, Character, Action }
        Layer layer;

        static int Luma(int rgb) {
            return ((rgb>>16)*54 + ((rgb>>8)&255)*183 + (rgb&255)*19)>>8;
        }

        int Paint(int rgb) {
            if(layer==Layer.Character) return rgb;
            int value=Luma(rgb);
            switch(layer) {
                case Layer.Window: value=10+value*23/100; break;
                case Layer.Wall: value=8+value*31/100; break;
                case Layer.Desk: value=5+value*46/100; break;
                case Layer.Monitor: value=4+value*55/100; break;
                case Layer.Action: value=3+value*78/100; break;
            }
            return value*0x010101;
        }

        void Dot(int x,int y,int color) {
            if ((uint)x<(uint)w && (uint)y<(uint)h)
                Image[y,mirror?w-1-x:x]=Paint(color);
        }
        void Box(int x,int y,int width,int height,int color) {
            color=Paint(color);
            int x0=Math.Max(x,0),x1=Math.Min(x+width,w);
            if (mirror) { int a=w-x1; x1=w-x0; x0=a; }
            for (int b=Math.Max(y,0); b<Math.Min(y+height,h); b++)
                for (int a=x0; a<x1; a++) Image[b,a]=color;
        }
        void Line(int x,int y,int tx,int ty,int color) {
            int dx=Math.Abs(tx-x), dy=-Math.Abs(ty-y), sx=x<tx?1:-1, sy=y<ty?1:-1, e=dx+dy;
            while (true) {
                Dot(x,y,color);
                if (x==tx && y==ty) break;
                int a=e*2;
                if (a>=dy) {e+=dy; x+=sx;}
                if (a<=dx) {e+=dx; y+=sy;}
            }
        }
        void Shine(int x,int y,int color) {
            Box(x-1,y,3,1,color); Box(x,y-1,1,3,color); Dot(x,y,Paper);
        }
        static int Wave(int t,int period,int amplitude) {
            return (int)Math.Round(amplitude*Math.Sin(t*Math.PI*2/period));
        }
        static int Ramp(int t,int start,int end,int to) {
            if(t<=start) return 0;
            if(t>=end) return to;
            double p=(t-start)/(double)(end-start);
            return (int)Math.Round(to*p*p*(3-2*p));
        }
        static int Lift(int t,int amount) {
            return Ramp(t,4,14,amount)-Ramp(t,34,44,amount);
        }

        static readonly int[] Sunset={0x414374,0x5D528C,0x846098,0xAE6D94,0xD58089,0xF4957A,0xFFB57F,0xFFCD85};
        static readonly int[] Evening={0x242848,0x2D3564,0x364782,0x465498,0x545EAA,0x716DB2,0x8F78B5,0xBC83AB};

        // The two halves of a panoramic window use one city coordinate and clock.
        void Window(int outer,int t) {
            int span=w-outer-(paired?0:outer>10?10:2);
            int width=paired?span*2:span;
            int height=Math.Max(7,d-16), sill=2+height;
            int[] sky=Night?Evening:Sunset;
            int sun=width*(Night?69:30)/100, radius=height>=12?3:2;
            int sunY=2+height/3;
            int plane=(t/3+place/2*13)%(width+25)-6;
            Box(outer-2,0,span+3,sill+2,Ink);
            for(int v=0;v<height;v++) Box(outer,2+v,span,1,sky[v*8/height]);
            for(int u=0;u<span;u++) {
                int x=outer+u, g=mirror && paired?width-1-u:u;
                int hash=g*17+place/2*11;
                if(Night && hash%11<2) {
                    int row=2+(hash/11)%(height/2);
                    Dot(x,row,(hash+t/10)%5==0?Paper:0x7284BD);
                }
                int cloud=(g+t/10+7)%31;
                if(cloud<10) Box(x,2+height/3+1,1,1,Night?0x5F62A4:0xD47C90);
                if(cloud>=4 && cloud<=7) Dot(x,2+height/3,Night?0x5F62A4:0xC77993);
                int sx=g-sun;
                for(int j=-radius;j<=radius;j++) {
                    if(sx*sx+j*j>radius*radius+1) continue;
                    if(Night && (sx-2)*(sx-2)+(j+1)*(j+1)<=radius*radius) continue;
                    Dot(x,sunY+j,Night?0xC6DDFF:j>0?0xFFCC7F:0xFFE8AB);
                }
                if(g>=plane-2 && g<=plane)
                    Dot(x,3,g==plane?(t%16<6?Peach:Paper):0x9292B2);
                int district=g/3+place/2*7;
                int high=1+(district*11+district/4)%Math.Max(3,height/2);
                Box(x,sill-high,1,high,Night?0x454E88:0x80577E);
                int block=g/5, col=g%5;
                int levels=1+(block*7+block/3+place/2*5)%Math.Max(3,height*2/3);
                if(Math.Abs(sx)<radius+2) levels=Math.Min(levels,height/3);
                if(col<4) {
                    int roof=sill-levels;
                    Box(x,roof,1,levels,col==3?0x242741:0x343556);
                    if(levels>=4 && col==1) {
                        Dot(x,roof-1,0x343556);
                        if(block%3==0) Dot(x,roof-2,t/10%3==0?Rose:0x80465F);
                    }
                    if(col==0 || col==2) for(int j=1;j<levels;j+=2) {
                        int light=(hash+j*7+t/36)%9;
                        Dot(x,roof+j,light<3?0x555180:light==3?0x6AA1B3:Night?0xE5AE77:0xEC9F79);
                    }
                }
            }
            if(height>=11) {
                int train=(t/2+width/2)%(width+42)-39;
                Box(outer,sill-2,span,1,0x20213E);
                for(int u=0;u<span;u++) {
                    int v=(mirror && paired?width-1-u:u)-train;
                    if(v<0 || v>=39 || v%10==9) continue;
                    int x=outer+u;
                    Box(x,sill-5,1,3,0x7576A0);
                    Dot(x,sill-4,v%10%3==0?0x343554:0xFFCC86);
                    Dot(x,sill-3,v==0?Rose:v==38?Paper:0x51466A);
                }
            }
            int pane=Math.Max(9,span/3);
            for(int i=pane;i<span-3;i+=pane) Box(outer+i,2,1,height,Deep);
            Box(outer-1,1,span+1,1,0x555269);
            Box(outer-1,2,1,height,0x443953);
            if(height>=10) {
                Box(outer,2,span,1,0x353249);
                Box(outer,4,span,1,0x47415F);
                Box(outer+2,2,1,5,Slate); Dot(outer+2,7,Amber);
            }
            Box(outer-2,sill,span+3,1,0xAC7368);
            Box(outer-2,sill+1,span+3,1,0x422E46);
            Box(outer,sill,span/3,1,Night?0x8186AA:0xDA9470);
        }

        void Shelf(int x,int y,int size) {
            Box(x-1,y,size+2,1,0x734959); Box(x,y,size,1,0xBF7858);
            Box(x,y+1,size,1,0x281F35); Dot(x+1,y+1,0x71485A);
            Dot(x+size-2,y+1,0x71485A);
        }

        void Wall(int outer,int t) {
            if(outer<10 || d<20) return;
            int size=outer-5, shelf=d-13;
            int x=2+(size-8)/2, y=Math.Max(1,shelf-7);
            switch(place%4) {
                case 0: {
                    // A low bookshelf with a trailing vine.
                    Shelf(2,shelf,size);
                    for(int j=0;j<size-4;j++) {
                        int n=3+(seed+j*5)%3;
                        Box(2+j,shelf-n,1,n,Tabs[(j+seed)%6]);
                        if(j%2==0) Dot(2+j,shelf-2,Paper);
                    }
                    Box(size-2,shelf-2,4,2,Wood); Box(size-2,shelf-2,4,1,Amber);
                    Line(size-1,shelf-3,size+1,shelf-5,Sea);
                    Box(size-2,shelf-4,2,2,0x4AAF8B);
                    Box(size,shelf-4,3,1,0x358672);
                    Box(size+2,shelf-4,1,6,Sea);
                    Dot(size+3,shelf-2,Mint); Dot(size+3,shelf+1,0x459F83);
                    break;
                }
                case 1:
                    Box(x-1,y,10,8,Ink); Box(x,y,9,7,0x916056);
                    Box(x,y,9,1,0xCC916B);
                    Box(x+1,y+1,4,5,Paper); Box(x+2,y+3,2,2,Sea);
                    Dot(x+2,y+1,Rose); Dot(x+3,y+2,Amber);
                    Box(x+6,y+2,2,2,0xFFC16D); Box(x+5,y+4,3,2,0x6CA9BE);
                    Dot(x+6,y+4,Light);
                    break;
                case 2:
                    Box(x-1,y,10,8,0x241F33); Box(x,y,9,7,0xAD6F54);
                    Box(x+1,y+1,7,5,0x6A659E); Box(x+1,y+3,7,2,0xDD8490);
                    Box(x+5,y+2,2,2,Amber); Dot(x+6,y+2,Paper);
                    for(int j=0;j<7;j++)
                        Box(x+1+j,y+5-Math.Abs(j-4)%3,1,1+Math.Abs(j-4)%3,0x286566);
                    Box(x+1,y+5,7,1,0x294553); Dot(x+2,y+3,Mint);
                    break;
                default: {
                    Box(x+1,y,6,8,Ink); Box(x,y+1,8,6,Ink);
                    Box(x+1,y+1,6,6,0xDFC29C); Box(x+2,y+1,4,6,0xF6DEB4);
                    int cx=x+4,cy=y+4;
                    Line(cx,cy,cx-2,cy-1,Deep);
                    Line(cx,cy,cx+Wave(t/12,60,2),cy-Wave(t/12+15,60,2),Wood);
                    Dot(cx,cy,Peach);
                    break;
                }
            }
            if(shelf>14) {
                Shelf(2,5,size);
                Box(3,3,5,2,Steel); Box(3,3,5,1,Light);
                Box(4,2,5,1,Wood); Dot(6,3,Amber);
                if(size>9) Box(10,2,2,3,accent);
            }
        }

        void Pendant(int x,int y) {
            Box(x,0,1,y,Ink); Box(x-1,y-1,3,2,Deep);
            Box(x-2,y,5,2,0x884958); Box(x-1,y,2,1,Peach);
            Box(x-3,y+2,7,1,0x542F46); Box(x-2,y+2,5,1,Amber);
            Box(x-1,y+3,3,1,0xFFDC95); Dot(x,y+3,Paper);
        }

        void DeskLamp(int x) {
            // Angled shade, reflected light and two hinged struts.
            for(int j=0;j<6;j++) {
                int tint=j==2?0x423249:j==3?0x825358:j<2?0x694656:0x573D50;
                Box(x-6-j/2,d-7+j,3+j/2,1,tint);
            }
            Box(x-8,d-1,6,1,0xF7AB69); Box(x-7,d,3,1,0xFBBF78);
            Box(x-2,d,5,1,0x714458); Box(x-1,d-1,3,1,0x555270);
            Line(x,d-2,x+1,d-6,Slate); Line(x+1,d-6,x-2,d-10,Light);
            Dot(x+1,d-6,Amber); Dot(x,d-2,Light);
            Box(x-5,d-10,4,2,Sea); Box(x-4,d-11,2,1,Sea);
            Box(x-6,d-9,5,1,0x449985); Box(x-6,d-8,4,1,Amber);
            Dot(x-5,d-8,Paper);
        }

        void PenCup(int x) {
            Box(x-3,d,6,1,0x844952);
            Line(x-1,d-1,x-2,d-6,Peach); Dot(x-2,d-6,Amber);
            Box(x,d-5,1,4,Blue); Line(x+1,d-2,x+2,d-5,Lilac);
            Box(x-2,d-2,5,3,0x884554); Box(x-1,d-2,3,3,0xCE7954);
            Box(x-2,d-3,5,1,0xF6AB67); Dot(x-1,d-1,Paper);
        }

        void Plant(int x,int y,int growth) {
            Box(x-3,y,7,1,0x844956);
            Box(x-3,y-2,7,1,0x733D42); Box(x-2,y-2,5,3,Wood);
            Box(x-2,y-2,4,1,Peach); Box(x-1,y-1,1,2,Honey);
            int k=y-5-growth;
            Line(x,y-3,x,k-2,Sea);
            if(place%3==1 && growth==0) {
                Box(x-1,k-3,3,5,0x31816D); Box(x-1,k-3,1,5,0x50AE7A);
                Dot(x,k-4,Mint); Box(x+1,k,3,1,Sea); Box(x+3,k-2,1,2,Mint);
                Box(x-3,k-1,2,1,Sea); Box(x-3,k-3,1,2,0x63C89A);
                Dot(x,k-3,Rose);
                return;
            }
            Line(x,k+1,x-3,k-2,Sea); Line(x,k,x+3,k-3,Sea);
            Box(x-4,k-2,3,2,0x52AF87); Dot(x-4,k-3,Mint);
            Box(x+1,k-3,3,2,0x2A7975); Box(x+2,k-4,2,1,Mint);
            Box(x-1,k-4,2,3,0x4CB98B); Dot(x,k-5,Mint);
            if(place%3==2 && growth==0) {
                Dot(x-3,k-3,Rose); Dot(x+2,k-5,Peach);
                Dot(x+3,k-5,Amber); Dot(x-1,k-5,Paper);
            }
            if (growth==1) Dot(x-1,k-5,Rose);
            if (growth==2) { Shine(x-1,k-5,Rose); Dot(x-1,k-5,Amber); }
        }

        // The room can face either way. Badge lettering and asymmetric silhouettes
        // must always read exactly as they do in the personnel directory.
        public void Portrait() {
            Room(0,0,true);
            Monitor(0,0);
            layer=Layer.Character;
            int left=c-9, top=d-11;
            for (int y=0;y<10;y++) for (int x=0;x<16;x++) {
                int pixel=actor.Sprite[y,x];
                if(pixel>=0) Dot(left+(mirror?15-x:x),top+y,pixel);
            }
        }

        void BackWall(int clock) {
            layer=Layer.Wall;
            Box(0,0,w,h,0x373049); Box(0,0,w,1,0x222137);
            for(int x=3;x<w;x+=9) Box(x,1,1,d-2,0x40354F);
            int outer=w>=52?c-8:w>=46?10:2;
            layer=Layer.Window;
            Window(outer,clock/2);
            layer=Layer.Wall;
            Wall(outer,clock);
            if(w>=52 && d>=21) {
                if(!paired || !mirror) Pendant(w-6,d>=28?5:3);
                else if(d>=25) Pendant(w-9,2);
            }
            Box(0,d-5,w,5,0x40334A); Box(0,d-5,w,1,0x2E253B);
            Box(0,d-4,w,1,0x5E4357);
            layer=Layer.Desk;
        }

        public void BreakRoom(int clock,bool coffee) {
            BackWall(clock);
            Box(0,d,w,8,0x443148);
            for(int j=0;j<8;j+=2) {
                Box(0,d+j,w,1,0x32283F);
                for(int i=j%4*3+2;i<w;i+=12) Dot(i,d+j+1,0x372C41);
            }
            Box(0,d-1,w,1,0x86605F);
            Box(0,0,1,h,Ink); Box(w-1,0,1,h,Ink); Box(0,h-1,w,1,Ink);
            if(coffee) CoffeeBar(clock); else Lounge(clock);
        }

        void Lounge(int t) {
            int x=w/2;
            Box(x-17,d+3,34,4,0xA15B5D); Box(x-16,d+4,32,2,0xD38160);
            for(int i=-15;i<16;i+=3) Dot(x+i,d+4,0xF6AE72);
            // Deep cushions, contrasting pillows and a low tea table.
            Box(x-14,d+1,28,2,Ink);
            Box(x-11,d-8,22,10,0x16344A); Box(x-12,d-6,24,8,0x16344A);
            for(int side=-1;side<=1;side+=2) {
                int bx=x+side*5-5;
                Box(bx,d-8,9,6,0x31747F); Box(bx,d-8,9,1,0x55A5A0);
                Box(bx,d-2,9,2,0x458B8B); Box(bx,d-2,9,1,0x61A69C);
                Box(x+side*11-2,d-4,4,5,0x285765);
                Box(x+side*11-2,d-4,4,1,0x64B8AD);
                int px=x+side*7;
                Box(px-2,d-5,4,3,side<0?Peach:Amber);
                Box(px-1,d-6,3,1,side<0?0xFFB083:Paper);
                Dot(px,d-4,side<0?Wood:Honey);
                Box(x+side*6,d+3,1,3,Ink);
            }
            Box(x-9,d+5,18,1,0x814555);
            Box(x-9,d+2,18,2,Wood); Box(x-9,d+2,18,1,0xFFB770);
            Mug(x-4,d+1,t);
            Box(x+1,d,6,2,0x875178); Box(x+1,d,5,1,Light);
            Box(x+2,d-1,5,1,Lilac);
            if(w>=47) {
                int px=7;
                Box(px-4,d+2,9,1,Ink); Box(px-3,d-2,7,5,0x945157);
                Box(px-2,d-2,4,4,Wood); Box(px-4,d-2,9,1,Honey);
                for(int i=-2;i<=2;i++) {
                    int top=d-11+Math.Abs(i)*2;
                    Line(px,d-3,px+i*2,top,Sea);
                    Box(px+i*2-1,top-1,3,3,0x338276);
                    Box(px+i*2-1,top-1,2,1,0x65C38C);
                    Dot(px+i*2+1,top+1,0x215D62);
                }
                int lamp=w-8;
                Box(lamp-3,d+2,7,1,Ink); Box(lamp-1,d+1,3,1,Slate);
                Box(lamp,d-9,1,10,Light);
                Box(lamp-2,d-11,5,4,0xF89C60); Box(lamp-3,d-9,7,3,Amber);
                Box(lamp-2,d-6,5,1,Paper);
            }
        }

        void CoffeeBar(int t) {
            int cx=w/2, x=cx-5;
            Box(cx-16,d+4,33,1,Ink);
            Box(cx-15,d-1,31,5,0x59354E);
            for(int j=0;j<3;j++) {
                int bx=cx-14+j*10;
                Box(bx,d-1,9,5,0x885153); Box(bx,d,9,3,0x985E57);
                Box(bx+2,d+1,4,1,0x543249); Box(bx+3,d+1,2,1,0xF4BF86);
            }
            Box(cx-16,d-2,33,2,0xB96452); Box(cx-16,d-2,33,1,0xFFB976);
            // Glass tank and a rising air bubble.
            int tank=cx+9;
            Box(tank-3,d-9,7,7,Light); Box(tank-2,d-7,5,4,Steel);
            Box(tank-2,d-13,5,4,Blue); Box(tank-1,d-14,3,1,Light);
            Box(tank-1,d-12,4,3,0x467EC0); Dot(tank-1,d-10-(t/6)%3,Paper);
            Dot(tank-1,d-7,Peach); Dot(tank+1,d-7,Mint); Box(tank-1,d-4,3,1,Deep);
            // Espresso machine with a pressure gauge, lit switches and a drip tray.
            Box(x-6,d-12,13,10,Ink); Box(x-5,d-13,11,2,Slate);
            Box(x-5,d-11,11,8,Steel); Box(x-5,d-11,11,3,0xAD6259);
            Box(x-4,d-10,3,1,Light); Dot(x+2,d-10,Amber); Dot(x+4,d-10,Mint);
            Box(x-4,d-8,9,5,Deep); Box(x-2,d-8,5,1,Slate);
            Box(x-5,d-3,11,1,Light); Box(x-4,d-3,9,1,Slate);
            Box(x-2,d-5,4,2,Paper); Dot(x+2,d-5,Paper); Dot(x+2,d-4,Light);
            if(t%36<20) Dot(x,d-7+(t/2)%3,Honey);
            else Dot(x-1+Wave(t,12,1),d-6-(t/3)%2,Light);
            if(w>=54) {
                Plant(6,d+2,0);
                Shelf(w-11,d-7,9);
                for(int i=0;i<3;i++) {
                    int bx=w-11+i*3;
                    Box(bx,d-10,2,3,Tabs[(i+1)%6]); Box(bx,d-10,2,1,Light);
                }
            }
        }

        // A staggered backlight travels across the keycaps. Typing sends a second
        // ripple in the opposite direction. The keys stay behind hands and tools.
        void KeyLight(int t,int action) {
            int beat=t%Cycle;
            bool typing=action==0 || action==2 || action==4 || action==10;
            for(int i=0;i<13;i+=2) {
                int value=162+Wave(beat-i*3,Cycle,50);
                if(typing)value+=Wave(beat+i*2,Cycle/3,36);
                Dot(c-3+i,d,value*0x010101);
            }
        }

        void Room(int t,int action,bool portrait=false,int clock=-1) {
            if(clock<0) clock=t;
            BackWall(clock);
            Box(0,d,w,h-d,0x242234);
            Box(1,d+6,w-2,1,0x332C41); Box(3,d+6,w-6,1,Ink);

            if (actor.Key!='5') {
                int back=portrait?c-1:c;
                Box(back-7,d-10,15,11,Ink); Box(back-8,d-9,17,10,Ink);
                Box(back-7,d-9,15,9,Luma(actor.Coat)<64?0x999999:0x34354E);
                Box(back-6,d-10,13,2,0x51536E);
                Box(back-5,d-10,11,1,accent);
                Box(back-6,d-8,1,7,Steel); Box(back+6,d-8,1,7,Steel);
                Box(c-1,d+3,3,3,Steel); Box(c-6,d+5,13,1,Steel);
                Box(c-6,d+6,2,1,0x36334D); Box(c+5,d+6,2,1,0x36334D);
                Dot(c-5,d+6,Slate); Dot(c+5,d+6,Slate);
            }

            // Front lip, wood grain, cable channel and under-desk storage.
            Box(0,d-1,w,3,0xBB6952); Box(0,d,w,2,0xD58259);
            for(int i=2;i<w-3;i+=9) {
                Box(i,d+1,3,1,0xBE6F54); Box(i+3,d,2,1,0xEB9D64);
            }
            Box(0,d+2,w,1,0xFFB775); Box(0,d+3,w,1,0x97504C);
            Box(0,d+4,w,1,Ink);
            Box(1,d+4,3,3,0x51374B); Box(1,d+4,1,3,0x92615F);
            Box(w-4,d+4,3,3,0x51374B); Box(w-2,d+4,1,3,0x92615F);
            Box(0,0,1,h,Ink); Box(w-1,0,1,h,Ink); Box(0,h-1,w,1,Ink);
            if(c>17) {
                Box(3,d+3,10,4,Ink);
                Box(4,d+3,8,2,0x98534C); Box(4,d+5,8,2,0x714052);
                Box(4,d+3,8,1,0xCB7958); Box(4,d+5,8,1,0xA35F55);
                Box(6,d+4,4,1,0xE9B887); Box(6,d+6,4,1,0xD9956D);
            }
            Box(m+4,d+3,11,4,Ink); Box(m+5,d+3,9,4,0x383954);
            Box(m+5,d+3,9,1,Steel);
            for(int i=0;i<3;i++) Box(m+6+i*2,d+4,1,2,Ink);
            Dot(m+12,d+4,clock%26<4?Mint:Sea);
            Dot(m+12,d+5,clock%11<3?Amber:0x9E5A4E);
            if(w>=58 && place%2==0 && d>=21) DeskLamp(w-4);
            else if(w>=50) PenCup(w-4);
            int phase=ClassicTime(t);
            if(portrait || action!=5 || c>=19)
                Plant(Math.Max(5,c-15),d,action==11 ? Pulse(phase,19,31,46,2):0);

            // The keyboard and monitor share the same anchors as the action tracks.
            Box(m+6,d-3,3,4,Steel); Box(m+7,d-2,1,2,Slate);
            Box(m+4,d,8,1,Deep); Box(m+5,d,6,1,0x505372);
            Box(m,d-12,16,10,Ink); Box(m+1,d-11,14,8,Display);
            Box(m+1,d-12,14,1,0x575D7B); Box(m+2,d-12,5,1,Slate);
            Dot(m+13,d-3,Mint);
            Box(c-4,d-1,15,3,Deep); Box(c-3,d,13,1,Slate);
            for(int i=0;i<13;i+=2) Dot(c-3+i,d,Light);
            Box(c,d+1,5,1,Steel); Dot(c+9,d+1,accent);
            Box(c+11,d,2,2,Steel); Dot(c+11,d,Light);
            if(!portrait) KeyLight(t,action);
            if(action!=5 && action!=11 && c>=19) Mug(c-10,d,clock);
        }
    }
}
