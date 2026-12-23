using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;
namespace HellMode {
    // Host-only working directory. Never open a file in the original Game
    // directory for writing, even during a rebuild after a player-count change.
    internal static class NightGame {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern bool CreateHardLink(string dest,string src,IntPtr unused);
        [StructLayout(LayoutKind.Explicit,Size=52)]
        struct FileInfoNative {
            [FieldOffset(28)]internal uint Volume;
            [FieldOffset(44)]internal uint High;
            [FieldOffset(48)]internal uint Low;
        }
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool GetFileInformationByHandle(SafeFileHandle file,out FileInfoNative info);
        // Windows cannot ReplaceFile a hard link with another name for itself.
        // Detect shared archives by file identity, including after a reinstall.
        static bool Shared(string original,string cached){
            if(!File.Exists(cached))return false;
            if((File.GetAttributes(cached)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Unexpected link in NightVision.");
            using(var a=File.OpenRead(original))
            using(var b=File.OpenRead(cached)){
                FileInfoNative x,y;
                return GetFileInformationByHandle(a.SafeFileHandle,out x)&&GetFileInformationByHandle(b.SafeFileHandle,out y)
                    &&x.Volume==y.Volume&&x.High==y.High&&x.Low==y.Low&&(x.High!=0||x.Low!=0);
            }
        }
        static string Folder(string parent,string name){
            string folder=Path.Combine(parent,name);
            Directory.CreateDirectory(folder);
            if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("NightVision cannot be a redirected directory.");
            return folder;
        }
        static void Install(string target,Action<string> build){
            string tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                build(tmp);
                if(File.Exists(target)){
                    if((File.GetAttributes(target)&FileAttributes.ReparsePoint)!=0)
                        throw new IOException("Unexpected link in NightVision.");
                    File.Replace(tmp,target,null);
                }else File.Move(tmp,target);
            }catch(IOException e){
                throw new IOException("Cannot prepare "+Path.GetFileName(target)+". "+e.Message,e);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        static void Copy(string from,string to,string name,bool optional=false){
            string source=Path.Combine(from,name);
            if(optional&&!File.Exists(source))return;
            Install(Path.Combine(to,name),tmp=>File.Copy(source,tmp));
        }
        internal static void Archive(string file,string target){
            if(Shared(file,target))return;
            // Only immutable archives are shared. A replacement is always
            // a new directory entry, never an in-place write through a link.
            Install(target,tmp=>{
                if(!CreateHardLink(tmp,file,IntPtr.Zero))File.Copy(file,tmp);
            });
        }
        internal static void Prepare(string root,int players){
            if(players<2||players>4)throw new ArgumentOutOfRangeException("players");
            bool first;
            using(var guard=new Mutex(true,@"Local\HellModeNightVision032",out first)){
                if(!first||Process.GetProcessesByName("Exanima").Length!=0)
                    throw new InvalidOperationException("Close the running game before preparing night vision gear.");
                string source=Path.Combine(root,"Game");
                string game=Folder(Folder(root,"NightVision"),"Game");
                if(Directory.Exists(Path.Combine(game,"Userdata")))
                    throw new IOException("Move the Userdata folder out of NightVision\\Game before hosting.");
                Install(Path.Combine(game,"Resource.rpk"),tmp=>NightLoot.Build(Path.Combine(source,"Resource.rpk"),tmp,players-1));
                foreach(string file in Directory.GetFiles(source,"*.rpk")){
                    string name=Path.GetFileName(file);
                    if(String.Equals(name,"Resource.rpk",StringComparison.OrdinalIgnoreCase))continue;
                    Archive(file,Path.Combine(game,name));
                }
                foreach(string name in new[]{"Exanima.exe","Exanima.rfp","OpenAL64.dll","steam_api64.dll","winmm.dll"})
                    Copy(source,game,name);
                Copy(source,game,"oalsoft.ini",true);
                string mods=Folder(Folder(game,"mods"),"exanima-coop");
                string original=Path.Combine(source,"mods","exanima-coop");
                Copy(original,mods,"exanima_coop.dll");
                Copy(original,mods,"install.json",true);
            }
        }
    }
}
