using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace HellMode {
    // All IDs below refer to the verified 0.2.2 Hell Mode templates.
    // Runtime and saved item IDs belong to the game, and are never edited.
    internal static class NightLoot {
        internal const string SourceHash="4A92AFA4E9A588116191D91422AE9E6436C212DE4D581810D631A2E0138084C8";
        const int Gear=0x10101000, Chest=0x10120000, Local=int.MinValue;
        internal static readonly string[] Names={"exanima01.rfc","exanima03.rfc","exanima05_sw.rfc","exanima08.rfc","exanima67.rfc"};
        static readonly int[] Starts={0x80e70,0x38594,0x96b64,0x8358aa,0x3fb83f};
        internal static readonly int[] Items={0x10f,0x4c4,0xe,0x142,0x153};
        static readonly string[] Models={"UHelmNVA1","CapArm_C","USplHelmA","UBMTHelmA","UWC2HelmA"};
        internal static int I(byte[] data,int at){return BitConverter.ToInt32(data,at);}
        static void Put(byte[] data,int at,int value){Buffer.BlockCopy(BitConverter.GetBytes(value),0,data,at,4);}
        static void Real(byte[] data,int at,float value){Buffer.BlockCopy(BitConverter.GetBytes(value),0,data,at,4);}
        static void Need(bool ok){if(!ok)throw new InvalidDataException("Unexpected Hell Mode loot layout. The original game is unchanged.");}
        internal static byte[] Slice(byte[] data,int start,int count){
            var part=new byte[count];Buffer.BlockCopy(data,start,part,0,count);return part;
        }
        static readonly char[] NullPadding = { '\0' };
        static string Field(byte[] data,int at){return Encoding.ASCII.GetString(data,at,16).TrimEnd(NullPadding);}
        sealed class Entry {
            internal int Id,Kind,At,Size;
            internal byte[] Bytes;
        }
        internal sealed class Level {
            readonly byte[] data;
            readonly int start, end, body, first, after;
            readonly List<Entry> rows=new List<Entry>();
            readonly int oldCount;
            int next;
            readonly List<byte[]> placed=new List<byte[]>();
            internal Level(byte[] raw,int index){
                data=raw;start=Starts[index];
                Need(I(data,start-8)==0xdbc0 && I(data,start)==0xdbdb && ((uint)I(data,start+8)>>16)==0xdbac);
                int size=I(data,start+12);
                Need(size>16&&size%16==0);
                body=start+16+size;end=start+8+I(data,start+4);after=start+I(data,start-4);
                Need(body<end&&end<after&&after<data.Length&&I(data,end)==0xdbcd&&I(data,after)==unchecked((int)0xcac00001));
                first=end+8+I(data,end+4);
                Need(I(data,first)==0xdbce&&first+8+I(data,first+4)==after);
                oldCount=size/16-1;
                for(int i=0;i<oldCount;i++){
                    int pos=start+16+i*16;
                    int id=I(data,pos),off=body+I(data,pos+8),length=I(data,pos+12);
                    Need(id>next&&off>=body&&length>0&&off+length<=end);
                    rows.Add(new Entry{Id=id,Kind=I(data,pos+4),At=off,Size=length});next=id;
                }
            }
            internal int MaxId {get{return next;}}
            internal int WorldCount {get{return I(data,first+8);}}
            internal byte[] Row(int id,int kind){
                var e=rows.Single(x=>x.Id==id);Need(e.Kind==kind);
                return e.Bytes==null?Slice(data,e.At,e.Size):(byte[])e.Bytes.Clone();
            }
            internal void Set(int id,byte[] bytes){rows.Single(x=>x.Id==id).Bytes=bytes;}
            internal int Add(int kind,byte[] bytes){
                rows.Add(new Entry{Id=++next,Kind=kind,Bytes=(byte[])bytes.Clone()});return Local|next;
            }
            internal int CountPlacement(int id){
                int n=0,i=first+12;
                for(int j=0;j<WorldCount;j++){
                    Need(i+76<=after && I(data,i)==0xdb01 && I(data,i+4)>=68);
                    if(I(data,i+8)==id)n++;
                    i+=8+I(data,i+4);
                }
                Need(i==after);return n;
            }
            internal void Place(int id,float x,float y,float z,bool modern){
                var entry=new byte[modern?76:92];
                Put(entry,0,0xdb01);Put(entry,4,entry.Length-8);Put(entry,8,id);
                Real(entry,20,1);Real(entry,36,1);Real(entry,52,1);
                Real(entry,56,x);Real(entry,60,y);Real(entry,64,z);
                if(!modern){Put(entry,76,0x3de0ec00);Put(entry,80,8);}
                placed.Add(entry);
            }
            internal byte[] Build(){
                // Keep object IDs and the untouched data region intact, including
                // padding, aliases and out-of-order records in late-game levels.
                int extraTable=16*(rows.Count-oldCount);
                var result=new MemoryStream();
                result.Write(data,0,start+16);
                result.Write(new byte[16*(rows.Count+1)],0,16*(rows.Count+1));
                int payload=(int)result.Position;
                result.Write(data,body,end-body);
                foreach(var e in rows){
                    if(e.Bytes==null)continue;
                    if(e.At!=0&&e.Size==e.Bytes.Length){
                        long back=result.Position;
                        result.Position=payload+e.At-body;
                        result.Write(e.Bytes,0,e.Bytes.Length);result.Position=back;
                    }else{
                        e.At=body+(int)result.Position-payload;e.Size=e.Bytes.Length;
                        result.Write(e.Bytes,0,e.Size);
                    }
                }
                int added=(int)result.Position-end;
                result.Write(data,end,after-end);
                int extraWorld=0;
                foreach(var world in placed){result.Write(world,0,world.Length);extraWorld+=world.Length;}
                result.Write(data,after,data.Length-after);
                byte[] output=result.ToArray();
                Put(output,start-4,I(data,start-4)+added+extraWorld);
                Put(output,start+4,I(data,start+4)+added);
                Put(output,start+12,I(data,start+12)+extraTable);
                for(int i=0;i<rows.Count;i++){
                    int pos=start+16+i*16;var e=rows[i];
                    Put(output,pos,e.Id);Put(output,pos+4,e.Kind);Put(output,pos+8,e.At-body);Put(output,pos+12,e.Size);
                }
                Put(output,first+added+4,I(data,first+4)+extraWorld);
                Put(output,first+added+8,WorldCount+placed.Count);
                return output;
            }
        }
        static byte[] BaseGear(byte[] db){
            int off=8+I(db,4);
            for(int i=8;i<off-16;i+=16){
                if(I(db,i)!=Items[0])continue;
                Need(I(db,i+4)==Gear&&I(db,i+12)==636);
                byte[] gear=Slice(db,off+I(db,i+8),636);
                Put(gear,28,Items[0]);Put(gear,60,Local);Put(gear,64,Local);
                return gear;
            }
            throw new InvalidDataException("The night vision helmet definition is missing.");
        }
        static byte[] Extend(byte[] box,List<int> ids,bool clear){
            int count=I(box,108);
            Need(I(box,80)==0x20000&&box.Length==112+count*12&&I(box,84)==box.Length-80);
            if(clear)count=0;
            int length=112+(count+ids.Count)*12;
            var output=new byte[length];Buffer.BlockCopy(box,0,output,0,112+count*12);
            Put(output,84,length-80);Put(output,108,count+ids.Count);
            for(int j=0;j<ids.Count;j++){
                int pos=112+(count+j)*12;
                Put(output,pos,ids[j]);
                int x=(j%2==0?-1:1)*1190, y=(j<2?-1:1)*950;
                if(!clear){x=(j-1)*2000;y=2150;}
                Put(output,pos+8,(x&65535)|(y<<16));
            }
            return output;
        }
        internal static void Modify(Dictionary<string,byte[]> files,int copies){
            Need(copies>=1&&copies<=3);
            var levels=Names.Select((key,index)=>new Level(files[key],index)).ToArray();
            var box=levels[0].Row(0x2d1,Chest);
            Need(Field(box,40)=="Strongbox A02"&&I(box,28)==0x25e);
            for(int ix=0;ix<levels.Length;ix++){
                var map=levels[ix];
                var item=ix==0?BaseGear(files["objdb.rdb"]):map.Row(Items[ix],Gear);
                Need(item.Length==636&&Field(item,40)==Models[ix]&&I(item,620)==1);
                var extras=new List<int>();
                for(int j=0;j<copies;j++)extras.Add(map.Add(Gear,item));
                if(ix==1||ix==3){
                    int id=ix==1?0x4c3:0x1c;
                    var existing=map.Row(id,Chest);
                    Need(map.CountPlacement(Local|id)==1&&I(existing,ix==1?112:136)==(Local|Items[ix]));
                    map.Set(id,Extend(existing,extras,false));
                }else if(ix==2){
                    // Change only the winning entry. The same roll awards one box
                    // with the original helmet and copies, never one per candidate.
                    var table=map.Row(13,0x10100200);
                    Need(Field(table,8)=="Sewer Specials"&&I(table,120)==(Local|Items[ix]));
                    var inside=new List<int>{Local|Items[ix]};inside.AddRange(extras);
                    int prize=map.Add(Chest,Extend(box,inside,true));
                    Put(table,120,prize);map.Set(13,table);
                }else{
                    int cache=map.Add(Chest,Extend(box,extras,true));
                    if(ix==0){
                        Need(map.CountPlacement(Items[0])==1);
                        // Beside the pedestal. Keep the loose helmet untouched.
                        map.Place(cache,-2423,38,-7050,false);
                    }else{
                        // On the table at the Shaper's starting position.
                        // The Shaper keeps the original helmet equipped.
                        map.Place(cache,-18212,-406,3620,true);
                    }
                }
            }
            for(int ix=0;ix<levels.Length;ix++){
                var raw=levels[ix].Build();
                var check=new Level(raw,ix);
                Need(check.MaxId==levels[ix].MaxId);
                check.CountPlacement(0);
                files[Names[ix]]=raw;
            }
        }
        static byte[] Read(Stream s,int length){
            byte[] b=new byte[length];int got=0;
            while(got<length){int n=s.Read(b,got,length-got);if(n==0)throw new EndOfStreamException();got+=n;}
            return b;
        }
        internal static Dictionary<string,byte[]> Parts(Stream file,out byte[] header){
            file.Position=0;
            var top=Read(file,8);Need(I(top,0)==unchecked((int)0xafbf0c01)&&I(top,4)==261*32);
            file.Position=0;header=Read(file,8+I(top,4));
            var files=new Dictionary<string,byte[]>();
            for(int i=8;i<header.Length;i+=32){
                string name=Field(header,i);
                if(name!="objdb.rdb"&&!Names.Contains(name))continue;
                file.Position=header.Length+I(header,i+16);files.Add(name,Read(file,I(header,i+20)));
            }
            Need(files.Count==6);return files;
        }
        internal static void Build(string original,string output,int copies){
            using(var file=File.OpenRead(original)){
                Need(GameLink.Matches(original,SourceHash));
                byte[] header;var files=Parts(file,out header);
                Modify(files,copies);
                using(var dst=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    dst.Position=header.Length;
                    var ordered=Enumerable.Range(0,261).Select(i=>8+i*32).OrderBy(i=>I(header,i+16)).ToArray();
                    byte[] buf=new byte[1024*1024];file.Position=header.Length;
                    foreach(int i in ordered){
                        int length=I(header,i+20);
                        Need(file.Position==header.Length+I(header,i+16));
                        Put(header,i+16,checked((int)dst.Position-header.Length));
                        byte[] replacement;
                        if(files.TryGetValue(Field(header,i),out replacement)){
                            dst.Write(replacement,0,replacement.Length);Put(header,i+20,replacement.Length);
                            file.Position+=length;
                        }else{
                            while(length>0){
                                int n=file.Read(buf,0,Math.Min(buf.Length,length));if(n==0)throw new EndOfStreamException();
                                dst.Write(buf,0,n);length-=n;
                            }
                        }
                    }
                    Need(file.Position==file.Length);
                    dst.Position=0;dst.Write(header,0,header.Length);dst.Flush(true);
                }
            }
        }
    }
}
