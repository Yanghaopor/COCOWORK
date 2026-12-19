namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    public static class TourTests {
        static void Check(bool ok,string label){
            if(!ok)throw new InvalidOperationException("Tour: "+label);
        }
        static Board View(Office office,int w,int h){
            return office.RenderView(w,h,k=>office.Key(k),null);
        }
        static bool Shows(Screen screen,string label){
            return screen.Text.Any(l=>l.Value==label);
        }
        static bool HasPartner(Screen screen,HashSet<int> coats,int fromRow,int toRow){
            // A label can list both partners while the stage shows only one.
            for(int y=fromRow*2;y<toRow*2;y++)
                for(int x=screen.Width*2/3;x<screen.Width;x++)
                    if(coats.Contains(screen.Pixels[y,x]))return true;
            return false;
        }
        static void Coverage(string root,string home,int w,int h,int pages,int rows){
            var office=new Office(root,home,"all");
            var coats=new HashSet<int>(Actor.Load(root).Select(a=>a.Coat));
            office.Key("T");office.Tick(0);office.Render(w,h);
            Check(office.ReelLength==pages,"unexpected page count at "+w+"x"+h);
            var labels=new HashSet<string>();
            for(int page=0;page<pages;page++){
                office.Tick(page*Scene.Cycle);
                var view=View(office,w,h);
                labels.UnionWith(view.Screen.Text.Select(l=>l.Value));
                if(!view.Screen.Text.Any(l=>Scene.Actions.Skip(Scene.LinkStart).Contains(l.Value)))continue;
                TerminalTests.Check(view,"duet "+w+"x"+h);
                int level=(h-2)/rows;
                for(int i=0;i<rows;i++)
                    Check(HasPartner(view.Screen,coats,1+i*level,(i+1)*level),"missing catcher at "+w+"x"+h+" page "+page+" row "+i);
            }
            Check(Scene.Actions.All(labels.Contains),"incomplete coverage at "+w+"x"+h);
        }
        static void ReceiverControls(string root,string home){
            foreach(string seat in new[]{"2","4"}){
                var office=new Office(root,home,"all");
                office.Key("T");office.Render(120,36);office.Key("P");office.Key(seat);
                string duet=Scene.Actions[Scene.Actions.Length-(seat=="2"?2:1)];
                office.Key("F");
                Check(office.Render(120,36).Text.Any(l=>l.Value.EndsWith("   "+duet,StringComparison.Ordinal)),"open picker from catcher "+seat);
                office.Key("Esc");office.Key("T");
                Check(Shows(office.Render(120,36),duet),"pin from catcher "+seat);
                office.Key("Space");
                var frozen=office.Render(70,24).Pixels;
                office.Tick(20);office.Tick(100);
                Check(frozen.Cast<int>().SequenceEqual(office.Render(70,24).Pixels.Cast<int>()),"pin while paused");
                office.Key(".");
                Check(!frozen.Cast<int>().SequenceEqual(office.Render(70,24).Pixels.Cast<int>()),"step a pinned duet");
            }
            var mouse=new Office(root,home,"all");
            mouse.Key("T");mouse.Render(120,36);mouse.Key("P");
            View(mouse,120,36).Click(90,6);
            Check(Shows(mouse.Render(120,36),Scene.Actions[Scene.Actions.Length-2]),"zoom by clicking catcher");
        }
        static void GallerySession(string root,string home){
            using(var gallery=new Gallery(root,home,"",null)){
                var first=gallery.Preview(false);
                first.Key("F");first.Key("5");first.Key("S");first.Key("Esc");first.Key("Q");
                gallery.Input("2");
                var second=gallery.Preview(false);
                second.Key("F");second.Key("8");
                Check(Shows(second.Render(120,36),Scene.Actions[Scene.CrittersStart]),"favorite lost on preview reopen");
            }
            using(var fresh=new Gallery(root,home,"",null)){
                var third=fresh.Preview(false);
                third.Key("F");third.Key("8");
                Check(!Shows(third.Render(120,36),Scene.Actions[Scene.CrittersStart]),"favorite leaked to another gallery");
            }
            Check(!File.Exists(Path.Combine(home,"company.json")),"gallery wrote a company ledger");
        }
        public static void Run(string root,string temp){
            string home=Path.Combine(temp,"tour-no-roster");
            Coverage(root,home,38,14,78,1);
            Coverage(root,home,70,36,39,2);
            Coverage(root,home,78,24,42,1);
            Coverage(root,home,120,36,21,2);
            ReceiverControls(root,home);
            GallerySession(root,home);
            Console.WriteLine("PASS: reel coverage, duet receivers, narrow stages and session favorites");
        }
    }
}
