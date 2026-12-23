using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Collections.Generic;

namespace HellMode {
    internal static class Faceplate {
        internal const int Width=273,Step=87;
        static Color C(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
        static LinearGradientBrush Metal(RectangleF rect, float angle,params int[] stops){
            var brush=new LinearGradientBrush(rect,Color.White,Color.Black,angle);
            var ramp=new ColorBlend(stops.Length);
            for(int i=0;i<stops.Length;i++){ramp.Colors[i]=C(stops[i]);ramp.Positions[i]=i/(float)(stops.Length-1);}
            brush.InterpolationColors=ramp;
            return brush;
        }
        static void Line(Graphics g,int color,float weight,params float[] coords){
            using(var p=new Pen(C(color),weight)){
                for(int i=2;i<coords.Length;i+=2)g.DrawLine(p,coords[i-2],coords[i-1],coords[i],coords[i+1]);
            }
        }
        static void Plate(Graphics g,int[] colors,params float[] coords){
            using(var path=new GraphicsPath()){
                var pts=new PointF[coords.Length/2];
                for(int j=0;j<pts.Length;j++)pts[j]=new PointF(coords[2*j],coords[2*j+1]);
                path.AddPolygon(pts);
                using(var b=Metal(path.GetBounds(),10,colors))g.FillPath(b,path);
                using(var p=new Pen(C(0x0c0b0a),1))g.DrawPath(p,path);
            }
        }
        static void Stud(Graphics g,float x,float y,float r){
            g.FillEllipse(Brushes.Black,x-r,y-r+.4f,r*2,r*2);
            using(var b=Metal(new RectangleF(x-r,y-r,r*2,r*2),67,0xe2d3ab,0x8b7853,0x261e15))
                g.FillEllipse(b,x-r,y-r,r*1.9f,r*1.9f);
        }
        // Original steel helm for party members whose inventory hasn't been viewed.
        static void Helm(Graphics g,int id){
            var steel=new[]{0x131318,0x454247,0xa49c8f,0x686563,0x35353a,0x171618};
            var trim=new[]{0x35291b,0xb99b63,0x735839,0x352b1f};
            var shade=new[]{0x141518,0x3b3939,0x76716d,0x282829,0x171414};
            using(var b=Metal(new RectangleF(10,10,65,65),75,0x312f2b,0x171719,0x090808))
                g.FillEllipse(b,10,10,65,65);
            Plate(g,shade,8,72,13,63,32,54,54,55,78,66,77,78,15,78);
            Plate(g,steel,23,63,29,48,53,49,60,63,47,71,32,68);
            Plate(g,shade,18,65,25,59,44,65,58,58,65,65,47,75,32,73);
            Plate(g,steel,21,39,22,28,26,21,34,16,44,14,55,18,61,26,62,37,57,49,31,53,22,47);
            Plate(g,trim,35,18,42,12,46,13,54,34,50,34,43,16);
            Plate(g,shade,20,34,43,30,56,30,62,32,63,37,50,34,26,40,20,43);
            Line(g,0xada398,1,21,34,46,30,56,30,61,32);
            Plate(g,new[]{0x020203,0x1d1917,0x030304},24,39,48,34,62,36,61,45,41,49,26,45);
            Plate(g,steel,21,41,29,37,37,40,53,38,64,40,60,53,52,60,42,60,31,54,22,48);
            Plate(g,shade,53,38,64,40,60,53,52,60,48,58);
            Line(g,0xc6c0b5,1,34,40,53,38,62,40);
            Line(g,0x817767,.8f,53,39,49,58);
            Line(g,0x302929,1.2f,24,44,32,51,47,57,59,52);
            for(int j=0;j<4;j++){
                float x=36+j*3.6f;
                Line(g,0x1c1b1b,1.5f,x,43-j*.35f,x-1,48+j*1.5f);
            }
            Stud(g,26,39,2.2f);Stud(g,30,45,1);Stud(g,32,30,1);
            Line(g,0x8c816f,.8f,23,61,45,67,55,62);
            if((id&1)==0)Line(g,0x968365,.9f,25,33,47,29,56,29);
        }
        static void Ring(Graphics g,int id,Image head){
            var circle=new RectangleF(3,3,78,78);
            using(var dark=new SolidBrush(Color.FromArgb(155,0,0,0)))g.FillEllipse(dark,2,4,81,81);
            g.FillEllipse(Brushes.Black,circle);
            for(int i=0;i<6;i++){
                circle.Inflate(-1,-1);
                int[] colors= (i==0||i==3)?new[]{0xb7aa91,0x766c57,0x302b24,0x887c64,0x28241e}
                    :(i==2||i==5)?new[]{0x0c0a08,0x24201b,0x121212}:new[]{0x67645c,0x292725,0x4e4b44,0x191919,0x948468};
                using(var b=Metal(circle,i==3?108:60,colors))g.FillEllipse(b,circle);
            }
            circle.Inflate(-1,-1);
            var state=g.Save();
            using(var path=new GraphicsPath()){
                path.AddEllipse(circle);g.SetClip(path,CombineMode.Intersect);
                if(head==null)Helm(g,id);
                else{
                    using(var attr=new ImageAttributes()){
                        attr.SetWrapMode(WrapMode.TileFlipXY);
                        attr.SetGamma(.78f);
                        int d=Math.Min(head.Width,head.Height);
                        g.DrawImage(head,Rectangle.Round(circle),(head.Width-d)/2,(head.Height-d)/2,d,d,GraphicsUnit.Pixel,attr);
                    }
                }
                using(var shade=new PathGradientBrush(path)){
                    shade.CenterColor=Color.Transparent;
                    shade.SurroundColors=new[]{Color.FromArgb(130,3,2,1)};
                    shade.FocusScales=new PointF(.73f,.73f);
                    g.FillEllipse(shade,circle);
                }
            }
            g.Restore(state);
            using(var edge=new Pen(C(0x110e0a),1.4f))g.DrawEllipse(edge,circle);
            for(int i=0;i<8;i++){
                double r=i*Math.PI/4;
                Stud(g,42+(float)Math.Cos(r)*35.2f,42+(float)Math.Sin(r)*35.2f,1.32f);
            }
        }
        static void Fill(Graphics g,float x,float y,float w,float h,params int[] colors){
            if(w<=.05f)return;
            using(var b=Metal(new RectangleF(x,y,w,h),90,colors))g.FillRectangle(b,x,y,w,h);
        }
        static void Meter(Graphics g,int y,float value,float cap,bool vitality){
            const int left=81,span=177;
            const int height=15;
            using(var b=Metal(new RectangleF(66,y,195,19),90,0x615c50,0x191815,0x080808,0x0a0908,0x4b473e))
                g.FillRectangle(b,66,y,195,19);
            g.FillRectangle(Brushes.Black,68,y+1,191,17);
            // Paint the full track first so adjoining segments never leave a seam.
            // From the left: available, recoverable, then injured or reserved.
            Fill(g,left,y+2,span,height,vitality?Red:Reserved);
            Fill(g,left,y+2,span*cap,height,vitality?Recoverable:Spent);
            Fill(g,left,y+2,span*value,height,vitality?Gold:Blue);
            Line(g,0x080706,1,67,y+.3f,260,y+.3f);
        }
        static readonly int[] Red={0x40130b,0x956052,0x78372b,0x591708,0x490603,0x500604,0x65270c,0x280905};
        static readonly int[] Recoverable={0x241f19,0x64594c,0x493923,0x33240a,0x271906,0x2b1c06,0x433419,0x1d1407};
        static readonly int[] Gold={0x544323,0xc9bda0,0xaa8c4a,0x876111,0x77500a,0x8e6009,0xba961a,0x5c3e03};
        static readonly int[] Spent={0x0c0b0c,0x211e1e,0x141214,0x080709};
        static readonly int[] Reserved={0x241335,0x623778,0x482060,0x2b0c3d,0x180822};
        static readonly int[] Blue={0x162455,0x5884cf,0x3156ac,0x193977,0x253e94,0x0b163c};
        static void Row(Graphics g,Member m,Image head){
            using(var back=new LinearGradientBrush(new Rectangle(47,5,213,73),Color.FromArgb(245,7,6,5),Color.FromArgb(132,7,6,6),0f))
                g.FillRectangle(back,51,8,209,62);
            g.FillRectangle(Brushes.Black,55,26,207,45);
            if(!m.HasVitals){
                g.DrawString("Waiting for vitals",SystemFonts.DefaultFont,Brushes.Silver,86,40);
            }else{
                Meter(g,28,m.Endurance,m.Life,true);
                if(m.HasFocus)Meter(g,49,m.Focus,m.Capacity,false);
                else g.DrawString("Focus unavailable",SystemFonts.DefaultFont,Brushes.Silver,86,51);
            }
            Line(g,0x524c40,.9f,64,26,259,26,261,28,261,68,259,70,60,70);
            Line(g,0x91856c,.8f,77,26,159,26);
            using(var p=new Pen(C(0x8b8066),.8f)){
                g.DrawBezier(p,234,23,250,23,258,22,255,16);
                g.DrawBezier(p,255,16,252,11,247,18,252,19);
                g.DrawBezier(p,257,24,256,21,263,14,264,22);
                g.DrawLine(p,264,22,264,39);
                g.DrawBezier(p,265,62,266,74,254,76,254,72);
                g.DrawLine(p,259,48,264,42);g.DrawLine(p,264,42,268,48);
                g.DrawLine(p,268,48,264,54);g.DrawLine(p,264,54,259,48);
            }
            Stud(g,264,48,1.5f);
            using(var type=new Font("Palatino Linotype",17,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var ink=new SolidBrush(C(0xe2d6b9)))
            using(var format=new StringFormat(StringFormat.GenericTypographic)){
                format.Trimming=StringTrimming.EllipsisCharacter;
                format.FormatFlags|=StringFormatFlags.NoWrap|StringFormatFlags.NoClip;
                var rect=new RectangleF(84,4,151,24);
                var shadow=rect;shadow.Offset(1,1);
                g.DrawString(m.Name,type,Brushes.Black,shadow,format);
                g.DrawString(m.Name,type,ink,rect,format);
            }
            Ring(g,m.Id,head);
        }
        internal static Bitmap Draw(List<Member> rows,Dictionary<string,Bitmap> pictures,float scale){
            var canvas=new Bitmap((int)Math.Ceiling(scale*Width),(int)Math.Ceiling(scale*Step*rows.Count),PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(canvas)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(scale,scale);
                foreach(var m in rows){
                    Bitmap head;pictures.TryGetValue(m.Key,out head);
                    Row(g,m,head);g.TranslateTransform(0,Step);
                }
            }
            return canvas;
        }
    }
}
