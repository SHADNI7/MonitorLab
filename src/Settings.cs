using System;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
namespace MonitorLab {
 sealed class AppSettings {
  public int Theme=0, Test=0, Variant=0, ScalePercent=100, HintSeconds=4,CycleSeconds=5, MotionVariant=1;
  public bool ShowCursor=false, ShowHint=true, AutoCycle=false, Remember=true, ShowCadence=true;
  public string MonitorDevice="";
  public AppSettings Clone(){return (AppSettings)MemberwiseClone();}
  public static string DefaultPath{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MonitorLab","settings.ini");}}
  static int Int(Dictionary<string,string> d,string key,int initial,int min,int max){string x;int v;if(d.TryGetValue(key,out x)&&Int32.TryParse(x,NumberStyles.Integer,CultureInfo.InvariantCulture,out v)&&v>=min&&v<=max)return v;return initial;}
  static bool Bool(Dictionary<string,string> d,string key,bool initial){string x;bool v;if(d.TryGetValue(key,out x)&&Boolean.TryParse(x,out v))return v;return initial;}
  public static AppSettings Load(){return LoadFrom(DefaultPath);}
  public static AppSettings LoadFrom(string path){var a=new AppSettings();try{if(!File.Exists(path))return a;var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(string l in File.ReadAllLines(path,Encoding.UTF8)){int sep=l.IndexOf('=');if(sep>0)d[l.Substring(0,sep).Trim()]=l.Substring(sep+1).Trim();}
    a.Theme=Int(d,"theme",0,0,Palette.All.Length-1);a.Test=Int(d,"test",0,0,TestInfo.All.Length-1);a.Variant=Int(d,"variant",0,0,TestInfo.All[a.Test].Variants.Length-1);a.ScalePercent=Int(d,"scale",100,80,120);if(a.ScalePercent%10!=0)a.ScalePercent=100;
    a.ShowCursor=Bool(d,"showCursor",false);a.ShowHint=Bool(d,"showHint",true);a.HintSeconds=Int(d,"hintSeconds",4,2,12);
    a.AutoCycle=Bool(d,"autoCycle",false);a.CycleSeconds=Int(d,"cycleSeconds",5,3,30);a.MotionVariant=Int(d,"motionVariant",1,0,4);a.Remember=Bool(d,"remember",true);a.ShowCadence=Bool(d,"showCadence",true);string dev;if(d.TryGetValue("monitor",out dev)&&dev.Length<=128)a.MonitorDevice=dev;
   }catch{/* malformed/inaccessible settings never prevent launch */}return a;}
  public bool Save(){return SaveTo(DefaultPath);}
  public bool SaveTo(string path){string tmp=null;try{string directory=Path.GetDirectoryName(Path.GetFullPath(path));Directory.CreateDirectory(directory);tmp=Path.Combine(directory,"settings-"+Guid.NewGuid().ToString("N")+".tmp");
    string dev=(MonitorDevice??"").Replace("\r","").Replace("\n","");if(dev.Length>128)dev="";
    File.WriteAllLines(tmp,new[]{ "# MonitorLab 1.0.3 — app-only preferences", "theme="+Theme,"test="+Test,"variant="+Variant,"scale="+ScalePercent,"showCursor="+ShowCursor,"showHint="+ShowHint,"hintSeconds="+HintSeconds,"autoCycle="+AutoCycle,"cycleSeconds="+CycleSeconds,"motionVariant="+MotionVariant,"remember="+Remember,"showCadence="+ShowCadence,"monitor="+dev},new UTF8Encoding(false));
    if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);return true;
   }catch{try{if(tmp!=null&&File.Exists(tmp))File.Delete(tmp);}catch{}return false;}}
 }
 sealed class SettingsDialog:Form {
  public AppSettings Result;public bool WasReset;Palette p;float s;Panel body;Label title,sub;Picker scale,hintSeconds,cycleSeconds,speed;CheckBox cursor,hint,cycle,remember,cadence;RoundButton reset,save,cancel;
  readonly List<Control> rows=new List<Control>();
  static readonly int[] ScaleValues={80,90,100,110,120}, HintValues={2,4,6,8,12}, CycleValues={3,5,10,15,20,30};
  public SettingsDialog(Palette palette,float visualScale,AppSettings settings){p=palette;s=visualScale;Result=settings.Clone();Text="MonitorLab · Настройки";BackColor=p.Bg;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;MaximizeBox=false;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Size=new Size(Math.Min(Screen.PrimaryScreen.WorkingArea.Width-30,(int)(740*s)),Math.Min(Screen.PrimaryScreen.WorkingArea.Height-35,(int)(855*s)));MinimumSize=new Size(500,400);
   title=L("Настройки приложения",22,true,this);sub=L("Меняют только MonitorLab. Параметры монитора остаются прежними.",12,false,this);body=new Panel{AutoScroll=true,BackColor=p.Card};Controls.Add(body);
   RowLabel("Размер интерфейса","Текст, карточки и меню; паттерны всегда выводятся в физических пикселях.");
   scale=Pick(new[]{"80%","90%","100%","110%","120%"});RowLabel("Полноэкранный режим","Показ указателя и автоматическая справка после открытия/смены варианта.");
   cursor=Check("Показывать указатель мыши");hint=Check("Показывать краткую подсказку");hintSeconds=Pick(new[]{"2 секунды","4 секунды","6 секунд","8 секунд","12 секунд"});
   RowLabel("Автопереключение цветов","Только однотонные заливки «Равномерность» и «Битые пиксели». Не мигание.");
   cycle=Check("Автоматически менять цвет");cycleSeconds=Pick(new[]{"3 секунды","5 секунд","10 секунд","15 секунд","20 секунд","30 секунд"});
   RowLabel("Тест движения","Начальная скорость. Можно изменить стрелками непосредственно в тесте.");speed=Pick(new[]{"Медленно • 180 px/с","Средне • 430 px/с","Быстро • 800 px/с","Три скорости • 180/430/800","Цветные фоны • 800/430/180"});cadence=Check("Счётчики программной отрисовки в сетке (M)");
   RowLabel("Запоминание состояния","Последняя тема, экран, тест и вариант при новом запуске.");remember=Check("Запоминать последнюю сессию");
   reset=Btn("По умолчанию",false);save=Btn("Сохранить",true);cancel=Btn("Отмена",false);reset.Click+=(a,b)=>{WasReset=true;Result=new AppSettings();Apply();};
   save.Click+=(a,b)=>{Read();DialogResult=DialogResult.OK;Close();};cancel.Click+=(a,b)=>{DialogResult=DialogResult.Cancel;Close();};CancelButton=cancel;AcceptButton=save;
   hint.CheckedChanged+=(a,b)=>hintSeconds.Enabled=hint.Checked;cycle.CheckedChanged+=(a,b)=>cycleSeconds.Enabled=cycle.Checked;
   Apply();Resize+=(a,b)=>Arrange();Arrange();
     HelpTips.Bind(scale,"Размер текста и кнопок MonitorLab; тестовые паттерны по-прежнему выводятся в физических пикселях. Windows DPI не изменяется.");
     HelpTips.Bind(cursor,"Показывает курсор поверх полноэкранного паттерна. Отключите для чистой оценки, Esc возвращает указатель.");
     HelpTips.Bind(hint,"Краткие клавиши управления в начале теста; подробная справка доступна по H/F1.");
     HelpTips.Bind(hintSeconds,"Сколько секунд видна краткая подсказка. Затем остаётся чистая тестовая картинка.");
     HelpTips.Bind(cycle,"Автоматическая смена только статических однотонных заливок для поиска дефектов. Не создаёт быстрых вспышек.");
     HelpTips.Bind(cycleSeconds,"Пауза между статическими цветами. Выберите больше времени, если не успеваете осмотреть экран.");
     HelpTips.Bind(speed,"Скорость объекта в пикселях в секунду, не FPS и не Гц. Сравните шлейф при одинаковой скорости.");
     HelpTips.Bind(cadence,"Paint/с и пропущенные программные слоты сетки; это не измерение частоты панели и не доказательство физического пропуска кадра.");
     HelpTips.Bind(remember,"Запоминает выбранный экран, тему и тест. При следующем открытии окно центрируется на сохранённом экране, если он ещё подключён.");
     HelpTips.Bind(reset,"Возвращает только настройки приложения. Монитор, драйвер, Windows и ICC не затрагиваются.");
  }
  Label L(string txt,float sz,bool bold,Control parent){var l=new Label{Text=txt,Font=Art.Font(sz*s,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=bold?p.Text:p.Dim,AutoSize=false,UseMnemonic=false};parent.Controls.Add(l);return l;}
  void RowLabel(string name,string detail){rows.Add(L(name,16,true,body));rows.Add(L(detail,12,false,body));}
  Picker Pick(string[] names){var x=new Picker{P=p,S=s};x.Items.AddRange(names);body.Controls.Add(x);rows.Add(x);return x;}
  CheckBox Check(string txt){var x=new CheckBox{Text=txt,Font=Art.Font(14*s),ForeColor=p.Text,BackColor=p.Card,AutoSize=false,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,Cursor=Cursors.Hand};x.FlatAppearance.CheckedBackColor=p.Accent;x.FlatAppearance.BorderColor=p.Accent;body.Controls.Add(x);rows.Add(x);return x;}
  RoundButton Btn(string txt,bool primary){var b=new RoundButton(txt,primary){P=p,S=s};Controls.Add(b);return b;}
  int Near(int[] a,int n){int best=0;for(int i=1;i<a.Length;i++)if(Math.Abs(a[i]-n)<Math.Abs(a[best]-n))best=i;return best;}
  void Apply(){scale.SelectedIndex=Near(ScaleValues,Result.ScalePercent);cursor.Checked=Result.ShowCursor;hint.Checked=Result.ShowHint;hintSeconds.SelectedIndex=Near(HintValues,Result.HintSeconds);cycle.Checked=Result.AutoCycle;cycleSeconds.SelectedIndex=Near(CycleValues,Result.CycleSeconds);speed.SelectedIndex=Result.MotionVariant;remember.Checked=Result.Remember;cadence.Checked=Result.ShowCadence;hintSeconds.Enabled=hint.Checked;cycleSeconds.Enabled=cycle.Checked;}
  void Read(){Result.ScalePercent=ScaleValues[Math.Max(0,scale.SelectedIndex)];Result.ShowCursor=cursor.Checked;Result.ShowHint=hint.Checked;Result.HintSeconds=HintValues[Math.Max(0,hintSeconds.SelectedIndex)];Result.AutoCycle=cycle.Checked;Result.CycleSeconds=CycleValues[Math.Max(0,cycleSeconds.SelectedIndex)];Result.MotionVariant=Math.Max(0,speed.SelectedIndex);Result.Remember=remember.Checked;Result.ShowCadence=cadence.Checked;}
  int D(float v){return (int)Math.Round(v*s);}
  void Arrange(){int m=D(18),W=ClientSize.Width,H=ClientSize.Height,bh=D(42);title.SetBounds(m,m,W-2*m,D(36));sub.SetBounds(m,m+D(41),W-2*m,D(36));body.SetBounds(m,m+D(81),W-2*m,Math.Max(100,H-m*3-D(81)-bh));body.AutoScrollPosition=Point.Empty;int x=D(14),w=Math.Max(20,body.Width-SystemInformation.VerticalScrollBarWidth-2*x),y=D(12);
   foreach(Control c in rows){int h;if(c is Label){var l=(Label)c;h=TextRenderer.MeasureText(l.Text,l.Font,new Size(w,2000),TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl).Height+D(5);}else if(c is Picker)h=D(34);else h=D(30);c.SetBounds(x,y,w,h);y+=h+(c is Picker?D(10):D(3));}
   body.AutoScrollMinSize=new Size(0,y+D(11));int yb=H-m-bh, bw=D(132);reset.SetBounds(m,yb,D(174),bh);cancel.SetBounds(W-m-bw*2-D(8),yb,bw,bh);save.SetBounds(W-m-bw,yb,bw,bh);
  }
  public AppSettings TestRead(){Read();return Result.Clone();}
 }
}