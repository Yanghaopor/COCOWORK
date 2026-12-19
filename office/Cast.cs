namespace Coco {
    using System;
    using System.IO;
    using System.Linq;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;

    internal sealed class Actor {
        public string Name, Nick, Role, Command, Route;
        public char Key;
        public int Number, Style;
        public int[,] Sprite;
        public int Coat, Edge;
        public static readonly string[] Traits = { L.T("严谨"), L.T("好奇"), L.T("直率"), L.T("沉稳"), L.T("风趣"), L.T("细心") };

        static int[,] ReadPixels(string[] lines, int start, Dictionary<char, int> colors) {
            var pixels = new int[10,16];
            for (int y = 0; y < 10; y++) {
                string row = lines[start+y];
                if (row.Length != 16) throw new InvalidDataException(L.T("角色点阵宽度不正确：") + row);
                for (int x = 0; x < 16; x++)
                    pixels[y,x] = row[x] == '.' ? -1 : colors[row[x]];
            }
            return pixels;
        }

        public static List<Actor> Load(string root) {
            string[] catalog = File.ReadAllLines(Path.Combine(root,"staff.txt"));
            var people = new List<Actor>();
            for (int n = 0; n < catalog.Length; n++) {
                if (!catalog[n].StartsWith("@|")) continue;
                string[] fields = catalog[n].Split('|');
                char key = fields[1][0];
                var id = fields[3].Split('·');
                var palette = new Dictionary<char,int>();
                foreach (Match m in Regex.Matches(catalog[n+1],@"(\w)=(\d+);(\d+);(\d+)")) {
                    int rgb = int.Parse(m.Groups[2].Value)*65536 + int.Parse(m.Groups[3].Value)*256 + int.Parse(m.Groups[4].Value);
                    palette.Add(m.Groups[1].Value[0],rgb);
                }
                int[,] sprite = ReadPixels(catalog,n+2,palette);
                people.Add(new Actor { Key=key, Name=fields[2], Nick=L.T(id[0].Trim()), Role=L.T(id[1].Trim()),
                    Command=fields[4], Route=fields[5],
                    Sprite=sprite, Coat=palette['a'], Edge=palette.ContainsKey('b') ? palette['b'] :
                        palette.ContainsKey('s') ? palette['s'] : palette['a'],
                    Style=people.Count%6 });
            }
            if (new string(people.Select(p=>p.Key).ToArray())!="123456789ABCDEFG") throw new InvalidDataException(L.T("staff.txt 需要有 16 位候选人"));
            return people;
        }

        internal Actor AsEmployee(Employee p){
            var copy=(Actor)MemberwiseClone();
            copy.Number=p.Id;copy.Name=p.Name;copy.Role=p.Title;
            int style=Array.IndexOf(Traits,p.Trait);
            if(style>=0)copy.Style=style;
            return copy;
        }
        public static List<Actor> Hired(List<Actor> catalog, string home) {
            var roster = new List<Actor>();
            if (!Directory.Exists(home)) return roster;
            foreach (var directory in Directory.GetDirectories(home)) {
                if (File.Exists(Path.Combine(directory,"departed.txt"))) continue;
                int number;
                string path = Path.Combine(directory, "profile.txt");
                if (!int.TryParse(Path.GetFileName(directory),out number) || number < 1 || !File.Exists(path))
                    throw new InvalidDataException(L.T("员工档案目录异常，无法排座。"));
                string identity = File.ReadAllText(path).Trim();
                if (!Regex.IsMatch(identity, @"^[1-9A-G]\.[1-6]$"))
                    throw new InvalidDataException(L.T("员工档案格式错误，工号 ") + number);
                var copy = (Actor)catalog.Single(p => p.Key==identity[0]).MemberwiseClone();
                copy.Number = number;
                copy.Style = identity[2]-'1';
                roster.Add(copy);
            }
            return roster.OrderBy(p=>p.Number).ToList();
        }
    }
}
