using System;
using System.IO;
using System.Text;

namespace DScursor
{
    internal sealed class Preferences
    {
        public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DScursor");
        public static readonly string FileName=Path.Combine(Folder,"settings.txt");
        static readonly string PreviousFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RiceFishTide","settings.txt");
        public const int Follow=0,Fixed=1,Free=2;
        public int Coat,Size=1,Toy,Mode;
        public System.Drawing.Point? Anchor;
        public bool Following { get { return Mode==Follow; } }
        public bool Laser=true,Economy;
        public static readonly string[] Sizes={"小","中","大"};
        public float Scale { get { return Size==0?.57f:Size==1?.81f:1.18f; } }
        static int ReadIndex(string s,int max,int fallback) {
            int value;
            return int.TryParse(s,out value) && value>=0 && value<max?value:fallback;
        }
        public static Preferences LoadCurrent() {
            return Read(FileName,PreviousFile);
        }
        public static Preferences Read(string path,string previousPath=null) {
            // On first launch Companion saves to the new location, leaving the previous file intact.
            if(previousPath!=null && !File.Exists(path) && File.Exists(previousPath)) path=previousPath;
            var prefs=new Preferences();
            try {
                foreach(string line in File.ReadAllLines(path)) {
                    var kv=line.Split('='); if(kv.Length!=2) continue;
                    switch(kv[0]) {
                        case "coat": prefs.Coat=ReadIndex(kv[1],WhalePet.Coats.Length,0); break;
                        case "size": prefs.Size=ReadIndex(kv[1],Sizes.Length,1); break;
                        case "toy": prefs.Toy=ReadIndex(kv[1],ToyArt.Count,0); break;
                        case "mode": prefs.Mode=ReadIndex(kv[1],3,Follow); break;
                        case "anchor":
                            var xy=kv[1].Split(','); int x,y;
                            if(xy.Length==2 && int.TryParse(xy[0],out x) && int.TryParse(xy[1],out y) &&
                                Math.Abs((long)x)<1000000 && Math.Abs((long)y)<1000000) prefs.Anchor=new System.Drawing.Point(x,y);
                            break;
                        case "laser": prefs.Laser=kv[1]!="0"; break;
                        case "economy": prefs.Economy=kv[1]=="1"; break;
                    }
                }
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
            return prefs;
        }
        public bool Save(string path) {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path+".new",new string[]{"coat="+Coat,"size="+Size,"toy="+Toy,
                    "mode="+Mode,"anchor="+(Anchor.HasValue?Anchor.Value.X+","+Anchor.Value.Y:""),
                    "laser="+(Laser?1:0),"economy="+(Economy?1:0)},new UTF8Encoding(false));
                if(File.Exists(path)) File.Replace(path+".new",path,null);
                else File.Move(path+".new",path);
                return true;
            } catch(IOException) { return false; } catch(UnauthorizedAccessException) { return false; }
        }
    }
}
