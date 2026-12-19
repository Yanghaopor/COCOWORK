namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.Text;

    internal sealed class Label {
        public int X,Y,Color,Back;
        public string Value;
        public bool Bold;
    }

    internal sealed class Screen {
        public readonly int Width,Height;
        public readonly int[,] Pixels;
        public readonly List<Label> Text = new List<Label>();
        public const int Night=UI.Canvas, Panel=UI.Panel, Selected=UI.Selected,
            Gray=UI.Dim, Focus=UI.Text, Secondary=UI.Hint;

        public Screen(int width,int height) {
            Width=width; Height=height;
            Pixels=new int[Height*2,Width];
            Fill(0,0,Width,Height,Night);
        }
        public void Fill(int x,int y,int columns,int rows,int color) {
            for(int i=y*2;i<(y+rows)*2;i++)
                for(int j=x;j<x+columns;j++) Pixels[i,j]=color;
        }

        // Positions in a terminal are cells, not UTF-16 code units.
        public static int Cells(int cp) {
            if (cp<0x300) return 1;
            if ((cp>=0x300 && cp<=0x36F) || (cp>=0xFE00 && cp<=0xFE0F) || cp==0x200D) return 0;
            if (cp>=0x1100 && (cp<=0x115F || cp==0x2329 || cp==0x232A ||
                (cp>=0x2E80 && cp<=0xA4CF && cp!=0x303F) || (cp>=0xAC00 && cp<=0xD7A3) ||
                (cp>=0xF900 && cp<=0xFAFF) || (cp>=0xFE10 && cp<=0xFE19) ||
                (cp>=0xFE30 && cp<=0xFE6F) || (cp>=0xFF01 && cp<=0xFF60) ||
                (cp>=0xFFE0 && cp<=0xFFE6) || (cp>=0x1F300 && cp<=0x1FAFF) ||
                (cp>=0x20000 && cp<=0x3FFFD))) return 2;
            return 1;
        }
        public static int Length(string value) {
            int length=0;
            for(int i=0;i<value.Length;i++){
                if(char.IsSurrogatePair(value,i)){length+=Cells(char.ConvertToUtf32(value,i));i++;}
                else length+=Cells(value[i]);
            }
            return length;
        }
        public void Write(int x,int y,string value,int fg,int bg,bool bold=false) {
            if (x<0 || y<0 || y>=Height || x+Length(value)>Width)
                throw new ArgumentOutOfRangeException("value",value);
            Text.Add(new Label{X=x,Y=y,Color=fg,Back=bg,Value=value,Bold=bold});
        }

        public void Blit(Scene scene,int left,int top,int scale) {
            var source=scene.Image;
            for(int y=0;y<source.GetLength(0)*scale;y++)
                for(int x=0;x<source.GetLength(1)*scale;x++)
                    Pixels[top*2+y,left+x]=source[y/scale,x/scale];
        }
    }

    // The terminal receives only changed pixel runs and complete rows for label changes, assembled before each write.
    internal sealed class Painter {
        readonly Dictionary<int,string> rgb=new Dictionary<int,string>();
        Screen previous;
        string Color(int color) {
            string value;
            if (!rgb.TryGetValue(color,out value)) {
                value=(color>>16)+";"+((color>>8)&255)+";"+(color&255)+"m";
                rgb.Add(color,value);
            }
            return value;
        }
        bool Changed(int row,int x,Screen screen) {
            return previous.Pixels[row*2,x]!=screen.Pixels[row*2,x] ||
                previous.Pixels[row*2+1,x]!=screen.Pixels[row*2+1,x];
        }

        bool SameLabels(int row,Screen screen) {
            int i=0,j=0;
            while(true) {
                while(i<previous.Text.Count && previous.Text[i].Y!=row) i++;
                while(j<screen.Text.Count && screen.Text[j].Y!=row) j++;
                if(i==previous.Text.Count || j==screen.Text.Count)
                    return i==previous.Text.Count && j==screen.Text.Count;
                var a=previous.Text[i++]; var b=screen.Text[j++];
                if(a.X!=b.X || a.Value!=b.Value || a.Color!=b.Color || a.Back!=b.Back || a.Bold!=b.Bold) return false;
            }
        }

        // A printable ANSI stream never clears or repositions the user's terminal.
        public string Print(Screen screen){
            var result=new StringBuilder();
            for(int y=0;y<screen.Height;y++){
                int fg=-1,bg=-1;
                var labels=screen.Text.FindAll(item=>item.Y==y);
                for(int x=0;x<screen.Width;){
                    var label=labels.Find(item=>item.X==x);
                    int a=label==null?screen.Pixels[y*2,x]:label.Color;
                    int b=label==null?screen.Pixels[y*2+1,x]:label.Back;
                    if(bg!=b){result.Append("\x1b[48;2;").Append(Color(b));bg=b;}
                    if(fg!=a && a!=b){result.Append("\x1b[38;2;").Append(Color(a));fg=a;}
                    if(label==null){result.Append(a==b?' ':'▀');x++;}
                    else {result.Append(label.Value);x+=Math.Max(1,Screen.Length(label.Value));}
                }
                result.AppendLine("\x1b[0m");
            }
            return result.ToString();
        }

        public string Diff(Screen screen) {
            var result=new StringBuilder();
            bool clear=previous==null || previous.Height!=screen.Height || previous.Width!=screen.Width;
            if(clear) result.Append("\x1b[0m\x1b[2J");
            for(int row=0;row<screen.Height;row++) {
                bool full=clear || !SameLabels(row,screen);
                bool painted=false;
                int fg=-1,bg=-1;
                for(int x=0;x<screen.Width;) {
                    if(!full && !Changed(row,x,screen)) {x++; continue;}
                    painted=true;
                    result.Append("\x1b[").Append(row+1).Append(';').Append(x+1).Append('H');
                    do {
                        int a=screen.Pixels[2*row,x], b=screen.Pixels[2*row+1,x];
                        if(b!=bg) {result.Append("\x1b[48;2;").Append(Color(b));bg=b;}
                        if(a==b) result.Append(' ');
                        else {
                            if(fg!=a){result.Append("\x1b[38;2;").Append(Color(a));fg=a;}
                            result.Append('▀');
                        }
                        x++;
                    } while(x<screen.Width && (full || Changed(row,x,screen)));
                }
                if(!painted) continue;
                foreach(var label in screen.Text) if(label.Y==row) {
                    if(label.Bold)result.Append("\x1b[1m");
                    result.Append("\x1b[").Append(label.X+1).Append("G\x1b[48;2;").Append(Color(label.Back))
                        .Append("\x1b[38;2;").Append(Color(label.Color)).Append(label.Value);
                    if(label.Bold)result.Append("\x1b[22m");
                }
            }
            previous=screen;
            if(result.Length>0) result.Append("\x1b[0m");
            return result.ToString();
        }
    }
}
