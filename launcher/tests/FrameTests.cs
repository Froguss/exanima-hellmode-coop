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
        static void Main(string[] args){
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
