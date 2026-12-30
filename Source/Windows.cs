using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Reflection;
using System.Globalization;

#if STANDBY
[assembly:AssemblyTitle("LumiStandby · GPT 启动待命")]
#else
[assembly:AssemblyTitle(LumiMeter.BuildInfo.Title)]
#endif
[assembly:AssemblyProduct("LumiMeter")]
[assembly:AssemblyInformationalVersion(LumiMeter.BuildInfo.Version)]
[assembly:AssemblyVersion(LumiMeter.BuildInfo.NumericVersion)]
[assembly:AssemblyFileVersion(LumiMeter.BuildInfo.NumericVersion)]
namespace LumiMeter {
internal static class BuildInfo {
 // Always copy the prior release and edit only the copy.
 // See AGENTS.md for prerelease numbering.
 internal const string Version="1.5Pre-5",NumericVersion="1.5.0.5";
 internal const string Title="LumiMeter "+Version;
}
#if !STANDBY
public class Position {
 public double X=1,Y=.11;
 public string ScreenId="";
 public bool Desktop;
 public static int Clamp(int x,int lo,int hi){return Math.Max(lo,Math.Min(hi,x));}
 public static Point Corner(Rectangle area,Size size,double x,double y){
  return new Point(area.Left+(int)Math.Round(x*Math.Max(0,area.Width-size.Width)),area.Top+(int)Math.Round(y*Math.Max(0,area.Height-size.Height)));
 }
 public Point Place(Rectangle area,Size size){return Corner(area,size,X,Y);}
 public static int Magnet(int val,int start,int end,int threshold){
  if(threshold>0&&Math.Min(Math.Abs(val-start),Math.Abs(val-end))<=threshold)return Math.Abs(val-start)<Math.Abs(val-end)?start:end;
  return val;
 }
 public static Point Move(Point raw,Size size,Rectangle screen,Rectangle win,int threshold,out bool desktop){
  // A center outside the host window pins to the display. Positions track available space, including negative origins.
  int w=size.Width,h=size.Height;
  var center=new Point(raw.X+w/2,raw.Y+h/2);
  desktop=win.IsEmpty||win.Width<w||win.Height<h||!win.Contains(center);
  var area=desktop?screen:win;
  int x=Magnet(raw.X,area.Left,area.Right-w,threshold),y=Magnet(raw.Y,area.Top,area.Bottom-h,threshold);
  var result=new Point(Clamp(x,screen.Left,screen.Right-w),Clamp(y,screen.Top,screen.Bottom-h));
  if(!desktop&&!win.Contains(new Rectangle(result,size)))desktop=true;
  return result;
 }
 public void Remember(Point shown,Size size,Rectangle area,bool desktop,string monitor){
  X=Math.Max(0,Math.Min(1,(shown.X-area.Left)/(double)Math.Max(1,area.Width-size.Width)));
  Y=Math.Max(0,Math.Min(1,(shown.Y-area.Top)/(double)Math.Max(1,area.Height-size.Height)));
  ScreenId=monitor;Desktop=desktop;
 }
 public bool Ok(){return X>=0&&X<=1&&Y>=0&&Y<=1;}
}
public partial class Settings {
 public int Mode=1,Period=2,Tab=0,Interval=20,Theme=0,Alert=20;
 public bool BackgroundOnly;
 public bool BuddyImpact=true,MagnetFlight;
 public int ImpactLoss=54,MagnetStrength=50;
 // Keep the original task keys in v2.json.
 internal readonly SoundOptions TaskTone=new SoundOptions{Volume=100};
 public int SoundVolume{get{return TaskTone.Volume;}set{TaskTone.Volume=value;}}
 public bool CompletionSound{get{return TaskTone.Enabled;}set{TaskTone.Enabled=value;}}
 public bool UseImportedSound{get{return TaskTone.Imported;}set{TaskTone.Imported=value;}}
 public SoundOptions PressTone=new SoundOptions(),ImpactTone=new SoundOptions();
 internal void CheckEffects(){
  MagnetStrength=Position.Clamp(MagnetStrength,0,100);
  ImpactLoss=Position.Clamp(ImpactLoss,0,100);
  SoundVolume=Position.Clamp(SoundVolume,0,100);
  if(PressTone==null)PressTone=new SoundOptions();
  if(ImpactTone==null)ImpactTone=new SoundOptions();
  PressTone.Normalize(SoundVolume);ImpactTone.Normalize(SoundVolume);
 }
 public bool Snap=true,Lock=false,Online=true,Local=true,ResetNotice=true;
 public string ChosenExe="",WatchFolder="";
 public bool WatchFiles=true;
 public Position Follow=new Position(),Free=new Position();
 public static string Folder {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumiMeter");}}
 static void ImportLegacy(){
  var old=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"IrisMeter");
  if(File.Exists(FileName)||!File.Exists(Path.Combine(old,"v2.json")))return;
  try{
   Directory.CreateDirectory(Folder);
   foreach(string name in new[]{"completion.wav","v2.json"}){
    string src=Path.Combine(old,name),dst=Path.Combine(Folder,name);
    if(File.Exists(src)&&!File.Exists(dst))File.Copy(src,dst);
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static string FileName {get{return Path.Combine(Folder,"v2.json");}}
 public static Settings Read(out bool first){
  ImportLegacy();first=!File.Exists(FileName);
  if(!first)try{
   var s=new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(FileName,Encoding.UTF8));
   if(s.Mode>=0&&s.Mode<=3&&s.Tab>=0&&s.Tab<=2&&s.Period>=0&&s.Period<=2&&s.Theme>=0&&s.Theme<=3&&
     new[]{10,20,60}.Contains(s.Interval)&&new[]{0,5,10,20,30}.Contains(s.Alert))return s;
  }catch{}
  var initial=new Settings();
  try{var prev=File.ReadAllText(Path.Combine(Folder,"display.txt")).Split(',').Select(int.Parse).ToArray();
   if(prev.Length==3&&prev.All(v=>v>=0)&&prev[0]<4&&prev[1]<3){
    initial.Mode=Math.Min(2,prev[0]);initial.Tab=prev[0]==3?1:0;initial.Period=prev[1];initial.Follow.X=prev[2]==1?0:1;
   }
  }catch{}
  return initial;
 }
 public bool Save(){
  return SaveTo(FileName);
 }
 internal bool SaveTo(string path){
  string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   File.WriteAllText(temp,new JavaScriptSerializer().Serialize(this),new UTF8Encoding(false));
   if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
   return true;
  }catch{return false;}
  finally{try{if(File.Exists(temp))File.Delete(temp);}catch{}}
 }
}
#endif
static class StartupLink {
 // Only manage this program's shortcut, for the current user.
 public static string PathName {get{var dir=Environment.GetFolderPath(Environment.SpecialFolder.Startup);var path=Path.Combine(dir,"LumiMeter.lnk");
  if(!File.Exists(path))foreach(string oldName in new[]{"RainbowMeter.lnk","IrisMeter2 - 虹尺.lnk"}){
   var old=Path.Combine(dir,oldName);if(File.Exists(old))return old;
  }
  return path;}}
 public static bool Enabled {get{return File.Exists(PathName);}}
 public static bool Set(bool enable,string target){
  try{
   if(!enable){File.Delete(target);return !File.Exists(target);}
   Type t=Type.GetTypeFromProgID("WScript.Shell");
   object shell=Activator.CreateInstance(t),link=null;
   try{
    link=t.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{target});
    var props=new[]{"TargetPath","Arguments","WorkingDirectory","Description"};
    var values=new[]{Application.ExecutablePath,"--watch",Application.StartupPath,"LumiMeter · 在 ChatGPT 前台显示用量浮窗"};
    for(int i=0;i<props.Length;i++)link.GetType().InvokeMember(props[i],BindingFlags.SetProperty,null,link,new object[]{values[i]});
    link.GetType().InvokeMember("Save",BindingFlags.InvokeMethod,null,link,null);
   }finally{if(link!=null)Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}
   if(File.Exists(target)&&Path.GetFileName(target)!="LumiMeter.lnk"){
    var dest=Path.Combine(Path.GetDirectoryName(target),"LumiMeter.lnk");
    if(!File.Exists(dest)){File.Move(target,dest);return true;}
   }
   return File.Exists(target);
  }catch{return false;}
 }
}
static class Native {
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Box rect);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out Box box,int size);
 [StructLayout(LayoutKind.Sequential)] struct Box{public int L,T,R,B;}
 public static int Pid(IntPtr h){int id;GetWindowThreadProcessId(h,out id);return id;}
