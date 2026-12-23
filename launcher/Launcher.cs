using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace HellMode {
    // Leave the installed UEMM files, installation data and Steam settings alone.
    internal static class Launcher {
        internal static string Script(){
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("PartyExtras.py")){
                if(stream==null)throw new InvalidDataException("Missing Party Frames launcher module.");
                using(var reader=new StreamReader(stream))return reader.ReadToEnd().Trim().Replace("\r\n","\n");
            }
        }
        internal static ProcessStartInfo Prepare(string root, string binary){
            string game=Path.Combine(root,"Game");
            string exe=Path.Combine(root,"UEMM","Exanima Co-op.exe");
            string script=Script();
            // The only code is the fixed module shipped in this assembly.
            // Paths are separate arguments and never interpolated into Python.
            if(script.IndexOf('"')>=0||binary.IndexOf('"')>=0||game.IndexOf('"')>=0)
                throw new InvalidDataException("Invalid launcher arguments.");
            var info=new ProcessStartInfo(exe,"-B -c \""+script+"\" \""+binary+"\" --game-dir \""+game+"\"");
            info.WorkingDirectory=Path.GetDirectoryName(exe);
            info.UseShellExecute=false;
            info.EnvironmentVariables["APPDATA"]=Path.Combine(root,"Profile");
            return info;
        }
        internal static void Open(string root, string binary){
            var start=Prepare(root,binary);
            string game=Path.Combine(root,"Game");
            foreach(string file in new[]{start.FileName,Path.Combine(game,"Exanima.exe"),Path.Combine(game,"HellmodeObjlib.rpk"),
                Path.Combine(game,"HellmodeTex.rpk"),Path.Combine(game,"Resource.rpk"),Path.Combine(game,"Exanima.rfp"),
                Path.Combine(root,@"UEMM\gui\exanima_coop_gui\app.py")})
                if(!File.Exists(file))throw new FileNotFoundException("Place this launcher in the Hell Mode Co-op folder. Missing file: "+file);
            if(Directory.Exists(Path.Combine(game,"Userdata")))
                throw new InvalidOperationException("UEMM cannot isolate saves while Game\\Userdata exists.");
            if(Process.GetProcessesByName("Exanima").Length>0||Process.GetProcessesByName("Exanima Co-op").Length>0)
                throw new InvalidOperationException("Close the running game and UEMM before opening another launcher.");
            Directory.CreateDirectory(start.EnvironmentVariables["APPDATA"]);
            using(var child=Process.Start(start)){
                if(child==null)throw new InvalidOperationException("Could not open UEMM.");
            }
        }
    }
}
