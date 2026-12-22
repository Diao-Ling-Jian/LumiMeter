using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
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
internal static class Standby {
 static void Launch(string arg){
  using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,arg){
   WorkingDirectory=Application.StartupPath,UseShellExecute=false,CreateNoWindow=true})){}
 }
 internal static void Ensure(){
  try{Launch("--standby");}
  catch(Exception e){MessageBox.Show("待命进程启动失败，请检查程序路径。\n"+e.Message,BuildInfo.Title);}
 }
 internal static void WaitForGPT(){
  string link=StartupLink.PathName;
  long stamp=File.GetLastWriteTimeUtc(link).Ticks;
  bool owner;
  using(var guard=new Mutex(true,@"Local\LumiMeterStandby_"+stamp,out owner)){
   if(!owner)return;
   var starts=new HostStarts();
   while(File.Exists(link)&&File.GetLastWriteTimeUtc(link).Ticks==stamp){
    try{
     if(starts.Update(Native.Hosts().Select(Native.Pid).Distinct().ToArray())){
      Mutex active;
      if(Mutex.TryOpenExisting(@"Local\IrisMeterDesktop_V2",out active))active.Dispose();
      else Launch("--watch");
     }
    }catch(Exception){starts=new HostStarts();}
    Thread.Sleep(1500);
   }
  }
 }
}
}
