using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace MonitorLab {
 sealed class MonitorFacts {
  public string Model="Модель не сообщена", Manufacturer="—", Product="—", Interface="—", Fingerprint="", ColorMode="Неизвестно", HdrSupport="Неизвестно", HdrUser="Неизвестно", AdvancedSupport="Неизвестно", Encoding="—", Warning="", Source="Windows";
  public uint AdapterLow,SourceId;public int AdapterHigh;public int BitsPerChannel,EffectiveDpi,Targets,PreferredWidth,PreferredHeight,PathScaling;public double RefreshHz;public bool HasTarget,EdidIdsValid,ColorReported,ColorModeExact;
  public bool UniqueIdentity{get{return HasTarget&&Targets==1&&Fingerprint.Length==64;}}
  public string ProfileId{get{return UniqueIdentity?Fingerprint:"";}}
  public string Scale{get{return EffectiveDpi>0?Math.Round(EffectiveDpi*100.0/96,1).ToString("0.#",CultureInfo.GetCultureInfo("ru-RU"))+"%  ("+EffectiveDpi+" DPI)": "Неизвестно";}}
  public string Refresh{get{return RefreshHz>0?RefreshHz.ToString("0.###",CultureInfo.GetCultureInfo("ru-RU"))+" Гц":"Неизвестно";}}
  public string HashShort{get{return UniqueIdentity?Fingerprint.Substring(0,12):"ID недоступен";}}
 }
 static class MonitorDiagnostics {
  [StructLayout(LayoutKind.Sequential)] struct Luid{public uint Low;public int High;}
  [StructLayout(LayoutKind.Sequential)] struct Rational{public uint Num,Den;}
  [StructLayout(LayoutKind.Sequential)] struct PathSource{public Luid adapter;public uint id,modeIdx,status;}
  [StructLayout(LayoutKind.Sequential)] struct PathTarget{public Luid adapter;public uint id,modeIdx;public int output;public uint rotation,scaling;public Rational refresh;public uint scanline;public int available;public uint status;}
  [StructLayout(LayoutKind.Sequential)] struct PathInfo{public PathSource Source;public PathTarget Target;public uint flags;}
  [StructLayout(LayoutKind.Sequential)] struct ModeInfo{public uint type,id;public Luid adapter;public ulong a,b,c,d,e,f;}
  [StructLayout(LayoutKind.Sequential)]struct Header{public uint type,size;public Luid adapter;public uint id;}
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct SourceName{public Header header;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;}
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct TargetName{public Header header;public uint flags;public int output;public ushort manufacturer,product;public uint connector;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string friendly;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string path;}
  [StructLayout(LayoutKind.Sequential)]struct PreferredMode{public Header header;public uint width,height;public ulong a,b,c,d,e,f;} [StructLayout(LayoutKind.Sequential)]struct ColorInfo{public Header header;public uint value;public int encoding;public uint bits;}
  [StructLayout(LayoutKind.Sequential)]struct ColorInfo2{public Header header;public uint value;public int encoding;public uint bits;public int activeMode;}
  [StructLayout(LayoutKind.Sequential)]struct PointL{public int X,Y;}
  [DllImport("user32.dll")]static extern int GetDisplayConfigBufferSizes(uint flags,out uint paths,out uint modes);
  [DllImport("user32.dll")]static extern int QueryDisplayConfig(uint flags,ref uint paths,[Out] PathInfo[] pathInfo,ref uint modes,[Out] ModeInfo[] modeInfo,IntPtr topology);
  [DllImport("user32.dll",EntryPoint="DisplayConfigGetDeviceInfo")]static extern int GetSource(ref SourceName data);
  [DllImport("user32.dll",EntryPoint="DisplayConfigGetDeviceInfo")]static extern int GetTarget(ref TargetName data);
  [DllImport("user32.dll",EntryPoint="DisplayConfigGetDeviceInfo")]static extern int GetColor(ref ColorInfo data); [DllImport("user32.dll",EntryPoint="DisplayConfigGetDeviceInfo")]static extern int GetPreferred(ref PreferredMode data);
  [DllImport("user32.dll",EntryPoint="DisplayConfigGetDeviceInfo")]static extern int GetColor2(ref ColorInfo2 data);
  [DllImport("user32.dll",CharSet=CharSet.Unicode,EntryPoint="CreateWindowExW")]static extern IntPtr CreateWindowEx(uint ex,string cls,string text,uint style,int x,int y,int w,int h,IntPtr parent,IntPtr menu,IntPtr inst,IntPtr param);
  [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr hwnd);
  [DllImport("user32.dll")][return:MarshalAs(UnmanagedType.Bool)]static extern bool DestroyWindow(IntPtr hwnd);
  [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(PointL pt,uint flag);
  static Header H(uint type,int size,Luid adapter,uint id){return new Header{type=type,size=(uint)size,adapter=adapter,id=id};}
  public static string Fingerprint(string devicePath){if(String.IsNullOrWhiteSpace(devicePath))return "";using(var sha=SHA256.Create()){byte[] b=sha.ComputeHash(Encoding.UTF8.GetBytes(devicePath.Trim().ToUpperInvariant()));return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();}}
  public static bool LayoutValid{get{return Marshal.SizeOf(typeof(PathInfo))==72&&Marshal.SizeOf(typeof(ModeInfo))==64&&Marshal.SizeOf(typeof(Header))==20&&Marshal.SizeOf(typeof(SourceName))==84&&Marshal.SizeOf(typeof(TargetName))==420&&Marshal.SizeOf(typeof(ColorInfo))==32&&Marshal.SizeOf(typeof(ColorInfo2))==36;}}
  public static IntPtr HandleFor(Screen screen){Rectangle r=screen.Bounds;return MonitorFromPoint(new PointL{X=r.X+r.Width/2,Y=r.Y+r.Height/2},2);}
  public static int ReadDpi(Screen screen){IntPtr w=IntPtr.Zero;try{Rectangle r=screen.Bounds;w=CreateWindowEx(0,"STATIC","",0x80000000u,r.X+r.Width/2,r.Y+r.Height/2,1,1,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);if(w!=IntPtr.Zero){uint d=GetDpiForWindow(w);return d>=48&&d<=768?(int)d:0;}}catch{}finally{if(w!=IntPtr.Zero)DestroyWindow(w);}return 0;}
  public static string DecodeManufacturer(ushort u){int a=(u>>10)&31,b=(u>>5)&31,c=u&31;return a>=1&&a<=26&&b>=1&&b<=26&&c>=1&&c<=26?new string(new[]{(char)('A'+a-1),(char)('A'+b-1),(char)('A'+c-1)}):"0x"+u.ToString("X4");}
  public static string Port(int value){switch(value){case 0:return "VGA";case 4:return "DVI";case 5:return "HDMI";case 6:return "LVDS";case 10:return "DisplayPort";case 11:return "eDP";case 12:return "UDI";case 15:return "Miracast";case 16:return "Indirect Wired";case 17:return "Indirect Virtual";case 18:return "DisplayPort USB tunnel";default:return value==unchecked((int)0x80000000)?"Встроенный":value==-1?"Неизвестно":"Код Windows "+value;}}
  static string Enc(int e){switch(e){case 0:return "RGB";case 1:return "YCbCr 4:4:4";case 2:return "YCbCr 4:2:2";case 3:return "YCbCr 4:2:0";case 4:return "Intensity";default:return "Код "+e;}}
  static string Yes(bool x){return x?"Да":"Нет";}
  public static void DecodeColor(MonitorFacts m,uint flags,int encoding,uint bits,int mode,bool exact){
   m.ColorReported=true;m.ColorModeExact=exact;m.AdvancedSupport=Yes((flags&1)!=0);m.Encoding=Enc(encoding);m.BitsPerChannel=bits>0&&bits<=64?(int)bits:0;
   if(exact){m.ColorMode=mode==0?"SDR":mode==1?"WCG (широкий цвет, SDR)":mode==2?"HDR активен":"Неизвестный режим "+mode;m.HdrSupport=Yes((flags&16)!=0);m.HdrUser=Yes((flags&32)!=0);}
   else{m.ColorMode=(flags&2)!=0?"Расширенный цвет включён (HDR/WCG не разделены)":"Расширенный цвет выключен";m.HdrSupport="Отдельно не сообщается старым API";m.HdrUser="Отдельно не сообщается";}
  }
  static PathInfo[] ActivePaths(){for(int attempt=0;attempt<4;attempt++){uint n,m;if(GetDisplayConfigBufferSizes(2,out n,out m)!=0||n==0||n>256||m>1024)return new PathInfo[0];var paths=new PathInfo[n];var modes=new ModeInfo[Math.Max(1,m)];int r=QueryDisplayConfig(2,ref n,paths,ref m,modes,IntPtr.Zero);if(r==0)return paths.Take((int)n).ToArray();if(r!=122)break;}return new PathInfo[0];}
  public static MonitorFacts Query(Screen screen){
   var info=new MonitorFacts();info.EffectiveDpi=ReadDpi(screen);
   try{
    if(!LayoutValid){info.Warning="Размеры структур Windows не совпали; данные цели недоступны.";return info;}
    var found=new List<PathInfo>();foreach(var path in ActivePaths()){var sn=new SourceName{header=H(1,Marshal.SizeOf(typeof(SourceName)),path.Source.adapter,path.Source.id),name=""};if(GetSource(ref sn)==0&&String.Equals(sn.name,screen.DeviceName,StringComparison.OrdinalIgnoreCase))found.Add(path);}
    info.Targets=found.Count;
    if(found.Count!=1){info.Warning=found.Count>1?"Для этого рабочего стола несколько физических целей (зеркальный режим); уникальный профиль отключён.":"Windows не сообщила активную физическую цель.";return info;}
    PathInfo p=found[0];info.AdapterLow=p.Target.adapter.Low;info.AdapterHigh=p.Target.adapter.High;info.SourceId=p.Source.id;info.PathScaling=(int)p.Target.scaling;var pref=new PreferredMode{header=H(3,Marshal.SizeOf(typeof(PreferredMode)),p.Target.adapter,p.Target.id)};if(Marshal.SizeOf(typeof(PreferredMode))==80&&GetPreferred(ref pref)==0&&pref.width>0&&pref.height>0&&pref.width<=32768&&pref.height<=32768){info.PreferredWidth=(int)pref.width;info.PreferredHeight=(int)pref.height;}info.Interface=Port(p.Target.output);if(p.Target.refresh.Den>0)info.RefreshHz=p.Target.refresh.Num/(double)p.Target.refresh.Den;
    var t=new TargetName{header=H(2,Marshal.SizeOf(typeof(TargetName)),p.Target.adapter,p.Target.id),friendly="",path=""};
    if(GetTarget(ref t)==0){info.HasTarget=true;if(!String.IsNullOrWhiteSpace(t.friendly))info.Model=t.friendly.Trim();info.EdidIdsValid=(t.flags&4)!=0;if(info.EdidIdsValid){info.Manufacturer=DecodeManufacturer(t.manufacturer);info.Product="0x"+t.product.ToString("X4");}info.Fingerprint=Fingerprint(t.path);info.Interface=Port(t.output);}
    var c2=new ColorInfo2{header=H(15,Marshal.SizeOf(typeof(ColorInfo2)),p.Target.adapter,p.Target.id)};
    if(GetColor2(ref c2)==0)DecodeColor(info,c2.value,c2.encoding,c2.bits,c2.activeMode,true);
    else{var c=new ColorInfo{header=H(9,Marshal.SizeOf(typeof(ColorInfo)),p.Target.adapter,p.Target.id)};if(GetColor(ref c)==0)DecodeColor(info,c.value,c.encoding,c.bits,-1,false);}
    if(!info.HasTarget)info.Warning="Windows не предоставила название/ID цели; профиль не сохраняется.";
   }catch{info.Warning="Некоторые свойства дисплея недоступны через Windows API.";}
   return info;
  }
 }
 sealed class DdcResult {public bool HighLevel,VcpRead;public uint Flags;public int PhysicalCount;public readonly List<int> Codes=new List<int>();public string Message="";
  public string Capabilities{get{if(!HighLevel)return "Не сообщены";var names=new List<string>();uint[] keys={1,2,4,8,16,32,128,256};string[] values={"тип панели","яркость","контраст","цветовая температура","RGB Gain","RGB Drive","положение","размер области"};for(int i=0;i<keys.Length;i++)if((Flags&keys[i])!=0)names.Add(values[i]);return names.Count>0?String.Join(", ",names):"Нет флагов этих органов управления";}}
  public string Vcp{get{return VcpRead?(Codes.Count>0?String.Join(" ",Codes.Select(x=>x.ToString("X2"))):"Список пуст/не распознан"):"Недоступно";}}
  public string Known{get{if(!VcpRead)return "Не сообщены";var known=new List<string>();int[] ids={0x10,0x12,0x14,0x16,0x18,0x1A,0x60,0x62,0x87,0xD6};string[] labels={"10 яркость","12 контраст","14 цветовой пресет","16 R Gain","18 G Gain","1A B Gain","60 вход","62 громкость","87 резкость","D6 питание"};for(int i=0;i<ids.Length;i++)if(Codes.Contains(ids[i]))known.Add(labels[i]);return known.Count==0?"Нет распознанных стандартных кодов":String.Join(", ",known);}}
 }
 static class DdcReader {
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Physical{public IntPtr handle;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string description;}
  [DllImport("dxva2.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor,out uint count);
  [DllImport("dxva2.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr monitor,uint count,[Out] Physical[] monitors);
  [DllImport("dxva2.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]static extern bool DestroyPhysicalMonitors(uint count,[In] Physical[] monitors);
  [DllImport("dxva2.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]static extern bool GetMonitorCapabilities(IntPtr monitor,out uint capabilities,out uint colorTemperatures);
  [DllImport("dxva2.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]static extern bool GetCapabilitiesStringLength(IntPtr monitor,out uint length);
  [DllImport("dxva2.dll",CharSet=CharSet.Ansi,SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]static extern bool CapabilitiesRequestAndCapabilitiesReply(IntPtr monitor,[Out] StringBuilder response,uint length);
  public static int[] ParseVcp(string raw){
   var set=new SortedSet<int>();if(String.IsNullOrEmpty(raw))return set.ToArray();Match m=Regex.Match(raw,@"\bvcp\s*\(",RegexOptions.IgnoreCase);if(!m.Success)return set.ToArray();
   int depth=1;for(int i=m.Index+m.Length;i<raw.Length&&depth>0;){char c=raw[i];if(c=='('){depth++;i++;continue;}if(c==')'){depth--;i++;continue;}
    if(depth==1&&Uri.IsHexDigit(c)){int start=i;while(i<raw.Length&&Uri.IsHexDigit(raw[i]))i++;int v;if(i-start==2&&Int32.TryParse(raw.Substring(start,2),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out v))set.Add(v);}
    else i++;
   }return set.ToArray();
  }
  public static DdcResult Read(Screen screen){var r=new DdcResult();Physical[] monitors=null;bool opened=false;try{
   uint count;IntPtr h=MonitorDiagnostics.HandleFor(screen);if(h==IntPtr.Zero||!GetNumberOfPhysicalMonitorsFromHMONITOR(h,out count)||count==0){r.Message="Windows не предоставила физический DDC/CI-канал.";return r;}r.PhysicalCount=(int)count;
   if(count!=1){r.Message="Несколько физических целей на одном рабочем столе: неоднозначный канал не опрашивается.";return r;}
   monitors=new Physical[count];opened=GetPhysicalMonitorsFromHMONITOR(h,count,monitors);if(!opened){r.Message="Не удалось открыть физический дескриптор для чтения.";return r;}
   uint f,temp;IntPtr ph=monitors[0].handle;r.HighLevel=GetMonitorCapabilities(ph,out f,out temp);if(r.HighLevel)r.Flags=f;
   uint len;if(GetCapabilitiesStringLength(ph,out len)&&len>0&&len<=65536){var b=new StringBuilder((int)len);if(CapabilitiesRequestAndCapabilitiesReply(ph,b,len)){r.VcpRead=true;r.Codes.AddRange(ParseVcp(b.ToString()));}}
   r.Message=r.HighLevel||r.VcpRead?"Ответ чтения получен. Заявленные возможности не гарантируют корректность реализации.":"DDC/CI недоступен, отключён или не поддерживается текущим подключением.";
  }catch{r.Message="DDC/CI-опрос не поддержан текущим драйвером/подключением.";}finally{if(opened&&monitors!=null)try{DestroyPhysicalMonitors((uint)monitors.Length,monitors);}catch{}}
   return r;
  }
 }
 sealed class MonitorDetailsDialog:Form {
  Palette p;float s;Screen screen;MonitorFacts facts;Panel body;Label title,desc,model,color,ddcTitle,ddcInfo;RoundButton read,close;bool busy;
  public MonitorDetailsDialog(Palette palette,float scale,Screen target,MonitorFacts loaded=null){p=palette;s=scale;screen=target;facts=loaded??MonitorDiagnostics.Query(screen);Text="MonitorLab · Монитор / HDR / DDC/CI";StartPosition=FormStartPosition.CenterParent;AutoScaleMode=AutoScaleMode.None;BackColor=p.Bg;MinimizeBox=false;MaximizeBox=false;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Size=new Size(Math.Min(Screen.PrimaryScreen.WorkingArea.Width-36,(int)(920*s)),Math.Min(Screen.PrimaryScreen.WorkingArea.Height-35,(int)(820*s)));MinimumSize=new Size(550,420);
   title=L("Информация о мониторе",23,true,this);desc=L("Windows / EDID · только чтение · ни одной команды изменения",13,false,this);body=new Panel{AutoScroll=true,BackColor=p.Card};Controls.Add(body);
   model=L("Модель: "+facts.Model+"\nEDID: "+(facts.EdidIdsValid?facts.Manufacturer+"  •  код продукта "+facts.Product:"идентификаторы не сообщены")+"\nПодключение: "+facts.Interface+"\nМасштаб Windows: "+facts.Scale+"  •  частота пути: "+facts.Refresh+"\nЛокальный отпечаток экземпляра: "+facts.HashShort+(String.IsNullOrEmpty(facts.Warning)?"":"\n"+facts.Warning),15,true,body);
   color=L("Режим: "+facts.ColorMode+"\nПоддержка HDR: "+facts.HdrSupport+"  •  выбран пользователем: "+facts.HdrUser+"\nРасширенный цвет: "+facts.AdvancedSupport+"  •  кодирование: "+facts.Encoding+"  •  "+(facts.BitsPerChannel>0?facts.BitsPerChannel+" бит/канал":"разрядность не сообщена")+"\nЦветовые параметры и HDR сообщает Windows. Обычные паттерны SDR; отдельный нативный HDR требует активного режима. Яркость не измеряется.",14,false,body);
   ddcTitle=L("DDC/CI — возможности органов управления",18,true,body);ddcInfo=L("Опрос ещё не выполнен. Кнопка «Прочитать DDC/CI» запрашивает только перечень возможностей. Значения не читаются и не меняются; ответ может занять несколько секунд.",14,false,body);
   read=new RoundButton("Прочитать DDC/CI",false){P=p,S=s};close=new RoundButton("Закрыть",true){P=p,S=s};Controls.Add(read);Controls.Add(close);read.Click+=(a,b)=>RequestRead();close.Click+=(a,b)=>Close();Resize+=(a,b)=>Arrange();Arrange();HelpTips.Bind(model,"EDID — сведения, которые монитор сообщает Windows. Отпечаток локальный; серийный номер не выводится. DPI — масштаб интерфейса, Гц пути — частота Windows.");HelpTips.Bind(color,"RGB/YCbCr, разрядность и HDR сообщает Windows; это не доказательство физического формата кабеля и не аппаратное измерение нитов.");HelpTips.Bind(ddcInfo,"VCP — коды возможностей DDC/CI. Наличие кода не гарантирует корректную запись. В этом окне только перечень возможностей.");HelpTips.Bind(read,"Читает заявленные возможности DDC/CI, не текущие значения и не команды записи. Если недоступно, проверьте DDC/CI в OSD (System/Setup).");
  }
  Label L(string txt,float size,bool bold,Control parent){var l=new Label{Text=txt,Font=Art.Font(size*s,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=bold?p.Text:p.Dim,AutoSize=false,UseMnemonic=false};parent.Controls.Add(l);return l;}
  void RequestRead(){if(busy)return;busy=true;read.Enabled=false;ddcInfo.Text="Читаю сведения о DDC/CI. Можно закрыть это окно; никаких настроек не меняется.";Arrange();
   ThreadPool.QueueUserWorkItem(x=>{var r=DdcReader.Read(screen);try{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>ApplyDdc(r)));}catch{}});
  }
  public void ApplyDdc(DdcResult r){if(IsDisposed)return;busy=false;read.Enabled=true;ddcInfo.Text=r.Message+"\nФизические цели: "+r.PhysicalCount+"\nВысокоуровневые флаги: "+r.Capabilities+"\nКоды VCP: "+r.Vcp+"\nИзвестные органы управления: "+r.Known+"\nТолько наличие кодов; текущие значения не запрошены, команды записи отсутствуют.";Arrange();}
  void Arrange(){int m=(int)(18*s),W=ClientSize.Width,H=ClientSize.Height,bh=(int)(42*s);title.SetBounds(m,m,W-2*m,(int)(35*s));desc.SetBounds(m,m+(int)(40*s),W-2*m,(int)(35*s));body.SetBounds(m,m+(int)(80*s),W-2*m,Math.Max(55,H-m*3-(int)(80*s)-bh));body.AutoScrollPosition=Point.Empty;int x=(int)(15*s),w=Math.Max(30,body.Width-SystemInformation.VerticalScrollBarWidth-2*x),y=(int)(16*s);foreach(var l in new[]{model,color,ddcTitle,ddcInfo}){int ht=TextRenderer.MeasureText(l.Text,l.Font,new Size(w,4000),TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl).Height+(int)(7*s);l.SetBounds(x,y,w,ht);y+=ht+(int)(12*s);}body.AutoScrollMinSize=new Size(0,y);read.SetBounds(m,H-m-bh,(int)(220*s),bh);close.SetBounds(W-m-(int)(130*s),H-m-bh,(int)(130*s),bh);}
 }
}