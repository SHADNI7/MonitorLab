using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
namespace MonitorLab {
 static class ComparisonPlan {
  public static bool Valid(Rectangle[] bounds,int a,int b){if(bounds==null||a<0||b<0||a>=bounds.Length||b>=bounds.Length||a==b||bounds[a].Width<=0||bounds[b].Width<=0)return false;Rectangle inter=Rectangle.Intersect(bounds[a],bounds[b]);return inter.Width<=0||inter.Height<=0;}
 }
 sealed class CompareState {
  public static readonly int[] Tests={5,9,10,3,4,13,0,1,2,6,7,15};
  public int TestIndex{get;private set;}public int Test{get{return Tests[TestIndex];}}public int Variant{get;private set;}public bool Help{get;private set;}public bool Hint{get;private set;}
  readonly bool showHint;public event Action Changed;public event Action CloseRequested;
  public CompareState(int testIndex,int variant,bool useHint){TestIndex=Math.Max(0,Math.Min(Tests.Length-1,testIndex));Variant=Math.Max(0,Math.Min(TestInfo.All[Test].Variants.Length-1,variant));showHint=useHint;Hint=useHint;}
  void Notify(){if(Changed!=null)Changed();}
  public void MoveVariant(int dir){int n=TestInfo.All[Test].Variants.Length;Variant=(Variant+dir+n)%n;Hint=showHint&&!Help;Notify();}
  public void MoveTest(int dir){TestIndex=(TestIndex+dir+Tests.Length)%Tests.Length;Variant=Test==2?2:Test==5?1:0;Hint=showHint&&!Help;Notify();}
  public void ToggleHelp(){Help=!Help;Hint=false;Notify();}
  public void HideHint(){if(!Hint)return;Hint=false;Notify();}
  public void Close(){if(CloseRequested!=null)CloseRequested();}
 }
 sealed class ComparePreview:Control {
  public Palette P=Palette.All[0];public int Test=5,Variant=1;public ComparePreview(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
  public static Rectangle[] Panes(Size size){int gap=Math.Max(4,size.Width/60),m=8,top=Math.Max(24,size.Height/9),width=Math.Max(1,(size.Width-2*m-gap)/2),height=Math.Max(1,size.Height-top-10);return new[]{new Rectangle(m,top,width,height),new Rectangle(m+width+gap,top,width,height)};}
  public static void DrawPair(Graphics g,Size sz,int test,int variant,Palette p){
   g.Clear(p.Secondary);var rects=Panes(sz);for(int i=0;i<2;i++){var r=rects[i];using(var b=new Bitmap(r.Width,r.Height,PixelFormat.Format32bppArgb)){using(var x=Graphics.FromImage(b))Patterns.Draw(x,b.Size,test,variant,-1,true);g.DrawImageUnscaled(b,r.Location);}using(var pen=new Pen(p.Line))g.DrawRectangle(pen,r);using(var f=Art.Font(Math.Max(11,sz.Width/65),FontStyle.Bold))Art.Text(g,i==0?"ПРЕДПРОСМОТР A":"ПРЕДПРОСМОТР B",f,p.Dim,new RectangleF(r.X,3,r.Width,r.Y-5),StringAlignment.Center,StringAlignment.Center);}
  }
  protected override void OnPaint(PaintEventArgs e){if(Width>24&&Height>40)DrawPair(e.Graphics,ClientSize,Test,Variant,P);}
 }
 sealed class CompareWindow:Form {
  Screen target;CompareState state;AppSettings config;Bitmap cache;int ct=-1,cv=-1;Size csz;string which;
  public CompareWindow(Screen screen,CompareState model,AppSettings settings,string name){target=screen;state=model;config=settings.Clone();which=name;Text="MonitorLab · Сравнение "+name;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Bounds=target.Bounds;TopMost=true;ShowInTaskbar=false;KeyPreview=true;DoubleBuffered=true;BackColor=Color.Black;
   state.Changed+=OnStateChanged;MouseDown+=(a,b)=>{if(b.Button==MouseButtons.Right)state.Close();else if(b.Button==MouseButtons.Left&&!state.Help)state.MoveVariant(1);};
  }
  protected override void OnShown(EventArgs e){base.OnShown(e);Bounds=target.Bounds;Invalidate();}
  void OnStateChanged(){if(!IsDisposed)Invalidate();}
  protected override bool ProcessCmdKey(ref Message m,Keys k){if(k==Keys.Escape||k==Keys.Back){state.Close();return true;}if(k==Keys.Right||k==Keys.Space){state.MoveVariant(1);return true;}if(k==Keys.Left){state.MoveVariant(-1);return true;}if(k==Keys.Up){state.MoveTest(-1);return true;}if(k==Keys.Down){state.MoveTest(1);return true;}if(k==Keys.H||k==Keys.F1){state.ToggleHelp();return true;}return base.ProcessCmdKey(ref m,k);}
  protected override void OnPaint(PaintEventArgs e){if(ClientSize.Width<1||ClientSize.Height<1)return;
   if(cache==null||ct!=state.Test||cv!=state.Variant||csz!=ClientSize){if(cache!=null)cache.Dispose();ct=state.Test;cv=state.Variant;csz=ClientSize;cache=new Bitmap(csz.Width,csz.Height,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(cache))Patterns.Draw(g,csz,ct,cv,-1);}
   e.Graphics.DrawImageUnscaled(cache,0,0);
   if(state.Help){TestWindow.DrawGuide(e.Graphics,ClientSize,ct,cv,config.ScalePercent/100f);return;}
   if(state.Hint){float f=Math.Max(.75f,ClientSize.Width/1920f)*config.ScalePercent/100f;int w=Math.Min(ClientSize.Width-24,(int)(800*f)),h=(int)(90*f);RectangleF r=new RectangleF((ClientSize.Width-w)/2f,ClientSize.Height-h-12,w,h);
    e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;Art.Rounded(e.Graphics,r,14*f,Color.FromArgb(242,16,24,36),Color.FromArgb(130,100,170,165));using(var head=Art.Font(18*f,FontStyle.Bold))Art.Text(e.Graphics,"ДИСПЛЕЙ "+which+" · "+TestInfo.All[ct].Name+" · "+TestInfo.All[ct].Variants[cv],head,Color.White,new RectangleF(r.X+8*f,r.Y+7*f,w-16*f,30*f),StringAlignment.Center,StringAlignment.Center);
    using(var text=Art.Font(13*f))Art.Text(e.Graphics,"← → вариант на обоих • ↑ ↓ тест • H помощь • Esc/ПКМ закрыть оба",text,Color.FromArgb(188,220,218),new RectangleF(r.X+8*f,r.Y+42*f,w-16*f,36*f),StringAlignment.Center,StringAlignment.Center);
   }
  }
  protected override void Dispose(bool d){if(d){state.Changed-=OnStateChanged;if(cache!=null){cache.Dispose();cache=null;}}base.Dispose(d);}
 }
 sealed class ComparisonSession:IDisposable {
  CompareWindow first,second;CompareState state;Timer hintTimer;bool closed,cursorHidden;Action finished;AppSettings config;
  public ComparisonSession(Screen a,Screen b,CompareState compare,AppSettings settings,Action onDone){state=compare;config=settings.Clone();finished=onDone;first=new CompareWindow(a,state,config,"A");second=new CompareWindow(b,state,config,"B");first.FormClosed+=(s,e)=>CloseCore(first);second.FormClosed+=(s,e)=>CloseCore(second);state.CloseRequested+=Close;state.Changed+=OnStateChanged;hintTimer=new Timer{Interval=Math.Max(2,config.HintSeconds)*1000};hintTimer.Tick+=(s,e)=>{hintTimer.Stop();state.HideHint();};}
  public void Start(Form owner){first.Show(owner);second.Show(owner);second.Activate();if(!config.ShowCursor){Cursor.Hide();cursorHidden=true;}OnStateChanged();}
  void OnStateChanged(){if(closed)return;hintTimer.Stop();if(state.Hint)hintTimer.Start();}
  public void Close(){CloseCore(null);}void CloseCore(Form origin){if(closed)return;closed=true;state.CloseRequested-=Close;state.Changed-=OnStateChanged;if(hintTimer!=null){hintTimer.Stop();hintTimer.Dispose();hintTimer=null;}if(first!=origin&&first!=null&&!first.IsDisposed){first.Close();first.Dispose();}if(second!=origin&&second!=null&&!second.IsDisposed){second.Close();second.Dispose();}if(cursorHidden){Cursor.Show();cursorHidden=false;}if(finished!=null)finished();}
  public void Dispose(){Close();}
 }
 sealed class ComparisonDialog:Form {
  Palette p;float s;AppSettings config;Screen[] screens;Picker a,b,tests,variants;Label title,sub,aLabel,bLabel,testLabel,status;RoundButton start,refresh,close;ComparePreview preview;ComparisonSession session;bool loading;
  public ComparisonDialog(Palette palette,float scale,AppSettings settings,int preferred){p=palette;s=scale;config=settings.Clone();Text="MonitorLab · Сравнение экранов";StartPosition=FormStartPosition.CenterParent;AutoScaleMode=AutoScaleMode.None;BackColor=p.Bg;MinimizeBox=false;MaximizeBox=false;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Size=new Size(Math.Min(Screen.PrimaryScreen.WorkingArea.Width-36,(int)(960*s)),Math.Min(Screen.PrimaryScreen.WorkingArea.Height-35,(int)(670*s)));MinimumSize=new Size(650,450);
   title=L("Сравнение двух экранов",23,true);sub=L("Одинаковые цифровые значения на двух физических экранах, ручная оценка.",13,false);aLabel=L("ЭКРАН A",12,true);bLabel=L("ЭКРАН B",12,true);testLabel=L("ТЕСТ / ВАРИАНТ",12,true);status=L("",13,false);
   a=Pick();b=Pick();tests=Pick();variants=Pick();foreach(int i in CompareState.Tests)tests.Items.Add(TestInfo.All[i].Name);
   preview=new ComparePreview{P=p};Controls.Add(preview);start=B("Начать сравнение",true);refresh=B("Обновить экраны",false);close=B("Закрыть",false);
   a.SelectedIndexChanged+=(x,y)=>RefreshChoice();b.SelectedIndexChanged+=(x,y)=>RefreshChoice();tests.SelectedIndexChanged+=(x,y)=>LoadVariants();variants.SelectedIndexChanged+=(x,y)=>RefreshChoice();
   start.Click+=(x,y)=>Begin();refresh.Click+=(x,y)=>Reload(a.SelectedIndex);close.Click+=(x,y)=>Close();FormClosing+=(x,y)=>{if(session!=null){var active=session;session=null;active.Close();}};
   Reload(preferred);tests.SelectedIndex=0;LoadVariants();variants.SelectedIndex=1;Resize+=(x,y)=>Arrange();Arrange();HelpTips.Bind(a,"Первый физический экран, сравнивается одинаковая цифровая картинка.");HelpTips.Bind(b,"Второй физический экран. В режиме зеркала или при одном экране сравнение недоступно.");HelpTips.Bind(tests,"Статический паттерн для двух экранов. Цвета одинаковы цифровым образом, но не гарантированно физически.");HelpTips.Bind(variants,"Одинаковый вариант паттерна выводится одновременно на обоих экранах.");HelpTips.Bind(start,"Визуально сравните яркость, оттенок и градации. Не измеряет разницу цветов или яркость в нитах.");
  }
  Label L(string txt,float size,bool bold){var l=new Label{Text=txt,Font=Art.Font(size*s,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=bold?p.Text:p.Dim,AutoSize=false,UseMnemonic=false};Controls.Add(l);return l;}
  Picker Pick(){var x=new Picker{P=p,S=s};Controls.Add(x);return x;}
  RoundButton B(string t,bool primary){var x=new RoundButton(t,primary){P=p,S=s};Controls.Add(x);return x;}
  void Reload(int preferred){loading=true;screens=Screen.AllScreens;a.Items.Clear();b.Items.Clear();for(int i=0;i<screens.Length;i++){string name=WindowsDisplay.ScreenLabel(screens[i],i);a.Items.Add(name);b.Items.Add(name);}if(screens.Length<2)b.Items.Add("Нет второго экрана");a.SelectedIndex=Math.Max(0,Math.Min(preferred,screens.Length-1));b.SelectedIndex=screens.Length<2?b.Items.Count-1:a.SelectedIndex==0?1:0;loading=false;RefreshChoice();}
  void LoadVariants(){if(tests.SelectedIndex<0)return;loading=true;int id=CompareState.Tests[tests.SelectedIndex];variants.Items.Clear();variants.Items.AddRange(TestInfo.All[id].Variants);variants.SelectedIndex=id==5?1:id==2?2:0;loading=false;RefreshChoice();}
  bool Valid(){return screens!=null&&ComparisonPlan.Valid(screens.Select(x=>x.Bounds).ToArray(),a.SelectedIndex,b.SelectedIndex);}
  void RefreshChoice(){if(loading||start==null)return;bool valid=Valid();start.Enabled=valid&&session==null;start.Invalidate();if(screens.Length<2)status.Text="Обнаружен 1 физический экран. Ниже только два одинаковых предпросмотра; подключите второй экран для реального сравнения.";
   else if(!valid)status.Text="Выберите разные экраны в расширенном режиме Windows. Зеркальные/перекрывающиеся области нельзя сравнить двумя окнами.";
   else status.Text="Физические экраны A и B получат один статический паттерн. Стрелки меняют оба, H — помощь, Esc/ПКМ — закрыть оба.";
   if(tests.SelectedIndex>=0&&variants.SelectedIndex>=0){preview.Test=CompareState.Tests[tests.SelectedIndex];preview.Variant=variants.SelectedIndex;preview.Invalidate();}
  }
  void Begin(){if(!Valid()||session!=null)return;try{var m=new CompareState(tests.SelectedIndex,variants.SelectedIndex,config.ShowHint);session=new ComparisonSession(screens[a.SelectedIndex],screens[b.SelectedIndex],m,config,()=>{session=null;if(!IsDisposed&&!Disposing)RefreshChoice();});RefreshChoice();session.Start(this);}catch(Exception ex){if(session!=null){session.Close();session=null;}RefreshChoice();MessageBox.Show(this,"Не удалось открыть оба экрана: "+ex.Message,"MonitorLab",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
  void Arrange(){int m=(int)(18*s),g=(int)(12*s),W=ClientSize.Width,H=ClientSize.Height,half=(W-2*m-g)/2,bh=(int)(42*s);title.SetBounds(m,m,W-2*m,(int)(34*s));sub.SetBounds(m,m+(int)(38*s),W-2*m,(int)(31*s));int top=m+(int)(78*s);aLabel.SetBounds(m,top,half,(int)(21*s));bLabel.SetBounds(m+half+g,top,half,(int)(21*s));a.SetBounds(m,top+(int)(23*s),half,(int)(34*s));b.SetBounds(m+half+g,top+(int)(23*s),half,(int)(34*s));testLabel.SetBounds(m,top+(int)(67*s),W-2*m,(int)(21*s));tests.SetBounds(m,top+(int)(90*s),half,(int)(34*s));variants.SetBounds(m+half+g,top+(int)(90*s),half,(int)(34*s));int yy=top+(int)(134*s);status.SetBounds(m,yy,W-2*m,(int)(54*s));preview.SetBounds(m,yy+(int)(58*s),W-2*m,Math.Max(65,H-yy-(int)(58*s)-bh-2*m));close.SetBounds(W-m-(int)(110*s),H-m-bh,(int)(110*s),bh);refresh.SetBounds(m,H-m-bh,(int)(170*s),bh);start.SetBounds(m+(int)(182*s),H-m-bh,Math.Max(90,W-3*m-(int)(292*s)),bh);}
 }
}