#if !STANDBY
 public static bool Match(IntPtr h,out string bundled){
  bundled=null;if(h==IntPtr.Zero)return false;
  try{using(var proc=Process.GetProcessById(Pid(h))){
    var name=proc.ProcessName.ToLowerInvariant();
    if(name!="chatgpt"&&name!="codex"&&name!="codex++"&&name!="openai.chatgpt")return false;
    try{bundled=DesktopCli.FromProcessDir(Path.GetDirectoryName(proc.MainModule.FileName));}catch{}
    return true;
  }}catch{return false;}
 }
#endif
 delegate bool WindowVisitor(IntPtr h,IntPtr param);
 [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor,IntPtr data);
 internal static IntPtr[] Hosts(){
  var hosts=new System.Collections.Generic.List<IntPtr>();
  var ids=new System.Collections.Generic.HashSet<int>();
  foreach(var name in new[]{"ChatGPT","Codex","Codex++","OpenAI.ChatGPT"})
   foreach(var p in Process.GetProcessesByName(name))using(p)ids.Add(p.Id);
  EnumWindows((h,unused)=>{
   if(IsWindowVisible(h)&&ids.Contains(Pid(h)))hosts.Add(h);
   return true;
  },IntPtr.Zero);
  return hosts.ToArray();
 }
 public static Rectangle Frame(IntPtr h){
  if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h))return Rectangle.Empty;
  Box r;if(DwmGetWindowAttribute(h,9,out r,16)!=0&&!GetWindowRect(h,out r))return Rectangle.Empty;
  return Rectangle.FromLTRB(r.L,r.T,r.R,r.B);
 }
 public static int Dpi(IntPtr h){
  try{int n=(int)GetDpiForWindow(h);return n>0?n:96;}catch{return 96;}
 }
 public static Rectangle Inset(Rectangle r,int padding){if(r.Width<2*padding||r.Height<2*padding)return Rectangle.Empty;r.Inflate(-padding,-padding);return r;}
}
}
