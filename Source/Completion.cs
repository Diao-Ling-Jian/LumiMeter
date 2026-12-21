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
  if(now-idle<5000)return false;
  Busy=false;idle=-1;return true;
 }
}
internal sealed class CompletionWatch:IDisposable {
 readonly Stopwatch watch=Stopwatch.StartNew();
 readonly Dictionary<IntPtr,int> working=new Dictionary<IntPtr,int>();
 int epoch,volume=100;
 long next,lastBusy;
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
  epoch++;working.Clear();state=new CompletionState();next=0;
  if(player!=null)player.Stop();
 }
 internal void Poll(IntPtr active,Action<Action> post){
  long now=watch.ElapsedMilliseconds;
  if(pending||now<next)return;
  next=now+450;
  if(working.Keys.Any(h=>!Native.IsWindow(h)||Native.Pid(h)!=working[h])||
     (state.Busy&&now-lastBusy>300000))Reset();
  var targets=new Dictionary<IntPtr,int>(working);
  string unused;
  if(active!=IntPtr.Zero&&!targets.ContainsKey(active)&&Native.Match(active,out unused))
   targets[active]=Native.Pid(active);
  if(targets.Count==0)return;
  int ticket=epoch;pending=true;
  Task.Run(()=>{
   var results=new Dictionary<IntPtr,int>();
   foreach(var h in targets.Keys){
    try{results[h]=Read(h);}catch(Exception){results[h]=-1;}
   }
   post(()=>{
    pending=false;
    if(epoch!=ticket)return;
    if(targets.Any(pair=>!Native.IsWindow(pair.Key)||Native.Pid(pair.Key)!=pair.Value)){Reset();return;}
    foreach(var pair in results)if(pair.Value==1)working[pair.Key]=targets[pair.Key];
    long stamp=watch.ElapsedMilliseconds;
    int combined=results.Values.Contains(1)?1:results.Values.Contains(-1)?-1:0;
    if(combined==1)lastBusy=stamp;
    if(state.Observe(combined,stamp)){working.Clear();Play();}
   });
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
