using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Automation;

namespace LumiMeter {
internal sealed class CompletionState {
 internal bool Busy;
 long idle=-1,last=-1;
 internal bool Observe(int state,long now){
  if(last>=0&&now-last>3000)idle=-1;
  last=now;
  if(state==1){Busy=true;idle=-1;return false;}
  if(state<0||!Busy){idle=-1;return false;}
  if(idle<0)idle=now;
  if(now-idle<1000)return false;
  Busy=false;idle=-1;return true;
 }
}
internal sealed class CompletionWatch:IDisposable {
 readonly Stopwatch watch=Stopwatch.StartNew();
 readonly HashSet<IntPtr> busyWindows=new HashSet<IntPtr>();
 readonly HashSet<IntPtr> tracked=new HashSet<IntPtr>();
 readonly HashSet<string> seen=new HashSet<string>();
 readonly HashSet<string> running=new HashSet<string>();
 readonly List<System.Windows.Forms.Timer> scheduled=new List<System.Windows.Forms.Timer>();
 readonly Action notify;
 internal Action<string> Changed;
 internal bool HasWork{get{return state.Busy||running.Count>0;}}
 internal CompletionWatch(Action signal=null){notify=signal??Play;}
 void Schedule(DateTime stamp){
  var delay=new System.Windows.Forms.Timer{Interval=Remaining(stamp,DateTime.UtcNow)};
  scheduled.Add(delay);
  delay.Tick+=(s,e)=>{delay.Stop();scheduled.Remove(delay);delay.Dispose();notify();};
  delay.Start();
 }
 int epoch,volume=100;
 long next,nextScan,lastBusy,ignoreUntil,uiCooldown;
 internal int Volume{get{return volume;}set{if(volume!=value){volume=value;SetSound(selected);}}}
 bool pending;
 CompletionState state=new CompletionState();
 SoundPlayer player;
 byte[] selected;
 internal void SetSound(byte[] wave){
  if(player!=null){player.Stop();player.Dispose();player=null;}
  selected=wave;
 }
 internal void Reset(){
  epoch++;tracked.Clear();busyWindows.Clear();running.Clear();seen.Clear();state=new CompletionState();next=nextScan=ignoreUntil=uiCooldown=0;
  foreach(var timer in scheduled)timer.Dispose();scheduled.Clear();
  if(player!=null)player.Stop();
 }
 internal static int Remaining(DateTime stamp,DateTime now){
  return Math.Max(1,Math.Min(1000,(int)Math.Ceiling(1000-(now-stamp).TotalMilliseconds)));
 }
 internal void Event(TaskEntry entry,bool enabled){
  string id=entry.Turn==""?entry.Utc.Ticks.ToString():entry.Turn;
  long now=watch.ElapsedMilliseconds;
  if(entry.Kind=="start"){
   if(!seen.Contains(id))running.Add(id);
   lastBusy=now;return;
  }
  if(entry.Kind!="done"&&entry.Kind!="cancel")return;
  if(seen.Contains(id))return;
  if(seen.Count>=512)seen.Clear();
  seen.Add(id);if(entry.Turn=="")running.Clear();else running.Remove(id);
  // Discard a UIA result that was already in flight for this turn.
  epoch++;busyWindows.Clear();state=new CompletionState();
  bool duplicate=now<uiCooldown;
  ignoreUntil=now+2200;
  if(!enabled||entry.Kind!="done"||duplicate||DateTime.UtcNow-entry.Utc>TimeSpan.FromSeconds(30))return;
  Schedule(entry.Utc);
 }
 internal void Poll(IntPtr active,Action<Action> post,bool enabled){
  long now=watch.ElapsedMilliseconds;
  if(pending||now<next)return;
  next=now+350;
  if(now-lastBusy>1800000)running.Clear();
  if(now<ignoreUntil)return;
  bool scan=now>=nextScan;
  if(scan)nextScan=now+1800;
  var targets=new HashSet<IntPtr>(tracked);
  if(!scan&&active==IntPtr.Zero&&targets.Count==0)return;
  int ticket=epoch;pending=true;
  Task.Run(()=>{
   var results=new Dictionary<IntPtr,int>();
   try{
    if(scan){targets.Clear();targets.UnionWith(Native.Hosts());}
    string ignored;
    if(active!=IntPtr.Zero&&!targets.Contains(active)&&Native.Match(active,out ignored))targets.Add(active);
    foreach(var h in targets){
     if(!Native.IsWindow(h)||!Native.Match(h,out ignored))continue;
     try{results[h]=Read(h);}catch(Exception){results[h]=-1;}
    }
   }finally{
    post(()=>{
     pending=false;
     if(epoch!=ticket)return;
     tracked.Clear();tracked.UnionWith(results.Keys);
     long stamp=watch.ElapsedMilliseconds;
     busyWindows.RemoveWhere(h=>!results.ContainsKey(h));
     foreach(var pair in results)if(pair.Value==1)busyWindows.Add(pair.Key);
     if(busyWindows.Count==0){state=new CompletionState();return;}
     int combined=results.Values.Contains(1)?1:busyWindows.All(h=>results[h]==0)?0:-1;
     if(combined==1){
      if(!HasWork&&Changed!=null)Changed("检测到任务运行");
      lastBusy=stamp;
     }
     if(state.Observe(combined,stamp)&&running.Count==0){
      busyWindows.Clear();
      if(Changed!=null)Changed("窗口已恢复就绪");
      uiCooldown=ignoreUntil=stamp+2200;
      if(enabled)notify();
     }
    });
   }
  });
 }
 // Only inspect accessible button labels. Never read chat text or send input.
 static int Read(IntPtr h){
  var root=AutomationElement.FromHandle(h);
  if(root==null)return -1;
  var buttons=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
  bool ready=false;
  foreach(AutomationElement button in buttons){
   var name=(button.Current.Name??"").Trim().ToLowerInvariant();
   if(name=="stop"||name=="停止"||name=="停止生成"||name=="停止响应"||name=="停止回答"||name=="停止工作"||
      name=="停止回复"||name=="停止运行"||name=="停止任务"||name=="stop generating"||name=="stop response"||
      name=="stop streaming"||name=="stop turn"||name=="stop task"||name=="stop working"||name=="停止生成回复")return 1;
   if(name=="send"||name=="发送"||name=="发送提示"||name=="发送消息"||name=="send prompt"||name=="send message"||
      name=="开始语音模式"||name=="使用语音模式"||name=="start voice mode"||name=="use voice mode"||name=="语音模式"||
      name=="voice mode"||name=="听写"||name=="dictate"||name=="开始听写"||name=="发送按钮")ready=true;
  }
  return ready?0:-1;
 }
 internal static byte[] Scale(byte[] original,int percent){
  var data=Tone.Normalize(original);
  int end=44+BitConverter.ToInt32(data,40);
  if(data[34]==8){
   for(int i=44;i<end;i++)data[i]=(byte)(128+(data[i]-128)*percent/100);
  }else for(int i=44;i<end;i+=2){
   int sample=BitConverter.ToInt16(data,i)*percent/100;
   data[i]=(byte)sample;data[i+1]=(byte)(sample>>8);
  }
  return data;
 }
 internal void Play(){
  if(volume==0)return;
  try{
   if(player==null){
    var data=selected;
    if(data==null)using(var reader=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("levelup.wav")))
     data=reader.ReadBytes((int)reader.BaseStream.Length);
    player=new SoundPlayer(new MemoryStream(Scale(data,volume),false));
   }
   player.Play();
  }catch(Exception){SetSound(selected);}
 }
 public void Dispose(){Reset();if(player!=null){player.Dispose();player=null;}}
}
}
