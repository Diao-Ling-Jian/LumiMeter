using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Globalization;
using System.Windows.Forms;

namespace LumiMeter {
internal sealed class HostStarts {
 int[] previous=new int[0];
 internal bool Update(int[] ids){
  bool start=ids.Any(id=>id!=0&&!previous.Contains(id));
  previous=ids;
  return start;
 }
}

internal static class ExitWatch {
 internal const string MainMutex=@"Local\IrisMeterDesktop_V2";
 internal static int[] Pids(){
  return Native.Hosts().Select(Native.Pid).Where(x=>x>0).Distinct().ToArray();
 }
 internal static void Arm(){
  string file=Path.Combine(Application.StartupPath,"LumiStandby.exe");
  string existing=String.Join(",",Pids());
  string args="--wait "+Process.GetCurrentProcess().Id+" "+File.GetLastWriteTimeUtc(StartupLink.PathName).Ticks+" "+(existing.Length==0?"0":existing);
  using(var helper=Process.Start(new ProcessStartInfo(file,args){UseShellExecute=false,WorkingDirectory=Application.StartupPath})){
   if(helper==null)throw new IOException("无法启动 LumiStandby.exe");
  }
 }
 internal static bool Running(){
  Mutex active;
  if(!Mutex.TryOpenExisting(MainMutex,out active))return false;
  active.Dispose();return true;
 }
 internal static bool Watch(int[] baseline,Func<int[]> hosts,Func<bool> enabled,Action delay,Action launch){
  var starts=new HostStarts();starts.Update(baseline);
  while(enabled()){
   if(starts.Update(hosts())){
    if(!enabled())return false;
    launch();return true;
   }
   delay();
  }
  return false;
 }
#if STANDBY
 [STAThread] public static void Main(string[] args){
  if(args.Length!=4||args[0]!="--wait")return;
  try{
   int parent=int.Parse(args[1],CultureInfo.InvariantCulture);
   long stamp=long.Parse(args[2],CultureInfo.InvariantCulture);
   var baseline=args[3].Split(',').Select(int.Parse).ToArray();
   try{using(var p=Process.GetProcessById(parent))if(!p.WaitForExit(15000))return;}
   catch(ArgumentException){}
   bool owner;
   using(var guard=new Mutex(true,@"Local\LumiMeterWait_"+stamp,out owner)){
    if(!owner)return;
    string file=Path.Combine(Application.StartupPath,"LumiMeter.exe");
    string link=StartupLink.PathName;
    Watch(baseline,Pids,()=>!Running()&&File.Exists(link)&&File.GetLastWriteTimeUtc(link).Ticks==stamp&&File.Exists(file),
     ()=>Thread.Sleep(1000),()=>{using(Process.Start(new ProcessStartInfo(file,"--watch"){UseShellExecute=false,WorkingDirectory=Application.StartupPath})){}});
   }
  }catch(Exception){return;}
 }
#endif
}
}
