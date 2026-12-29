using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
namespace MonitorLab {
 static class MorePatterns {
  static Color Gray(int n){return Color.FromArgb(n,n,n);}static void Fill(Graphics g,Color c,Rectangle r){using(var b=new SolidBrush(c))g.FillRectangle(b,r);}
  public sealed class Transition{public Color From,To;public int Speed;public Transition(Color f,Color t,int speed){From=f;To=t;Speed=speed;}}
  static Color Channel(int c,int level){return c==0?Color.FromArgb(level,0,0):c==1?Color.FromArgb(0,level,0):Color.FromArgb(0,0,level);}
  public static Transition[] Transitions(int variant){
   if(variant==1)return new[]{new Transition(Gray(32),Gray(0),430),new Transition(Gray(64),Gray(8),430),new Transition(Gray(96),Gray(16),430)};
   if(variant>=2&&variant<=4){int c=variant-2;return new[]{new Transition(Channel(c,8),Channel(c,64),430),new Transition(Channel(c,32),Channel(c,140),430),new Transition(Channel(c,64),Channel(c,230),430)};}
   if(variant==5)return new[]{new Transition(Gray(32),Gray(128),430),new Transition(Gray(128),Gray(224),430),new Transition(Gray(220),Gray(32),430)};
   int[] speed=variant==6?new[]{180,430,800}:new[]{430,430,430};return new[]{new Transition(Gray(0),Gray(24),speed[0]),new Transition(Gray(12),Gray(48),speed[1]),new Transition(Gray(24),Gray(80),speed[2])};
  }
  static string RGB(Color c){return c.R.ToString()+"/"+c.G+"/"+c.B;}
  public static void VaMotion(Graphics g,Size sz,int variant,double seconds,bool miniature){
   int w=sz.Width,h=sz.Height,band=h/3,boxW=Math.Max(4,w/12),boxH=Math.Max(3,band*2/5);var tr=Transitions(variant);
   for(int i=0;i<3;i++){int y=i*band;var t=tr[i];Fill(g,t.From,new Rectangle(0,y,w,i==2?h-y:band));int x=(int)((Math.Max(0,seconds)*t.Speed+i*boxW*1.3)%(w+boxW))-boxW;Fill(g,t.To,new Rectangle(x,y+(band-boxH)/2,boxW,boxH));if(!miniature){using(var f=Art.Font(Math.Max(12,w/95),FontStyle.Bold))Art.Text(g,"RGB "+RGB(t.From)+" → "+RGB(t.To)+"   •   "+t.Speed+" px/с",f,t.From.GetBrightness()>.6f?Gray(25):Gray(210),new RectangleF(Math.Max(8,w/90),y+Math.Max(4,h/108),w-20,Math.Max(18,h/40)));}}
  }
  static void Tile(Graphics g,Rectangle r,int cell,int kind,Color a,Color b){
   using(var tile=new Bitmap(cell*2,cell*2,PixelFormat.Format32bppArgb)){for(int y=0;y<tile.Height;y++)for(int x=0;x<tile.Width;x++){bool v=kind==1?(x/cell)%2==0:kind==2?(y/cell)%2==0:((x/cell)+(y/cell))%2==0;tile.SetPixel(x,y,v?a:b);}using(var brush=new TextureBrush(tile,WrapMode.Tile)){brush.TranslateTransform(r.X,r.Y);g.FillRectangle(brush,r);}}
  }
  public static void TextScaling(Graphics g,Size sz,int variant,bool miniature){
   int w=sz.Width,h=sz.Height;g.Clear(Color.White);g.SmoothingMode=SmoothingMode.None;
   if(variant==1||variant==2){int m=Math.Max(3,w/12),gap=Math.Max(2,w/45),cw=Math.Max(1,(w-2*m-2*gap)/3),y=h/5,hh=Math.Max(1,h*3/5);
    for(int i=0;i<3;i++){Rectangle r=new Rectangle(m+i*(cw+gap),y,cw,hh);if(variant==1)Tile(g,r,1,i==0?1:i==1?2:0,Color.Black,Color.White);
     else{for(int x=0;x<r.Width;x++){Color c=i==0?new[]{Color.Red,Color.Lime,Color.Blue}[x%3]:i==1?new[]{Color.Blue,Color.Lime,Color.Red}[x%3]:x%2==0?Color.Black:Color.White;Fill(g,c,new Rectangle(r.X+x,r.Y,1,r.Height));}}
     if(!miniature)using(var f=Art.Font(Math.Max(12,w/75),FontStyle.Bold))Art.Text(g,variant==1?new[]{"Вертикаль 1 px","Горизонталь 1 px","Сетка 1 px"}[i]:new[]{"RGB • 1 px","BGR • 1 px","Ч/Б • 1 px"}[i],f,Gray(28),new RectangleF(r.X,r.Bottom+6,r.Width,Math.Max(16,h/8)),StringAlignment.Center,StringAlignment.Center);
    }return;
   }
   if(variant==5){int m=Math.Max(5,w/15);Fill(g,Gray(220),new Rectangle(0,0,w,h));using(var p=new Pen(Color.Black,1))g.DrawRectangle(p,m,m,Math.Max(1,w-2*m-1),Math.Max(1,h-2*m-1));Rectangle r=new Rectangle(w/4,h/3,Math.Max(1,w/2),Math.Max(1,h/3));Tile(g,r,1,1,Color.Black,Color.White);if(!miniature)using(var f=Art.Font(Math.Max(12,w/72)))Art.Text(g,"Рамка 1 px · вертикальные линии 1 px · физический паттерн",f,Gray(28),new RectangleF(m,Math.Max(0,h/10),w-2*m,h/8),StringAlignment.Center);return;}
   if(miniature){for(int i=0;i<5;i++)Fill(g,Gray(20),new Rectangle(w/8,h/8+i*h/6,w*3/4,Math.Max(1,h/24)));return;}
   g.TextRenderingHint=variant==3?TextRenderingHint.SingleBitPerPixelGridFit:variant==4?TextRenderingHint.ClearTypeGridFit:TextRenderingHint.SystemDefault;
   using(var b=new SolidBrush(Gray(18)))using(var head=Art.Font(Math.Max(15,w/58),FontStyle.Bold))g.DrawString(variant==3?"Текст без сглаживания (запрошено)":variant==4?"Текст ClearType (запрошено, зависит от Windows)":"Размер шрифта в физических пикселях",head,b,w/12,h/10);
   int posY=h/5;foreach(int px in new[]{9,11,13,16,20,24,32}){using(var label=Art.Font(12,FontStyle.Bold))using(var b=new SolidBrush(Gray(70)))g.DrawString(px+" px",label,b,w/12,posY+3);using(var f=Art.Font(px))using(var b=new SolidBrush(Color.Black))g.DrawString("Aa Бб Шщ 0123456789 · Тонкие и толстые штрихи",f,b,w/12+65,posY,StringFormat.GenericTypographic);posY+=Math.Max(px+7,h/14);}
   g.TextRenderingHint=TextRenderingHint.SystemDefault;
  }
  public static Rectangle InversionRect(Size s){return new Rectangle(s.Width*2/5,s.Height*2/5,Math.Max(1,s.Width/5),Math.Max(1,s.Height/5));}
  public static void Inversion(Graphics g,Size sz,int variant,bool active,bool miniature){
   g.Clear(Gray(128));Rectangle patch=InversionRect(sz);
   if(active&&!miniature)Tile(g,patch,variant==3?2:1,variant==1?1:variant==2?2:0,Gray(96),Gray(160));
   if(miniature){using(var p=new Pen(Gray(98)))g.DrawRectangle(p,patch);return;}
   using(var f=Art.Font(Math.Max(12,sz.Width/85),FontStyle.Bold))Art.Text(g,active?"Статический микроузор включён · I — скрыть · Esc — выход":"I — добровольно показать небольшой статический микроузор",f,Gray(30),new RectangleF(sz.Width/12,sz.Height*4/5,sz.Width*5/6,sz.Height/10),StringAlignment.Center,StringAlignment.Center);
  }
 }
}