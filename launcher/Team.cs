using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace HellMode {
    // Host saves identify the co-op bodies even while their owners are away.
    // UEMM's normal roster lines also cover guests and newly joined players.
    internal sealed class Team {
        internal sealed class Slot { public string key {get;set;} public int slot {get;set;} public int char_id {get;set;} }
        internal sealed class Book { public Slot current {get;set;} public Slot[] bindings {get;set;} }
        readonly string profile, logHint;
        readonly long logFrom;
        readonly DateTime started;
        internal const int Host = 0x40000001;
        readonly HashSet<int> bound = new HashSet<int>();
        readonly HashSet<int> connected = new HashSet<int>();
        string activeLog="";
        long cursor;
        DateTime written;
        int owner;
        string suffix="";
        internal Team(string root,DateTime start,string hint=null,long from=0){
            profile=Path.GetFullPath(Path.Combine(root,"Profile","ExanimaCoop"));
            logHint=hint;
            logFrom=Math.Max(0,from);
            started=start.ToUniversalTime().AddSeconds(-3);
        }
        internal static Team ForGame(string root,DateTime start){
            long from;
            long.TryParse(Environment.GetEnvironmentVariable("HELLMODE_HUD_FROM"),out from);
            return new Team(root,start,Environment.GetEnvironmentVariable("HELLMODE_HUD_LOG"),from);
        }
        // Use only a role-specific UEMM save folder immediately under this profile.
        // Never allow an arbitrary path from the environment to select a file.
        internal string LogFile(bool host,out bool exact){
            string role=host?"HostSaves":"ClientSaves";
            exact=false;
            if(!String.IsNullOrEmpty(logHint)){
                var match=Regex.Match(logHint,@"(?:^|[\\/])("+role+@"(?:-instance[0-9]{1,2})?)[\\/]Exanima[\\/]exanima-coop\.log\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
                if(match.Success){
                    string expected=Path.Combine(profile,match.Groups[1].Value,"Exanima","exanima-coop.log");
                    if(String.Equals(expected,logHint,StringComparison.OrdinalIgnoreCase)){
                        exact=true;
                        return expected;
                    }
                }
            }
            return Path.Combine(profile,role,"Exanima","exanima-coop.log");
        }
        internal static bool Story(int id){return (id & unchecked((int)0xc0000000)) == 0x40000000 && id!=0x40000000;}
        internal bool OnRoster(int local,int id){return owner==local && connected.Contains(id);}
        internal bool Includes(int local,int id){
            return id!=local && Story(id) && (id==Host || bound.Contains(id) || OnRoster(local,id));
        }
        internal int Priority(int id) { return id==Host ? 0 : (connected.Contains(id)?1:2); }
        internal void ReadBindings(string data) {
            var book=new JavaScriptSerializer().Deserialize<Book>(data);
            bound.Clear();
            if(book==null||book.current==null||String.IsNullOrEmpty(book.current.key)||book.bindings==null)return;
            foreach(var x in book.bindings)
                if(x!=null&&x.key==book.current.key&&x.slot==book.current.slot&&Story(x.char_id))bound.Add(x.char_id);
        }
        static readonly Regex remote=new Regex(@"\[\s*""0[xX]([a-fA-F0-9]{8})""\s*,\s*\d+\s*,");
        static readonly Regex self=new Regex(@"""self""\s*:\s*""0[xX]([a-fA-F0-9]{8})""");
        static readonly Regex players=new Regex(@"""players""\s*:\s*\[");
        internal void ReadLine(string line) {
            if(line.Contains("::bodies: bodies: story LOAD started")||line.Contains("::multiinst: save folder:")){
                owner=0;connected.Clear();return;
            }
            if(!line.Contains("::shadowsim::pair:"))return;
            Match m=self.Match(line), list=players.Match(line);
            if(!m.Success||!list.Success)return;
            int from=list.Index+list.Length,depth=1,end=from;
            bool quoted=false;
            for(;end<line.Length;end++){
                char ch=line[end];
                if(quoted&&ch=='\\'){end++;continue;}
                if(ch=='"')quoted=!quoted;
                if(quoted)continue;
                if(ch=='[')depth++;
                if(ch==']'&&--depth==0)break;
            }
            if(depth!=0)return;
            owner=Convert.ToInt32(m.Groups[1].Value,16);
            connected.Clear();
            foreach(Match f in remote.Matches(line.Substring(from,end-from))) {
                int id=Convert.ToInt32(f.Groups[1].Value,16);
                if(Story(id))connected.Add(id);
            }
        }
        static FileStream Shared(string file){return new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);}
        void ReadChanges(string log,long offset) {
            DateTime stamp=File.GetLastWriteTimeUtc(log);
            if(log==activeLog && written==stamp && new FileInfo(log).Length==cursor)return;
            using(var input=Shared(log)){
                if(log!=activeLog||input.Length<cursor){
                    cursor=log!=activeLog && offset<=input.Length?offset:0;
                    suffix="";connected.Clear();owner=0;activeLog=log;
                }
                if(input.Length-cursor>4194304){cursor=input.Length-4194304;suffix="";}
                input.Position=cursor;
                using(var reader=new StreamReader(input,Encoding.UTF8,false,16384)){
                    string data=suffix+reader.ReadToEnd();
                    cursor=input.Position;
                    int start=0,end;
                    while((end=data.IndexOf('\n',start))>=0){
                        if(end-start<65536 && (data.IndexOf("::shadowsim::pair:",start,end-start,StringComparison.Ordinal)>=0
                            ||data.IndexOf("::bodies: bodies: story LOAD",start,end-start,StringComparison.Ordinal)>=0
                            ||data.IndexOf("::multiinst: save folder:",start,end-start,StringComparison.Ordinal)>=0))
                            ReadLine(data.Substring(start,end-start));
                        start=end+1;
                    }
                    suffix=data.Length-start>65536?"":data.Substring(start);
                    written=stamp;
                }
            }
        }
        internal void Refresh(bool host) {
            bound.Clear();
            bool exact;
            string log=LogFile(host,out exact);
            string hostDir=Path.GetDirectoryName(log);
            try{
                if(host){
                    using(var input=Shared(Path.Combine(hostDir,"coop-bindings.json")))
                    using(var reader=new StreamReader(input))
                        if(input.Length<=2097152)ReadBindings(reader.ReadToEnd());
                }
            }catch(Exception){bound.Clear();}
            try{
                if(File.Exists(log)&&(exact||File.GetLastWriteTimeUtc(log)>=started))
                    ReadChanges(log,exact?logFrom:0);
                else{owner=0;connected.Clear();activeLog="";}
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
