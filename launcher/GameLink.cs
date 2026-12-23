using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace HellMode {
    internal interface IGameView {
        bool Read(long address,byte[] data);
        long Ptr(long address);
    }
    // Layout only applies to the Steam build used by the 0.2.2 installer.
    internal sealed class GameLink : IDisposable, IGameView {
        internal const string ExeHash="AF9033C7857565DDF2E842A486B0A158B32375A8F95E18B69F4E171B919B6F70";
        internal readonly Process Game;
        internal readonly long Base;
        readonly IntPtr handle;
        [DllImport("kernel32.dll", SetLastError=true)]
        static extern IntPtr OpenProcess(int access, bool inherit, int id);
        [DllImport("kernel32.dll")]
        static extern bool ReadProcessMemory(IntPtr h, IntPtr ptr, [Out] byte[] data, IntPtr size, out IntPtr count);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        internal static bool Matches(string path,string hash) {
            using(var input=File.OpenRead(path))
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","")==hash;
        }
        internal GameLink(Process p,string root) {
            Game=p;
            var mod=p.MainModule;
            var target=Path.GetFullPath(Path.Combine(root,"Game","Exanima.exe"));
            if(!String.Equals(target,mod.FileName,StringComparison.OrdinalIgnoreCase)||!Matches(target,ExeHash))
                throw new InvalidDataException("This version needs the supported Exanima executable in the selected co-op folder.");
            Base=mod.BaseAddress.ToInt64();
            handle=OpenProcess(0x1010,false,p.Id); // query limited information + VM_READ only
            if(handle==IntPtr.Zero)throw new UnauthorizedAccessException("Cannot read the co-op game.");
        }
        public void Dispose(){CloseHandle(handle);Game.Dispose();}
        public bool Read(long address, byte[] data) {
            IntPtr got;
            return address>=65536 && address<=0x7fffffffffffL-data.Length &&
                ReadProcessMemory(handle,(IntPtr)address,data,(IntPtr)data.Length,out got)&&got.ToInt64()==data.Length;
        }
        readonly byte[] word=new byte[8];
        public long Ptr(long address){return Read(address,word)?BitConverter.ToInt64(word,0):0;}
    }
}
