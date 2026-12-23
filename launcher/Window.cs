using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HellMode {
    internal sealed class Window : Form {
        [StructLayout(LayoutKind.Sequential)]
        struct Box { public int left,top,right,bottom; }
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        struct Blend {public byte op,flags,opacity,alpha;}
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Box r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point p);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h,IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dc,ref Point pos,ref Size size,
            IntPtr source,ref Point start,int key,ref Blend blend,int flags);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int size,uint flags);
        internal Window(){
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
            StartPosition=FormStartPosition.Manual;Text="Hell Mode party frames";AutoScaleMode=AutoScaleMode.None;
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {get{
            var opt=base.CreateParams;
            opt.ExStyle|=0x80000|0x20|0x80|0x8000000; // layered, click-through, tool, no activation
            return opt;
        }}
        protected override void WndProc(ref Message m){
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;} // HTTRANSPARENT
            base.WndProc(ref m);
        }
        internal static bool Active(int pid,out IntPtr handle,out Rectangle rect){
            handle=GetForegroundWindow();rect=Rectangle.Empty;
            Box b;Point p=new Point();int actual;
            if(handle==IntPtr.Zero||GetWindowThreadProcessId(handle,out actual)==0||actual!=pid||IsIconic(handle)
                ||!GetClientRect(handle,out b)||b.right<600||b.bottom<400||!ClientToScreen(handle,ref p))return false;
            rect=new Rectangle(p.X,p.Y,b.right,b.bottom);
            return true;
        }
        // Read just the small inventory head region. Ignore obscured or offscreen panels.
        internal static Bitmap Thumbnail(IntPtr game,Rectangle rect){
            if(rect.Width<32||rect.Width>340||rect.Width!=rect.Height||GetForegroundWindow()!=game||
                !SystemInformation.VirtualScreen.Contains(rect)||rect.Contains(Cursor.Position))return null;
            for(int j=0;j<=4;j++)for(int i=0;i<=4;i++)
                if(WindowFromPoint(new Point(rect.X+(rect.Width-1)*i/4,rect.Y+(rect.Height-1)*j/4))!=game)return null;
            Bitmap photo=new Bitmap(rect.Width,rect.Height);
            try{
                using(var g=Graphics.FromImage(photo))g.CopyFromScreen(rect.Location,Point.Empty,rect.Size,CopyPixelOperation.SourceCopy);
                int light=0,dark=0;
                for(int x=1;x<photo.Width;x+=3)for(int y=1;y<photo.Height;y+=3){
                    Color c=photo.GetPixel(x,y);
                    if(c.R+c.G+c.B>=105)light++;
                    if(c.R+c.G+c.B<60)dark++;
                }
                if(GetForegroundWindow()==game&&light>8&&dark>8)return photo;
            }catch(System.ComponentModel.Win32Exception){}
            photo.Dispose();return null;
        }
        internal void PaintLayer(Bitmap frame,Point pos){
            IntPtr dc=GetDC(IntPtr.Zero),mem=CreateCompatibleDC(dc),bmp=IntPtr.Zero,prev=IntPtr.Zero;
            try{
                bmp=frame.GetHbitmap(Color.FromArgb(0));prev=SelectObject(mem,bmp);
                var size=frame.Size;var start=Point.Empty;
                var blend=new Blend{opacity=255,alpha=1};
                if(!UpdateLayeredWindow(Handle,dc,ref pos,ref size,mem,ref start,0,ref blend,2))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                if(!Visible)Show();
                SetWindowPos(Handle,new IntPtr(-1),pos.X,pos.Y,size.Width,size.Height,0x10|0x40);
            }finally{
                if(prev!=IntPtr.Zero)SelectObject(mem,prev);
                if(bmp!=IntPtr.Zero)DeleteObject(bmp);
                if(mem!=IntPtr.Zero)DeleteDC(mem);
                ReleaseDC(IntPtr.Zero,dc);
            }
        }
    }
}
