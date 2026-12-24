using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace LumiMeter {
// One waitable, high-resolution timer while visible. No global timer-resolution changes.
// Do not accumulate animation work if painting is slower than the target cadence.
sealed class FramePump:IDisposable {
 internal static readonly int[] Rates={60,120,144,165};
 volatile int fps;
 internal int Rate{
  get{return fps;}
  set{
   if(stopped||value==fps)return;
   if(Array.IndexOf(Rates,value)<0)throw new ArgumentOutOfRangeException("value");
   fps=value;
   if(worker!=null)change.Set();
  }
 }
 readonly Control owner;
 volatile bool stopped;
 volatile bool enabled;
 int pending;
 readonly AutoResetEvent change=new AutoResetEvent(false);
 Thread worker;
 public event EventHandler Tick;
 public FramePump(Control host,int rate=165){owner=host;Rate=rate;}
 public bool Enabled{
  get{return enabled;}
  set{
   if(stopped||value==enabled)return;
   enabled=value;
   if(worker==null){
    worker=new Thread(Run){IsBackground=true,Name="LumiMeter animation clock"};
    worker.Start();
   }else change.Set();
  }
 }
 public void Stop(){Enabled=false;}
 public void Dispose(){
  if(stopped)return;
  enabled=false;stopped=true;change.Set();
  if(worker==null||worker.Join(300))change.Dispose();
  else System.Threading.Tasks.Task.Run(()=>{worker.Join();change.Dispose();});
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="CreateWaitableTimerExW",ExactSpelling=true)]
 static extern SafeWaitHandle NewTimer(IntPtr attrs,string name,uint options,uint access);
 [DllImport("kernel32.dll",EntryPoint="SetWaitableTimer")]
 static extern bool Arm(SafeWaitHandle timer,ref long due,int period,IntPtr callback,IntPtr state,bool resume);
 void Run(){
  using(var wake=new AutoResetEvent(false)){
   bool precise=false;
   try{
    var h=NewTimer(IntPtr.Zero,null,2,0x00100002);
    if(!h.IsInvalid){wake.SafeWaitHandle=h;precise=true;}else h.Dispose();
   }catch(EntryPointNotFoundException){}
   WaitHandle[] both={change,wake};
   while(!stopped){
    if(!enabled){change.WaitOne();continue;}
    double step=Stopwatch.Frequency/(double)fps;
    double next=Stopwatch.GetTimestamp()+step;
    while(enabled&&!stopped){
     double left=(next-Stopwatch.GetTimestamp())/Stopwatch.Frequency;
     if(left>0){
      if(precise){
       long due=-Math.Max(1L,(long)(left*10000000));
       if(Arm(wake.SafeWaitHandle,ref due,0,IntPtr.Zero,IntPtr.Zero,false)){
        if(WaitHandle.WaitAny(both)==0)break;
       }else precise=false;
      }
      if(!precise&&change.WaitOne(Math.Max(1,(int)Math.Round(left*1000))))break;
     }
     if(stopped||!enabled||change.WaitOne(0))break;
     next+=step;
     long now=Stopwatch.GetTimestamp();
     if(next<=now)next=now+step;
     if(Interlocked.Exchange(ref pending,1)!=0)continue;
     try{owner.BeginInvoke(new Action(Dispatch));}
     catch(InvalidOperationException){Interlocked.Exchange(ref pending,0);}
     catch(System.ComponentModel.InvalidAsynchronousStateException){Interlocked.Exchange(ref pending,0);}
    }
   }
  }
 }
 void Dispatch(){
  try{var tick=Tick;if(enabled&&!stopped&&tick!=null)tick(this,EventArgs.Empty);}
  finally{Interlocked.Exchange(ref pending,0);}
 }
}
}
