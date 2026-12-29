using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace MonitorLab {
 sealed class DisplayModeInfo {
  public int Width,Height,Hz,Bits;
  public DisplayModeInfo(int w,int h,int hz,int bits){Width=w;Height=h;Hz=hz;Bits=bits;}
  public string Rate{get{return Hz<=1?"частота не указана":Hz+" Гц";}}
  public string Label{get{return Width+" × "+Height+"   •   "+Rate+(Bits>0?"   •   "+Bits+" б/пикс.":"");}}
  public string Key{get{return Width+"x"+Height+"@"+Hz+":"+Bits;}}
 }
 sealed class DisplaySnapshot {public DisplayModeInfo Current;public readonly List<DisplayModeInfo> Modes=new List<DisplayModeInfo>();public bool CurrentReported;public string Warning="";}
 static class WindowsDisplay {
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
  struct DEVMODE {
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string dmDeviceName;
   public ushort dmSpecVersion,dmDriverVersion,dmSize,dmDriverExtra; public uint dmFields;
   public int dmPositionX,dmPositionY;public uint dmDisplayOrientation,dmDisplayFixedOutput;
   public short dmColor,dmDuplex,dmYResolution,dmTTOption,dmCollate;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string dmFormName;
   public ushort dmLogPixels;public uint dmBitsPerPel,dmPelsWidth,dmPelsHeight,dmDisplayFlags,dmDisplayFrequency,dmICMMethod,dmICMIntent,dmMediaType,dmDitherType,dmReserved1,dmReserved2,dmPanningWidth,dmPanningHeight;
  }
  [DllImport("user32.dll",CharSet=CharSet.Unicode,EntryPoint="EnumDisplaySettingsW",SetLastError=false)]
  [return: MarshalAs(UnmanagedType.Bool)] static extern bool EnumDisplaySettings(string device,int mode,ref DEVMODE data);
  static DEVMODE NewMode(){return new DEVMODE{dmSize=(ushort)Marshal.SizeOf(typeof(DEVMODE)),dmDeviceName="",dmFormName=""};}
  static DisplayModeInfo ConvertMode(DEVMODE d){return new DisplayModeInfo((int)d.dmPelsWidth,(int)d.dmPelsHeight,(int)d.dmDisplayFrequency,(int)d.dmBitsPerPel);}
  public static int StructSize{get{return Marshal.SizeOf(typeof(DEVMODE));}}
  public static DisplaySnapshot Query(Screen s){
   var result=new DisplaySnapshot{Current=new DisplayModeInfo(s.Bounds.Width,s.Bounds.Height,0,0)};
   try{
    DEVMODE data=NewMode();if(EnumDisplaySettings(s.DeviceName,-1,ref data)&&data.dmPelsWidth>0&&data.dmPelsHeight>0){result.Current=ConvertMode(data);result.CurrentReported=true;}else result.Warning="У Windows не удалось прочитать текущий режим. Показаны размеры экрана; частота неизвестна.";
    var seen=new HashSet<string>();for(int i=0;i<4096;i++){data=NewMode();if(!EnumDisplaySettings(s.DeviceName,i,ref data))break;if(data.dmPelsWidth==0||data.dmPelsHeight==0)continue;var m=ConvertMode(data);if(seen.Add(m.Key))result.Modes.Add(m);}
    result.Modes.Sort((a,b)=>{int r=b.Width.CompareTo(a.Width);if(r!=0)return r;r=b.Height.CompareTo(a.Height);if(r!=0)return r;r=b.Hz.CompareTo(a.Hz);return r!=0?r:b.Bits.CompareTo(a.Bits);});
    if(result.Modes.Count==0&&String.IsNullOrEmpty(result.Warning))result.Warning="Windows не предоставила список режимов.";
   }catch(Exception){result.Warning="Данные режимов Windows недоступны; показаны только размеры экрана.";}
   return result;
  }
  public static string ScreenLabel(Screen s,int i){return "Экран "+(i+1)+"  •  "+s.Bounds.Width+" × "+s.Bounds.Height+(s.Primary?"  •  основной":"");}
 }
 sealed class DisplayInfoDialog:Form {
  Palette p;float s;Screen[] screens;Picker pick;Label title,sub,current,count;CheckBox same;ListBox list;RoundButton update,close,details,smart;DisplaySnapshot snapshot;MonitorFacts facts;
  public DisplayInfoDialog(Palette palette,float scale,int preferred){p=palette;s=scale;Text="MonitorLab · Дисплеи Windows";StartPosition=FormStartPosition.CenterParent;AutoScaleMode=AutoScaleMode.None;BackColor=p.Bg;MinimizeBox=false;MaximizeBox=false;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Size=new Size(Math.Min(Screen.PrimaryScreen.WorkingArea.Width-36,(int)(820*s)),Math.Min(Screen.PrimaryScreen.WorkingArea.Height-35,(int)(770*s)));MinimumSize=new Size(500,400);
   title=L("Дисплеи Windows",23,true);sub=L("Только чтение. Частота сообщается драйвером, не измеряется приложением.",13,false);current=L("",16,true);count=L("",12,false);
   pick=new Picker{P=p,S=s};Controls.Add(pick);same=new CheckBox{Text="Только режимы текущего разрешения",Font=Art.Font(14*s),ForeColor=p.Text,BackColor=p.Bg,AutoSize=false,Checked=true,FlatStyle=FlatStyle.Flat};Controls.Add(same);
   list=new ListBox{BackColor=p.Card,ForeColor=p.Text,BorderStyle=BorderStyle.None,Font=Art.Font(14*s),IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=(int)(29*s)};list.DrawItem+=(a,b)=>{if(b.Index<0)return;bool sel=(b.State&DrawItemState.Selected)!=0;using(var br=new SolidBrush(sel?p.CardHover:p.Card))b.Graphics.FillRectangle(br,b.Bounds);Art.Text(b.Graphics,list.Items[b.Index].ToString(),list.Font,sel?p.Text:p.Dim,new RectangleF(b.Bounds.X+10,b.Bounds.Y,b.Bounds.Width-14,b.Bounds.Height),StringAlignment.Near,StringAlignment.Center);};Controls.Add(list);
   update=B("Обновить",false);details=B("EDID / HDR / DDC",false);smart=B("Диагностика",true);smart.Click+=(a,b)=>{if(pick.SelectedIndex>=0)using(var f=new SmartDiagnosisDialog(p,pick.SelectedIndex))f.ShowDialog(this);};close=B("Закрыть",false);close.Click+=(a,b)=>Close();update.Click+=(a,b)=>Reload(pick.SelectedIndex);details.Click+=(a,b)=>ShowDetails();pick.SelectedIndexChanged+=(a,b)=>ReadDisplay();same.CheckedChanged+=(a,b)=>ShowModes();Reload(preferred);Resize+=(a,b)=>Arrange();Arrange();HelpTips.Bind(pick,"Физический экран, для которого Windows сообщает разрешение и частоту. Ничего не переключает.");HelpTips.Bind(current,"Текущий режим Windows, масштаб и цветовое состояние. Гц сообщает драйвер, FPS приложений отличается и здесь не измеряется.");HelpTips.Bind(same,"Скрывает режимы других разрешений, не устанавливая ни один из них.");HelpTips.Bind(list,"Режимы, доступные драйверу; отмеченный режим используется сейчас. Выбор строки не меняет Windows.");HelpTips.Auto(this);
  }
  Label L(string txt,float sz,bool bold){var l=new Label{Text=txt,Font=Art.Font(sz*s,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=bold?p.Text:p.Dim,AutoSize=false,UseMnemonic=false};Controls.Add(l);return l;}
  RoundButton B(string t,bool primary){var b=new RoundButton(t,primary){P=p,S=s};Controls.Add(b);return b;}
  void Reload(int preferred){screens=Screen.AllScreens;pick.Items.Clear();for(int i=0;i<screens.Length;i++)pick.Items.Add(WindowsDisplay.ScreenLabel(screens[i],i));pick.SelectedIndex=Math.Max(0,Math.Min(preferred,screens.Length-1));ReadDisplay();}
  void ReadDisplay(){if(screens==null||pick.SelectedIndex<0||pick.SelectedIndex>=screens.Length)return;snapshot=WindowsDisplay.Query(screens[pick.SelectedIndex]);facts=MonitorDiagnostics.Query(screens[pick.SelectedIndex]);current.Text="Текущий режим: "+snapshot.Current.Label+(snapshot.CurrentReported?"":" (резервные данные)")+"\nМасштаб Windows: "+facts.Scale+"  •  "+facts.ColorMode;ShowModes();}
  void ShowDetails(){if(screens==null||pick.SelectedIndex<0||pick.SelectedIndex>=screens.Length)return;using(var dlg=new MonitorDetailsDialog(p,s,screens[pick.SelectedIndex],facts))dlg.ShowDialog(this);}
  void ShowModes(){if(snapshot==null)return;list.Items.Clear();foreach(var m in snapshot.Modes){if(same.Checked&&(m.Width!=snapshot.Current.Width||m.Height!=snapshot.Current.Height))continue;list.Items.Add((m.Key==snapshot.Current.Key?"●  ":"    ")+m.Label);}count.Text="Доступно "+list.Items.Count+" из "+snapshot.Modes.Count+" режимов • "+(String.IsNullOrEmpty(snapshot.Warning)?"целое значение Гц по данным Windows":snapshot.Warning);if(list.Items.Count==0)list.Items.Add("Нет режимов по выбранному фильтру.");}
  void Arrange(){int m=(int)(18*s),W=ClientSize.Width,H=ClientSize.Height,bh=(int)(42*s),y=(int)(20*s);title.SetBounds(m,y,W-m*2,(int)(35*s));sub.SetBounds(m,y+(int)(40*s),W-m*2,(int)(39*s));pick.SetBounds(m,y+(int)(83*s),W-m*2,(int)(34*s));current.SetBounds(m,y+(int)(129*s),W-m*2,(int)(62*s));same.SetBounds(m,y+(int)(197*s),W-m*2,(int)(29*s));count.SetBounds(m,y+(int)(230*s),W-m*2,(int)(40*s));int top=y+(int)(272*s);list.SetBounds(m,top,W-m*2,Math.Max(65,H-top-m*2-bh));int gap=(int)(6*s),bw=Math.Max(30,(W-2*m-3*gap)/4);update.SetBounds(m,H-m-bh,bw,bh);details.SetBounds(m+bw+gap,H-m-bh,bw,bh);smart.SetBounds(m+2*(bw+gap),H-m-bh,bw,bh);close.SetBounds(m+3*(bw+gap),H-m-bh,bw,bh);}
 }
}