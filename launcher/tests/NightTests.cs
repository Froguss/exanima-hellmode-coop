using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HellMode {
    internal static class NightTests {
        static void Check(bool yes){if(!yes)throw new Exception("Night vision loot check failed.");}
        static int Read(byte[] bytes,int pos){return BitConverter.ToInt32(bytes,pos);}
        static void Verify(Dictionary<string,byte[]> original,Dictionary<string,byte[]> updated,int count){
            for(int ix=0;ix<5;ix++){
                var key=NightLoot.Names[ix];
                var before=new NightLoot.Level(original[key],ix);
                var after=new NightLoot.Level(updated[key],ix);
                bool loose=ix==0||ix==4, old=ix==1||ix==3;
                int box=old?(ix==1?0x4c3:0x1c):after.MaxId;
                Check(after.MaxId==before.MaxId+count+(old?0:1));
                Check(after.WorldCount==before.WorldCount+(loose?1:0));
                if(loose||old)Check(after.CountPlacement(int.MinValue|box)==1);
                if(ix==0)Check(after.CountPlacement(0x10f)==1);
                if(ix==2)Check(Read(after.Row(13,0x10100200),120)==(int.MinValue|box));
                var contents=after.Row(box,0x10120000);
                int existing=old?Read(before.Row(box,0x10120000),108):ix==2?1:0;
                Check(Read(contents,108)==existing+count);
                if(ix==2)Check(Read(contents,112)==(int.MinValue|14));
                if(old)Check(contents.Skip(112).Take(existing*12).SequenceEqual(before.Row(box,0x10120000).Skip(112)));
                for(int i=0;i<count;i++){
                    int id=Read(contents,112+12*(i+existing));
                    Check(id==(int.MinValue|(before.MaxId+1+i)));
                    var gear=after.Row(id&int.MaxValue,0x10101000);
                    Check(Read(gear,620)==1);
                    if(ix>0)Check(gear.SequenceEqual(before.Row(NightLoot.Items[ix],0x10101000)));
                    else Check(Read(gear,28)==0x10f);
                }
            }
        }
        static void CheckRelaunch(){
            string dir=Path.Combine(Path.GetTempPath(),"NightVision-"+Guid.NewGuid().ToString("N"));
            string a=Path.Combine(dir,"original.rpk"),b=Path.Combine(dir,"cache.rpk");
            Directory.CreateDirectory(dir);
            try{
                File.WriteAllText(a,"first");
                NightGame.Archive(a,b);
                NightGame.Archive(a,b);
                Check(File.ReadAllText(b)=="first");
                File.Delete(a);
                File.WriteAllText(a,"other");
                NightGame.Archive(a,b);
                Check(File.ReadAllText(b)=="other");
                File.Delete(b);
                Check(File.ReadAllText(a)=="other");
                Console.WriteLine("PASS: repeat preparation and replacement of a shared archive.");
            }finally{
                File.Delete(a);File.Delete(b);Directory.Delete(dir);
            }
        }
        static int Main(string[] args){
            string path=Path.Combine(args[0],"Game","Resource.rpk");
            string tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".rpk");
            try{
                CheckRelaunch();
                byte[] h;
                Dictionary<string,byte[]> originals;
                using(var f=File.OpenRead(path))originals=NightLoot.Parts(f,out h);
                for(int n=1;n<=3;n++){
                    var changed=new Dictionary<string,byte[]>(originals);
                    NightLoot.Modify(changed,n);
                    Verify(originals,changed,n);
                    Console.WriteLine("PASS: {0} players, five sets, original drops, distinct IDs and placements.",n+1);
                }
                NightLoot.Build(path,tmp,3);
                using(var f=File.OpenRead(tmp))Verify(originals,NightLoot.Parts(f,out h),3);
                Check(GameLink.Matches(path,NightLoot.SourceHash));
                Console.WriteLine("PASS: archive round-trip and untouched source.");
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
}
