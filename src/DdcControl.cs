using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace MonitorLab {
 sealed class DdcValue {
 public int Code;public uint Min,Max,Current;public uint[] Choices;public string Name{get{return Code==0x10?"Яркость":Code==0x12?"Контраст":"Вход (код VCP)";}}
 public override string ToString(){return Name+" • "+(Choices==null?Current.ToString():"0x"+Current.ToString("X2"));}
 }
 static class DdcControl {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Physical{public IntPtr handle;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string description;}
 [DllImport("dxva2.dll")]static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr h,out uint n);
 [DllImport("dxva2.dll")]static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr h,uint n,[Out] Physical[] a);
 [DllImport("dxva2.dll")]static extern bool DestroyPhysicalMonitors(uint n,[In] Physical[] a);
 [DllImport("dxva2.dll")]static extern bool GetMonitorCapabilities(IntPtr h,out uint f,out uint t);
 [DllImport("dxva2.dll")]static extern bool GetMonitorBrightness(IntPtr h,out uint min,out uint current,out uint max);
 [DllImport("dxva2.dll")]static extern bool GetMonitorContrast(IntPtr h,out uint min,out uint current,out uint max);
 [DllImport("dxva2.dll")]static extern bool SetMonitorBrightness(IntPtr h,uint v);
 [DllImport("dxva2.dll")]static extern bool SetMonitorContrast(IntPtr h,uint v);
 [DllImport("dxva2.dll")]static extern bool GetCapabilitiesStringLength(IntPtr h,out uint len);
 [DllImport("dxva2.dll",CharSet=CharSet.Ansi)]static extern bool CapabilitiesRequestAndCapabilitiesReply(IntPtr h,[Out]StringBuilder b,uint n);
 [DllImport("dxva2.dll")]static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr h,byte code,out int kind,out uint current,out uint max);
 [DllImport("dxva2.dll")]static extern bool SetVCPFeature(IntPtr h,byte code,uint v);
 public static uint[] InputCodes(string raw){var m=Regex.Match(raw??"",@"\bvcp\s*\(",RegexOptions.IgnoreCase);if(!m.Success)return new uint[0];int depth=1;for(int i=m.Index+m.Length;i<raw.Length&&depth>0;i++){if(raw[i]=='('){depth++;continue;}if(raw[i]==')'){depth--;continue;}if(depth!=1||i+1>=raw.Length||!Uri.IsHexDigit(raw[i]))continue;int start=i;while(i+1<raw.Length&&Uri.IsHexDigit(raw[i+1]))i++;if(raw.Substring(start,i-start+1).ToLowerInvariant()!="60")continue;int j=i+1;while(j<raw.Length&&Char.IsWhiteSpace(raw[j]))j++;if(j>=raw.Length||raw[j]!='(')continue;int end=raw.IndexOf(')',j+1);if(end<0)return new uint[0];var values=new List<uint>();foreach(Match token in Regex.Matches(raw.Substring(j+1,end-j-1),@"\b[0-9a-fA-F]{2}\b")){uint v;if(UInt32.TryParse(token.Value,System.Globalization.NumberStyles.HexNumber,null,out v))values.Add(v);}return values.Distinct().OrderBy(x=>x).ToArray();}return new uint[0];}
 static T With<T>(Screen screen,string id,Func<IntPtr,T> action){var f=MonitorDiagnostics.Query(screen);if(!f.UniqueIdentity||f.ProfileId!=id)throw new InvalidOperationException("Монитор изменился или не определён.");uint n;IntPtr h=MonitorDiagnostics.HandleFor(screen);if(!GetNumberOfPhysicalMonitorsFromHMONITOR(h,out n)||n!=1)throw new InvalidOperationException("Требуется ровно одна физическая цель DDC/CI.");var a=new Physical[n];if(!GetPhysicalMonitorsFromHMONITOR(h,n,a))throw new InvalidOperationException("Нет канала DDC/CI.");try{return action(a[0].handle);}finally{DestroyPhysicalMonitors(n,a);}}
 static List<DdcValue> ReadHandle(IntPtr h){var a=new List<DdcValue>();uint flags,temps,lo,v,hi;if(GetMonitorCapabilities(h,out flags,out temps)){if((flags&2)!=0&&GetMonitorBrightness(h,out lo,out v,out hi)&&lo<=v&&v<=hi&&hi>lo)a.Add(new DdcValue{Code=0x10,Min=lo,Max=hi,Current=v});if((flags&4)!=0&&GetMonitorContrast(h,out lo,out v,out hi)&&lo<=v&&v<=hi&&hi>lo)a.Add(new DdcValue{Code=0x12,Min=lo,Max=hi,Current=v});}
 uint len;if(GetCapabilitiesStringLength(h,out len)&&len>0&&len<=65536){var b=new StringBuilder((int)len);if(CapabilitiesRequestAndCapabilitiesReply(h,b,len)){uint[] inputs=InputCodes(b.ToString());int kind;uint max;if(inputs.Length>=2&&GetVCPFeatureAndVCPFeatureReply(h,0x60,out kind,out v,out max)&&inputs.Contains(v))a.Add(new DdcValue{Code=0x60,Current=v,Choices=inputs});}}return a;}
 public static List<DdcValue> Read(Screen s,string id){return With(s,id,ReadHandle);}
 public static bool Valid(DdcValue d,uint v){return d!=null&&(d.Choices==null?v>=d.Min&&v<=d.Max:d.Choices.Contains(v));}
 public static string BackupPath(string id,int code){if(!Regex.IsMatch(id??"","^[a-f0-9]{64}$")||!(new[]{0x10,0x12,0x60}).Contains(code))throw new InvalidOperationException("Неверная цель.");return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MonitorLab","DdcBackup",id+"-"+code.ToString("X2")+".txt");}
 public static uint? Backup(string id,int code){uint v;string p=BackupPath(id,code);return File.Exists(p)&&UInt32.TryParse(File.ReadAllText(p),out v)?(uint?)v:null;}
 public static void Apply(Screen screen,string id,int code,uint requested,bool restore){With(screen,id,h=>{DdcValue d=ReadHandle(h).FirstOrDefault(x=>x.Code==code);if(!Valid(d,requested))throw new InvalidOperationException("Текущее значение или поддержка изменились; команда отменена.");if(d.Current==requested)return true;string p=BackupPath(id,code);if(!restore){Directory.CreateDirectory(Path.GetDirectoryName(p));if(!File.Exists(p))using(var f=new FileStream(p,FileMode.CreateNew,FileAccess.Write))using(var w=new StreamWriter(f))w.Write(d.Current);}else if(Backup(id,code)!=requested)throw new InvalidOperationException("Резервная копия отсутствует или изменилась.");bool ok=code==0x10?SetMonitorBrightness(h,requested):code==0x12?SetMonitorContrast(h,requested):SetVCPFeature(h,(byte)code,requested);if(!ok)throw new InvalidOperationException("Монитор не подтвердил команду; исходное значение сохранено.");if(code!=0x60){uint min,current,max;bool verified=code==0x10?GetMonitorBrightness(h,out min,out current,out max):GetMonitorContrast(h,out min,out current,out max);if(!verified||current!=requested)throw new InvalidOperationException("Монитор не подтвердил новое значение чтением; исходное сохранено.");}return true;});}
 }
}
