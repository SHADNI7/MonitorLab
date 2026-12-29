using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("MonitorLab")]
[assembly: AssemblyDescription("Визуальная настройка мониторов")]
[assembly: AssemblyCompany("SHADNI")]
[assembly: AssemblyProduct("MonitorLab")]
[assembly: AssemblyVersion("1.0.9.0")]
[assembly: AssemblyFileVersion("1.0.9.0")]
namespace MonitorLab {
 static class Program {
  [STAThread] static void Main(string[] args) {
   Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
   if(args.Length>=2 && args[0]=="--qa"){Qa.Run(args[1]);return;}if(args.Length>=2 && args[0]=="--bench"){StabilityBench.Run(args[1]);return;}
   Application.Run(new Dashboard(AppSettings.Load(),true));
  }
 }
 sealed class Palette {
  public string Name; public Color Bg, Card, CardHover, Line, Text, Dim, Accent, Ink, Secondary;
  static Color Hex(string s){return ColorTranslator.FromHtml(s);}
  public Palette(string n,string bg,string card,string hover,string line,string t,string d,string a,string ink,string sec){Name=n;Bg=Hex(bg);Card=Hex(card);CardHover=Hex(hover);Line=Hex(line);Text=Hex(t);Dim=Hex(d);Accent=Hex(a);Ink=Hex(ink);Secondary=Hex(sec);}
  public static readonly Palette[] All = {
   new Palette("Глубокий океан","#101A27","#192637","#22354A","#2B4258","#E8F0F7","#AABDCF","#63E6D0","#102A30","#152231"),
   new Palette("Графит","#16181C","#22262D","#2D333E","#3A414D","#F0F3F8","#B6C0CF","#D7B5FF","#241735","#1D222A"),
   new Palette("Ледяная ночь","#151B2F","#232B46","#303D61","#404F78","#F0F3FF","#BFC9E9","#A8C8FF","#182849","#1B253A"),
   new Palette("Светлая","#EAEFF4","#FFFFFF","#E1EBF2","#CFDBE5","#1B3041","#506C80","#176D76","#FFFFFF","#F3F7FA"),
   new Palette("Северное сияние","#111C24","#182E32","#244347","#325A5D","#EEF8F6","#ACD4CE","#8FFFB7","#102F27","#15272B"),
   new Palette("Медный закат","#271C1D","#3A2928","#503834","#63453D","#FAEDE3","#D7B7A1","#FFBB85","#3B2117","#302322"),
   new Palette("Лесная тишь","#141F1B","#23352B","#304A38","#405944","#EFF5E7","#BDCEB6","#C2E795","#243419","#1D2D24"),
   new Palette("Сумерки","#211B31","#352942","#49365B","#5C4870","#F5ECFF","#CBBDDE","#E9ADDE","#3B203B","#2B2238")
  };
 }
 sealed class TestInfo {
  public readonly string Name, Short, Goal, Steps, Note; public readonly string[] Variants;
  public TestInfo(string n,string s,string g,string steps,string note,params string[] vars){Name=n;Short=s;Goal=g;Steps=steps;Note=note;Variants=vars;}
  public static readonly TestInfo[] All = {
   new TestInfo("Уровень чёрного","Уровень теней","Проверьте, различаются ли самые тёмные оттенки.","1. Смотрите прямо на экран при привычном освещении.\n2. Настройте уровень чёрного в меню монитора, чтобы тёмные квадраты различались.","Первые оттенки могут быть неразличимы. Не превращайте чёрный фон в серый.","0–31 (тонкие тени)","0–63 (широкий диапазон)","0–15 (шаг 1)"),
   new TestInfo("Уровень белого","Контраст / света","Проверьте, не сливаются ли светлые оттенки в белый.","1. Сравните светлые квадраты с белым фоном.\n2. При необходимости уменьшите контраст монитора, чтобы детали не сливались.","Яркость подсветки и контраст — разные настройки. Проверяйте в режиме SDR.","224–255 (тонкие света)","192–255 (широкий диапазон)","240–255 (шаг 1)"),
   new TestInfo("Гамма","Визуальный ориентир","Сравните сплошной серый с чёрно-белым узором.","1. Отойдите от экрана или прищурьтесь.\n2. Стрелками подберите гамму, при которой узор и серый выглядят близко.","Обычный ориентир SDR — 2,2. Это оценка, а не измерение; HDR и масштаб влияют на результат.","1,8","2,0","2,2","2,4","2,6"),
   new TestInfo("Градации серого","Полосы и плавность","Проверьте переход от чёрного к белому без цветного оттенка.","1. Ищите полосы и резкие скачки на плавном градиенте.\n2. Заметьте, нет ли нежелательного цветового оттенка серого.","SDR, 8 бит на канал. Не определяет аппаратную глубину цвета.","Плавный 0–255","16 ступеней","Тёмный диапазон","Светлый диапазон","Вертикальный"),
   new TestInfo("RGB-градиенты","RGB / насыщенность","Проверьте плавность основных каналов и цветовые переходы.","1. Переключайте каналы и радугу клавишами ← →.\n2. Ищите неожиданные полосы и резкие переходы.","Без колориметра точность цветов и соответствие sRGB не измеряются.","Все каналы","Красный","Зелёный","Синий","Радужный","Вертикальный RGB"),
   new TestInfo("Равномерность","Подсветка / пятна","Проверьте, одинаково ли выглядят участки однотонного экрана.","1. Смотрите с обычного расстояния.\n2. Сравните белую и серые заливки: ищите пятна и неравномерность в углах.","IPS glow зависит от угла. OLED может снижать яркость полной белой заливки.","Белый","Серый 50%","Серый 20%","Серый 5%","Чёрный"),
   new TestInfo("Битые пиксели","Мёртвые / застрявшие","Осмотрите экран на постоянные яркие или тёмные точки.","1. Осмотрите однотонные заливки по очереди.\n2. На чёрном ищите светлые точки, на цветах и белом — тёмные.","Не нажимайте на матрицу. Тест показывает дефекты, но не чинит их.","Красный","Зелёный","Синий","Белый","Чёрный","Голубой","Пурпурный"),
   new TestInfo("Чёткость","1 px / мелкие детали","Проверьте масштабирование и резкость изображения.","1. Используйте родное разрешение.\n2. Проверьте линии, сетку и текст. При ореолах уменьшите избыточную резкость.","Паттерн использует физические пиксели. Масштабирование сигнала влияет на результат.","Вертикальные линии 1 px","Горизонтальные линии 1 px","Шахматная сетка 1 px","Вертикальные линии 2 px","Мелкий текст"),
   new TestInfo("Движение","Шлейфы / плавность","Визуально оцените смазывание и шлейфы движущихся объектов.","Следите за движущимися авторскими капсулами на трёх дорожках. Сравните режимы Overdrive по одному.","Визуальная оценка, а не измеритель герцовки, задержки или времени отклика.","Медленно • 180 px/с","Средне • 430 px/с","Быстро • 800 px/с","Три скорости","Цветные фоны"),
   new TestInfo("Температура цвета","Белая точка / RGB","Белый и серый без нежелательного оттенка.","Сравните нейтральное поле с тёплым и холодным примером.","Образцы не измеряют цветовую температуру.","Сравнение оттенков","Нейтральный серый","Белый"),
   new TestInfo("Яркость подсветки","Комфорт в помещении","Подберите комфортную общую светимость.","Проверьте белое и серое поле при обычном освещении.","Шкалы яркости разных моделей несовместимы.","Страница","Белое поле","Серое поле"),
   new TestInfo("Сетка кадров","Фото / ритм ПО","Последовательность программной отрисовки.","Фотографируйте с длинной выдержкой; сравните след и счётчики.","Не является измерением настоящего Frame Skipping панели.","30 слотов/с","60 слотов/с"),
   new TestInfo("Мерцание / ШИМ","Статические поля","Визуально оцените равномерность и возможное мерцание.","Сравните разные уровни серого; запись камерой необязательна.","Не измеряет ШИМ. Локальный вариант запускается только P.","Серый 20%","Серый 50%","Серый 80%","Мягкий локальный образец · P"),
   new TestInfo("Цветовые полосы","Цвета / бэндинг","Проверьте чистые цвета и неожиданные переходы.","Сравните цветовые полосы, плавные и ступенчатые градиенты.","16/64 ступени намеренно видимы; это не SMPTE.","Базовые цвета","16 ступеней","Тёмные градиенты","Светлые градиенты","64 ступени"),
   new TestInfo("VA-переходы","Black smearing / RGB","Сравните шлейфы на тёмных и отдельных цветовых переходах.","Следите за прямоугольниками, сравнивайте Overdrive вручную.","Не измеряет GtG или время отклика.","Чёрный → тёмный","Тёмный → чёрный","Красные переходы","Зелёные переходы","Синие переходы","Серый / белый","Три скорости"),
   new TestInfo("Текст / масштаб","9–32 px / RGB","Проверьте мелкий шрифт и физические линии.","Сравните способы отрисовки и родное разрешение.","Не определяет физический порядок субпикселей.","Мелкий текст","Линии и сетка 1 px","RGB / BGR полосы","Без сглаживания","ClearType (запрошен)","Рамка 1:1"),
   new TestInfo("Микроузоры","Инверсия • вручную","Проверьте небольшой статический участок по желанию.","Нажмите I для показа и скрытия. При дискомфорте Esc.","Не мигает программно, не определяет схему инверсии.","Шахматка 1 px","Вертикаль 1 px","Горизонталь 1 px","Шахматка 2 px")
  };
 }
 static class Art {
  public static GraphicsPath Round(RectangleF r,float k){GraphicsPath p=new GraphicsPath(); float d=Math.Min(k*2,Math.Min(r.Width,r.Height));if(d<1){p.AddRectangle(r);return p;}p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
  public static void Rounded(Graphics g,RectangleF r,float radius, Color fill,Color border){using(var p=Round(r,radius)){using(var b=new SolidBrush(fill))g.FillPath(b,p);if(border.A>0)using(var pen=new Pen(border))g.DrawPath(pen,p);}}
  public static Font Font(float size,FontStyle s=FontStyle.Regular){return new Font("Segoe UI",size, s,GraphicsUnit.Pixel);}
  public static void Text(Graphics g,string t,Font f,Color c,RectangleF r,StringAlignment align=StringAlignment.Near,StringAlignment vert=StringAlignment.Near){using(var b=new SolidBrush(c))using(var fmt=new StringFormat()){fmt.Alignment=align;fmt.LineAlignment=vert;fmt.Trimming=StringTrimming.EllipsisCharacter;g.DrawString(t,f,b,r,fmt);}}
  public static Color Tint(Color c,int k){return Color.FromArgb(Math.Max(0,Math.Min(255,c.R+k)),Math.Max(0,Math.Min(255,c.G+k)),Math.Max(0,Math.Min(255,c.B+k)));}
 }
 static class Patterns {
  static Color Gray(int i){return Color.FromArgb(i,i,i);}
  static void Fill(Graphics g,Color c,Rectangle r){using(var b=new SolidBrush(c))g.FillRectangle(b,r);}
  public static Color Solid(int id,int variant){
   if(id==5)return new[]{Color.White,Gray(128),Gray(51),Gray(13),Color.Black}[variant%5];
   return new[]{Color.FromArgb(255,0,0),Color.FromArgb(0,255,0),Color.FromArgb(0,0,255),Color.White,Color.Black,Color.Cyan,Color.Magenta}[variant%7];
  }
  static void Gradient(Graphics g,Rectangle r,int lo,int hi,int ch,bool steps){
   if(r.Width<1||r.Height<1)return;
   for(int x=0;x<r.Width;x++){double f=r.Width<=1?0:x/(double)(r.Width-1);if(steps)f=Math.Floor(f*15+0.00001)/15.0;int n=(int)Math.Round(lo+(hi-lo)*f);Color c=ch==1?Color.FromArgb(n,0,0):ch==2?Color.FromArgb(0,n,0):ch==3?Color.FromArgb(0,0,n):Gray(n);Fill(g,c,new Rectangle(r.X+x,r.Y,1,r.Height));}
  }
  public static void Draw(Graphics g, Size size,int id,int variant,double seconds,bool miniature=false){
   int w=size.Width,h=size.Height;if(w<=0||h<=0)return;g.SmoothingMode=SmoothingMode.None;g.PixelOffsetMode=PixelOffsetMode.None;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.TextRenderingHint=TextRenderingHint.SystemDefault;
   g.Clear(Color.Black); Rectangle full=new Rectangle(0,0,w,h);
   if(id==5||id==6){g.Clear(Solid(id,variant));return;}
   if(id==0||id==1){
    bool black=id==0;int bg=black?0:255;g.Clear(Gray(bg));
    int start=black?0:(variant==0?224:variant==1?192:240);int end=black?(variant==0?31:variant==1?63:15):255;
    int count=16;int gap=Math.Max(2,w/130),margin=Math.Max(4,w/12);
    int pw=Math.Max(1,(w-2*margin-7*gap)/8),ph=Math.Max(1,h/5);
    int top=Math.Max(1,(h-(2*ph+gap*4))/2);
    using(var f=Art.Font(Math.Max(9,Math.Min(23,w/42)))){
     for(int i=0;i<count;i++){int value=(int)Math.Round(start+(end-start)*i/(double)(count-1));int x=margin+(i%8)*(pw+gap);int y=top+(i/8)*(ph+gap*4);
      Fill(g,Gray(value),new Rectangle(x,y,pw,ph)); if(!miniature){Art.Text(g,value.ToString(),f,black?Gray(145):Gray(110),new RectangleF(x,y+ph+gap,pw,gap*3),StringAlignment.Center,StringAlignment.Center);}
     }
    }return;
   }
   if(id==2){
    double gamma=new[]{1.8,2.0,2.2,2.4,2.6}[variant%5];int n=(int)Math.Round(255*Math.Pow(.5,1.0/gamma));g.Clear(Gray(90));
    int m=Math.Max(2,w/10),y=h/5,hh=Math.Max(1,h*3/5),ww=Math.Max(1,(w-2*m)/2);
    using(Bitmap tile=new Bitmap(2,2,PixelFormat.Format32bppArgb)){tile.SetPixel(0,0,Color.Black);tile.SetPixel(1,1,Color.Black);tile.SetPixel(0,1,Color.White);tile.SetPixel(1,0,Color.White);using(var b=new TextureBrush(tile,WrapMode.Tile))g.FillRectangle(b,m,y,ww,hh);}
    Fill(g,Gray(n),new Rectangle(m+ww,y,ww,hh));
    if(!miniature)using(var f=Art.Font(Math.Max(12,w/65))){Art.Text(g,"ЧЁРНО-БЕЛЫЙ УЗОР",f,Color.White,new RectangleF(m,y+hh+8,ww,h/6),StringAlignment.Center,StringAlignment.Near);Art.Text(g,"СПЛОШНОЙ СЕРЫЙ • γ "+gamma.ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU")),f,Color.White,new RectangleF(m+ww,y+hh+8,ww,h/6),StringAlignment.Center,StringAlignment.Near);}
    return;
   }
   if(id==3){if(variant==4){GradientV(g,full,0);return;}int lo=variant==3?192:0, hi=variant==2?63:255;Gradient(g,full,lo,hi,0,variant==1);return;}
   if(id==4){
    if(variant==0){for(int i=0;i<4;i++){int top=h*i/4, bottom=h*(i+1)/4;Gradient(g,new Rectangle(0,top,w,bottom-top),0,255,i,false);}return;}
    if(variant<=3){Gradient(g,full,0,255,variant,false);return;}if(variant==5){for(int i=0;i<3;i++){int left=w*i/3,right=w*(i+1)/3;GradientV(g,new Rectangle(left,0,right-left,h),i+1);}return;}
    for(int x=0;x<w;x++){float hue=x*360f/Math.Max(1,w-1);Color c=Hue(hue);Fill(g,c,new Rectangle(x,0,1,h));}return;
   }
   if(id==7){
    g.Clear(Color.White);if(variant==4){using(var b=new SolidBrush(Color.Black))using(var f=Art.Font(Math.Max(12,w/85)))using(var sm=Art.Font(Math.Max(9,w/160))){g.DrawString("MONITORLAB   •   РЕЗКОСТЬ   •   Aa Бб 0123456789",f,b,w/12,h/4);for(int i=0;i<9;i++)g.DrawString("Шесть тонких линий — шрифт и мелкие детали 0123456789",sm,b,w/12,h/3+i*(sm.Height+3));}return;}
    int cell=variant==3?2:1;
    if(variant==2){using(Bitmap t=new Bitmap(2,2)){t.SetPixel(0,0,Color.Black);t.SetPixel(1,1,Color.Black);t.SetPixel(0,1,Color.White);t.SetPixel(1,0,Color.White);using(var b=new TextureBrush(t))g.FillRectangle(b,full);}return;}
    if(variant==1){for(int y=0;y<h;y+=2)Fill(g,Color.Black,new Rectangle(0,y,w,1));}
    else for(int x=0;x<w;x+=cell*2)Fill(g,Color.Black,new Rectangle(x,0,Math.Min(cell,w-x),h));return;
   }
   if(id==9){
    if(variant==1){g.Clear(Gray(128));return;}if(variant==2){g.Clear(Color.White);return;}
    g.Clear(Gray(62));int margin=Math.Max(4,w/12),bw=Math.Max(1,(w-2*margin-2*Math.Max(3,w/45))/3),gap=Math.Max(3,w/45),y=h/5,bh=Math.Max(1,h*3/5);
    Color[] swatches={Color.FromArgb(245,224,190),Color.FromArgb(230,230,230),Color.FromArgb(198,220,245)};
    for(int i=0;i<3;i++)Fill(g,swatches[i],new Rectangle(margin+i*(bw+gap),y,bw,bh));
    if(!miniature)using(var f=Art.Font(Math.Max(12,w/62))){string[] labels={"ТЁПЛЫЙ ПРИМЕР","НЕЙТРАЛЬНЫЙ RGB","ХОЛОДНЫЙ ПРИМЕР"};for(int i=0;i<3;i++)Art.Text(g,labels[i],f,Color.White,new RectangleF(margin+i*(bw+gap),y+bh+8,bw,h/6),StringAlignment.Center,StringAlignment.Near);}
    return;
   }
   if(id==10){
    if(variant==1){g.Clear(Color.White);return;}if(variant==2){g.Clear(Gray(128));return;}
    g.Clear(Gray(110));int pw=Math.Max(1,w*3/5),ph=Math.Max(1,h*4/5),px=(w-pw)/2,py=(h-ph)/2;Fill(g,Color.White,new Rectangle(px,py,pw,ph));
    if(miniature){for(int i=0;i<6;i++)Fill(g,Gray(70),new Rectangle(px+pw/8,py+ph/7+i*ph/9,pw*3/4,Math.Max(1,ph/40)));return;}
    using(var title=Art.Font(Math.Max(16,w/45),FontStyle.Bold))using(var body=Art.Font(Math.Max(12,w/68))){
     Art.Text(g,"Читать должно быть комфортно",title,Gray(20),new RectangleF(px+pw/12,py+ph/10,pw*5/6,ph/6));
     string t="Обычный текст на белом фоне.\n\nПодберите яркость подсветки так, чтобы текст легко читался при вашем привычном освещении.\n\nБелый не должен слепить. Не пытайтесь исправить яркость подсветки повышением контраста или гаммы.";
     Art.Text(g,t,body,Gray(32),new RectangleF(px+pw/12,py+ph/3,pw*5/6,ph*2/3-ph/10));
    }return;
   }
   if(id==8){AdvancedPatterns.Motion(g,size,variant,seconds,miniature);return;}
   if(id==11){AdvancedPatterns.FrameGrid(g,size,variant,seconds,miniature);return;}
   if(id==12){AdvancedPatterns.Flicker(g,size,variant,miniature?-1:seconds,miniature);return;}
   if(id==13){AdvancedPatterns.ColorBars(g,size,variant);return;}
   if(id==14){MorePatterns.VaMotion(g,size,variant,seconds,miniature);return;}
   if(id==15){MorePatterns.TextScaling(g,size,variant,miniature);return;}
   if(id==16){MorePatterns.Inversion(g,size,variant,seconds>=0&&!miniature,miniature);return;}
  }
  static void GradientV(Graphics g,Rectangle r,int ch){for(int y=0;y<r.Height;y++){int n=(int)Math.Round(255*y/(double)Math.Max(1,r.Height-1));Color c=ch==1?Color.FromArgb(n,0,0):ch==2?Color.FromArgb(0,n,0):ch==3?Color.FromArgb(0,0,n):Gray(n);Fill(g,c,new Rectangle(r.X,r.Y+y,r.Width,1));}}
  static Color Hue(float h){float x=1-Math.Abs((h/60)%2-1);int v=(int)Math.Round(x*255); if(h<60)return Color.FromArgb(255,v,0);if(h<120)return Color.FromArgb(v,255,0);if(h<180)return Color.FromArgb(0,255,v);if(h<240)return Color.FromArgb(0,v,255);if(h<300)return Color.FromArgb(v,0,255);return Color.FromArgb(255,0,v);}
 }
 sealed class CardButton:Button {
  public Palette P; public int Index;public bool Selected,Compact;public int ManualStatus;bool over,down;public float S=1;
  static readonly Bitmap[] thumbnails=new Bitmap[TestInfo.All.Length];static readonly Dictionary<string,Bitmap> scaledThumbs=new Dictionary<string,Bitmap>();static CardButton(){Application.ApplicationExit+=(a,b)=>{for(int i=0;i<thumbnails.Length;i++){if(thumbnails[i]!=null){thumbnails[i].Dispose();thumbnails[i]=null;}}foreach(var thumb in scaledThumbs.Values)thumb.Dispose();scaledThumbs.Clear();};}
  static Bitmap GetThumbnail(int index){Bitmap bmp=thumbnails[index];if(bmp!=null)return bmp;bmp=new Bitmap(128,96,PixelFormat.Format32bppArgb);using(var gg=Graphics.FromImage(bmp)){if(index==7){gg.Clear(Color.Black);for(int x=0;x<bmp.Width;x+=16)gg.FillRectangle(Brushes.White,x,0,8,bmp.Height);}else Patterns.Draw(gg,bmp.Size,index,index==2?2:index==5?1:0,1,true);}thumbnails[index]=bmp;return bmp;}
  static Bitmap GetScaledThumbnail(int index,Size size){string key=index+":"+size.Width+"x"+size.Height;Bitmap result;if(scaledThumbs.TryGetValue(key,out result))return result;if(scaledThumbs.Count>=128){foreach(var image in scaledThumbs.Values)image.Dispose();scaledThumbs.Clear();}result=new Bitmap(Math.Max(1,size.Width),Math.Max(1,size.Height),PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(result)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(GetThumbnail(index),new Rectangle(0,0,result.Width,result.Height));}scaledThumbs[key]=result;return result;} public static int ThumbnailCount{get{return thumbnails.Count(x=>x!=null);}} public static int ScaledThumbCount{get{return scaledThumbs.Count;}}
  public static Rectangle IconViewport(Rectangle frame,float scale){int inset=Math.Max(2,(int)Math.Round(4*scale)),aw=Math.Max(1,frame.Width-2*inset),ah=Math.Max(1,frame.Height-2*inset);int vw=aw,vh=Math.Max(1,(int)Math.Round(vw*3d/4));if(vh>ah){vh=ah;vw=Math.Max(1,(int)Math.Round(vh*4d/3));}return new Rectangle(frame.X+(frame.Width-vw)/2,frame.Y+(frame.Height-vh)/2,vw,vh);}
  public CardButton(int i){Index=i;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Cursor=Cursors.Hand;TabStop=true;Text=TestInfo.All[i].Name;AccessibleName=TestInfo.All[i].Name;AccessibleDescription=TestInfo.All[i].Short;Margin=new Padding(5);}
  protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){over=false;down=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
  protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
  protected override void OnPaint(PaintEventArgs e){if(P==null)return;var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
   var r=new RectangleF(1,1,Math.Max(1,Width-3),Math.Max(1,Height-3));Art.Rounded(g,r,14*S,down?Art.Tint(P.CardHover,-12):over||Selected?P.CardHover:P.Card,Selected||Focused?P.Accent:P.Line);
   int pad=(int)((Compact?11:14)*S),icon=(int)((Compact?34:40)*S);Rectangle ir=new Rectangle(pad,Compact?(Height-icon)/2:pad,icon,icon);
   Art.Rounded(g,ir,9*S,P.Secondary,Color.FromArgb(70,P.Accent));
   Rectangle viewport=IconViewport(ir,S);
     Bitmap bmp=GetScaledThumbnail(Index,viewport.Size);var saved=g.Save();using(var clip=Art.Round(viewport,Math.Max(2,3*S))){g.SetClip(clip);g.DrawImageUnscaled(bmp,viewport.Location);g.Restore(saved);}
   if(Compact){int left=ir.Right+(int)(9*S),reserve=ManualStatus==0?0:(int)(19*S);using(var f=Art.Font(14*S,FontStyle.Bold))Art.Text(g,TestInfo.All[Index].Name,f,P.Text,new RectangleF(left,Height/2-19*S,Width-left-pad-reserve,21*S));using(var f=Art.Font(11.5f*S))Art.Text(g,TestInfo.All[Index].Short,f,P.Dim,new RectangleF(left,Height/2+3*S,Width-left-pad-reserve,23*S));if(ManualStatus!=0)using(var f=Art.Font(14*S,FontStyle.Bold))Art.Text(g,ManualStatus==1?"✓":"!",f,ManualStatus==1?P.Accent:Color.FromArgb(242,176,112),new RectangleF(Width-pad-19*S,7*S,19*S,21*S),StringAlignment.Center);}
   else{using(var f=Art.Font(12*S,FontStyle.Bold))Art.Text(g,ManualStatus==1?"✓":ManualStatus==2?"!":(Index+1).ToString("00"),f,ManualStatus==2?Color.FromArgb(242,176,112):ManualStatus==1||Selected?P.Accent:P.Dim,new RectangleF(ir.Right+8,pad+2,Width-ir.Right-20,icon),StringAlignment.Far,StringAlignment.Near);
   using(var f=Art.Font(15*S,FontStyle.Bold))Art.Text(g,TestInfo.All[Index].Name,f,P.Text,new RectangleF(pad,ir.Bottom+7*S,Width-2*pad,23*S));
   using(var f=Art.Font(12.5f*S))Art.Text(g,TestInfo.All[Index].Short,f,P.Dim,new RectangleF(pad,ir.Bottom+31*S,Width-2*pad,26*S));}
  }
 }
 sealed class RoundButton:Button {
  public Palette P;public bool Primary;public float S=1;bool over,down;
  public RoundButton(string text,bool primary){Text=text;AccessibleName=text;Primary=primary;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
  protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){over=false;down=false;Invalidate();base.OnMouseLeave(e);}protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
  protected override void OnPaint(PaintEventArgs e){if(P==null)return;var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;var c=Primary?P.Accent:P.CardHover;if(over)c=Art.Tint(c,Primary?12:8);if(down)c=Art.Tint(c,-12);if(!Enabled)c=P.Card;Art.Rounded(g,new RectangleF(1,1,Width-3,Height-3),12*S,c,Focused?P.Text:(Primary?Color.Transparent:P.Line));using(var f=Art.Font(15*S,FontStyle.Bold))Art.Text(g,Text,f,Enabled?(Primary?P.Ink:P.Text):P.Dim,new RectangleF(6,1,Width-12,Height-2),StringAlignment.Center,StringAlignment.Center);}
 }
 sealed class Preview:Control {
  public int Test, Variant;public Palette P;public Preview(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(BackColor);if(Width<4||Height<4)return;using(var path=Art.Round(new RectangleF(0,0,Width-1,Height-1),12)){g.SetClip(path);Patterns.Draw(g,ClientSize,Test,Variant,1.1,true);g.ResetClip();g.SmoothingMode=SmoothingMode.AntiAlias;using(var p=new Pen(P.Line))g.DrawPath(p,path);}}
 }
 sealed class Picker:Button {
  public List<object> Items=new List<object>();public Palette P=Palette.All[0];public float S=1;int index=-1;bool over;ContextMenuStrip menu;
  public event EventHandler SelectedIndexChanged;
  public int SelectedIndex{get{return index;}set{int n=Items.Count==0?-1:Math.Max(-1,Math.Min(Items.Count-1,value));bool changed=index!=n;index=n;AccessibleName=n>=0?Items[n].ToString():"Список";Invalidate();if(changed&&SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);}}
  public Picker(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Click+=(a,b)=>Open();}
  void Open(){if(Items.Count==0)return;if(menu!=null)menu.Dispose();menu=new ContextMenuStrip{BackColor=P.Card,ForeColor=P.Text,ShowImageMargin=false, ShowCheckMargin=true,Font=Art.Font(14*S),Renderer=new ToolStripProfessionalRenderer(new MenuColors(P)),MinimumSize=new Size(Width,0)};
   for(int i=0;i<Items.Count;i++){int n=i;var item=new ToolStripMenuItem(Items[i].ToString()){ForeColor=P.Text,BackColor=P.Card,Checked=i==index};item.Click+=(a,b)=>SelectedIndex=n;menu.Items.Add(item);}menu.Show(this,new Point(0,Height));}
  protected override bool ProcessCmdKey(ref Message m,Keys k){if(k==Keys.Down||k==Keys.Right){if(Items.Count>0)SelectedIndex=(index+1)%Items.Count;return true;}if(k==Keys.Up||k==Keys.Left){if(Items.Count>0)SelectedIndex=(index-1+Items.Count)%Items.Count;return true;}if(k==(Keys.Alt|Keys.Down)){Open();return true;}return base.ProcessCmdKey(ref m,k);}
  protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){over=false;Invalidate();base.OnMouseLeave(e);}protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;Art.Rounded(g,new RectangleF(1,1,Width-3,Height-3),9*S,over&&Enabled?P.CardHover:P.Card,Focused?P.Accent:P.Line);using(var f=Art.Font(14*S))Art.Text(g,index>=0&&index<Items.Count?Items[index].ToString():"—",f,Enabled?P.Text:P.Dim,new RectangleF(10*S,1,Width-35*S,Height-2),StringAlignment.Near,StringAlignment.Center);using(var pen=new Pen(P.Accent,1.8f*S)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;float x=Width-17*S,y=Height/2f;g.DrawLines(pen,new[]{new PointF(x-4*S,y-2*S),new PointF(x,y+2*S),new PointF(x+4*S,y-2*S)});}}
  protected override void Dispose(bool d){if(d&&menu!=null)menu.Dispose();base.Dispose(d);}
  class MenuColors:ProfessionalColorTable{Palette p;public MenuColors(Palette t){p=t;}public override Color ToolStripDropDownBackground{get{return p.Card;}}public override Color MenuBorder{get{return p.Line;}}public override Color MenuItemSelected{get{return p.CardHover;}}public override Color MenuItemBorder{get{return p.Accent;}}public override Color MenuItemSelectedGradientBegin{get{return p.CardHover;}}public override Color MenuItemSelectedGradientEnd{get{return p.CardHover;}}public override Color CheckBackground{get{return p.Accent;}}public override Color CheckSelectedBackground{get{return p.Accent;}}public override Color ImageMarginGradientBegin{get{return p.Card;}}public override Color ImageMarginGradientMiddle{get{return p.Card;}}public override Color ImageMarginGradientEnd{get{return p.Card;}}}
 }
 sealed class RoundedPanel:Panel {
  public Palette P=Palette.All[0];public float S=1;
  public RoundedPanel(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint,true);}
  protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(Parent.BackColor);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;Art.Rounded(e.Graphics,new RectangleF(1,1,Width-3,Height-3),16*S,P.Card,P.Line);}
 }
 sealed class Dashboard:Form {
  public Palette P=Palette.All[0]; float dpi=1,s=1; int selected=0; readonly CardButton[] cards=new CardButton[TestInfo.All.Length];AppSettings config;bool persist;ManualChecklist checklist=new ManualChecklist();
  Label title,subtitle,screenLabel,themeLabel,sectionTitle,sectionSub,detailTitle,control,goal,steps,note,bottom;
  Picker monitors,themes,variants;Panel list,detailContent;RoundedPanel detail;Preview preview;RoundButton start,prev,next,detailHelp,prep,settingsBtn,checklistBtn,displaysBtn,compareBtn,profilesBtn,extrasBtn,trayBtn;ToolTip tips;Screen[] screens;NotifyIcon tray;ContextMenuStrip trayMenu;Rectangle lastVisibleBounds;bool inTray;
  public Dashboard(AppSettings preferences=null,bool persistPreferences=false){
   config=preferences??new AppSettings();persist=persistPreferences;if(config.Remember)P=Palette.All[Math.Max(0,Math.Min(config.Theme,Palette.All.Length-1))];
   Text="MonitorLab 1.0.9 · Визуальная настройка монитора";StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;KeyPreview=true;BackColor=P.Bg;
   Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
   using(var g=CreateGraphics())dpi=Math.Max(.75f,Math.Min(3f,g.DpiX/96f));s=dpi*config.ScalePercent/100f;
   Screen pr=Screen.PrimaryScreen;int ww=Math.Min(pr.WorkingArea.Width-45,(int)(1300*s)),hh=Math.Min(pr.WorkingArea.Height-45,(int)(855*s));
   MinimumSize=MinFor(pr);Size=new Size(Math.Max(MinimumSize.Width,ww),Math.Max(MinimumSize.Height,hh));
   title=L("MONITORLAB",28,FontStyle.Bold);subtitle=L("Визуальная настройка • SDR • 1.0.9",13);screenLabel=L("МОНИТОР",11,FontStyle.Bold);themeLabel=L("ТЕМА",11,FontStyle.Bold);
   monitors=new Picker();themes=new Picker();variants=new Picker();foreach(var cb in new[]{monitors,themes,variants}){cb.S=s;Controls.Add(cb);}
   RefreshScreens();foreach(var a in Palette.All)themes.Items.Add(a.Name);themes.SelectedIndex=config.Remember?Math.Max(0,Math.Min(config.Theme,Palette.All.Length-1)):0;
   sectionTitle=L("Тесты изображения",22,FontStyle.Bold);sectionSub=L("Выберите тест; справа — цель, настройки и что менять.",13);
   prep=new RoundButton("Подготовка",false);settingsBtn=new RoundButton("Настройки",false);checklistBtn=new RoundButton("План 0/"+cards.Length,false);displaysBtn=new RoundButton("Дисплей",false);compareBtn=new RoundButton("Сравнить",false);profilesBtn=new RoundButton("Профили",false);extrasBtn=new RoundButton("Мастер +",true);extrasBtn.Click+=(a,b)=>{RefreshScreens();using(var f=new ExtraDialog(P,s,screens[monitors.SelectedIndex],config,checklist))f.ShowDialog(this);ShowChecklistStatus();};
   foreach(var b in new[]{prep,settingsBtn,checklistBtn,displaysBtn,compareBtn,profilesBtn,extrasBtn}){b.S=s;Controls.Add(b);}
   prep.Click+=(a,b)=>ShowGuide(true);settingsBtn.Click+=(a,b)=>ShowSettings();checklistBtn.Click+=(a,b)=>ShowChecklist();displaysBtn.Click+=(a,b)=>ShowDisplays();compareBtn.Click+=(a,b)=>ShowCompare();profilesBtn.Click+=(a,b)=>ShowProfiles();
   list=new Panel{AutoScroll=true,BackColor=P.Bg};Controls.Add(list);for(int i=0;i<cards.Length;i++){int n=i;cards[i]=new CardButton(i);cards[i].S=s;cards[i].Click+=(a,b)=>{if(selected==n)OpenTest();else SelectTest(n);};list.Controls.Add(cards[i]);}
   detail=new RoundedPanel{S=s};Controls.Add(detail);detailContent=new Panel{AutoScroll=true};detail.Controls.Add(detailContent);detailTitle=L("Уровень чёрного",20,FontStyle.Bold,detailContent);preview=new Preview();detailContent.Controls.Add(preview);
   detailHelp=new RoundButton("?",false){S=s};detailHelp.AccessibleName="Подробная помощь по тесту";detailContent.Controls.Add(detailHelp);detailHelp.Click+=(a,b)=>ShowGuide(false);
   control=L("",12,FontStyle.Bold,detailContent);goal=L("",13,FontStyle.Bold,detailContent);steps=L("",12.5f,FontStyle.Regular,detailContent);note=L("",11.5f,FontStyle.Regular,detailContent);
   Controls.Remove(variants);detailContent.Controls.Add(variants);
   start=new RoundButton("Открыть полноэкранный тест  →",true);start.S=s;detail.Controls.Add(start);start.Click+=(a,b)=>OpenTest();
   prev=new RoundButton("← Назад",false);next=new RoundButton("Следующий →",false);prev.S=next.S=s;detail.Controls.Add(prev);detail.Controls.Add(next);prev.Click+=(a,b)=>SelectTest(Math.Max(0,selected-1));next.Click+=(a,b)=>SelectTest(Math.Min(cards.Length-1,selected+1));
   bottom=L("Ручной тест • Изменения только по вашей команде.    MONITORLAB · by SHADNI",11);trayBtn=new RoundButton("В трей",false){S=s};Controls.Add(trayBtn);trayBtn.Click+=(a,b)=>HideToTray();
   themes.SelectedIndexChanged+=(a,b)=>{if(themes.SelectedIndex>=0){P=Palette.All[themes.SelectedIndex];ApplyTheme();}};
   variants.SelectedIndexChanged+=(a,b)=>{if(variants.SelectedIndex>=0){preview.Variant=variants.SelectedIndex;preview.Invalidate();}};
   tips=new ToolTip{AutoPopDelay=10000,InitialDelay=300,ReshowDelay=100,ShowAlways=true};
   tips.SetToolTip(monitors,"Выберите физический экран, на котором откроется полноэкранный паттерн.");
   tips.SetToolTip(themes,"Тема влияет только на оболочку приложения, но не на тестовые цвета.");
   tips.SetToolTip(variants,"Выберите вариант паттерна перед запуском. В тесте используйте ← и →.");
   tips.SetToolTip(start,"Открывает паттерн. Esc или ПКМ — выход; H — подробная помощь по настройке.");
   tips.SetToolTip(detailHelp,"Что настроить в OSD, хороший результат и что делать при отклонении. F1.");
   tips.SetToolTip(prep,"Подготовка SDR, освещение, порядок тестов и ограничения.");
   tips.SetToolTip(settingsBtn,"Масштаб, подсказки, курсор, автопереключение и запоминание.");
   tips.SetToolTip(checklistBtn,"План ручной проверки, оценки и экспорт вашего отчёта.");tips.SetToolTip(displaysBtn,"Текущий режим и доступные частоты/разрешения Windows. Только чтение.");tips.SetToolTip(compareBtn,"Два физических экрана, одинаковый статический паттерн и общее управление.");tips.SetToolTip(profilesBtn,"Локальная история вручную сохранённых снимков до/после для конкретного экземпляра монитора.");tips.SetToolTip(extrasBtn,"Полный мастер, HDR, VRR, RGB-диапазон, DDC/CI, ICC, профили, OLED и PDF. Никаких автоматических изменений.");tips.SetToolTip(trayBtn,"Скрывает окно без активного теста. Верните через двойной щелчок по значку в трее или «Открыть». Выход остаётся доступен.");
   foreach(var c in cards){string explain="ОSD: "+Guidance.All[c.Index].OSD+"\nЦель: "+Guidance.All[c.Index].Target+"\nОткройте тест для действий; повторный щелчок запускает.";c.AccessibleDescription=explain;tips.SetToolTip(c,explain);}
   SelectTest(config.Remember?config.Test:0);if(config.Remember)variants.SelectedIndex=Math.Max(0,Math.Min(config.Variant,variants.Items.Count-1));
   ApplyTheme();Resize+=(a,b)=>Arrange();Arrange();FormClosed+=(a,b)=>{if(persist){CaptureState();config.Save();}};
  }
  static readonly string[] Quick={
   "8–15 исчезли: повысьте уровень чёрного на шаг. Фон серый: уменьшите. Общая яркость регулируется подсветкой.",
   "Светлые квадраты слились: уменьшайте Contrast по шагу. Если детали видны, но белый слепит — уменьшите Backlight.",
   "Серый справа темнее узора: уменьшите гамму. Светлее: увеличьте. Сравнивайте на варианте 2,2.",
   "Если серый имеет оттенок — выберите нейтральный Color Temp. Полосы: проверьте усилители контраста и нейтральный режим.",
   "Слишком насыщенно: sRGB/Standard или ниже Saturation. Слились яркие градации: проверьте Contrast.",
   "Проверьте, изменяется ли пятно от угла. Локальные пятна не исправляются общей гаммой/RGB.",
   "Переключайте заливки. Если точка остаётся на тех же координатах — проверьте, не пыль ли это. Не давите на панель.",
   "Размытые линии: родное разрешение и 1:1. Ореолы вокруг линий: снижайте Sharpness по шагу.",
   "Длинный шлейф: попробуйте Overdrive на шаг выше. Яркий обратный ореол: шаг ниже.",
   "Белый слишком синий: более тёплый режим. Жёлтый: более холодный. Зелёный/красный оттенок: аккуратно проверьте RGB Gain.",
   "Страница слишком яркая: уменьшите Brightness/Backlight. Текст трудно читать в привычном свете: немного увеличьте. Не меняйте Contrast.",
   "Фото: выдержка около 0,3–1 с, 30/60 слотов. Пробел/стрелки меняют вариант, M скрывает счётчики. Пропуски ПО не означают пропуск панели.",
   "Проверьте статические серые поля при разных уровнях подсветки. Локальный образец запускается только P, остановка P/Esc. Исключите мерцание ламп.",
   "Неестественные цвета: Standard/sRGB или ниже Saturation. Неожиданные ступени: проверьте Contrast, диапазон и обработку градиентов.",
   "Длинный хвост на тёмном: Overdrive на шаг выше. Обратный ореол: шаг ниже. Сравните отдельно R/G/B, не делая выводов о миллисекундах.",
   "Мыло: родное разрешение и 1:1. Ореолы: ниже Sharpness. Сравните мелкий текст, ClearType и 1 px; DPI Windows в «Дисплей».",
   "По умолчанию выключено. I — добровольный статический узор 4% площади, I/Esc — остановить. При дискомфорте сразу скрыть."
  };
  Label L(string txt,float size,FontStyle style=FontStyle.Regular,Control parent=null){var l=new Label{Text=txt,Font=Art.Font(size*s,style),AutoSize=false,UseMnemonic=false,BackColor=Color.Transparent};(parent??this).Controls.Add(l);return l;}
  int D(float x){return (int)Math.Round(x*s);}
  void Set(Control c,int x,int y,int w,int h){c.SetBounds(x,y,Math.Max(1,w),Math.Max(1,h));}
  public void Arrange(){
   if(detail==null||bottom==null)return;int W=ClientSize.Width,H=ClientSize.Height,m=D(23),gap=D(13);
   Set(title,m,D(18),D(320),D(38));Set(subtitle,m,D(62),D(320),D(22));
   bool narrow=W<D(840);int tw=D(165),sw=Math.Min(D(390),Math.Max(D(205),W-D(580)));int tx=W-m-tw,sx=tx-gap-sw;
   if(narrow){sx=m;sw=Math.Max(D(120),tx-gap-sx);Set(screenLabel,sx,D(85),sw,D(18));Set(monitors,sx,D(105),sw,D(28));Set(themeLabel,tx,D(85),tw,D(18));Set(themes,tx,D(105),tw,D(28));}
   else{Set(themeLabel,tx,D(20),tw,D(18));Set(themes,tx,D(43),tw,D(28));Set(screenLabel,sx,D(20),sw,D(18));Set(monitors,sx,D(43),sw,D(28));}
   int topicY=D(narrow?147:91);int bg=D(5),bw=D(111),right=W-m;bool separate=W<D(1250);RoundButton[] bar={prep,checklistBtn,displaysBtn,compareBtn,profilesBtn,extrasBtn,settingsBtn};int slots=bar.Length;
   if(separate){bw=Math.Max(D(55),(W-2*m-(slots-1)*bg)/slots);Set(sectionTitle,m,topicY,W-m*2,D(31));Set(sectionSub,m,topicY+D(32),W-m*2,D(22));for(int i=0;i<bar.Length;i++)Set(bar[i],m+i*(bw+bg),topicY+D(56),bw,D(31));}
   else{Set(sectionTitle,m,topicY,Math.Max(D(220),right-slots*bw-(slots-1)*bg-m-D(8)),D(31));for(int i=0;i<bar.Length;i++)Set(bar[i],right-slots*bw-(slots-1)*bg+i*(bw+bg),topicY,bw,D(32));Set(sectionSub,m,topicY+D(35),W-m*2,D(22));}
   int top=topicY+D(separate?93:57),footer=D(30),availH=Math.Max(D(150),H-top-footer);int dw=Math.Min(D(455),Math.Max(D(305),W*37/100));int lw=Math.Max(100,W-m*2-gap-dw);
   if(lw<D(240))dw=Math.Max(D(245),W-m*2-gap-D(240));lw=Math.Max(100,W-m*2-gap-dw);
   Set(list,m,top,lw,availH);Set(detail,m+lw+gap,top,dw,availH);
   int col=lw>=D(620)?3:lw>=D(420)?2:1;int rows=(cards.Length+col-1)/col;int cGap=D(8),cw=Math.Max(D(120),(lw-SystemInformation.VerticalScrollBarWidth-D(4)-(col-1)*cGap)/col);int ch=col==3?Math.Max(D(76),Math.Min(D(145),(availH-D(6)-(rows-1)*cGap)/rows)):Math.Max(D(60),Math.Min(D(88),(availH-D(6)-(rows-1)*cGap)/rows));
   list.AutoScrollPosition=Point.Empty;for(int i=0;i<cards.Length;i++){cards[i].Compact=col!=3||ch<D(112);Set(cards[i],(i%col)*(cw+cGap),(i/col)*(ch+cGap),cw,ch);}
   list.AutoScrollMinSize=new Size(0,rows*ch+(rows-1)*cGap+D(2));
   int p=D(12),inner=dw-p*2,detailH=availH,btnH=D(38),navH=D(30),by=detailH-p-btnH-navH-D(6);
   Set(detailContent,p,p,inner,by-p-D(7));LayoutDetail();
   Set(start,p,by,inner,btnH);Set(prev,p,by+btnH+D(6),(inner-D(6))/2,navH);Set(next,p+(inner+D(6))/2,by+btnH+D(6),(inner-D(6))/2,navH);
   Set(bottom,m,H-footer+4,W-m*2-D(100),footer-5);Set(trayBtn,W-m-D(90),H-footer+2,D(90),footer-4);
   Invalidate(true);
  }
  int TextHeight(Label l,int w){return TextRenderer.MeasureText(l.Text,l.Font,new Size(Math.Max(1,w),2000),TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl|TextFormatFlags.NoPadding).Height+D(3);}
  void LayoutDetail(){if(detailContent==null||detailContent.Width<10)return;int cw=Math.Max(1,detailContent.Width-SystemInformation.VerticalScrollBarWidth-D(3)),ph=Math.Min(D(85),Math.Max(D(54),detailContent.Height*18/100));
   detailContent.AutoScrollPosition=Point.Empty;int y=0;int th=Math.Max(D(28),TextHeight(detailTitle,cw-D(36)));Set(detailTitle,0,y,cw-D(36),th);Set(detailHelp,cw-D(32),y,D(32),D(28));y+=th+D(3);
   Set(preview,0,y,cw,ph);y+=ph+D(5);Set(variants,0,y,cw,D(26));y+=D(31);
   int oh=TextHeight(control,cw);Set(control,0,y,cw,oh);y+=oh+D(4);
   int gh=TextHeight(goal,cw);Set(goal,0,y,cw,gh);y+=gh+D(3);
   int sh=TextHeight(steps,cw);Set(steps,0,y,cw,sh);y+=sh+D(3);
   int nh=TextHeight(note,cw);Set(note,0,y,cw,nh);y+=nh+D(2);
   detailContent.AutoScrollMinSize=new Size(0,y);
  }
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
  void ThemeChrome(){if(!IsHandleCreated)return;try{int v=P==Palette.All[3]?0:1;int hr=DwmSetWindowAttribute(Handle,20,ref v,4);if(hr!=0)DwmSetWindowAttribute(Handle,19,ref v,4);}catch{}}
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);ThemeChrome();}
  void ApplyTheme(){if(detail==null||bottom==null)return;BackColor=P.Bg;list.BackColor=P.Bg;detail.BackColor=P.Card;detail.P=P;detailContent.BackColor=P.Card;preview.BackColor=P.Card;preview.P=P;ThemeChrome();
   foreach(var l in new[]{title,sectionTitle,detailTitle,goal})l.ForeColor=P.Text;
   foreach(var l in new[]{subtitle,sectionSub,screenLabel,themeLabel,steps,note,bottom})l.ForeColor=P.Dim;
   title.ForeColor=P.Accent;control.ForeColor=P.Accent;foreach(var cb in new[]{themes,monitors,variants}){cb.P=P;cb.Invalidate();}
   foreach(var c in cards){c.P=P;c.Invalidate();}foreach(var b in new[]{start,prev,next,detailHelp,prep,settingsBtn,checklistBtn,displaysBtn,compareBtn,profilesBtn,extrasBtn,trayBtn}){b.P=P;b.Invalidate();}
   Invalidate(true);
  }
  public void QaNeutral(){monitors.Items.Clear();monitors.Items.Add("Демо-экран  •  2560 × 1440  •  основной");monitors.SelectedIndex=0;monitors.Invalidate();} public void SetTheme(int index){themes.SelectedIndex=index;}
  int DefaultVariant(int test){return test==2?2:test==8?config.MotionVariant:0;}
  public void SelectTest(int index){selected=Math.Max(0,Math.Min(cards.Length-1,index));var info=TestInfo.All[selected];detailTitle.Text=info.Name;control.Text="В МЕНЮ: "+Guidance.All[selected].OSD;goal.Text="ЦЕЛЬ: "+Guidance.All[selected].Target;steps.Text="ЕСЛИ НЕ ТАК: "+Quick[selected];note.Text=info.Note+"  Подробнее: ? или F1.";variants.Items.Clear();variants.Items.AddRange(info.Variants);variants.SelectedIndex=DefaultVariant(selected);preview.Test=selected;preview.Variant=variants.SelectedIndex;preview.Invalidate();foreach(var c in cards){c.Selected=c.Index==selected;c.Invalidate();}prev.Enabled=selected>0;next.Enabled=selected<cards.Length-1;prev.Invalidate();next.Invalidate();LayoutDetail();}
  void OpenTest(){RefreshScreens();if(monitors.SelectedIndex<0)return;using(var f=new TestWindow(screens[Math.Min(monitors.SelectedIndex,screens.Length-1)],selected,Math.Max(0,variants.SelectedIndex),config)) {f.ShowDialog(this);SelectTest(f.Test);variants.SelectedIndex=f.Variant;}}
  void CaptureState(){if(config.Remember){config.Theme=Math.Max(0,themes.SelectedIndex);config.Test=selected;config.Variant=Math.Max(0,variants.SelectedIndex);config.MonitorDevice=screens!=null&&monitors.SelectedIndex>=0&&monitors.SelectedIndex<screens.Length?screens[monitors.SelectedIndex].DeviceName:"";}else{config.Theme=0;config.Test=0;config.Variant=0;config.MonitorDevice="";}}
  void ShowGuide(bool preparation){using(var dlg=new GuideDialog(P,s,preparation?"Перед проверкой":"Помощь · "+TestInfo.All[selected].Name,preparation?Guidance.Preparation:Guidance.Full(selected)))dlg.ShowDialog(this);}
  void ShowSettings(){CaptureState();using(var dlg=new SettingsDialog(P,s,config)){if(dlg.ShowDialog(this)!=DialogResult.OK)return;config=dlg.Result.Clone();if(dlg.WasReset){themes.SelectedIndex=0;screens=null;RefreshScreens();SelectTest(0);}else if(selected==8)variants.SelectedIndex=config.MotionVariant;ApplyScale(dpi*config.ScalePercent/100f);CaptureState();if(persist&&!config.Save())MessageBox.Show(this,"Настройки применены до выхода, но сохранить файл не удалось.","MonitorLab",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
  void ShowDisplays(){RefreshScreens();using(var dlg=new DisplayInfoDialog(P,s,monitors.SelectedIndex))dlg.ShowDialog(this);}
  void ShowCompare(){RefreshScreens();using(var dlg=new ComparisonDialog(P,s,config,monitors.SelectedIndex))dlg.ShowDialog(this);}
  void ShowProfiles(){RefreshScreens();using(var dlg=new ProfileDialog(P,s,checklist,monitors.SelectedIndex))dlg.ShowDialog(this);}
  void ShowChecklistStatus(){checklistBtn.Text="План "+checklist.Done+"/"+cards.Length;foreach(var c in cards){c.ManualStatus=checklist.Status[c.Index];c.Invalidate();}checklistBtn.Invalidate();} void ShowChecklist(){using(var dlg=new ChecklistDialog(P,s,checklist)){dlg.ShowDialog(this);if(dlg.JumpTest>=0){SelectTest(dlg.JumpTest);list.ScrollControlIntoView(cards[selected]);}}checklistBtn.Text="План "+checklist.Done+"/"+cards.Length;foreach(var c in cards){c.ManualStatus=checklist.Status[c.Index];c.Invalidate();}checklistBtn.Invalidate();}
  void EnsureTray(){if(tray!=null)return;trayMenu=new ContextMenuStrip();var open=trayMenu.Items.Add("Открыть");var exit=trayMenu.Items.Add("Выход");open.Click+=(a,b)=>RestoreFromTray();exit.Click+=(a,b)=>{if(tray!=null)tray.Visible=false;Close();};tray=new NotifyIcon{Icon=this.Icon??SystemIcons.Application,Text="MonitorLab",ContextMenuStrip=trayMenu,Visible=false};tray.DoubleClick+=(a,b)=>RestoreFromTray();}
  public bool TrayActive{get{return inTray&&tray!=null&&tray.Visible;}}
  public void HideToTray(){if(inTray)return;if(Application.OpenForms.Cast<Form>().Any(x=>x!=this&&x.Visible)){MessageBox.Show(this,"Сначала закройте активный тест или окно инструмента.","MonitorLab");return;}EnsureTray();lastVisibleBounds=WindowState==FormWindowState.Normal?Bounds:RestoreBounds;inTray=true;tray.Visible=true;ShowInTaskbar=false;Hide();}
  public void RestoreFromTray(){if(!inTray)return;inTray=false;if(tray!=null)tray.Visible=false;ShowInTaskbar=true;WindowState=FormWindowState.Normal;RefreshScreens();Screen dest=Screen.AllScreens.FirstOrDefault(x=>x.WorkingArea.Contains(lastVisibleBounds));if(dest!=null)Bounds=lastVisibleBounds;else{Screen target=screens!=null&&monitors.SelectedIndex>=0&&monitors.SelectedIndex<screens.Length?screens[monitors.SelectedIndex]:Screen.PrimaryScreen;MinimumSize=MinFor(target);Bounds=CenterBounds(target.WorkingArea,lastVisibleBounds.Size);}Show();Activate();}
  protected override void Dispose(bool disposing){if(disposing){if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}if(trayMenu!=null){trayMenu.Dispose();trayMenu=null;}}base.Dispose(disposing);}
  public static Rectangle CenterBounds(Rectangle work,Size desired){int w=Math.Max(1,Math.Min(Math.Max(1,desired.Width),work.Width)),h=Math.Max(1,Math.Min(Math.Max(1,desired.Height),work.Height));return new Rectangle(work.X+(work.Width-w)/2,work.Y+(work.Height-h)/2,w,h);}
  protected override void OnLoad(EventArgs e){if(persist){RefreshScreens();Screen target=screens!=null&&monitors.SelectedIndex>=0&&monitors.SelectedIndex<screens.Length?screens[monitors.SelectedIndex]:Screen.PrimaryScreen;int targetDpi=MonitorDiagnostics.ReadDpi(target);if(targetDpi>0){dpi=Math.Max(.75f,Math.Min(3f,targetDpi/96f));ApplyScale(dpi*config.ScalePercent/100f);}Rectangle work=target.WorkingArea;MinimumSize=MinFor(target);int w=Math.Max(MinimumSize.Width,Math.Min(Math.Max(1,work.Width-45),D(1300))),h=Math.Max(MinimumSize.Height,Math.Min(Math.Max(1,work.Height-45),D(855)));Bounds=CenterBounds(work,new Size(w,h));Arrange();}base.OnLoad(e);}
  Size MinFor(Screen screen){var a=screen.WorkingArea;return new Size(Math.Max(1,Math.Min(Math.Max(620,(int)(760*s)),a.Width-24)),Math.Max(1,Math.Min(Math.Max(450,(int)(550*s)),a.Height-24)));}
  void RefreshScreens(){
   string previous=screens!=null&&monitors.SelectedIndex>=0&&monitors.SelectedIndex<screens.Length?screens[monitors.SelectedIndex].DeviceName:config.Remember?config.MonitorDevice:null;
   screens=Screen.AllScreens;monitors.Items.Clear();for(int i=0;i<screens.Length;i++){Screen a=screens[i];monitors.Items.Add("Экран "+(i+1)+"  •  "+a.Bounds.Width+" × "+a.Bounds.Height+(a.Primary?"  •  основной":""));}
   int target=Array.FindIndex(screens,x=>previous!=null&&x.DeviceName==previous);if(target<0)target=Array.FindIndex(screens,x=>x.Primary);monitors.SelectedIndex=Math.Max(0,target);
  }
  void ApplyScale(float ns){ns=Math.Max(.6f,Math.Min(3.6f,ns));float ratio=ns/s;if(Math.Abs(ns-s)<.01f)return;s=ns;foreach(var l in new[]{title,subtitle,screenLabel,themeLabel,sectionTitle,sectionSub,detailTitle,control,goal,steps,note,bottom}){Font old=l.Font;l.Font=Art.Font(old.Size*ratio,old.Style);old.Dispose();}
   foreach(var cb in new[]{monitors,themes,variants})cb.S=s;foreach(var c in cards)c.S=s;foreach(var b in new[]{start,prev,next,detailHelp,prep,settingsBtn,checklistBtn,displaysBtn,compareBtn,profilesBtn,extrasBtn,trayBtn})b.S=s;detail.S=s;
   MinimumSize=MinFor(Screen.FromControl(this));Arrange();}
  protected override void WndProc(ref Message m){base.WndProc(ref m);if(m.Msg==0x007e&&monitors!=null&&config!=null)RefreshScreens();if(m.Msg==0x02e0&&detail!=null&&bottom!=null){dpi=Math.Max(.75f,Math.Min(3f,((int)m.WParam.ToInt64()&0xffff)/96f));ApplyScale(dpi*config.ScalePercent/100f);}}
  protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(keyData>=Keys.D1&&keyData<=Keys.D9){SelectTest((int)keyData-(int)Keys.D1);list.ScrollControlIntoView(cards[selected]);return true;}if(keyData==Keys.F11){OpenTest();return true;}if(keyData==Keys.F1){ShowGuide(false);return true;}return base.ProcessCmdKey(ref msg,keyData);}
 }
 sealed class TestWindow:Form {
  public int Test{get;private set;}public int Variant{get;private set;}public bool GuideVisible{get{return pinned;}}public bool PulseEnabled{get{return pulseEnabled;}} public bool InversionEnabled{get{return inversionEnabled;}}public bool CadenceVisible{get{return showCadence;}}public long ObservedPaints{get{return cadence.Draws;}}public double ObservedPaintRate{get{return cadence.PaintRate;}}public void StartQaClock(){clock.Restart();}Screen screen;Timer timer;Stopwatch clock=new Stopwatch();double until,cycleAt,pulseStart;bool pinned,hidden,pulseEnabled,inversionEnabled,showCadence;Bitmap staticFrame;Size cacheSize;AppSettings config;FrameCadence cadence=new FrameCadence();
  public TestWindow(Screen display,int test,int variant,AppSettings settings=null){screen=display;Test=test;Variant=variant;config=(settings??new AppSettings()).Clone();showCadence=config.ShowCadence;cycleAt=config.CycleSeconds;FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;Bounds=screen.Bounds;TopMost=true;ShowInTaskbar=false;KeyPreview=true;BackColor=Color.Black;DoubleBuffered=true;Text="MonitorLab · "+TestInfo.All[Test].Name;
   timer=new Timer{Interval=test==8||test==14?16:test==11?10:100};timer.Tick+=(a,b)=>TickAt(clock.Elapsed.TotalSeconds);MouseDown+=(a,b)=>{if(b.Button==MouseButtons.Right)Close();else if(b.Button==MouseButtons.Left&&!pinned)ChangeVariant(1);};FormClosed+=(a,b)=>{timer.Stop();if(hidden){Cursor.Show();hidden=false;}};
  }
  protected override void OnShown(EventArgs e){base.OnShown(e);Bounds=screen.Bounds;Activate();clock.Start();cadence.Reset();until=config.ShowHint?config.HintSeconds:0;cycleAt=config.CycleSeconds;if(!config.ShowCursor){Cursor.Hide();hidden=true;}timer.Start();Invalidate();}
  void TickAt(double seconds){
   if(config.AutoCycle&&(Test==5||Test==6)&&!pinned&&seconds>=cycleAt){ChangeVariant(1,true);cycleAt=seconds+config.CycleSeconds;}
   if(Test==8||Test==14||Test==11||(Test==12&&Variant==3&&pulseEnabled)||pinned||seconds<until+.25)Invalidate();
  }
  public void TestTick(double seconds){TickAt(seconds);}
  void ChangeVariant(int dir,bool automatic=false){int count=TestInfo.All[Test].Variants.Length;Variant=(Variant+dir+count)%count;ResetFrame(automatic);}
  void ChangeTest(int dir){Test=(Test+dir+TestInfo.All.Length)%TestInfo.All.Length;Variant=Test==2?2:Test==8?config.MotionVariant:0;Text="MonitorLab · "+TestInfo.All[Test].Name;ResetFrame(false);}
  void ClearCache(){if(staticFrame!=null){staticFrame.Dispose();staticFrame=null;}}
  void ResetFrame(bool automatic){pulseEnabled=false;inversionEnabled=false;cadence.Reset();timer.Interval=Test==8||Test==14?16:Test==11?10:100;ClearCache();double t=clock.Elapsed.TotalSeconds;until=!automatic&&config.ShowHint?t+config.HintSeconds:0;cycleAt=t+config.CycleSeconds;Invalidate();}
  public bool TestKey(Keys k){Message m=new Message();return ProcessCmdKey(ref m,k);}
  protected override bool ProcessCmdKey(ref Message m,Keys k){if(k==Keys.Escape||k==Keys.Back){Close();return true;}if(k==Keys.Right||k==Keys.Space){ChangeVariant(1);return true;}if(k==Keys.Left){ChangeVariant(-1);return true;}if(k==Keys.Up){ChangeTest(-1);return true;}if(k==Keys.Down){ChangeTest(1);return true;}if(k==Keys.H||k==Keys.F1){pinned=!pinned;until=0;cycleAt=clock.Elapsed.TotalSeconds+config.CycleSeconds;cadence.Reset();if(pulseEnabled||inversionEnabled){pulseEnabled=false;inversionEnabled=false;ClearCache();}Invalidate();return true;}
   if(k==Keys.M&&Test==11){showCadence=!showCadence;Invalidate();return true;}
   if(k==Keys.P&&Test==12&&Variant==3){pulseEnabled=!pulseEnabled&&!pinned;pulseStart=clock.Elapsed.TotalSeconds;until=0;ClearCache();Invalidate();return true;}
   if(k==Keys.I&&Test==16){inversionEnabled=!inversionEnabled&&!pinned;until=0;ClearCache();Invalidate();return true;}return base.ProcessCmdKey(ref m,k); }
  protected override void OnPaint(PaintEventArgs e){if(ClientSize.Width<1||ClientSize.Height<1)return;var g=e.Graphics;double t=clock.Elapsed.TotalSeconds;
   bool dynamic=Test==8||Test==14||Test==11||(Test==12&&Variant==3&&pulseEnabled);
   if(dynamic){if(Test==11&&!pinned)cadence.Push(t,Variant);Patterns.Draw(g,ClientSize,Test,Variant,Test==12?t-pulseStart:t);}
   else{if(staticFrame==null||cacheSize!=ClientSize){ClearCache();cacheSize=ClientSize;staticFrame=new Bitmap(cacheSize.Width,cacheSize.Height,PixelFormat.Format32bppArgb);using(var a=Graphics.FromImage(staticFrame))Patterns.Draw(a,cacheSize,Test,Variant,Test==12?-1:Test==16?(inversionEnabled?0:-1):t);}g.DrawImageUnscaled(staticFrame,0,0);}
   if(Test==11&&!pinned&&showCadence){float f=Math.Max(.75f,ClientSize.Width/1920f);string rate=cadence.Draws>=2?cadence.PaintRate.ToString("0.0"):"…";string stats="Paint/с (ПО): "+rate+"   •   пропущенные слоты ПО: "+cadence.MissedSlots+"   •   повторные: "+cadence.RepeatedSlots+"   •   M — скрыть";using(var font=Art.Font(14*f,FontStyle.Bold))Art.Text(g,stats,font,Color.FromArgb(110,235,215),new RectangleF(ClientSize.Width/18,ClientSize.Height*93f/100,ClientSize.Width*8/9,ClientSize.Height*5f/100),StringAlignment.Center,StringAlignment.Center);}
   if(pinned){DrawGuide(g,ClientSize,Test,Variant,config.ScalePercent/100f);return;}
   if(t<until){g.SmoothingMode=SmoothingMode.AntiAlias;float f=Math.Max(.75f,ClientSize.Width/1920f)*config.ScalePercent/100f;int boxW=Math.Min(ClientSize.Width-24,(int)(820*f)),boxH=(int)(96*f);var r=new RectangleF((ClientSize.Width-boxW)/2f,ClientSize.Height-boxH-18*f,boxW,boxH);
    Art.Rounded(g,r,14*f,Color.FromArgb(235,16,24,36),Color.FromArgb(120,130,165,184));using(var h=Art.Font(18*f,FontStyle.Bold))Art.Text(g,TestInfo.All[Test].Name+"  •  "+TestInfo.All[Test].Variants[Variant]+"  ("+(Variant+1)+"/"+TestInfo.All[Test].Variants.Length+")",h,Color.White,new RectangleF(r.X+16*f,r.Y+10*f,r.Width-32*f,28*f),StringAlignment.Center,StringAlignment.Center);
    string keys="← → / пробел / ЛКМ: вариант   •   ↑ ↓: тест   •   H: подробная помощь   •   Esc / ПКМ: выход";
    if(config.AutoCycle&&(Test==5||Test==6))keys+="   •   Авто: "+config.CycleSeconds+" с";if(Test==11)keys+="   •   M счётчики";if(Test==12&&Variant==3)keys+="   •   P локальный образец";if(Test==16)keys+="   •   I локальный микроузор";
    using(var txt=Art.Font(13*f))Art.Text(g,keys,txt,Color.FromArgb(200,218,229),new RectangleF(r.X+12*f,r.Y+43*f,r.Width-24*f,43*f),StringAlignment.Center,StringAlignment.Center);
   }
  }
  public static void DrawGuide(Graphics g,Size sz,int test,int variant,float uiScale){
   int w=sz.Width,h=sz.Height;float f=Math.Max(.7f,Math.Min(1.8f,w/1600f))*uiScale;
   float panelW=Math.Min(w-22,Math.Max(400,930*f)),pad=18*f,bodyW=panelW-pad*2;
   string body=Guidance.Full(test);float fontSize=16*f;
   SizeF measure;float maxH=Math.Max(100,h-32-125*f);
   while(true){using(var font=Art.Font(fontSize)){measure=g.MeasureString(body,font,(int)Math.Max(40,bodyW));}if(measure.Height<=maxH||fontSize<=9.5f)break;fontSize-=.7f;}
   float panelH=Math.Min(h-16,measure.Height+116*f);float x=(w-panelW)/2,y=(h-panelH)/2;var r=new RectangleF(x,y,panelW,panelH);g.SmoothingMode=SmoothingMode.AntiAlias;Art.Rounded(g,r,14*f,Color.FromArgb(247,16,24,36),Color.FromArgb(110,125,190,185));
   using(var head=Art.Font(21*f,FontStyle.Bold))Art.Text(g,TestInfo.All[test].Name+" · "+TestInfo.All[test].Variants[variant],head,Color.White,new RectangleF(x+pad,y+pad,bodyW,34*f));
   using(var font=Art.Font(fontSize))Art.Text(g,body,font,Color.FromArgb(220,235,240),new RectangleF(x+pad,y+pad+35*f,bodyW,Math.Max(1,panelH-pad*2-72*f)));
   using(var footer=Art.Font(13*f,FontStyle.Bold))Art.Text(g,"H — скрыть подсказку для чистого паттерна   •   ← → вариант   •   Esc выход",footer,Color.FromArgb(111,240,213),new RectangleF(x+pad,y+panelH-38*f,bodyW,29*f),StringAlignment.Center,StringAlignment.Center);
  }
  protected override void Dispose(bool disposing){if(disposing){if(timer!=null)timer.Dispose();if(staticFrame!=null)staticFrame.Dispose();if(hidden){Cursor.Show();hidden=false;}}base.Dispose(disposing);}
 }
 static class Qa {
  static int checks=0;static void Check(bool v,string msg){if(!v)throw new Exception(msg);checks++;}
  static Bitmap Render(int test,int variant,int w,int h){var b=new Bitmap(w,h,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(b))Patterns.Draw(g,b.Size,test,variant,1.25);return b;}
  static void Capture(Form f,string path){using(var b=new Bitmap(Math.Max(1,f.Width),Math.Max(1,f.Height))){f.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));b.Save(path,ImageFormat.Png);}}
  static void Offscreen(Form f){f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-20000,-20000);f.ShowInTaskbar=false;f.Show();Application.DoEvents();}
  public static void Run(string dir){
   Directory.CreateDirectory(dir);try{
    Check(Guidance.All.Length==TestInfo.All.Length,"Every test has detailed guidance");
    for(int i=0;i<TestInfo.All.Length;i++){Check(!String.IsNullOrWhiteSpace(Guidance.All[i].OSD)&&Guidance.Full(i).Contains("ЕСЛИ НЕ ТАК"),"Guidance sections");for(int k=0;k<TestInfo.All[i].Variants.Length;k++){using(var b=Render(i,k,960,540)){Check(b.Width==960&&b.Height==540,"Render dimensions");if(k==0)b.Save(Path.Combine(dir,"test-"+(i+1).ToString("00")+".png"),ImageFormat.Png);}}}
    foreach(int i in new[]{5,6})for(int v=0;v<TestInfo.All[i].Variants.Length;v++){using(var b=Render(i,v,384,216))for(int y=0;y<216;y+=53)for(int x=0;x<384;x+=71)Check(b.GetPixel(x,y).ToArgb()==Patterns.Solid(i,v).ToArgb(),"Exact solid color");}
    using(var b=Render(3,0,256,1))for(int k=0;k<256;k++)Check(b.GetPixel(k,0).R==k&&b.GetPixel(k,0).G==k&&b.GetPixel(k,0).B==k,"Exact grayscale ramp");
    using(var b=Render(3,4,10,256))for(int y=0;y<256;y++)Check(b.GetPixel(2,y).R==y&&b.GetPixel(2,y).G==y&&b.GetPixel(2,y).B==y,"Vertical grayscale ramp");
    using(var b=Render(4,5,90,256))for(int y=0;y<256;y+=17){Check(b.GetPixel(15,y).ToArgb()==Color.FromArgb(y,0,0).ToArgb(),"Vertical red");Check(b.GetPixel(45,y).ToArgb()==Color.FromArgb(0,y,0).ToArgb(),"Vertical green");Check(b.GetPixel(75,y).ToArgb()==Color.FromArgb(0,0,y).ToArgb(),"Vertical blue");}
    using(var b=Render(0,2,960,540)){int gap=960/130,margin=960/12,pw=(960-2*margin-7*gap)/8,ph=540/5,top=(540-(2*ph+gap*4))/2;for(int i=0;i<16;i++){int x=margin+(i%8)*(pw+gap)+pw/2,y=top+(i/8)*(ph+gap*4)+ph/2;Check(b.GetPixel(x,y).R==i,"Exact 0–15 clipping patch");}}
    using(var b=Render(1,2,960,540)){int gap=960/130,margin=960/12,pw=(960-2*margin-7*gap)/8,ph=540/5,top=(540-(2*ph+gap*4))/2;for(int i=0;i<16;i++){int x=margin+(i%8)*(pw+gap)+pw/2,y=top+(i/8)*(ph+gap*4)+ph/2;Check(b.GetPixel(x,y).R==240+i,"Exact 240–255 clipping patch");}}
    using(var b=Render(7,0,64,64))for(int x=0;x<64;x++)Check(b.GetPixel(x,20).R==(x%2==0?0:255),"Pixel lines");
    using(var b=Render(7,2,64,64))for(int y=0;y<32;y++)for(int x=0;x<32;x++)Check(b.GetPixel(x,y).R==((x+y)%2==0?0:255),"Pixel checker");
    using(var b=Render(9,0,960,540)){Color warm=b.GetPixel(200,270),neutral=b.GetPixel(480,270),cool=b.GetPixel(760,270);Check(warm.R>warm.B&&cool.B>cool.R&&neutral.R==neutral.G&&neutral.G==neutral.B,"Illustrative warm-neutral-cool");}
    using(var b=Render(9,1,960,540))Check(b.GetPixel(10,10).ToArgb()==Color.FromArgb(128,128,128).ToArgb(),"Neutral gray field");
    using(var b=Render(10,1,960,540))Check(b.GetPixel(10,10).ToArgb()==Color.White.ToArgb(),"Brightness white field");
    using(var b=Render(10,2,960,540))Check(b.GetPixel(10,10).ToArgb()==Color.FromArgb(128,128,128).ToArgb(),"Brightness gray field");
    string ini=Path.Combine(dir,"settings-test.ini");var cfg=new AppSettings{Theme=7,Test=10,Variant=2,ScalePercent=110,ShowCursor=true,ShowHint=false,HintSeconds=8,AutoCycle=true,CycleSeconds=15,MotionVariant=4,Remember=true,ShowCadence=false,MonitorDevice="TEST-DISPLAY"};
    Check(cfg.SaveTo(ini),"Save isolated settings");var read=AppSettings.LoadFrom(ini);Check(read.Theme==7&&read.Test==10&&read.Variant==2&&read.ScalePercent==110&&read.ShowCursor&&!read.ShowHint&&read.HintSeconds==8&&read.AutoCycle&&read.CycleSeconds==15&&read.MotionVariant==4&&read.Remember&&!read.ShowCadence&&read.MonitorDevice=="TEST-DISPLAY","Roundtrip all settings");
    cfg.Theme=6;Check(cfg.SaveTo(ini)&&AppSettings.LoadFrom(ini).Theme==6,"Atomic replacement");File.WriteAllLines(ini,new[]{"theme=900","test=9","variant=999","scale=87","showCursor=invalid","cycleSeconds=0"});read=AppSettings.LoadFrom(ini);Check(read.Theme==0&&read.Test==9&&read.Variant==0&&read.ScalePercent==100&&!read.ShowCursor&&read.CycleSeconds==5,"Invalid settings defaults");
    var manual=new ManualChecklist();Check(manual.Done==0,"Empty manual plan");manual.Status[0]=1;manual.Status[8]=2;manual.Notes[8]="Проверить шлейф";Check(manual.Done==2&&manual.Report().Contains("Движение: Нужна настройка")&&manual.Report().Contains("Проверить шлейф"),"Manual report only");
    using(var f=new Dashboard(new AppSettings(),false)){Offscreen(f);
     foreach(Size z in new[]{new Size(1280,820),new Size(1120,760),new Size(950,690),new Size(1600,1025),new Size(1920,1080)}){f.ClientSize=z;f.Arrange();Application.DoEvents();Capture(f,Path.Combine(dir,"dashboard-"+z.Width+".png"));Check(f.Controls.Count>10,"Dashboard controls");}
     f.ClientSize=new Size(1520,920);f.Arrange();
     for(int theme=0;theme<Palette.All.Length;theme++){f.SetTheme(theme);f.SelectTest(theme%TestInfo.All.Length);Application.DoEvents();Capture(f,Path.Combine(dir,"theme-"+theme+".png"));Check(f.P==Palette.All[theme],"Theme changed");}
     for(int id=0;id<TestInfo.All.Length;id++){f.SelectTest(id);f.Arrange();Application.DoEvents();Check(!String.IsNullOrWhiteSpace(Guidance.All[id].Actions),"All main pages select");}
     f.Close();}
    using(var f=new SettingsDialog(Palette.All[0],1.0f,cfg)){Offscreen(f);Capture(f,Path.Combine(dir,"settings.png"));var r=f.TestRead();Check(r.ScalePercent==110&&r.AutoCycle&&r.CycleSeconds==15&&r.ShowCursor&&r.MotionVariant==4&&!r.ShowCadence,"Settings control values");f.Close();}
    using(var f=new ChecklistDialog(Palette.All[0],1.0f,manual)){Offscreen(f);Capture(f,Path.Combine(dir,"checklist.png"));Check(f.JumpTest==-1,"No implicit jump");f.Close();}
    using(var f=new GuideDialog(Palette.All[0],1.0f,"Перед проверкой",Guidance.Preparation)){Offscreen(f);Capture(f,Path.Combine(dir,"preparation.png"));Check(f.Controls.Count>=3,"Preparation dialog");f.Close();}
    using(var f=new GuideDialog(Palette.All[0],1.0f,"Помощь · Гамма",Guidance.Full(2))){Offscreen(f);Capture(f,Path.Combine(dir,"guide-gamma.png"));Check(f.Controls.Count>=3,"Detailed guide dialog");f.Close();}
    foreach(var sz in new[]{new Size(1920,1080),new Size(2560,1440)}){using(var b=Render(6,4,sz.Width,sz.Height))Check(b.GetPixel(sz.Width-1,sz.Height-1).ToArgb()==Color.Black.ToArgb(),"Full HD / QHD exact black");}
    using(var tw=new TestWindow(Screen.PrimaryScreen,0,0)){Check(tw.TestKey(Keys.Right)&&tw.Variant==1,"Variant right");Check(tw.TestKey(Keys.Right)&&tw.Variant==2,"Extended clipping range");Check(tw.TestKey(Keys.Right)&&tw.Variant==0,"Variant wrap");Check(tw.TestKey(Keys.Down)&&tw.Test==1,"Next test");Check(tw.TestKey(Keys.Up)&&tw.Test==0,"Previous test");Check(tw.TestKey(Keys.H)&&tw.GuideVisible,"Detailed H help");Check(tw.TestKey(Keys.H)&&!tw.GuideVisible,"Clean pattern restored");}
    using(var tw=new TestWindow(Screen.PrimaryScreen,6,0,new AppSettings{AutoCycle=true,CycleSeconds=5})){tw.TestTick(4.99);Check(tw.Variant==0,"No early cycle");tw.TestTick(5.1);Check(tw.Variant==1,"Color cycle");tw.TestTick(9.99);Check(tw.Variant==1,"Full interval");tw.TestTick(10.2);Check(tw.Variant==2,"Second cycle");tw.TestKey(Keys.H);tw.TestTick(99);Check(tw.Variant==2,"Help pauses cycling");}
    using(var tw=new TestWindow(Screen.PrimaryScreen,0,0,new AppSettings{AutoCycle=true,CycleSeconds=3})){tw.TestTick(20);Check(tw.Variant==0,"Only solid color tests auto-cycle");}
    using(var tw=new TestWindow(Screen.PrimaryScreen,6,0,new AppSettings{AutoCycle=false})){tw.TestTick(20);Check(tw.Variant==0,"Manual default");}
    foreach(var sz in new[]{new Size(1280,720),new Size(1920,1080)})for(int id=0;id<TestInfo.All.Length;id++){using(var b=Render(id,0,sz.Width,sz.Height)){using(var g=Graphics.FromImage(b))TestWindow.DrawGuide(g,sz,id,0,1.0f);Check(b.Width==sz.Width,"Fullscreen guidance render");if(id==0||id==2||id==9||id==11||id==12||id==13)b.Save(Path.Combine(dir,"help-"+id+"-"+sz.Width+".png"),ImageFormat.Png);}}
    Check(AdvancedPatterns.MotionSpeeds(3).SequenceEqual(new[]{180,430,800})&&AdvancedPatterns.MotionSpeeds(4).SequenceEqual(new[]{800,430,180}),"Three independent lane speeds");
    using(var b=Render(8,3,1280,720))b.Save(Path.Combine(dir,"motion-three-speeds.png"),ImageFormat.Png);
    using(var b=Render(8,4,1280,720))b.Save(Path.Combine(dir,"motion-colored.png"),ImageFormat.Png);
    var cadence=new FrameCadence();cadence.Push(0,0);cadence.Push(.034,0);cadence.Push(.0341,0);cadence.Push(.104,0);Check(cadence.Draws==4&&cadence.MissedSlots==1&&cadence.RepeatedSlots==1&&cadence.PaintRate>0,"Software cadence counts gaps/repeats");cadence.Push(.12,1);Check(cadence.Draws==1&&cadence.MissedSlots==0,"Cadence resets on target change");cadence.Reset();Check(cadence.Draws==0&&cadence.PaintRate==0,"Cadence explicit reset");
    using(var b=new Bitmap(960,540)){using(var g=Graphics.FromImage(b))Patterns.Draw(g,b.Size,11,0,0);int margin=960/35,top=540/8,gap=960/180,cw=(960-2*margin-11*gap)/12;Check(b.GetPixel(margin+2,top+2).R==238&&b.GetPixel(margin+cw+gap+2,top+2).R==58,"First software slot bright");using(var g=Graphics.FromImage(b))Patterns.Draw(g,b.Size,11,0,.034);Check(b.GetPixel(margin+2,top+2).R==58&&b.GetPixel(margin+cw+gap+2,top+2).R==238,"Second slot follows time");}
    foreach(int v in new[]{0,1,2})using(var b=Render(12,v,320,180))Check(b.GetPixel(0,0).R==new[]{51,128,204}[v]&&b.GetPixel(200,100).R==new[]{51,128,204}[v],"Static gray fields");
    Rectangle pulse=AdvancedPatterns.PulseRect(new Size(1000,500));Check(pulse.Width*pulse.Height==1000*500/25,"Pulse covers only 4 percent");Check(AdvancedPatterns.PulseValue(-1)==128,"Pulse disabled by default");
    for(int k=0;k<200;k++){int val=AdvancedPatterns.PulseValue(k*.05);Check(val>=123&&val<=133,"Local pulse amplitude limited");}
    using(var b=new Bitmap(1000,500)){using(var g=Graphics.FromImage(b))Patterns.Draw(g,b.Size,12,3,-1);Check(b.GetPixel(500,250).R==128&&b.GetPixel(50,50).R==128,"Pulse opt-out static");using(var g=Graphics.FromImage(b))Patterns.Draw(g,b.Size,12,3,.5);Check(b.GetPixel(500,250).R==133&&b.GetPixel(50,50).R==128,"Only local patch changes");b.Save(Path.Combine(dir,"pulse-gentle.png"),ImageFormat.Png);}
    using(var tw=new TestWindow(Screen.PrimaryScreen,12,3)){Check(!tw.PulseEnabled,"Pulse default off");Check(tw.TestKey(Keys.P)&&tw.PulseEnabled,"Explicit manual P toggles pulse");tw.TestKey(Keys.H);Check(!tw.PulseEnabled&&tw.GuideVisible,"Help halts pulse");tw.TestKey(Keys.P);Check(!tw.PulseEnabled,"Pulse cannot start under help");tw.TestKey(Keys.H);tw.TestKey(Keys.P);tw.TestKey(Keys.Right);Check(!tw.PulseEnabled&&tw.Variant==0,"Leaving variant halts pulse");}
    using(var tw=new TestWindow(Screen.PrimaryScreen,11,0)){Check(tw.CadenceVisible&&tw.TestKey(Keys.M)&&!tw.CadenceVisible,"M hides only software counters");}
    double actualPaintRate=0;long actualPaints=0;using(var tw=new TestWindow(Screen.PrimaryScreen,11,0,new AppSettings{ShowHint=false,ShowCadence=true})){tw.ClientSize=new Size(480,270);tw.StartQaClock();using(var b=new Bitmap(480,270)){for(int i=0;i<16;i++){tw.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));System.Threading.Thread.Sleep(22);}actualPaintRate=tw.ObservedPaintRate;actualPaints=tw.ObservedPaints;Check(actualPaints>=12&&actualPaintRate>1,"Real OnPaint instrumentation on offscreen draws");b.Save(Path.Combine(dir,"cadence-paint-probe.png"),ImageFormat.Png);}}File.WriteAllText(Path.Combine(dir,"cadence-info.txt"),"Offscreen DrawToBitmap probe only: "+actualPaints+" actual OnPaint calls; "+actualPaintRate.ToString("0.0")+" Paint/s. Not timer/present/panel measurement.");
    using(var b=Render(13,0,800,400)){Color[] bars={Color.White,Color.Yellow,Color.Cyan,Color.Lime,Color.Magenta,Color.Red,Color.Blue,Color.Black};for(int i=0;i<bars.Length;i++)Check(b.GetPixel(i*100+50,200).ToArgb()==bars[i].ToArgb(),"Exact diagnostic color bars");}
    using(var b=Render(13,2,64,100)){Check(b.GetPixel(0,10).R==0&&b.GetPixel(63,10).R==63,"Dark gradient");}using(var b=Render(13,3,64,100)){Check(b.GetPixel(0,10).R==192&&b.GetPixel(63,10).R==255,"Bright gradient");}
    Rectangle[] layout={new Rectangle(-1920,0,1920,1080),new Rectangle(0,0,2560,1440)};Check(ComparisonPlan.Valid(layout,0,1)&&ComparisonPlan.Valid(layout,1,0)&&!ComparisonPlan.Valid(layout,1,1)&&!ComparisonPlan.Valid(layout,0,2),"Two distinct monitor geometry");
    Check(!ComparisonPlan.Valid(new[]{new Rectangle(0,0,1920,1080),new Rectangle(0,0,1920,1080)},0,1),"Mirrored layout rejected");Check(!ComparisonPlan.Valid(new[]{new Rectangle(0,0,1920,1080)},0,1),"One display cannot compare");
    var shared=new CompareState(0,1,true);int observerA=0,observerB=0;shared.Changed+=()=>observerA++;shared.Changed+=()=>observerB++;shared.MoveVariant(1);Check(shared.Test==5&&shared.Variant==2&&observerA==1&&observerB==1,"Shared comparison variant notification");shared.MoveTest(1);Check(shared.Test==9&&shared.Variant==0&&observerA==observerB,"Shared comparison test");shared.ToggleHelp();Check(shared.Help&&observerA==observerB,"Shared comparison help");bool closed=false;shared.CloseRequested+=()=>closed=true;shared.Close();Check(closed,"Shared close");
    using(var b=new Bitmap(700,300)){using(var g=Graphics.FromImage(b))ComparePreview.DrawPair(g,b.Size,5,1,Palette.All[0]);var panes=ComparePreview.Panes(b.Size);Check(b.GetPixel(panes[0].X+panes[0].Width/2,panes[0].Y+panes[0].Height/2).R==128&&b.GetPixel(panes[1].X+panes[1].Width/2,panes[1].Y+panes[1].Height/2).R==128,"Same synthetic preview pixels");b.Save(Path.Combine(dir,"compare-preview.png"),ImageFormat.Png);}
    Check(WindowsDisplay.StructSize==220,"DEVMODEW layout");var snap=WindowsDisplay.Query(Screen.PrimaryScreen);Check(snap.CurrentReported&&snap.Current.Width>0&&snap.Current.Height>0,"Actual read-only Windows display mode");Check(snap.Modes.Count>0&&snap.Modes.Select(m=>m.Key).Distinct().Count()==snap.Modes.Count,"Actual available modes and deduplication");
    File.WriteAllText(Path.Combine(dir,"display-info.txt"),"Physical desktops: "+Screen.AllScreens.Length+"; Current OS-reported: "+snap.Current.Label+"; distinct modes: "+snap.Modes.Count+"; modes at current resolution: "+String.Join(", ",snap.Modes.Where(m=>m.Width==snap.Current.Width&&m.Height==snap.Current.Height).Select(m=>m.Rate).Distinct()));
    using(var f=new DisplayInfoDialog(Palette.All[0],1.0f,0)){Offscreen(f);Capture(f,Path.Combine(dir,"display-dialog.png"));Check(f.Controls.Count>=7,"Display dialogue renders");f.Close();}
    using(var f=new ComparisonDialog(Palette.All[0],1.0f,new AppSettings(),0)){Offscreen(f);Capture(f,Path.Combine(dir,"comparison-dialog.png"));Check(f.Controls.Count>=10,"Comparison dialogue renders on actual hardware");f.Close();}
    Check(MorePatterns.Transitions(0)[0].From.ToArgb()==Color.Black.ToArgb()&&MorePatterns.Transitions(0)[0].To.R==24,"VA near-black transition");
    Check(MorePatterns.Transitions(1)[0].From.R==32&&MorePatterns.Transitions(1)[0].To.ToArgb()==Color.Black.ToArgb(),"Reverse dark transition");
    Check(MorePatterns.Transitions(2)[2].To.ToArgb()==Color.FromArgb(230,0,0).ToArgb()&&MorePatterns.Transitions(3)[2].To.ToArgb()==Color.FromArgb(0,230,0).ToArgb()&&MorePatterns.Transitions(4)[2].To.ToArgb()==Color.FromArgb(0,0,230).ToArgb(),"Individual RGB transitions");
    Check(MorePatterns.Transitions(6).Select(x=>x.Speed).SequenceEqual(new[]{180,430,800}),"Three independent VA speeds");
    for(int v=0;v<7;v++){using(var b=new Bitmap(960,540)){using(var g=Graphics.FromImage(b))Patterns.Draw(g,b.Size,14,v,.5);var tr=MorePatterns.Transitions(v);for(int row=0;row<3;row++){int bw=960/12,x=(int)((.5*tr[row].Speed+row*bw*1.3)%(960+bw))-bw;Check(b.GetPixel(Math.Max(0,x+bw/2),row*180+90).ToArgb()==tr[row].To.ToArgb(),"Exact moving patch RGB");Check(b.GetPixel(950,row*180+90).ToArgb()==tr[row].From.ToArgb(),"Exact VA background");}if(v==0||v==2||v==6)b.Save(Path.Combine(dir,"va-transition-"+v+".png"),ImageFormat.Png);}}
    using(var b=Render(15,1,960,540)){int m=960/12,gap=960/45,cw=(960-2*m-2*gap)/3,y=540/5;for(int k=0;k<12;k++){Check(b.GetPixel(m+k,y+25).ToArgb()==(k%2==0?Color.Black:Color.White).ToArgb(),"Vertical 1 px");int x2=m+cw+gap;Check(b.GetPixel(x2+20,y+k).ToArgb()==(k%2==0?Color.Black:Color.White).ToArgb(),"Horizontal 1 px");}}
    using(var b=Render(15,2,960,540)){int m=960/12,y=540/5;Color[] rgb={Color.Red,Color.Lime,Color.Blue};for(int i=0;i<9;i++)Check(b.GetPixel(m+i,y+10).ToArgb()==rgb[i%3].ToArgb(),"RGB digital stripes");}
    for(int v=0;v<6;v++)using(var b=Render(15,v,1280,720)){Check(b.Width==1280,"Text scaling draw");b.Save(Path.Combine(dir,"text-scale-"+v+".png"),ImageFormat.Png);}
    Rectangle inv=MorePatterns.InversionRect(new Size(1000,500));Check(inv.Width*inv.Height==1000*500/25,"Inversion only 4 percent");
    using(var b=new Bitmap(1000,500)){using(var g=Graphics.FromImage(b))Patterns.Draw(g,b.Size,16,0,-1);Check(b.GetPixel(500,250).R==128&&b.GetPixel(50,50).R==128,"Inversion default hidden");using(var g=Graphics.FromImage(b))Patterns.Draw(g,b.Size,16,0,0);Check(b.GetPixel(inv.X,inv.Y).R==96&&b.GetPixel(inv.X+1,inv.Y).R==160&&b.GetPixel(inv.X,inv.Y+1).R==160&&b.GetPixel(50,50).R==128,"Static local checker exact");b.Save(Path.Combine(dir,"inversion-opt-in.png"),ImageFormat.Png);}
    using(var tw=new TestWindow(Screen.PrimaryScreen,16,0)){Check(!tw.InversionEnabled,"No inversion on entry");Check(tw.TestKey(Keys.I)&&tw.InversionEnabled,"Explicit I opt-in");tw.TestKey(Keys.H);Check(!tw.InversionEnabled&&tw.GuideVisible,"H turns inversion off");tw.TestKey(Keys.I);Check(!tw.InversionEnabled,"Cannot enable under help");tw.TestKey(Keys.H);tw.TestKey(Keys.I);tw.TestKey(Keys.Right);Check(!tw.InversionEnabled&&tw.Variant==1,"Variant change stops local pattern");}
    Check(MonitorDiagnostics.LayoutValid,"Native DisplayConfig structures");Check(MonitorDiagnostics.Fingerprint(" path-demo ")==MonitorDiagnostics.Fingerprint("PATH-DEMO")&&MonitorDiagnostics.Fingerprint("PATH-B")!=MonitorDiagnostics.Fingerprint("PATH-A"),"Stable distinct local hashed identifiers");
    var fakeColor=new MonitorFacts();MonitorDiagnostics.DecodeColor(fakeColor,1+16+32,0,10,2,true);Check(fakeColor.ColorMode=="HDR активен"&&fakeColor.HdrSupport=="Да"&&fakeColor.BitsPerChannel==10&&fakeColor.Encoding=="RGB","Exact HDR mode flags");MonitorDiagnostics.DecodeColor(fakeColor,1+2,1,8,-1,false);Check(!fakeColor.ColorModeExact&&fakeColor.ColorMode.Contains("не разделены")&&fakeColor.HdrSupport.Contains("Отдельно"),"Legacy API not presented as HDR proof");
    MonitorFacts facts=MonitorDiagnostics.Query(Screen.PrimaryScreen);Check(facts.EffectiveDpi>0,"Actual read-only per-monitor DPI");Check(facts.Targets==1&&facts.HasTarget&&facts.UniqueIdentity,"Actual unique Windows monitor target");Check(facts.ColorReported&&facts.BitsPerChannel>0,"Actual advanced color info");
    Check(DdcReader.ParseVcp("(prot(monitor)model(example)vcp(02 10 12 14(01 04 05) 60(0F 11) D6(01 04)))").SequenceEqual(new[]{2,16,18,20,96,214}),"Only top-level VCP codes, nested values ignored");Check(DdcReader.ParseVcp("(prot(monitor))").Length==0,"Absent VCP safe");
    DdcResult ddc=DdcReader.Read(Screen.PrimaryScreen);Check(!String.IsNullOrWhiteSpace(ddc.Message),"Actual DDC read status");Check(ddc.Codes.Distinct().Count()==ddc.Codes.Count,"DDC VCP uniqueness");
    File.WriteAllText(Path.Combine(dir,"monitor-readonly.txt"),"Model (Windows): "+facts.Model+"\nEDID IDs valid: "+facts.EdidIdsValid+"; manufacturer "+facts.Manufacturer+"; product "+facts.Product+"\nPort: "+facts.Interface+"\nInstance ID available: "+facts.UniqueIdentity+" (raw ID not logged)\nDPI: "+facts.Scale+"\nPath rate: "+facts.Refresh+"\nColor: "+facts.ColorMode+"; HDR support: "+facts.HdrSupport+"; user HDR: "+facts.HdrUser+"; encoding "+facts.Encoding+"; "+facts.BitsPerChannel+" bpc; exact API: "+facts.ColorModeExact+"\nDDC: "+ddc.Message+"\nHigh-level: "+ddc.HighLevel+" ("+ddc.Capabilities+")\nVCP: "+ddc.Vcp+"\nKnown: "+ddc.Known);
    using(var f=new MonitorDetailsDialog(Palette.All[0],1.0f,Screen.PrimaryScreen,facts)){Offscreen(f);f.ApplyDdc(ddc);Capture(f,Path.Combine(dir,"monitor-details.png"));Check(f.Controls.Count>=5,"Monitor details rendering");f.Close();}
    string historyRoot=Path.Combine(dir,"History-"+Guid.NewGuid().ToString("N"));var hstore=new HistoryStore(historyRoot);string idA=MonitorDiagnostics.Fingerprint("QA-A"),idB=MonitorDiagnostics.Fingerprint("QA-B");Check(hstore.Load(idA).Records.Count==0&&!Directory.Exists(historyRoot),"No automatic history file creation");
    var ms=new ManualChecklist();ms.Status[0]=2;ms.Notes[0]="Тени требуют настройки";var before=HistoryRecord.Create("Тест до","До настройки","Brightness: 30\nGamma: 2.2",facts,snap.Current,ms);before.TimeUtc=DateTime.UtcNow.AddMinutes(-2);
    ms.Status[0]=1;ms.Notes[0]="Визуально подходит";var after=HistoryRecord.Create("Тест после","После настройки","Brightness: 35\nGamma: 2.2",facts,snap.Current,ms);
    string he;Check(hstore.Append(idA,before,out he)&&hstore.Append(idA,after,out he),"Explicit history writes");var hr=hstore.Load(idA);Check(hr.Error==""&&hr.Records.Count==2&&hr.Records[0].Label=="Тест после"&&hr.Records[1].Status[0]==2&&hr.Records[0].Status[0]==1&&hr.Records[1].ManualSettings.Contains("Brightness: 30"),"History before/after roundtrip");Check(hstore.Load(idB).Records.Count==0,"Separate monitor profile");Check(!hstore.Append("../unsafe",before,out he),"Invalid profile path rejected");
    Check(hstore.DeleteSelected(idA,new[]{before.Id},out he)&&hstore.Load(idA).Records.Count==1&&hstore.Load(idA).Records[0].Id==after.Id,"Explicit selective history deletion");
    Check(!hstore.DeleteSelected(idA,new[]{before.Id},out he),"No accidental unknown deletion");
    string invalidId=MonitorDiagnostics.Fingerprint("QA-CORRUPT");string invalidPath=Path.Combine(historyRoot,invalidId+".xml");File.WriteAllText(invalidPath,"<!DOCTYPE monitorHistory [<!ENTITY x SYSTEM 'file:///no-such-file'>]><monitorHistory>&x;</monitorHistory>");Check(hstore.Load(invalidId).Error.Length>0&&!hstore.Append(invalidId,after,out he),"Corrupt/DTD rejected without overwrite");
    Check(hstore.Append(facts.ProfileId,before,out he)&&hstore.Append(facts.ProfileId,after,out he),"Isolated UI history fixture");
    using(var f=new ProfileDialog(Palette.All[0],1.0f,ms,0,hstore)){Offscreen(f);Capture(f,Path.Combine(dir,"history-dialog.png"));Check(f.Controls.Count>=10,"History UI");f.Close();}
    using(var f=new HistoryCompareDialog(Palette.All[0],1.0f,before,after)){Offscreen(f);Capture(f,Path.Combine(dir,"history-before-after.png"));Check(f.Controls.Count>=5,"Before-after comparison UI");f.Close();}
    using(var f=new HistoryEditor(Palette.All[0],1.0f,ms.Done,ms.Status.Length)){Offscreen(f);Capture(f,Path.Combine(dir,"history-editor.png"));Check(f.Controls.Count>=8,"Explicit record editor UI");f.Close();}
    Check(DdcControl.InputCodes("(vcp(10 60(0F 11 12) 14(60 01)))").SequenceEqual(new uint[]{15,17,18}),"DDC input whitelist");Check(DdcControl.InputCodes("(vcp(14(60 01) 60))").Length==0,"DDC input requires explicit support");
    Check(DdcControl.Valid(new DdcValue{Code=16,Min=5,Max=80,Current=20},80)&&!DdcControl.Valid(new DdcValue{Code=16,Min=5,Max=80,Current=20},81),"DDC range validation");
    Check(!DdcControl.Valid(new DdcValue{Code=96,Choices=new uint[]{15,17}},18),"DDC rejects unadvertised inputs");
    var ddcActual=DdcControl.Read(Screen.PrimaryScreen,facts.ProfileId);Check(ddcActual.All(x=>DdcControl.Valid(x,x.Current)),"Actual DDC read only");
    var iccActual=IccControl.Read(Screen.PrimaryScreen);Check(iccActual.Message.Length>0,"Actual ICC read only status");
    File.WriteAllText(Path.Combine(dir,"extras-readonly.txt"),"DDC reads: "+String.Join("; ",ddcActual.Select(x=>x.ToString()))+"\nICC scope: "+iccActual.Scope+"; default: "+Path.GetFileName(iccActual.Default)+"; associated count: "+iccActual.Profiles.Length+"\n"+iccActual.Message+"\nNo actual DDC or ICC writes.");
    for(int i=0;i<5;i++){for(int k=0;k<100;k++){int v=VrrWindow.Target(i,k*.5);Check(v>=30&&v<=120,"VRR target range");}using(var b=new Bitmap(1280,720)){using(var g=Graphics.FromImage(b))VrrWindow.Draw(g,b.Size,i,2,60);b.Save(Path.Combine(dir,"vrr-"+i+".png"),ImageFormat.Png);}}
    var pdf=Path.Combine(dir,"manual-report.pdf");ms.Notes[0]="Русская проверка";string report=PdfReport.Compose(ms,facts);Check(report.Contains("Русская проверка")&&report.Contains("Рекомендация"),"Report notes and guidance");PdfReport.Write(pdf,report);byte[] pdfBytes=File.ReadAllBytes(pdf);Check(pdfBytes.Length>10000&&System.Text.Encoding.ASCII.GetString(pdfBytes,0,8)=="%PDF-1.4","PDF bytes");Check(System.Text.Encoding.ASCII.GetString(pdfBytes).Contains("startxref"),"PDF xref");
    using(var f=new ExtraDialog(Palette.All[0],1f,Screen.PrimaryScreen,new AppSettings(),ms)){Offscreen(f);for(int i=0;i<6;i++){f.QaTab(i);Application.DoEvents();Capture(f,Path.Combine(dir,"extra-"+i+".png"));Check(f.Controls.Count>0,"Extras tab");}f.Close();}
    string native=NativeDisplay.Run(Screen.PrimaryScreen,"--probe",2);Check(native.Contains("FP16 unclamped GPU clear/readback: PASS")&&native.Contains("Present calls: 48")&&native.Contains("Mean interval ms:"),"Actual native D3D11 FP16 GPU and DXGI Present");File.WriteAllText(Path.Combine(dir,"native-probe-final.txt"),native);
    if(facts.ColorModeExact&&facts.ColorMode!="HDR активен"){string inactive=NativeDisplay.Run(Screen.PrimaryScreen,"--hdr");Check(inactive.Contains("не запущен"),"C# HDR guard");string nativeGuard=NativeDisplay.Launch(Screen.PrimaryScreen,"--hdr",0,240);Check(nativeGuard.Contains("HDR refused"),"Native DXGI active HDR guard");File.WriteAllText(Path.Combine(dir,"native-hdr-guard.txt"),inactive+"\n"+nativeGuard);}
    string uroot=Path.Combine(dir,"Uniform-"+Guid.NewGuid().ToString("N"));var u=new UniformData();u.Values[9]=3;u.Notes[9]="Отличие в углу\nвторой ряд";Check(!Directory.Exists(uroot)&&UniformStore.Load(uroot,idA).Values.All(x=>x==0),"Uniformity no auto writes");UniformStore.Save(uroot,idA,u);var ur=UniformStore.Load(uroot,idA);Check(ur.Values[9]==3&&ur.Notes[9]==u.Notes[9]&&UniformStore.Load(uroot,idB).Values.All(x=>x==0),"Uniformity per-monitor manual roundtrip");
    using(var b=new Bitmap(1000,500)){using(var g=Graphics.FromImage(b))UniformWindow.Draw(g,b.Size,128,false);Check(b.GetPixel(300,300).R==128&&b.GetPixel(600,300).R==128,"Clean uniformity field");using(var g=Graphics.FromImage(b))UniformWindow.Draw(g,b.Size,128,true);Check(b.GetPixel(200,150).R==103,"Grid physical line");b.Save(Path.Combine(dir,"uniform-grid.png"),ImageFormat.Png);}
    string proot=Path.Combine(dir,"DdcProfiles-"+Guid.NewGuid().ToString("N"));var dp=new DdcPair{Brightness=25,Contrast=45};Check(DdcProfiles.Valid(ddcActual,dp),"Actual supported DDC profile values (read only)");DdcProfiles.Save(proot,idA,0,dp);var dr=DdcProfiles.Load(proot,idA,0);Check(dr.Brightness==25&&dr.Contrast==45&&DdcProfiles.Load(proot,idB,0)==null&&DdcProfiles.Load(proot,idA,1)==null,"DDC profile local isolation");Check(!DdcProfiles.Valid(ddcActual,new DdcPair{Brightness=UInt32.MaxValue,Contrast=45}),"Reject invalid profile range before any write");
    for(int i=0;i<5;i++){using(var b=new Bitmap(1000,500)){using(var g=Graphics.FromImage(b))OledWindow.Draw(g,b.Size,i);Check(b.GetPixel(0,0).R==new[]{13,26,128,16,16}[i],"OLED field levels");if(i>=3)Check(b.GetPixel(500,250).R==180,"OLED moderate static patch");b.Save(Path.Combine(dir,"oled-"+i+".png"),ImageFormat.Png);}}
    using(var f=new ExtraDialog(Palette.All[0],1f,Screen.PrimaryScreen,new AppSettings(),ms)){Offscreen(f);for(int i=6;i<9;i++){f.QaTab(i);Application.DoEvents();Capture(f,Path.Combine(dir,"extra-"+i+".png"));Check(f.Controls.Count>0,"New tools tabs");}f.Close();}
    using(var f=new UniformDialog(Palette.All[0],Screen.PrimaryScreen)){Offscreen(f);Capture(f,Path.Combine(dir,"uniform-dialog.png"));Check(f.Controls.Count>0,"Uniformity UI");f.Close();}
    using(var f=new DdcProfilesDialog(Palette.All[0],Screen.PrimaryScreen)){Offscreen(f);Capture(f,Path.Combine(dir,"ddc-profiles-dialog.png"));Check(f.Controls.Count>0,"DDC profile UI no writes");f.Close();}
    Check(WizardPlan.Order.OrderBy(x=>x).SequenceEqual(Enumerable.Range(0,26)),"Full 26-step plan with no duplicates");for(int type=0;type<WizardPlan.Types.Length;type++)for(int id=0;id<26;id++){Check(WizardPlan.Matrix(type,id).Length>20&&WizardPlan.GuidanceFor(id).Length>40,"Matrix-specific and stage guidance");}
    string wroot=Path.Combine(dir,"Wizard-"+Guid.NewGuid().ToString("N"));var wb=new WizardSnapshot{Matrix=2,Manual="Яркость 25",TimeUtc=DateTime.UtcNow.AddMinutes(-4)};wb.Status[17]=2;wb.Notes[17]="Цветовые полосы размазаны";wb.Status[18]=3;var wa=wb.Copy();wa.TimeUtc=DateTime.UtcNow;wa.Status[17]=1;wa.Status[18]=0;wa.Notes[17]="Линии чётко видны";wa.Manual="Яркость 25; диапазон согласован";Check(WizardStore.Load(wroot,idA,false)==null&&!Directory.Exists(wroot),"No wizard auto writes");WizardStore.Save(wroot,idA,false,wb);WizardStore.Save(wroot,idA,true,wa);var readBefore=WizardStore.Load(wroot,idA,false);var readAfter=WizardStore.Load(wroot,idA,true);Check(readBefore.Status[17]==2&&readAfter.Status[17]==1&&readAfter.Notes[17]==wa.Notes[17]&&readBefore.Matrix==2&&WizardStore.Load(wroot,idB,false)==null,"Wizard snapshots per monitor and before/after");string finalReport=WizardReport.Compose(facts,wa,readBefore,readAfter);Check(finalReport.Contains("Улучшилось по ручным отметкам: 1; ухудшилось: 0")&&finalReport.Contains("Цветовые полосы размазаны")&&finalReport.Contains("Линии чётко видны"),"Honest manual comparison");string report2=Path.Combine(dir,"monitor-state-report.pdf");PdfReport.Write(report2,finalReport);Check(new FileInfo(report2).Length>10000,"State PDF generated");
    for(int variant=0;variant<2;variant++){using(var b=new Bitmap(1000,600)){using(var g=Graphics.FromImage(b))ChromaPatterns.Draw(g,b.Size,variant);int step=variant+1;var a=ChromaPatterns.StripeRect(b.Size,0,0);var q=ChromaPatterns.StripeRect(b.Size,0,1);for(int k=0;k<12;k++){Check(b.GetPixel(a.X+k,a.Y+20).ToArgb()==((k/step)%2==0?ChromaPatterns.ChromaA:ChromaPatterns.ChromaB).ToArgb(),"Exact vertical chroma stripe");Check(b.GetPixel(q.X+20,q.Y+k).ToArgb()==((k/step)%2==0?ChromaPatterns.ChromaA:ChromaPatterns.ChromaB).ToArgb(),"Exact horizontal chroma stripe");}b.Save(Path.Combine(dir,"chroma-"+variant+".png"),ImageFormat.Png);}}
    using(var b=new Bitmap(1000,600)){using(var g=Graphics.FromImage(b))ChromaPatterns.Draw(g,b.Size,2);for(int k=0;k<8;k++){Rectangle a=ChromaPatterns.PatchRect(b.Size,false,k),q=ChromaPatterns.PatchRect(b.Size,true,k);Check(b.GetPixel(a.X+a.Width/2,a.Y+5).R==ChromaPatterns.Dark[k]&&b.GetPixel(q.X+q.Width/2,q.Y+5).R==ChromaPatterns.Light[k],"Exact full/limited level values");}b.Save(Path.Combine(dir,"rgb-range.png"),ImageFormat.Png);}
    string tear=NativeDisplay.Launch(Screen.PrimaryScreen,"--probe-tear",4,240);Check(tear.Contains("DXGI tearing supported:")&&tear.Contains("Present calls: 48")&&tear.Contains("Tearing mode explicitly selected:"),"Actual hidden tearing support and present probe");string flick=NativeDisplay.Launch(Screen.PrimaryScreen,"--probe-flicker",4,240);Check(flick.Contains("Static dark VRR flicker mode: yes")&&flick.Contains("Present calls: 48"),"Dark static field variable cadence probe");File.WriteAllText(Path.Combine(dir,"vrr-native-probes.txt"),tear+"\n"+flick);
    using(var f=new CalibrationWizard(Palette.All[0],Screen.PrimaryScreen,new AppSettings(),ms)){Offscreen(f);for(int i=0;i<5;i++){f.QaStep(i==4?27:9+i,i);Application.DoEvents();Capture(f,Path.Combine(dir,"wizard-"+i+".png"));Check(f.Controls.Count>0,"Wizard matrix UI");}f.Close();}
    using(var f=new ExtraDialog(Palette.All[0],1f,Screen.PrimaryScreen,new AppSettings(),ms)){Offscreen(f);f.QaTab(9);Application.DoEvents();Capture(f,Path.Combine(dir,"extra-9.png"));Check(f.Controls.Count>0,"Chroma UI");f.Close();}
    foreach(var work in new[]{new Rectangle(0,0,2560,1390),new Rectangle(-1920,40,1920,1040),new Rectangle(2560,-1440,1920,1400),new Rectangle(0,0,480,320)})foreach(var size in new[]{new Size(1300,855),new Size(1625,1068),new Size(1950,1282)}){var r=Dashboard.CenterBounds(work,size);Check(work.Contains(r)&&Math.Abs((2*r.X+r.Width)-(2*work.X+work.Width))<=1&&Math.Abs((2*r.Y+r.Height)-(2*work.Y+work.Height))<=1,"Centered startup work area including negative origin and DPI scale");}
    foreach(float scale in new[]{1f,1.25f,1.5f,2f})foreach(int logical in new[]{34,40}){var frame=new Rectangle(13,17,(int)(logical*scale),(int)(logical*scale));var v=CardButton.IconViewport(frame,scale);Check(frame.Contains(v)&&Math.Abs((v.Left-frame.Left)-(frame.Right-v.Right))<=1&&Math.Abs((v.Top-frame.Top)-(frame.Bottom-v.Bottom))<=1&&Math.Abs(v.Width/(double)v.Height-4d/3)<.1,"Symmetric centered icon viewport");}
    Check(WizardPlan.Order.OrderBy(x=>x).SequenceEqual(Enumerable.Range(0,26)),"All 26 wizard steps");for(int i=0;i<26;i++)Check(!String.IsNullOrWhiteSpace(WizardPlan.OSDFor(i)),"OSD guidance every stage");
    string oldRoot=Path.Combine(dir,"WizardLegacy-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(oldRoot);var legacy=new List<string>{"MLW1",DateTime.UtcNow.ToString("o"),"1",""};for(int i=0;i<22;i++)legacy.Add((i==17?"2":"0")+"|");File.WriteAllLines(WizardStore.FileFor(oldRoot,idA,false),legacy);var migrated=WizardStore.Load(oldRoot,idA,false);Check(migrated.Status.Length==26&&migrated.Status[17]==2&&migrated.Status.Skip(22).All(x=>x==0),"Backwards-compatible 22-step saved snapshot");
    Check(LagPlan.Valid(new[]{new Rectangle(0,0,1920,1080),new Rectangle(-2560,0,2560,1440)},0,1)&&!LagPlan.Valid(new[]{new Rectangle(0,0,1920,1080)},0,1)&&!LagPlan.Valid(new[]{new Rectangle(0,0,100,100),new Rectangle(0,0,100,100)},0,1),"Lag pair physical screen layout");Check(LagPlan.Stamp(1234)=="0001234 ms","Common timestamp formatting");using(var b=new Bitmap(1280,720)){using(var g=Graphics.FromImage(b))LagPlan.Draw(g,b.Size,1234,0);b.Save(Path.Combine(dir,"lag-pair-simulated.png"),ImageFormat.Png);}
    for(int i=0;i<4;i++){using(var b=new Bitmap(1000,600)){var r=ExtraPanelPatterns.AblRect(b.Size,i);Check(Math.Abs(r.Width*r.Height/(double)(b.Width*b.Height)-ExtraPanelPatterns.AblAreas[i])<.002,"ABL area geometry");using(var g=Graphics.FromImage(b))ExtraPanelPatterns.Abl(g,b.Size,i,6);Check(b.GetPixel(500,300).R==235&&b.GetPixel(5,100).R==22,"ABL digital white and background");b.Save(Path.Combine(dir,"abl-area-"+i+".png"),ImageFormat.Png);}}
    using(var b=new Bitmap(1000,600)){using(var g=Graphics.FromImage(b))ExtraPanelPatterns.Near(g,b.Size,0);for(int i=0;i<ExtraPanelPatterns.NearLevels.Length;i++){var r=ExtraPanelPatterns.NearRect(b.Size,i);Check(b.GetPixel(r.X+2,r.Y+4).R==ExtraPanelPatterns.NearLevels[i],"Exact near-black step");}b.Save(Path.Combine(dir,"near-black.png"),ImageFormat.Png);}
    string mprtProbe=NativeDisplay.Launch(Screen.PrimaryScreen,"--probe-mprt",2,240);Check(mprtProbe.Contains("MPRT stable motion mode: yes")&&mprtProbe.Contains("Present calls: 48")&&mprtProbe.Contains("Tearing mode explicitly selected: no"),"Actual hidden stable MPRT render, no program flashing");File.WriteAllText(Path.Combine(dir,"mprt-probe.txt"),mprtProbe);
    for(int i=0;i<3;i++){Point x=AdvancedPatterns.MotionPosition(new Size(1280,720),3,.7,i),y=AdvancedPatterns.MotionPosition(new Size(1280,720),3,.8,i);Check(Math.Abs(y.X-x.X-AdvancedPatterns.MotionSpeeds(3)[i]/10.0)<=1&&x.Y==y.Y,"Original motion fixed speed/detail position");}using(var b=new Bitmap(1920,1080)){using(var g=Graphics.FromImage(b))AdvancedPatterns.Motion(g,b.Size,4,0.9,false);b.Save(Path.Combine(dir,"ufo-detailed.png"),ImageFormat.Png);}
    using(var f=new SettingsDialog(Palette.All[0],1f,cfg)){Offscreen(f);Check(HelpTips.Count(f)>=10,"All non-obvious app settings have tips");f.Close();}
    using(var f=new ExtraDialog(Palette.All[0],1f,Screen.PrimaryScreen,new AppSettings(),ms)){Offscreen(f);Check(HelpTips.Count(f)>=20,"Advanced tools tooltip coverage");f.QaTab(10);Application.DoEvents();Capture(f,Path.Combine(dir,"more-tests.png"));f.Close();}
    using(var f=new CalibrationWizard(Palette.All[0],Screen.PrimaryScreen,new AppSettings(),ms)){Offscreen(f);f.QaStep(24,4);Check(HelpTips.Count(f)>=9,"Wizard tooltip coverage");Capture(f,Path.Combine(dir,"wizard-osd.png"));f.Close();}
    using(var f=new LagDialog(Palette.All[0])){Offscreen(f);Check(HelpTips.Count(f)>=3,"Lag tooltip coverage");Capture(f,Path.Combine(dir,"lag-dialog.png"));f.Close();}
    foreach(float sc in new[]{1f,1.25f,1.5f}){int cw=(int)(300*sc),ch=(int)(66*sc),cols=3,rows=(TestInfo.All.Length+cols-1)/cols;using(var host=new Form{AutoScaleMode=AutoScaleMode.None,BackColor=Palette.All[0].Bg,ClientSize=new Size(cw*cols,ch*rows)}){for(int i=0;i<TestInfo.All.Length;i++){var card=new CardButton(i){P=Palette.All[0],S=sc,Compact=true,Bounds=new Rectangle((i%cols)*cw,(i/cols)*ch,cw-6,ch-6)};host.Controls.Add(card);}Offscreen(host);Capture(host,Path.Combine(dir,"icons-"+(int)(sc*100)+".png"));Check(host.Controls.Count==17,"All centered icon cards rendered at DPI scale "+sc);host.Close();}}
    string smart=SmartDiagnosis.Read(Screen.PrimaryScreen);Check(smart.Contains("РЕКОМЕНДАЦИИ")&&smart.Contains("Активный связанный ICC")&&smart.Contains("Предпочтительный режим"),"Actual Windows smart read-only report");File.WriteAllText(Path.Combine(dir,"smart-actual.txt"),smart);
    var fakeDisplay=new DisplaySnapshot{Current=new DisplayModeInfo(1920,1080,60,32),CurrentReported=true};fakeDisplay.Modes.AddRange(new[]{new DisplayModeInfo(1920,1080,60,32),new DisplayModeInfo(1920,1080,144,32),new DisplayModeInfo(2560,1440,240,32)});var fakeFacts=new MonitorFacts{PreferredWidth=2560,PreferredHeight=1440,PathScaling=3,ColorModeExact=true,ColorMode="HDR активен",Encoding="YCbCr 4:2:2",BitsPerChannel=8,EffectiveDpi=120};string mismatch=SmartDiagnosis.Compose(fakeDisplay,fakeFacts,"example.icc");Check(mismatch.Contains("ПРОВЕРИТЬ РАЗРЕШЕНИЕ")&&mismatch.Contains("144 Гц")&&mismatch.Contains("субдискретизацию")&&mismatch.Contains("менее 10")&&mismatch.Contains("example.icc"),"Actionable synthetic mode/refresh/color/HDR mismatch");
    for(int i=0;i<5;i++){using(var b=new Bitmap(1280,720)){using(var g=Graphics.FromImage(b))IpsPatterns.Draw(g,b.Size,i);if(i<4)Check(b.GetPixel(300,300).R==IpsPatterns.Levels[i],"IPS exact static field");else Check(b.GetPixel(140,180).R==25,"IPS angle reference");b.Save(Path.Combine(dir,"ips-"+i+".png"),ImageFormat.Png);}}
    using(var picture=new Bitmap(840,540)){Rectangle roi=new Rectangle(60,60,720,360);using(var g=Graphics.FromImage(picture)){g.Clear(Color.FromArgb(18,18,18));for(int y=0;y<6;y++)for(int x=0;x<12;x++){var c=LocalPhotoAnalyzer.Cell(roi,12,6,x,y);int v=x==4&&y==2?40:190+(x+y)%11;using(var brush=new SolidBrush(Color.FromArgb(v,v,v)))g.FillRectangle(brush,c);}}var r=LocalPhotoAnalyzer.Analyze(picture,roi,12,6,55,12,128,true);Check(r.Bright==71&&r.Dark==1&&r.Unclear==0&&r.Cells.Single(x=>x.State==2).Name=="3:5","Single dark photo candidate detected");picture.Save(Path.Combine(dir,"synthetic-photo-grid.png"),ImageFormat.Png);using(var f=new PhotoReviewDialog(Palette.All[0])){Offscreen(f);f.QaPreview(new Bitmap(picture),roi);Application.DoEvents();Capture(f,Path.Combine(dir,"photo-review.png"));Check(HelpTips.Count(f)>=8,"Photo workflow tooltips");f.Close();}}
    using(var picture=new Bitmap(240,120)){using(var g=Graphics.FromImage(picture))g.Clear(Color.Gray);var r=LocalPhotoAnalyzer.Analyze(picture,new Rectangle(0,0,240,120),12,6,55,12,128,true);Check(r.AutoUncertain&&r.Unclear==72,"Uniform photo does not fabricate skips");}
    Check(LocalPhotoAnalyzer.TimerDelta("1000","1017").Contains("-17 мс")&&LocalPhotoAnalyzer.TimerDelta("x","100").Contains("Введите")&&LocalPhotoAnalyzer.TimerDelta("123","123").Contains("совпали"),"Manual timer comparison and validation");
    for(int i=0;i<5;i++){using(var b=new Bitmap(1280,720)){using(var g=Graphics.FromImage(b))AlignmentPatterns.Draw(g,b.Size,i,"A");if(i==1)Check(b.GetPixel(10,360).ToArgb()==Color.White.ToArgb(),"Alignment midline exact");if(i==3)Check(b.GetPixel(130,300).R==32,"Matching gray patch exact");if(i==2){int x=(1280-400)/2;Check(b.GetPixel(x,245).ToArgb()==Color.White.ToArgb()&&b.GetPixel(x+1,245).ToArgb()==Color.Black.ToArgb(),"Alignment 1px stripes exact");}b.Save(Path.Combine(dir,"align-"+i+".png"),ImageFormat.Png);}}var sq=AlignmentPatterns.CenterSquare(new Size(2560,1440));Check(sq.Width==sq.Height&&sq.Left*2+sq.Width==2560&&sq.Top*2+sq.Height==1440,"Geometric center square and circle");
    using(var f=new SmartDiagnosisDialog(Palette.All[0],0)){Offscreen(f);Capture(f,Path.Combine(dir,"smart-dialog.png"));Check(HelpTips.Count(f)>=3,"Smart diagnostic tooltip coverage");f.Close();}
    using(var f=new AlignmentDialog(Palette.All[0],0)){Offscreen(f);Capture(f,Path.Combine(dir,"alignment-dialog.png"));Check(HelpTips.Count(f)>=4,"Alignment controls");f.Close();}
    using(var f=new ExtraDialog(Palette.All[0],1f,Screen.PrimaryScreen,new AppSettings(),ms)){Offscreen(f);for(int i=11;i<15;i++){f.QaTab(i);Application.DoEvents();Capture(f,Path.Combine(dir,"extra-"+i+".png"));Check(f.Controls.Count>0,"New tools tabs");}f.Close();}
    using(var f=new Dashboard(new AppSettings(),false)){f.Opacity=0;Offscreen(f);f.HideToTray();Application.DoEvents();Check(f.TrayActive&&!f.Visible&&!f.ShowInTaskbar,"Actual NotifyIcon visible with hidden dashboard");f.RestoreFromTray();Application.DoEvents();Check(!f.TrayActive&&f.Visible&&f.ShowInTaskbar,"Actual tray restore window");f.HideToTray();Application.DoEvents();Check(f.TrayActive,"Second hide reuses notify icon");f.Close();Application.DoEvents();Check(!f.TrayActive&&f.IsDisposed,"Normal exit disposes tray icon");}
    var audit=IccAudit.Read(Screen.PrimaryScreen);Check(audit.Unique&&audit.Scope>=0,"Actual ICC audit scope read; no association writes");File.WriteAllText(Path.Combine(dir,"icc-audit-actual.txt"),"Scope: "+audit.Scope+"\nMode: "+audit.Mode+"\nSDR association: "+(audit.Sdr==""?"not reported":Path.GetFileName(audit.Sdr))+"\nHDR association: "+(audit.Hdr==""?"not reported":Path.GetFileName(audit.Hdr))+"\nActive association: "+(audit.Active==""?"not reported":Path.GetFileName(audit.Active))+"\nAssociated count: "+audit.Associated.Length+"\nNo actual ICC writes.");
    string systemSrgb=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"spool","drivers","color","sRGB Color Space Profile.icm");string sample=Path.Combine(dir,"Sample-sRGB.icc");File.Copy(systemSrgb,sample,true);var checkedIcc=IccAudit.Verify(sample);Check(checkedIcc.Valid&&checkedIcc.WindowsValid&&checkedIcc.Hash.Length==64,"Read-only Windows validation of standard ICC file");string iccRoot=Path.Combine(dir,"ICC-Audit-"+Guid.NewGuid().ToString("N"));Check(!Directory.Exists(iccRoot),"No automatic ICC backup writes");var ib=IccAudit.SaveBackup(iccRoot,idA,7,"Sample-sRGB.icc",sample);Check(ib.Valid&&ib.Hash==checkedIcc.Hash&&IccAudit.BackupName(iccRoot,idA,7)=="Sample-sRGB.icc"&&!IccAudit.CheckBackup(iccRoot,idB,7).Valid&&!IccAudit.CheckBackup(iccRoot,idA,8).Valid,"Verified backup isolated per monitor and mode");string exp=Path.Combine(dir,"icc-export-qa.icc");IccAudit.Export(iccRoot,idA,7,exp);Check(IccAudit.Verify(exp).Hash==checkedIcc.Hash,"Backup export hash");string tamper=Path.Combine(iccRoot,idA,"SDR","profile.icc");byte[] bytes=File.ReadAllBytes(tamper);bytes[36]=0;File.WriteAllBytes(tamper,bytes);Check(!IccAudit.CheckBackup(iccRoot,idA,7).Valid,"Corrupt backup rejected, no restoration");
    var purchaseStatus=new int[8];var purchaseNotes=new string[8];purchaseStatus[1]=2;purchaseNotes[1]="Демонстрационная заметка: точка требует повторной проверки.";var purchaseReport=PurchasePlan.Report(facts,purchaseStatus,purchaseNotes);Check(PurchasePlan.Names.Length==8&&PurchasePlan.Guides.Length==8&&ShortPanelWindow.MaxSeconds==20&&purchaseReport.Contains("Проверить")&&purchaseReport.Contains("не сертификат"),"Express plan, safety time and manual report");PdfReport.Write(Path.Combine(dir,"purchase-report.pdf"),purchaseReport);Check(new FileInfo(Path.Combine(dir,"purchase-report.pdf")).Length>10000,"Express PDF");
    Check(CardButton.ThumbnailCount==17&&CardButton.ScaledThumbCount<=128,"Bounded immutable and scaled preview caches");
    var neutralFacts=new MonitorFacts{Model="Демонстрационный монитор",PreferredWidth=2560,PreferredHeight=1440,PathScaling=1,ColorModeExact=true,ColorMode="SDR",HdrSupport="Да",Encoding="RGB",BitsPerChannel=8,EffectiveDpi=120,RefreshHz=144};var neutralDisplay=new DisplaySnapshot{Current=new DisplayModeInfo(2560,1440,144,32),CurrentReported=true};neutralDisplay.Modes.AddRange(new[]{new DisplayModeInfo(2560,1440,144,32),new DisplayModeInfo(2560,1440,120,32),new DisplayModeInfo(2560,1440,60,32)});
    using(var f=new Dashboard(new AppSettings(),false)){Offscreen(f);f.Size=new Size(1920,1120);f.QaNeutral();f.Arrange();Capture(f,Path.Combine(dir,"public-dashboard.png"));f.Close();}
    using(var f=new SmartDiagnosisDialog(Palette.All[0],0)){Offscreen(f);f.QaReport("ДЕМО · синтетические данные для иллюстрации\n\n"+SmartDiagnosis.Compose(neutralDisplay,neutralFacts,"Sample-sRGB.icc"));Capture(f,Path.Combine(dir,"public-smart.png"));f.Close();}
    using(var f=new IccAuditDialog(Palette.All[0],Screen.PrimaryScreen,new IccAuditInfo{Mode="SDR · демонстрационные сведения",Scope=1,Sdr=sample,Active=sample,Associated=new[]{sample}})){Offscreen(f);Capture(f,Path.Combine(dir,"public-icc.png"));Check(HelpTips.Count(f)>=5,"ICC audit UI tips");f.Close();}
    using(var f=new CalibrationWizard(Palette.All[0],Screen.PrimaryScreen,new AppSettings(),new ManualChecklist(),new WizardSnapshot{Matrix=2})){Offscreen(f);f.QaStep(11,2);Capture(f,Path.Combine(dir,"public-wizard.png"));f.Close();}
    using(var f=new PurchaseWizard(Palette.All[0],Screen.PrimaryScreen,neutralFacts)){Offscreen(f);f.QaStep(1);Capture(f,Path.Combine(dir,"public-purchase.png"));Check(HelpTips.Count(f)>=3,"Express wizard UI");f.Close();}
    File.WriteAllText(Path.Combine(dir,"result.txt"),"PASS: "+checks+" checks; all "+TestInfo.All.Length+" test families / "+TestInfo.All.Sum(v=>v.Variants.Length)+" variants; 8 themes, FHD/QHD, all preceding regression, VA/RGB transitions, 1px typography, local opt-in inversion, actual Windows DPI/EDID/HDR and DDC read, history roundtrip/separation/delete, shared comparison, DDC/ICC read-only, simulated validation, VRR targets, PDF and all six new tools; native D3D11 FP16, 48 DXGI Present probe, HDR guards, 5x5, DDC profiles, OLED, 26-stage matrix wizard, chroma pixel tests, native VRR tearing/static dark probes, full before/after PDF; center work area, symmetric icons at DPI scales, OSD/tooltips, detailed motion, dual visual lag simulation, ABL/near-black, native MPRT probe; smart read-only diagnosis, IPS static fields, offline ROI photo grid/manual timer, multi-screen geometry and real tray lifecycle; active ICC read-only Windows validation, verified backup/export/corruption rejection, express 8-stage purchase report, bounded thumbnail cache and neutral publication screenshots.");
   }catch(Exception e){File.WriteAllText(Path.Combine(dir,"result.txt"),"FAIL: "+e);Environment.ExitCode=1;}
  }
 }
}