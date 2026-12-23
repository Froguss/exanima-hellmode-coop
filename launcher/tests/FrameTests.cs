using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
namespace HellMode {
    internal static class FrameTests {
        static int total;
        static void Test(bool pass,string description){
            if(!pass)throw new Exception("FAIL "+description);
            total++;
        }
        const int Host=Team.Host, A=Host+2, B=Host+3, C=Host+4;
        static string Line(int local,params int[] ids){
            return "INFO  exanima_coop::shadowsim::pair: shadow-pair-near {\"self\":\"0x"+local.ToString("x8")+
                "\",\"players\":["+String.Join(",",ids.Select((id,i)=>"[\"0x"+id.ToString("x8")+"\","+i+",false,true]"))+
                "],\"pc\":\"client\"}";
        }
        // Small, deterministic game view. Never touches a running game or saves.
        sealed class Sample : IGameView {
            internal const long Base=0x100000,World=0x20000,List=0x30000;
            internal const long Guest=0x40000,Leader=0x50000,Other=0x60000;
            internal const long Gui=0x80000,Pane=0x81000,Doll=0x82000;
            readonly byte[] bytes=new byte[0x600000];
            public bool Read(long address,byte[] result){
                if(address<0||address>bytes.Length-result.Length)return false;
                Array.Copy(bytes,address,result,0,result.Length);return true;
            }
            public long Ptr(long address){return BitConverter.ToInt64(bytes,(int)address);}
            internal void Put(long address,long value){BitConverter.GetBytes(value).CopyTo(bytes,address);}
            internal void SetFloat(long address,float value){BitConverter.GetBytes(value).CopyTo(bytes,address);}
            void Actor(long actor,int id,string name){
                long c=actor+0x2000;
                Put(actor,Base+0x31b4c8);Put(actor+0x10a0,c);Put(actor+0x10e8,World);
                Put(c,Base+0x311de8);Put(c+0x124,id);
                System.Text.Encoding.ASCII.GetBytes(name).CopyTo(bytes,c+12);
                SetFloat(actor+0x103c,.25f);SetFloat(actor+0xd5c,.2f);
                SetFloat(actor+0xd70,.1f);SetFloat(actor+0xd74,.25f);SetFloat(actor+0xd78,.5f);
            }
            internal Sample(){
                Put(Base+0x4f0830,Guest);Put(Base+0x4995c0,4);
                Put(World,Base+0x302038);Put(World+0x10c,3);Put(World+0x110,List);
                Put(List-8,3);Put(List,Guest);Put(List+8,Leader);Put(List+16,Other);
                Actor(Guest,A,"Guest");Actor(Leader,Host,"Ember");Actor(Other,B,"Scout");
                Put(Base+0x4997a0,Gui);Put(Gui+0xa8,1);Put(Gui+0xb0,Gui+0x400);
                Put(Gui+0x400,Pane);Put(Pane,Base+0x3174e8);Put(Pane+0x160,Leader);
                Put(Pane+0x158,Doll);Put(Doll,Base+0x317308);Put(Doll+0x2e8,Leader);
                Put(Doll+0x2d0,Leader+0x2000);Put(Pane+0x20,20);Put(Pane+0x24,5);
                Put(Pane+0x28,200);Put(Doll+0x2c,300);
            }
        }
        static void ClientSession(){
            string root=Path.Combine(Path.GetTempPath(),"Test HUD "+Guid.NewGuid().ToString("N"));
            string profile=Path.Combine(root,"Profile","ExanimaCoop");
            string client=Path.Combine(profile,"ClientSaves-instance2","Exanima","exanima-coop.log");
            string other=Path.Combine(profile,"ClientSaves","Exanima","exanima-coop.log");
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(client));
                Directory.CreateDirectory(Path.GetDirectoryName(other));
                File.WriteAllText(client,Line(A,B)+"\n");
                long offset=new FileInfo(client).Length;
                File.WriteAllText(other,Line(A,B)+"\n");
                var team=new Team(root,DateTime.Now,client,offset);
                bool exact;
                Test(team.LogFile(false,out exact)==client&&exact,"UEMM selects exact second client");
                team.LogFile(true,out exact);Test(!exact,"host cannot use client log");
                var rejected=new Team(root,DateTime.Now,client+"bad",offset);
                Test(rejected.LogFile(false,out exact)==other&&!exact,"reject invalid log filenames");
                var game=new Sample();
                var session=new Session(game,Sample.Base,team);
                session.Step(0,false);
                Test(session.Members.Count==1&&session.Members[0].Id==Host,"joining player sees host with no current roster");
                Test(!session.Combat&&session.Members[0].Name=="Ember","client outside combat");
                Test(session.Members[0].Life==.8f&&session.Members[0].HasFocus,"client meters");
                File.AppendAllText(client,Line(A,Host,B));
                session.Step(1000,false);
                Test(session.Members.Count==1,"incomplete log row cannot add a teammate");
                File.AppendAllText(client,"\n");
                session.Step(2000,false);
                Test(session.Members.Count==2&&session.Members[1].Id==B,"live guest roster after possession");
                game.Put(Sample.Guest+0x12fe,1);
                game.SetFloat(Sample.Leader+0x103c,0);
                session.Step(2100,false);
                Test(session.Combat&&session.Members.Count==2&&!session.Members[0].HasVitals,"delayed vitals retain frame");
                game.SetFloat(Sample.Leader+0x103c,.25f);
                game.SetFloat(Sample.Leader+0xd74,float.NaN);
                session.Step(2200,false);
                Test(session.Members[0].HasVitals&&!session.Members[0].HasFocus,"vitals recover without focus");
                Rectangle rect;var size=new Size(1600,900);
                var member=session.Inventory(size,out rect);
                Test(member!=null&&member.Id==Host&&rect.Width==52,"tracks host inventory panel");
                Test(Start.Placement(size,rect,2,1f).X>rect.Right,"avoid inventory overlap");
                game.Put(Sample.Gui+0xa8,0);
                Test(session.Inventory(size,out rect)==null&&rect.IsEmpty,"stop capturing when inventory closes");
                game.Put(Sample.Gui+0xa8,1);
                Test(session.Inventory(size,out rect)!=null,"reopen inventory");
                game.Put(Sample.Doll+0x2e8,Sample.Guest);
                Test(session.Inventory(size,out rect)==null,"do not capture another actor");
                game.Put(Sample.Other+0x10e8,0);
                session.Step(2300,false);
                Test(session.Members.Count==1,"other level filtered immediately");
                game.Put(Sample.Other+0x10e8,Sample.World);
                game.Put(Sample.Base+0x4f0830,Sample.Other);
                File.AppendAllText(client,Line(B,Host,A)+"\n");
                session.Step(2400,false);
                Test(session.ResetPortraits&&session.Members.Count==2&&session.Members[1].Id==A,"new possession swaps local character");
                File.WriteAllText(client,Line(B,Host)+"\n");
                session.Step(3400,false);
                Test(session.Members.Count==1&&session.Members[0].Id==Host,"rotated log clears peer");
                game.Put(Sample.Base+0x4f0830,0);
                session.Step(3550,false);
                Test(session.ResetPortraits&&session.Members.Count==0,"menu clears party and portraits");
            }finally{if(Directory.Exists(root))Directory.Delete(root,true);}
        }
        static void Main(string[] args){
            Test(!Start.ShouldDisplay(false,false,1),"hidden out of combat by default");
            Test(Start.ShouldDisplay(true,false,1),"combat displays teammates");
            Test(Start.ShouldDisplay(false,true,1),"always visible outside combat");
            Test(Start.ShouldDisplay(true,true,3),"always visible in combat");
            Test(!Start.ShouldDisplay(true,true,0),"empty party hidden");
            ClientSession();
            var t=new Team(".",DateTime.Now);
            Test(!t.Includes(Host,Host),"local excluded");
            Test(t.Includes(A,Host),"host visible to guest");
            Test(!t.Includes(Host,Host+1),"unbound story actor excluded");
            Test(!t.Includes(Host,unchecked((int)0x80000001)),"level NPC excluded");
            Test(!t.Includes(Host,0),"null ID");
            t.ReadLine(Line(Host,A,B,C));
            Test(t.Includes(Host,A)&&t.Includes(Host,B)&&t.Includes(Host,C),"four player party");
            t.ReadLine(Line(A,Host,B,C));
            Test(!t.Includes(A,A)&&t.Includes(A,B)&&t.Includes(A,C),"guest peers");
            Test(!t.Includes(Host,B),"identity change");
            t.ReadLine(@"::shadowsim::pair: client {""pc"":1, ""players"" : [ [ ""0x40000004"" , 1, false ] ], ""self"" : ""0x40000003""}");
            Test(t.OnRoster(A,B)&&!t.OnRoster(A,C),"spaced client roster with reordered keys");
            t.ReadLine(@"::shadowsim::pair: client {""self"":""0x40000003"",""players"":[");
            Test(t.OnRoster(A,B),"ignore partial roster");
            t.ReadLine(Line(A));
            Test(!t.Includes(A,B),"left party");
            t.ReadLine(Line(A,Host,B));
            t.ReadLine("INFO  exanima_coop::bodies: bodies: story LOAD started");
            Test(!t.Includes(A,B),"new level");
            t.ReadBindings(@"{""current"":{""slot"":2,""key"":""now""},""bindings"":[{""slot"":2,""key"":""now"",""char_id"":1073741827},{""slot"":1,""key"":""old"",""char_id"":1073741828},{""slot"":2,""key"":""old"",""char_id"":1073741829}]}");
            Test(t.Includes(Host,A)&&!t.Includes(Host,B)&&!t.Includes(Host,C),"only current campaign");
            t.ReadBindings("{}");Test(!t.Includes(Host,A),"clear old bindings");
            var m=new Member{Name="Alaric",Id=A};
            Test(m.Update(.25f,.2f,.1f,.15f,.4f)&&m.Life==.8f&&m.Endurance==.4f&&m.Focus==.15f&&m.Capacity==.4f,"three separate values");
            Test(m.Update(.25f,.25f,0,1,1)&&m.Life==1&&m.Endurance==0,"unconscious");
            Test(!m.Update(.25f,float.NaN,0,0,0)&&!m.Update(0,0,0,0,0),"reject invalid state");
            Test(m.Update(.25f,0,0,0,0)&&m.Life==0,"empty meters");
            Test(m.Update(.25f,.14f,.23f,1,1)&&m.Endurance==m.Life,"injury always limits gold");
            Test(m.Update(.25f,.009f,.003f,1,1)&&m.Life==0&&m.Endurance==0,"native minimum threshold");
            Test(m.Update(.25f,.2f,.1f,float.NaN,0)&&!m.HasFocus&&m.Life==.8f,"keep health without focus");
            Test(m.Update(.25f,.2f,.1f,.1f,.5f)&&m.HasFocus,"restore focus");
            var pictures=new Dictionary<string,Bitmap>();
            var rows=new List<Member>{m};
            for(int count=1;count<=3;count++){
                foreach(float scale in new[]{.73f,1f,1.35f,1.65f}){
                    using(var canvas=Faceplate.Draw(rows,pictures,scale)){
                        Test(canvas.Height==(int)Math.Ceiling(count*Faceplate.Step*scale),"row heights");
                        Test(canvas.GetPixel(0,0).A==0,"transparent edges");
                    }
                }
                rows.Add(new Member{Name="Long party name "+count,Id=A+count,Life=.76f,Endurance=.44f,Focus=.21f,Capacity=.62f});
            }
            m.Update(.25f,.20f,.1f,.15f,.4f);
            using(var tile=new Bitmap(100,100)){
                using(var g=Graphics.FromImage(tile))g.Clear(Color.Lime);
                pictures[m.Key]=tile;
                using(var canvas=Faceplate.Draw(new List<Member>{m},pictures,1f)){
                    Test(canvas.GetPixel(42,42).G>180,"portrait mapped");
                    Color gold=canvas.GetPixel(103,37),gap=canvas.GetPixel(177,37),injury=canvas.GetPixel(236,37);
                    Test(gold.G>gold.B*2&&gold.G>55,"gold on left");
                    Test(gap.G<gold.G*.6f&&gap.G>injury.G,"recoverable in the middle");
                    Test(injury.R>injury.G*4,"injury on right");
                    Test(canvas.GetPixel(88,60).B>canvas.GetPixel(88,60).R*2,"focus hue");
                    Test(canvas.GetPixel(195,60).B>canvas.GetPixel(195,60).G,"reserved focus");
                }
                foreach(var values in new[]{new[]{1f,1f},new[]{1f,.5f},new[]{.45f,.45f},new[]{.7f,0f},new[]{0f,0f}}){
                    m.Update(.25f,.25f*values[0],.25f*values[1],1f,1f);
                    using(var tile2=Faceplate.Draw(new List<Member>{m},pictures,1f)){
                        int bright=0,wound=0;
                        for(int x=82;x<258;x++){
                            var c=tile2.GetPixel(x,37);
                            if(c.G>55)bright++;
                            if(c.R>c.G*4&&c.R>50)wound++;
                        }
                        Test(Math.Abs(bright-Math.Max(0,177*values[1]-1))<2,"gold width");
                        Test(Math.Abs(wound-Math.Min(176,177*(1-values[0])))<2,"red width");
                    }
                }
            }
            if(args.Length==3){
                var h=new Team(".",DateTime.Now);
                h.ReadBindings(File.ReadAllText(args[0]));
                Test(h.Includes(Host,A),"actual campaign binding");
                foreach(string file in args.Skip(1)){
                    int count=0;
                    var parser=new Team(".",DateTime.Now);
                    foreach(string line in File.ReadLines(file)){
                        if(!line.Contains("::shadowsim::pair:")||!line.Contains("\"players\":["))continue;
                        parser.ReadLine(line);
                        if(line.Contains("\"self\":\"0x40000001\"")&&line.Contains("\"players\":[[\"0x40000003\"")){
                            Test(parser.OnRoster(Host,A)&&parser.Includes(Host,A),"host roster");count++;
                        }else if(line.Contains("\"self\":\"0x40000003\"")&&line.Contains("\"players\":[[\"0x40000001\"")){
                            Test(parser.OnRoster(A,Host)&&parser.Includes(A,Host)&&!parser.Includes(A,A),"guest roster");count++;
                        }
                    }
                    Test(count>0,"recorded roster lines");
                    Console.WriteLine("Verified "+count+" roster updates.");
                }
            }
            Console.WriteLine(total+" checks passed.");
        }
    }
}
