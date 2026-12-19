namespace Coco {
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading;

    // A short, pitched gesture per syllable. The data is pronunciation only:
    // every sample, including the consonant transients, is synthesized locally.
    internal sealed class VoiceFx {
        public const int Rate=24000;
        public static readonly string[] Modes={L.T("关闭"),L.T("聊天"),L.T("聊天和邮件")};
        public static readonly string[] Names={L.T("随工号分配"),L.T("暖木"),L.T("汽水"),L.T("像素"),L.T("星铃"),L.T("电台"),L.T("绵云"),L.T("静音")};
        readonly Dictionary<string,string> readings=new Dictionary<string,string>(StringComparer.Ordinal);
        readonly Dictionary<char,int> longest=new Dictionary<char,int>();
        public VoiceFx(string root){
            string path=Path.Combine(root,"company","voice","readings.tsv.gz");
            using(var file=File.OpenRead(path))
            using(var unzip=new GZipStream(file,CompressionMode.Decompress))
            using(var reader=new StreamReader(unzip,Encoding.UTF8)){
                string s;while((s=reader.ReadLine())!=null){
                    int i=s.IndexOf('\t');
                    if(i<1 || i>=s.Length-1)throw new InvalidDataException(L.T("拟声读音表损坏。"));
                    Add(s.Substring(0,i),s.Substring(i+1));
                }
            }
            Add("重做","chong2 zuo4");Add("重构","chong2 gou4");Add("重跑","chong2 pao3");
            Add("重试","chong2 shi4");Add("重启","chong2 qi3");Add("重写","chong2 xie3");
            Add("代码行","dai4 ma3 hang2");Add("行号","hang2 hao4");Add("逐行","zhu2 hang2");
            Add("回调","hui2 diao4");Add("调试","tiao2 shi4");Add("调用","diao4 yong4");
        }
        void Add(string token,string code){
            readings[token]=code;
            int count;
            if(!longest.TryGetValue(token[0],out count) || count<token.Length)longest[token[0]]=token.Length;
        }
        static readonly string[] digits={"ling2","yi1","er4","san1","si4","wu3","liu4","qi1","ba1","jiu3"};
        internal IEnumerable<string> Pronounce(string text){
            for(int i=0;i<text.Length;){
                char ch=char.ToLowerInvariant(text[i]);
                if(ch>='a' && ch<='z'){
                    yield return ch.ToString()+("aeiou".IndexOf(ch)<0?"aeiou"[(ch-'a')%5].ToString():"")+"5";
                    i++;continue;
                }
                if(ch>='0' && ch<='9'){yield return digits[ch-'0'];i++;continue;}
                int len;
                if(longest.TryGetValue(ch,out len)){
                    string phrase=null;
                    for(len=Math.Min(len,text.Length-i);len>0;len--)
                        if(readings.TryGetValue(text.Substring(i,len),out phrase))break;
                    if(len>0){
                        foreach(string s in phrase.Split(' '))yield return s;
                        i+=len;continue;
                    }
                }
                if("。.!！?？…\n".IndexOf(ch)>=0)yield return "?？".IndexOf(ch)>=0?"?":"!！".IndexOf(ch)>=0?"!":".";
                else if("，,、；;：:—".IndexOf(ch)>=0)yield return ",";
                else if(char.IsWhiteSpace(ch))yield return " ";
                i+=char.IsSurrogatePair(text,i)?2:1;
            }
        }
        public static int Select(int employee,int voice){
            return voice>0 && voice<Names.Length?voice:1+(Math.Max(1,employee)-1)%(Names.Length-2);
        }
        static readonly double[] pitches={0,207,348,266,392,177,303};
        static readonly double[] speed={0,0.93,1.09,1.18,1.02,0.96,0.89};
        static readonly double[] throat={0,0.88,1.22,1.04,1.28,0.95,1.11};
        const double Tau=Math.PI*2;
        static double Square(double x){return x*x;}
        static double Peak(double x){return 1/(1+x*x);}
        public static double Contour(int tone,double t){
            switch(tone){
                case 1:return 2.3-0.45*t;
                case 2:return -1.8+5.1*t*t;
                case 3:return -3.7+18*Square(t-0.43);
                case 4:return 3.8-7.2*t;
                default:return 0.4-1.6*t;
            }
        }
        static double[] Spectrum(string syllable,double pitch,int voice){
            double f1=780,f2=1400;
            if(syllable.Contains("a")){f1=870;f2=1390;}
            else if(syllable.Contains("o")){f1=510;f2=950;}
            else if(syllable.Contains("e")){f1=560;f2=1840;}
            else if(syllable.Contains("i")){f1=370;f2=2410;}
            else if(syllable.Contains("u") || syllable.Contains("v")){f1=345;f2=880;}
            // Resonant clusters over a harmonic source give the sound a mouth-like colour.
            var a=new double[17];double power=0;
            for(int h=1;h<a.Length;h++){
                double f=h*pitch/throat[voice];
                double amp=0.18/h+0.72*Peak((f-f1)/190)+0.42*Peak((f-f2)/240)+0.16*Peak((f-2900)/330);
                if(voice==3)amp=h%2==1?amp*0.82+0.49/h:amp*0.13;
                if(voice==4)amp=amp*0.5+(h==1?0.7:h==2?0.3:0);
                if(voice==5)amp*=h<3?0.34:1.19;
                if(voice==1 || voice==6)amp/=1+f/2100;
                if(h==1)amp+=0.35;
                a[h]=amp;power+=amp*amp;
            }
            for(int h=1;h<a.Length;h++)a[h]/=Math.Sqrt(power);
            return a;
        }
        internal sealed class Clip {
            public byte[] Wav;
            public int Duration;
            public int[] Peaks;
        }
        public Clip Render(int employee,int style,string mood,string text,int volume,int seconds,CancellationToken cancel){
            int voice=Select(employee,style);
            if(voice==Names.Length-1 || volume<=0)return null;
            bool mad=mood=="生气" || mood=="不爽",happy=mood=="开心",tired=mood=="疲惫";
            double intensity=mad?1.2:tired?0.73:happy?1.06:1;
            double tempo=speed[voice]*(mad?1.19:tired?0.78:happy?1.09:1);
            double baseHz=pitches[voice]*(1+((employee*17)%19-9)*0.006)*(mad?1.12:tired?0.91:happy?1.07:1);
            var random=new Random(unchecked(employee*1061+voice*8999));
            var values=new List<short>();
            string shortText=Company.Cut(text,2000);
            shortText=Regex.Replace(shortText,@"(?s)\x60\x60\x60.*?(\x60\x60\x60|$)|https?://\S+"," ");
            var tokens=new List<string>(Pronounce(shortText));
            int cap=Math.Max(1,Math.Min(seconds,45))*Rate,spoken=0,pause=0;
            double gain=UI.Limit(volume,0,100)*0.0078;
            for(int i=0;i<tokens.Count && values.Count<cap;i++){
                cancel.ThrowIfCancellationRequested();
                string s=tokens[i];
                if(s.Length<2){
                    pause=Math.Max(pause,s==" "?24:s==","?105:184);
                    continue;
                }
                if(spoken!=0){
                    int gap=(int)(Rate*(Math.Max(7,pause)/1000.0)/tempo);
                    if(values.Count+gap>cap)break;
                    for(int j=0;j<gap;j++)values.Add(0);
                }
                int tone=s[s.Length-1]-'0';
                string next=i+1<tokens.Count?tokens[i+1]:".";
                bool end=next.Length==1 && next!=" ";
                double stress=(spoken%4==0 || pause>50?1.09:0.96)*(end?1.12:1);
                pause=0;
                double ms=(tone==5?66:tone==3?102:85)*(0.91+random.NextDouble()*0.18)*(end?1.33:1)/tempo;
                int count=(int)(ms*Rate/1000);
                if(values.Count+count>cap)break;
                double pitch=baseHz*Math.Pow(2,(0.9*Math.Sin(1.91*spoken)+random.NextDouble()-0.5)/12);
                double[] spectrum=Spectrum(s,pitch,voice);
                char initial=s[0];
                bool hiss="fhsxczjq".IndexOf(initial)>=0;
                bool stop="bpdktgzjcq".IndexOf(initial)>=0;
                bool nasal="mnlr".IndexOf(initial)>=0;
                double onset=hiss?0.22:stop?0.13:nasal?0.18:0.08;
                double articulation=(initial-'a')*0.011;
                double phase=0,previous=0,low=0;
                for(int j=0;j<count;j++){
                    double t=(double)j/count,u=Math.Min(1,t/onset);
                    double accent=next=="?"?3.7*t*t:next=="!"?1.8-2*t:next=="."?-1.15*t:0;
                    double path=Contour(tone,t)+accent+(articulation-0.14)*8*(1-u)+
                        (happy?0.7:0.25)*Math.Sin(Tau*1.4*t);
                    if(voice==3)path=Math.Round(path*1.8)/1.8;
                    double hz=pitch*Math.Pow(2,path/12);
                    phase+=Tau*hz/Rate;
                    double first=Math.Sin(phase),twice=2*Math.Cos(phase),prev=0,cur=first,wave=0;
                    for(int h=1;h<spectrum.Length;h++){
                        wave+=spectrum[h]*cur;
                        double nextSine=twice*cur-prev;prev=cur;cur=nextSine;
                    }
                    double noise=random.NextDouble()*2-1;
                    low+=(0.21+articulation)*(noise-low);
                    double burst=hiss?(noise-previous)*0.41:stop?(noise-low)*0.51:low*0.24;
                    previous=noise;
                    wave=wave*(nasal?0.3+0.7*u:u)+first*(nasal?0.81:0.1)*(1-u);
                    wave+=burst*(1-u)+(voice==5?0.075:0.019)*low;
                    if(voice==4)wave+=Math.Sin(phase*2.016)*(1-t)*0.16;
                    double envelope=Math.Min(1,t*22)*Math.Min(1,(1-t)*4.1)*(1-0.19*t);
                    double sample=Math.Tanh(wave*intensity*0.89)*envelope*stress*gain;
                    values.Add((short)(sample*32767));
                }
                spoken++;
            }
            if(spoken==0)return null;
            const int block=Rate/25;
            int[] peaks=new int[(values.Count+block-1)/block];
            using(var ms=new MemoryStream())
            using(var writer=new BinaryWriter(ms)){
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+2*values.Count);
                writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);
                writer.Write((short)1);writer.Write((short)1);writer.Write(Rate);writer.Write(2*Rate);
                writer.Write((short)2);writer.Write((short)16);
                writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(2*values.Count);
                for(int i=0;i<values.Count;i++){
                    writer.Write(values[i]);
                    peaks[i/block]=Math.Max(peaks[i/block],Math.Abs((int)values[i]));
                }
                return new Clip{Wav=ms.ToArray(),Duration=(int)(1000L*values.Count/Rate),Peaks=peaks};
            }
        }
    }
}
