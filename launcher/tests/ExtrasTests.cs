using System;
using System.IO;
using System.Diagnostics;
namespace HellMode {
    internal static class ExtrasTests {
        static int Main(string[] args) {
            if(args.Length!=2)throw new ArgumentException("Pass the installation directory and the test source path.");
            string working=Path.Combine(Path.GetTempPath(),"Hell Mode Extras "+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(working);
            string result=Path.Combine(working,"Result.txt");
            string exe=Path.Combine(working,"Test 'with spaces'","Start-Hellmode-Coop.exe");
            var info=Launcher.Prepare(working,exe);
            info.FileName=Path.Combine(Path.GetFullPath(args[0]),"UEMM","Exanima Co-op.exe");
            info.WorkingDirectory=Path.GetDirectoryName(info.FileName);
            info.EnvironmentVariables["TEST_BINARY"]=exe;
            info.EnvironmentVariables["TEST_GAME_PATH"]=Path.Combine(working,"Game");
            info.EnvironmentVariables["TEST_RESULT"]=result;
            info.EnvironmentVariables["TEST_SOURCE_PROFILE"]=Path.Combine(Path.GetFullPath(args[0]),"Profile","ExanimaCoop","launcher.json");
            info.WindowStyle=ProcessWindowStyle.Hidden;
            Directory.CreateDirectory(info.EnvironmentVariables["APPDATA"]);
            string script=Launcher.Script();
            string test=script.Substring(0,script.IndexOf("if __name__",StringComparison.Ordinal))+File.ReadAllText(args[1]).Trim().Replace("\r\n","\n");
            if(test.Contains("\""))throw new Exception("Unexpected quote in test.");
            info.Arguments=info.Arguments.Replace(script,test);
            using(var proc=Process.Start(info)){
                if(!proc.WaitForExit(20000))throw new TimeoutException("The launcher test timed out.");
                if(!File.Exists(result))throw new Exception("No launcher result: "+proc.ExitCode);
                string data=File.ReadAllText(result);
                Console.WriteLine(data);
                return proc.ExitCode==0&&data.StartsWith("PASS:")?0:1;
            }
        }
    }
}
