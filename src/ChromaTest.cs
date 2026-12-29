using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
namespace MonitorLab{
 static class ChromaPatterns{
 public static readonly Color ChromaA=Color.FromArgb(255,0,255),ChromaB=Color.FromArgb(0,102,0);
 public static readonly int[] Dark={0,4,8,12,16,20,24,32},Light={223,231,235,239,243,247,251,255};
 static void Fill(Graphics g,Color c,Rectangle r){using(var b=new SolidBrush(c))g.FillRectangle(b,r);}
 static void Stripes(Graphics g,Rectangle r,bool vertical,int step){using(var b=new Bitmap(vertical?step*2:1,vertical?1:step*2,PixelFormat.Format32bppArgb)){for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)b.SetPixel(x,y,(vertical?x:y)<step?ChromaA:ChromaB);using(var brush=new TextureBrush(b,WrapMode.Tile)){brush.TranslateTransform(r.X,r.Y);g.FillRectangle(brush,r);}}}
 public static Rectangle StripeRect(Size s,int row,int col){int gap=Math.Max(8,s.Width/50),m=Math.Max(16,s.Width/12),w=(s.Width-2*m-gap)/2,h=Math.Max(10,s.Height/5);return new Rectangle(m+col*(w+gap),s.Height/5+row*(h+s.Height/12),w,h);}
 public static Rectangle PatchRect(Size s,bool light,int i){int m=Math.Max(10,s.Width/12),gap=Math.Max(3,s.Width/120),pw=Math.Max(1,(s.Width-2*m-gap*7)/8),h=s.Height/4;return new Rectangle(m+i*(pw+gap),light?s.Height*56/100:s.Height*14/100,pw,h);}
 public static void Draw(Graphics g,Size s,int mode){g.SmoothingMode=SmoothingMode.None;g.PixelOffsetMode=PixelOffsetMode.None;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.TextRenderingHint=TextRenderingHint.SingleBitPerPixelGridFit;int w=s.Width,h=s.Height;g.Clear(Color.FromArgb(18,18,18));using(var f=Art.Font(Math.Max(14,w/70),FontStyle.Bold)){if(mode==0||mode==1){int step=mode==0?1:2;Art.Text(g,"ЦВЕТОВАЯ СУБДИСКРЕТИЗАЦИЯ • "+step+" px",f,Color.White,new RectangleF(20,18,w-40,50),StringAlignment.Center);for(int row=0;row<2;row++)for(int col=0;col<2;col++){var r=StripeRect(s,row,col);if(row==0)Stripes(g,r,col==0,step);else{Fill(g,col==0?ChromaA:ChromaB,r);using(var font=Art.Font(Math.Max(9,w/100)))for(int j=0;j<4;j++)Art.Text(g,"RGB 4:4:4 · Цветной мелкий текст · 123456789",font,col==0?ChromaB:ChromaA,new RectangleF(r.X+8,r.Y+8+j*font.Height,r.Width-16,font.Height+3));}Art.Text(g,row==0?(col==0?"Вертикаль":"Горизонталь"):"Мелкий цветной текст",f,Color.White,new RectangleF(r.X,r.Y-36,r.Width,34),StringAlignment.Center);}}
 else{Fill(g,Color.Black,new Rectangle(0,0,w,h/2));Fill(g,Color.White,new Rectangle(0,h/2,w,h-h/2));for(int i=0;i<8;i++){var r=PatchRect(s,false,i);int n=Dark[i];Fill(g,Color.FromArgb(n,n,n),r);Art.Text(g,n.ToString(),f,Color.Gray,new RectangleF(r.X,r.Bottom+4,r.Width,40),StringAlignment.Center);r=PatchRect(s,true,i);n=Light[i];Fill(g,Color.FromArgb(n,n,n),r);Art.Text(g,n.ToString(),f,Color.Gray,new RectangleF(r.X,r.Bottom+4,r.Width,40),StringAlignment.Center);}Art.Text(g,"ТЕНИ • цифровые значения",f,Color.Gray,new RectangleF(20,10,w-40,40),StringAlignment.Center);Art.Text(g,"СВЕТА • цифровые значения",f,Color.Gray,new RectangleF(20,h/2+4,w-40,40),StringAlignment.Center);}
 }}
 }
 sealed class ChromaWindow:Form{
 readonly Screen screen;int mode;bool help=true;public ChromaWindow(Screen s,int initial=0){screen=s;mode=Math.Max(0,Math.Min(2,initial));StartPosition=FormStartPosition.Manual;Bounds=screen.Bounds;FormBorderStyle=FormBorderStyle.None;TopMost=true;ShowInTaskbar=false;KeyPreview=true;DoubleBuffered=true;MouseDown+=(a,b)=>{if(b.Button==MouseButtons.Right)Close();};}
 protected override void OnShown(EventArgs e){base.OnShown(e);Bounds=screen.Bounds;}
 protected override bool ProcessCmdKey(ref Message m,Keys k){if(k==Keys.Escape){Close();return true;}if(k==Keys.H){help=!help;Invalidate();return true;}if(k==Keys.Space||k==Keys.Right||k==Keys.Left){mode=(mode+(k==Keys.Left?2:1))%3;Invalidate();return true;}return base.ProcessCmdKey(ref m,k);}
 protected override void OnPaint(PaintEventArgs e){ChromaPatterns.Draw(e.Graphics,ClientSize,mode);if(!help)return;int w=ClientSize.Width,h=ClientSize.Height;using(var f=Art.Font(Math.Max(12,w/95))){var r=new RectangleF(w/8f,h*.89f,w*3/4f,h*.095f);Art.Rounded(e.Graphics,r,8,Color.FromArgb(235,24,32,42),Color.FromArgb(122,190,195));Art.Text(e.Graphics,(mode==0?"1 px: сравните вертикальный и горизонтальный цвет.":mode==1?"2 px: контроль для устранения ложного вывода.":"0–32 и 223–255: чёрный 0/белый 255 сливаются с фоном; проверьте 16 и 235.")+"  •  ← → вариант   H скрыть   Esc выход",f,Color.White,r,StringAlignment.Center,StringAlignment.Center);}}
 }
}
