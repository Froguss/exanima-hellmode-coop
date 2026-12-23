using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Reflection;
[assembly: AssemblyTitle("Hell Mode Co-op")]
[assembly: AssemblyVersion("0.3.2.0")]
[assembly: AssemblyInformationalVersion("0.3.2-alpha")]
namespace HellMode {
    internal sealed class Start : ApplicationContext {
        const string PluginHash="BC8DE6C160600855101647DD42720A05A5C827C63769BFAF8381763CE77B2540";
        const string Title="Hell Mode Co-op  •  Party Frames";
        readonly string root;
        readonly string gameRoot;
        readonly Timer timer=new Timer();
        readonly Window view=new Window();
        readonly NotifyIcon tray=new NotifyIcon();
        readonly ContextMenuStrip menu=new ContextMenuStrip();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Dictionary<string,Bitmap> heads=new Dictionary<string,Bitmap>();
        readonly ToolStripMenuItem enabled=new ToolStripMenuItem("Show party in combat"){Checked=true,CheckOnClick=true};
        readonly ToolStripMenuItem portraits=new ToolStripMenuItem("Use teammate inventory portraits"){Checked=true,CheckOnClick=true};
        GameLink game;
        Session session;
        string previous="",panel="";
        long captureAt;
        int revision;
        readonly bool host;
        readonly int pid;
        string status="";
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr type);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args){
            try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){SetProcessDPIAware();}
            Application.EnableVisualStyles();
            try{
                string folder=AppDomain.CurrentDomain.BaseDirectory;
                if(args.Length==0){Launcher.Open(folder,Application.ExecutablePath);return;}
                int requested;
                if(args[0]=="--night-vision"){
                    Environment.ExitCode=1;
                    if(args.Length!=2||!int.TryParse(args[1],out requested))return;
                    NightGame.Prepare(folder,requested);
                    Environment.ExitCode=0;return;
                }
                bool night=args.Length==4&&args[1]=="host"&&args[3]=="night";
                if((args.Length!=3&&!night)||args[0]!="--party-hud"||(args[1]!="host"&&args[1]!="join")||
                   !int.TryParse(args[2],out requested)||requested<0)return;
                string target=night?Path.Combine(folder,"NightVision"):folder;
                bool first;
                using(var guard=new System.Threading.Mutex(true,@"Local\HellmodePartyFrames030",out first)){
                    if(!first)return;
                    string exe=Path.Combine(target,"Game","Exanima.exe");
                    string mod=Path.Combine(target,@"Game\mods\exanima-coop\exanima_coop.dll");
                    if(!File.Exists(exe)||!File.Exists(mod)||
                       !File.Exists(Path.Combine(target,@"Game\HellmodeObjlib.rpk"))||
                       !GameLink.Matches(exe,GameLink.ExeHash)||!GameLink.Matches(mod,PluginHash))
                       throw new InvalidDataException("Choose a complete Hell Mode Co-op 0.2.2 installation with UEMM 0.7.1 and Exanima 0.9.5.2g.");
                    using(var context=new Start(folder,target,args[1]=="host",requested))Application.Run(context);
                }
            }catch(Exception ex){
                Environment.ExitCode=1;
                MessageBox.Show(ex.Message,args.Length>0&&args[0]=="--night-vision"?"Extra night vision gear":Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }
        static Process Find(string root,string name,string subdir,int target){
            string file=Path.GetFullPath(Path.Combine(root,subdir,name+".exe"));
            Process found=null;
            foreach(Process p in Process.GetProcessesByName(name)){
                try{
                    if(found==null && (target==0||target==p.Id) && String.Equals(p.MainModule.FileName,file,StringComparison.OrdinalIgnoreCase)){
                        found=p;continue;
                    }
                }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
                p.Dispose();
            }
            return found;
        }
        internal Start(string folder,string gameFolder,bool hosting,int target){
            root=folder;gameRoot=gameFolder;host=hosting;pid=target;
            menu.Items.Add(enabled);menu.Items.Add(portraits);
            portraits.CheckedChanged+=delegate{ClearPhotos();panel="";};
            menu.Items.Add("Clear session portraits",null,delegate{ClearPhotos();});
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit Party Frames",null,delegate{ExitThread();});
            tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application;
            tray.ContextMenuStrip=menu;
            State("Waiting for Exanima");tray.Visible=true;
            timer.Interval=350;timer.Tick+=Tick;timer.Start();
        }
        [Conditional("LAB")]
        void Trace(string data){File.AppendAllText(Path.Combine(root,"FrameTest.txt"),clock.ElapsedMilliseconds+" "+data+Environment.NewLine);}
        void State(string text){
            if(text==status)return;
            status=text;tray.Text="Party Frames | "+text;
            Trace(text);
        }
        void ClearPhotos(){
            foreach(var image in heads.Values)image.Dispose();
            heads.Clear();revision++;
        }
        void Capture(IntPtr hwnd,Rectangle screen,long now){
            if(!portraits.Checked)return;
            Rectangle rect;Member peer=session.Inventory(screen.Size,out rect);
            if(peer==null){panel="";return;}
            rect.Offset(screen.Location);
            string key=peer.Key+rect.ToString();
            if(panel!=key){panel=key;captureAt=now+550;return;}
            if(now<captureAt)return;
            captureAt=now+700;
            var head=Window.Thumbnail(hwnd,rect);
            if(head==null)return;
            if(heads.Count>=24)ClearPhotos();
            Bitmap old;if(heads.TryGetValue(peer.Key,out old))old.Dispose();
            heads[peer.Key]=head;
            revision++;captureAt=long.MaxValue;
            Trace("Inventory head "+peer.Name+" "+rect.Size);
        }
        void Tick(object sender,EventArgs args){
            try{
                if(game==null){
                    if(clock.Elapsed.TotalSeconds>90){ExitThread();return;}
                    var p=Find(gameRoot,"Exanima","Game",pid);
                    if(p==null){if(clock.Elapsed.TotalSeconds>10)ExitThread();return;}
                    if(!p.MainWindowTitle.Contains("UEMM")){p.Dispose();return;}
                    game=new GameLink(p,gameRoot);
                    session=new Session(game,root);
                    Trace("Connected host="+host);
                }
                if(game.Game.HasExited){ExitThread();return;}
                IntPtr hwnd;Rectangle rect;
                if(!enabled.Checked||!Window.Active(game.Game.Id,out hwnd,out rect)){
                    view.Hide();timer.Interval=180;State(enabled.Checked?"Game in background":"Disabled");return;
                }
                long now=clock.ElapsedMilliseconds;
                session.Step(now,host);
                var members=session.Members;
                timer.Interval=session.Combat?65:145;
                Capture(hwnd,rect,now);
                if(!session.Combat||members.Count==0){
                    if(view.Visible)view.Hide();
                    State(members.Count==0?"Waiting for party":"Out of combat ("+members.Count+")");
                    return;
                }
                float scale=Math.Min(1.65f,Math.Max(.73f,Math.Min(rect.Height/1080f,rect.Width/1450f)));
                string signature=revision+" "+rect+" "+String.Join("|",members.Select(m=>m.Key+":"+(int)(m.Life*400)+","+(int)(m.Endurance*400)+","+(int)(m.Focus*400)+","+(int)(m.Capacity*400)));
                if(!view.Visible||signature!=previous){
                    var anchor=new Point(rect.X+(int)(15*scale),rect.Y+(int)(19*scale));
                    using(var frame=Faceplate.Draw(members,heads,scale))view.PaintLayer(frame,anchor);
                    previous=signature;
                    Trace("Draw "+signature);
                }
                State("In combat ("+members.Count+")");
            }catch(Exception e){
                view.Hide();Trace(e.ToString());timer.Stop();
                if(game==null||!game.Game.HasExited)MessageBox.Show("Party Frames stopped. "+e.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
                ExitThread();
            }
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                timer.Dispose();tray.Visible=false;tray.Dispose();menu.Dispose();view.Dispose();
                ClearPhotos();if(game!=null)game.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
