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
[assembly: AssemblyInformationalVersion("0.3.2-alpha+net48.1")]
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
        readonly ToolStripMenuItem enabled=new ToolStripMenuItem("Show party frames"){Checked=true,CheckOnClick=true};
        readonly ToolStripMenuItem alwaysVisible=new ToolStripMenuItem("Always visible"){CheckOnClick=true};
        readonly ToolStripMenuItem portraits=new ToolStripMenuItem("Use teammate inventory portraits"){Checked=true,CheckOnClick=true};
        GameLink game;
        Session session;
        System.Threading.Mutex guard;
        Rectangle headRegion;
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
                string exe=Path.Combine(target,"Game","Exanima.exe");
                string mod=Path.Combine(target,@"Game\mods\exanima-coop\exanima_coop.dll");
                if(!File.Exists(exe)||!File.Exists(mod)||
                   !File.Exists(Path.Combine(target,@"Game\HellmodeObjlib.rpk"))||
                   !GameLink.Matches(exe,GameLink.ExeHash)||!GameLink.Matches(mod,PluginHash))
                   throw new InvalidDataException("Choose a complete Hell Mode Co-op 0.2.2 installation with UEMM 0.7.1 and Exanima 0.9.5.2g.");
                using(var context=new Start(folder,target,args[1]=="host",requested))Application.Run(context);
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
            alwaysVisible.Checked=Environment.GetEnvironmentVariable("HELLMODE_HUD_ALWAYS")=="1";
            menu.Items.Add(enabled);menu.Items.Add(alwaysVisible);menu.Items.Add(portraits);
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
            if(text=="Game in background")return;
            // Only the latest state. No character names, images or log excerpts.
            try{File.WriteAllText(Path.Combine(root,"PartyFrames-status.txt"),
                DateTime.UtcNow.ToString("u")+" "+(host?"host":"join")+" "+text);}
            catch(IOException){}catch(UnauthorizedAccessException){}
            Trace(text);
        }
        void ClearPhotos(){
            foreach(var image in heads.Values)image.Dispose();
            heads.Clear();revision++;
        }
        void Capture(IntPtr hwnd,Rectangle screen,long now){
            headRegion=Rectangle.Empty;
            if(!portraits.Checked)return;
            Rectangle rect;Member peer=session.Inventory(screen.Size,out rect);
            if(peer==null){panel="";return;}
            headRegion=rect;
            rect.Offset(screen.Location);
            string key=peer.Key+rect.ToString();
            if(panel!=key){panel=key;captureAt=now+300;return;}
            if(now<captureAt)return;
            captureAt=now+125;
            var head=Window.Thumbnail(hwnd,rect);
            if(head==null)return;
            if(heads.Count>=24&&!heads.ContainsKey(peer.Key))ClearPhotos();
            Bitmap old;if(heads.TryGetValue(peer.Key,out old))old.Dispose();
            heads[peer.Key]=head;
            revision++;
            Trace("Inventory head "+peer.Name+" "+rect.Size);
        }
        void Tick(object sender,EventArgs args){
            try{
                if(game==null){
                    if(clock.Elapsed.TotalSeconds>120){State("Game window timeout");ExitThread();return;}
                    var p=Find(gameRoot,"Exanima","Game",pid);
                    if(p==null && pid!=0 && clock.Elapsed.TotalSeconds>5)
                        p=Find(gameRoot,"Exanima","Game",0);
                    if(p==null){State("Waiting for game process");return;}
                    if(p.MainWindowHandle==IntPtr.Zero){p.Dispose();State("Waiting for window");return;}
                    // One HUD per actual game process. A previous game or the host
                    // must never suppress the overlay for a new client process.
                    bool first;
                    guard=new System.Threading.Mutex(false,@"Local\HellmodePartyFrames032-"+p.Id,out first);
                    if(!first){p.Dispose();ExitThread();return;}
                    game=new GameLink(p,gameRoot);
                    session=new Session(game,root);
                    Trace("Connected host="+host);
                }
                if(game.Game.HasExited){ExitThread();return;}
                IntPtr hwnd;Rectangle rect;
                if(!enabled.Checked||!Window.Active(game.Game.Id,out hwnd,out rect)){
                    panel="";view.Hide();timer.Interval=180;State(enabled.Checked?"Game in background":"Disabled");return;
                }
                long now=clock.ElapsedMilliseconds;
                session.Step(now,host);
                if(session.ResetPortraits){panel="";ClearPhotos();}
                var members=session.Members;
                timer.Interval=session.Combat?65:130;
                Capture(hwnd,rect,now);
                if(!ShouldDisplay(session.Combat,alwaysVisible.Checked,members.Count)){
                    if(view.Visible)view.Hide();
                    State(members.Count==0?session.Status:(panel!=""?"Inventory portrait":"Out of combat ("+members.Count+")"));
                    return;
                }
                float scale=Math.Min(1.65f,Math.Max(.73f,Math.Min(rect.Height/1080f,rect.Width/1450f)));
                Point offset=Placement(rect.Size,headRegion,members.Count,scale);
                string signature=revision+" "+rect+" "+offset+" "+String.Join("|",members.Select(m=>m.Key+":"+m.HasVitals+":"+m.HasFocus+":"+(int)(m.Life*400)+","+(int)(m.Endurance*400)+","+(int)(m.Focus*400)+","+(int)(m.Capacity*400)));
                if(!view.Visible||signature!=previous){
                    var anchor=new Point(rect.X+offset.X,rect.Y+offset.Y);
                    using(var frame=Faceplate.Draw(members,heads,scale))view.PaintLayer(frame,anchor);
                    previous=signature;
                    Trace("Draw "+signature);
                }
                if(members.All(m=>!m.HasVitals)){State("Party visible, waiting for vitals");return;}
                State((session.Combat?"In combat (":"Party visible (")+members.Count+")");
            }catch(Exception e){
                view.Hide();Trace(e.ToString());timer.Stop();
                if(game==null||!game.Game.HasExited)MessageBox.Show("Party Frames stopped. "+e.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
                ExitThread();
            }
        }
        internal static bool ShouldDisplay(bool combat,bool always,int count){
            return count>0 && (combat||always);
        }
        internal static Point Placement(Size window,Rectangle head,int count,float scale){
            int x=(int)(15*scale), y=(int)(19*scale);
            int width=(int)Math.Ceiling(Faceplate.Width*scale);
            int height=(int)Math.Ceiling(Faceplate.Step*count*scale);
            // Move the overlay out of the inventory crop before refreshing the portrait.
            if(!head.IsEmpty&&head.IntersectsWith(new Rectangle(x,y,width,height)))
                x=Math.Max(x,window.Width-width-x);
            return new Point(x,y);
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                timer.Dispose();tray.Visible=false;tray.Dispose();menu.Dispose();view.Dispose();
                ClearPhotos();if(game!=null)game.Dispose();
                if(guard!=null)guard.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
