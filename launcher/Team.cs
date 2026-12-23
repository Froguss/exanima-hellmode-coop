using System;
using System.IO;
using System.Linq;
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
        readonly string profile;
        readonly DateTime started;
        internal const int Host = 0x40000001;
        readonly HashSet<int> bound = new HashSet<int>();
        readonly HashSet<int> connected = new HashSet<int>();
        string activeLog="";
        long cursor;
        DateTime written;
        int owner;
        string suffix="";
        internal Team(string root,DateTime start){
            profile=Path.Combine(root,"Profile","ExanimaCoop");
            started=start.ToUniversalTime().AddSeconds(-3);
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
        static readonly Regex remote=new Regex(@"\[""0x([a-fA-F0-9]{8})"",\s*\d+,");
        static readonly Regex self=new Regex(@"""self"":""0x([a-fA-F0-9]{8})""");
        internal void ReadLine(string line) {
            if(line.Contains("::bodies: bodies: story LOAD started")||line.Contains("::multiinst: save folder:")){
                owner=0;connected.Clear();return;
            }
            if(!line.Contains("::shadowsim::pair:"))return;
            int from=line.IndexOf(@"""players"":[",StringComparison.Ordinal);
            if(from<0)return;
            int to=line.IndexOf(@"],""pc"":",from,StringComparison.Ordinal);
            if(to<0)return;
            Match m=self.Match(line);
            if(!m.Success)return;
            owner=Convert.ToInt32(m.Groups[1].Value,16);
            connected.Clear();
            foreach(Match f in remote.Matches(line.Substring(from,to-from))) {
                int id=Convert.ToInt32(f.Groups[1].Value,16);
                if(Story(id))connected.Add(id);
            }
        }
        static FileStream Shared(string file){return new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);}
        void ReadChanges(string log) {
            DateTime stamp=File.GetLastWriteTimeUtc(log);
            if(log==activeLog && written==stamp)return;
            using(var input=Shared(log)){
                if(log!=activeLog||input.Length<cursor){
                    cursor=0;suffix="";connected.Clear();owner=0;activeLog=log;
                }
                if(input.Length-cursor>4194304){cursor=input.Length-4194304;suffix="";}
                input.Position=cursor;
                using(var reader=new StreamReader(input,Encoding.UTF8,false,16384)){
                    string data=suffix+reader.ReadToEnd();
                    cursor=input.Position;
                    int start=0,end;
                    while((end=data.IndexOf('\n',start))>=0){
                        if(end-start<65536 && (data.IndexOf("::shadowsim::pair: shadow-",start,end-start,StringComparison.Ordinal)>=0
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
        internal void Refresh(int local,bool host) {
            bound.Clear();
            string hostDir=Path.Combine(profile,"HostSaves","Exanima");
            try{
                if(host){
                    using(var input=Shared(Path.Combine(hostDir,"coop-bindings.json")))
                    using(var reader=new StreamReader(input))
                        if(input.Length<=2097152)ReadBindings(reader.ReadToEnd());
                }
            }catch(Exception){bound.Clear();}
            try{
                string log=host?Path.Combine(hostDir,"exanima-coop.log"):Directory.EnumerateFiles(profile,"exanima-coop.log",SearchOption.AllDirectories)
                    .Where(f=>!f.StartsWith(hostDir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
                if(log!=null&&File.GetLastWriteTimeUtc(log)>=started)ReadChanges(log);
                if(owner!=local)connected.Clear();
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
