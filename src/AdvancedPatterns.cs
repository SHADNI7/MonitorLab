using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MonitorLab {
 static class AdvancedPatterns {
  static Color Gray(int n){return Color.FromArgb(n,n,n);}static void Fill(Graphics g,Color c,Rectangle r){using(var b=new SolidBrush(c))g.FillRectangle(b,r);}
  public static int[] MotionSpeeds(int v){return v==3?new[]{180,430,800}:v==4?new[]{800,430,180}:new[]{new[]{180,430,800}[Math.Max(0,Math.Min(2,v))],new[]{180,430,800}[Math.Max(0,Math.Min(2,v))],new[]{180,430,800}[Math.Max(0,Math.Min(2,v))]};}
  public static Point MotionPosition(Size sz,int variant,double seconds,int lane){int w=sz.Width,h=sz.Height,band=h/3,objW=Math.Max(12,Math.Min(w/6,w/12+5)),objH=Math.Max(6,Math.Min(band/2,objW*2/5));return new Point((int)((Math.Max(0,seconds)*MotionSpeeds(variant)[lane]+lane*objW*1.7)%(w+objW))-objW,lane*band+Math.Max(2,(band-objH)/2));}
  static void Ship(Graphics g,int x,int y,int w,int h,Color rim,Color dome,Color core){Func<int,int,Point> pt=(a,b)=>new Point(x+a*w/100,y+b*h/100);Action<Color,int[]> poly=(c,xy)=>{var pts=new Point[xy.Length/2];for(int i=0;i<pts.Length;i++)pts[i]=pt(xy[2*i],xy[2*i+1]);using(var brush=new SolidBrush(c))g.FillPolygon(brush,pts);};
   poly(dome,new[]{27,43,33,12,43,0,57,0,67,12,73,43});
   poly(core,new[]{36,37,42,12,58,12,64,37});
   poly(rim,new[]{0,60,8,43,25,35,75,35,92,43,100,60,92,78,73,91,27,91,8,78});
   poly(core,new[]{10,61,24,52,76,52,90,61,76,76,24,76});
   poly(dome,new[]{25,82,75,82,65,99,35,99});
   int stripeY=y+h*62/100;for(int i=0;i<6;i++){int sx=x+w/4+i*w/10;Fill(g,i%2==0?rim:dome,new Rectangle(sx,stripeY,Math.Max(1,w/26),Math.Max(2,h/6)));}
   // Intentional static digital 1/2/3-px details, no interpolation or moving glow.
   int detailX=x+w*36/100,detailY=y+h*43/100;for(int i=0;i<3;i++)Fill(g,core,new Rectangle(detailX+i*5,detailY,i+1,Math.Max(2,h/7)));
   Fill(g,core,new Rectangle(x+w*47/100,y+h*6/100,Math.Max(2,w/16),Math.Max(3,h/8)));
  }
  public static void Motion(Graphics g,Size sz,int variant,double seconds,bool miniature){
   int w=sz.Width,h=sz.Height,band=h/3,objW=Math.Max(12,Math.Min(w/6,w/12+5)),objH=Math.Max(6,Math.Min(band/2,objW*2/5));int[] speeds=MotionSpeeds(variant);if(miniature){objW=Math.Max(12,w/4);objH=Math.Max(4,Math.Min(band/2,objW*2/5));}
   Color[] bg=variant==4?new[]{Color.FromArgb(25,41,57),Color.FromArgb(95,102,116),Color.FromArgb(219,201,181)}:new[]{Gray(24),Gray(128),Gray(226)};
   for(int row=0;row<3;row++){
    int y=row*band;Fill(g,bg[row],new Rectangle(0,y,w,row==2?h-y:band));
    Point pos=MotionPosition(sz,variant,seconds,row);int x=miniature?(w-objW)/2:pos.X,oy=miniature?y+Math.Max(1,(band-objH)/2):pos.Y;
    Color rim=row==2?Gray(35):row==1?Gray(240):Color.FromArgb(90,230,210);
    Color dome=row==2?Color.FromArgb(55,122,136):row==1?Gray(28):Color.FromArgb(240,250,247);
    Color core=row==2?Gray(235):row==1?Gray(32):Gray(8);
    if(miniature){g.SmoothingMode=SmoothingMode.None;Ship(g,x,oy,objW,objH,rim,dome,core);}
    else{g.SmoothingMode=SmoothingMode.None;Ship(g,x,oy,objW,objH,rim,dome,core);
     using(var f=Art.Font(Math.Max(12,w/95),FontStyle.Bold))Art.Text(g,speeds[row]+" px/с · "+(row==0?"тёмный":row==1?"средний":"светлый")+" фон · чёткие края 1/2/3 px",f,row==2?Gray(34):Gray(235),new RectangleF(Math.Max(6,w/90),y+Math.Max(3,h/115),w*9/10,Math.Max(16,h/45)));
     g.SmoothingMode=SmoothingMode.None;}
   }
  }
  public static int SlotRate(int variant){return variant==0?30:60;}
  public static long Slot(double seconds,int variant){return (long)Math.Floor(Math.Max(0,seconds)*SlotRate(variant));}
  public static void FrameGrid(Graphics g,Size sz,int variant,double seconds,bool miniature){
   int w=sz.Width,h=sz.Height,cols=12,rows=6,margin=Math.Max(2,w/35),top=Math.Max(6,h/8),bottom=Math.Max(6,h/7),gap=Math.Max(1,w/180);
   int cellW=Math.Max(1,(w-2*margin-(cols-1)*gap)/cols),cellH=Math.Max(1,(h-top-bottom-(rows-1)*gap)/rows);
   g.Clear(Gray(24));int active=(int)(Slot(seconds,variant)%(cols*rows));
   for(int i=0;i<cols*rows;i++){int x=margin+(i%cols)*(cellW+gap),y=top+(i/cols)*(cellH+gap);Fill(g,i==active?Gray(238):Gray(58),new Rectangle(x,y,cellW,cellH));if(!miniature){using(var f=Art.Font(Math.Max(10,w/120)))Art.Text(g,(i+1).ToString("00"),f,i==active?Gray(28):Gray(114),new RectangleF(x+2,y+2,cellW-4,cellH-4),StringAlignment.Center,StringAlignment.Center);}}
   if(!miniature){using(var f=Art.Font(Math.Max(14,w/70),FontStyle.Bold))Art.Text(g,"СЕТКА ПРОГРАММНОЙ ОТРИСОВКИ · "+SlotRate(variant)+" слотов/с",f,Gray(234),new RectangleF(margin,h/100,w-2*margin,top-h/100),StringAlignment.Center,StringAlignment.Center);
    using(var f=Art.Font(Math.Max(12,w/94)))Art.Text(g,"Фото с длинной выдержкой • интервалы отрисовки приложения, не измерение частоты панели",f,Gray(177),new RectangleF(margin,h-bottom,w-2*margin,bottom/2),StringAlignment.Center,StringAlignment.Center);}
  }
  public static Rectangle PulseRect(Size s){return new Rectangle(s.Width*2/5,s.Height*2/5,Math.Max(1,s.Width/5),Math.Max(1,s.Height/5));}
  public static int PulseValue(double seconds){return seconds<0?128:128+(int)Math.Round(5*Math.Sin(seconds*Math.PI));}
  public static void Flicker(Graphics g,Size sz,int variant,double seconds,bool miniature){
   if(variant<3){g.Clear(Gray(new[]{51,128,204}[variant]));return;}
   g.Clear(Gray(128));Rectangle patch=PulseRect(sz);Fill(g,Gray(PulseValue(seconds)),patch);
   if(!miniature){using(var f=Art.Font(Math.Max(12,sz.Width/95),FontStyle.Bold))Art.Text(g,seconds<0?"Локальный образец выключен · P — включить/выключить":"Локальный образец активен · 0,5 Гц, ±5 RGB · P — остановить",f,Gray(35),new RectangleF(sz.Width/12,sz.Height*4/5,sz.Width*5/6,sz.Height/10),StringAlignment.Center,StringAlignment.Center);}
  }
  static void Ramp(Graphics g,Rectangle r,int lo,int hi,int ch,int steps){
   if(r.Width<1||r.Height<1)return;for(int x=0;x<r.Width;x++){double f=r.Width<=1?0:x/(double)(r.Width-1);if(steps>1)f=Math.Floor(f*(steps-1)+.00001)/(steps-1);int v=(int)Math.Round(lo+(hi-lo)*f);Color c=ch==1?Color.FromArgb(v,0,0):ch==2?Color.FromArgb(0,v,0):ch==3?Color.FromArgb(0,0,v):Gray(v);Fill(g,c,new Rectangle(r.X+x,r.Y,1,r.Height));}
  }
  public static void ColorBars(Graphics g,Size sz,int variant){
   int w=sz.Width,h=sz.Height;if(variant==0){Color[] cols={Color.White,Color.Yellow,Color.Cyan,Color.Lime,Color.Magenta,Color.Red,Color.Blue,Color.Black};for(int i=0;i<cols.Length;i++){int l=w*i/cols.Length,r=w*(i+1)/cols.Length;Fill(g,cols[i],new Rectangle(l,0,r-l,h));}return;}
   int lo=variant==3?192:0,hi=variant==2?63:255,steps=variant==1?16:variant==4?64:0;
   for(int i=0;i<4;i++){int t=h*i/4,b=h*(i+1)/4;Ramp(g,new Rectangle(0,t,w,b-t),lo,hi,i,steps);}
  }
 }
 sealed class FrameCadence {
  readonly Queue<double> times=new Queue<double>();long last=-1;int rate=-1;public long Draws{get;private set;}public long MissedSlots{get;private set;}public long RepeatedSlots{get;private set;}
  public void Reset(){times.Clear();last=-1;rate=-1;Draws=MissedSlots=RepeatedSlots=0;}
  public void Push(double seconds,int variant){int r=AdvancedPatterns.SlotRate(variant);long slot=AdvancedPatterns.Slot(seconds,variant);if(rate!=r||slot<last){Reset();rate=r;}if(last>=0){if(slot>last+1)MissedSlots+=slot-last-1;else if(slot==last)RepeatedSlots++;}last=slot;Draws++;times.Enqueue(seconds);while(times.Count>1&&seconds-times.Peek()>1.5)times.Dequeue();}
  public double PaintRate{get{if(times.Count<2)return 0;double span=times.Last()-times.Peek();return span>0?(times.Count-1)/span:0;}}
 }
}