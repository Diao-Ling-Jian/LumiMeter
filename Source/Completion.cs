using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Automation;

namespace LumiMeter {
internal sealed class CompletionState {
 internal bool Busy;
 long idle=-1,last=-1;
 internal void Reset(){Busy=false;idle=last=-1;}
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
 sealed class Session {
  internal int Number;
  internal string Turn="",Project="";
  internal bool Busy,Matched;
  internal DateTime Started,Ended;
  internal long Last;
 }
 internal sealed class Sample {
  internal readonly IntPtr Handle;
  internal readonly int Process,State;
  internal readonly string Page,Project;
  internal Sample(IntPtr handle,int process,string page,int state,string project=""){
   Handle=handle;Process=process;Page=page;State=state;Project=project;
  }
 }
 sealed class Window {
  internal readonly CompletionState State=new CompletionState();
  internal int Number;
  internal long Started,Last;
  internal DateTime Began,Ready;
  internal bool Reported;
  internal string Project="";
  internal void Clear(){
   State.Reset();Reported=false;Began=Ready=DateTime.MinValue;
  }
 }
 readonly Stopwatch watch=Stopwatch.StartNew();
 readonly Dictionary<Tuple<IntPtr,int,string>,Window> windows=new Dictionary<Tuple<IntPtr,int,string>,Window>();
 readonly HashSet<IntPtr> tracked=new HashSet<IntPtr>();
 readonly HashSet<string> seen=new HashSet<string>();
 readonly Dictionary<string,string> projectNames=new Dictionary<string,string>();
 Dictionary<Guid,string> pageProjects;
 readonly Dictionary<string,Session> sessions=new Dictionary<string,Session>();
 internal Action<int[]> HostsChanged;
 internal Action<TaskEntry> WindowEvent;
 internal Action<int,string> ProjectFound;
 readonly List<System.Windows.Forms.Timer> scheduled=new List<System.Windows.Forms.Timer>();
 readonly Action notify;
 bool Logging{get{return sessions.Values.Any(x=>x.Busy);}}
 internal bool HasWork{get{return Logging||windows.Values.Any(x=>x.State.Busy);}}
 internal CompletionWatch(Action signal=null){notify=signal??delegate{};}
 void Schedule(DateTime stamp){
  var delay=new System.Windows.Forms.Timer{Interval=Remaining(stamp,DateTime.UtcNow)};
  scheduled.Add(delay);
  delay.Tick+=(s,e)=>{delay.Stop();scheduled.Remove(delay);delay.Dispose();notify();};
  delay.Start();
 }
 int epoch,serial;
 long next,nextScan,ignoreUntil;
 bool pending;
 internal void Reset(){
  epoch++;tracked.Clear();windows.Clear();sessions.Clear();projectNames.Clear();pageProjects=null;seen.Clear();serial=0;next=nextScan=ignoreUntil=0;
  MutePending();
 }
 internal void MutePending(){
  foreach(var timer in scheduled)timer.Dispose();scheduled.Clear();
 }
 internal static int Remaining(DateTime stamp,DateTime now){
  return Math.Max(1,Math.Min(1000,(int)Math.Ceiling(1000-(now-stamp).TotalMilliseconds)));
 }
 static string Label(string status,string project=""){
  return "窗口 "+(project==""?"项目未知":project)+" "+status;
 }
 void AttachProject(Session session,string project){
  if(project==""||session.Project!="")return;
  session.Project=project;
  if(ProjectFound!=null)ProjectFound(session.Number,project);
 }
 // Only reconcile a late log with an unambiguous button transition. Never
 // apply a global duplicate cooldown to unrelated background completions.
 Window LateMatch(TaskEntry entry,bool start,Session session){
  if(windows.Count==0||Logging||entry.Kind=="cancel")return null;
  Window found=null;
  foreach(var window in windows.Values){
   if(window.Number==0||(!window.Reported&&window.State.Busy)||(session!=null&&window.Number!=session.Number))continue;
   if(window.Project!=""&&entry.Project!=""&&window.Project!=entry.Project)continue;
   var stamp=start?window.Began:window.Ready;
   if(stamp==DateTime.MinValue||Math.Abs((entry.Utc-stamp).TotalMilliseconds)>1500)continue;
   if(start&&!window.Reported&&entry.Utc>window.Ready)continue;
   if(found!=null)return null;
   found=window;
  }
  return found;
 }
 void Remember(string turn){
  if(turn==""||seen.Contains(turn))return;
  if(seen.Count>=1024)seen.Clear();
  seen.Add(turn);
 }
 internal bool Event(TaskEntry entry,bool enabled){
  string turn=entry.Turn;
  string key=entry.Session!=""?"session:"+entry.Session:"turn:"+turn;
  Session session;
  sessions.TryGetValue(key,out session);
  if(entry.Kind=="project"){
   if(projectNames.Count>=256)projectNames.Clear();
   projectNames[key]=entry.Project;
   if(session!=null)AttachProject(session,entry.Project);
   return false;
  }
  bool start=entry.Kind=="start"||entry.Kind=="active";
  if(!start&&entry.Kind!="done"&&entry.Kind!="idle"&&entry.Kind!="cancel")return false;
  string known;
  if(entry.Project==""&&projectNames.TryGetValue(key,out known))entry.Project=known;
  if(session!=null)AttachProject(session,entry.Project);
  if(turn!=""&&seen.Contains(turn))return false;
  // A turn can be reported both by the desktop and by a session file.
  if(turn!=""&&(session==null||!session.Busy)){
   var byTurn=sessions.Values.FirstOrDefault(x=>x.Busy&&x.Turn==turn);
   if(byTurn!=null)session=byTurn;
  }
  if(entry.Kind=="idle"&&(session==null||!session.Busy||session.Turn!=""))return false;
  if(session!=null&&(entry.Utc<=session.Ended||entry.Utc<session.Started)){
   if(start&&session.Busy&&session.Turn==""&&turn!=""&&entry.Utc>session.Ended&&
      (session.Started-entry.Utc).TotalSeconds<3){session.Turn=turn;session.Started=entry.Utc;}
   return false;
  }
  var match=LateMatch(entry,start,session);
  if(session==null){
   if(sessions.Count>=512){
    var oldest=sessions.Where(p=>!p.Value.Busy).OrderBy(p=>p.Value.Last).FirstOrDefault();
    if(oldest.Key!=null)sessions.Remove(oldest.Key);
   }
   sessions[key]=session=new Session{Number=match==null?++serial:match.Number};
  }
  AttachProject(session,entry.Project);
  entry.WindowNumber=session.Number;
  long now=watch.ElapsedMilliseconds;
  if(match!=null){
   AttachProject(session,match.Project);
   bool complete=!match.Reported;
   if(complete)session.Ended=start?match.Ready:entry.Utc;
   match.Clear();
   if(complete){Remember(turn);session.Last=now;return false;}
  }
  if(start){
   bool first=!session.Busy;
   if(first||turn!=""){session.Turn=turn;session.Started=entry.Utc;}
   session.Last=now;session.Busy=true;
   entry.Text=Label("开始",session.Project);
   return first&&match==null;
  }
  if(session.Busy&&session.Turn!=""&&turn!=""&&turn!=session.Turn)return false;
  if(!session.Busy&&(turn==""||session.Turn=="")&&(entry.Utc-session.Ended).TotalSeconds<2)return false;
  Remember(turn);
  if(session.Busy)Remember(session.Turn);
  session.Last=now;session.Ended=entry.Utc;session.Busy=false;session.Turn=turn;session.Matched=match!=null;
  ignoreUntil=now+1800;
  entry.Text=Label(entry.Kind!="cancel"?"结束":entry.Text=="任务失败"?"失败":"中止",session.Project);
  if(enabled&&entry.Kind!="cancel"&&DateTime.UtcNow-entry.Utc<=TimeSpan.FromSeconds(30))Schedule(entry.Utc);
  return true;
 }
 internal void Poll(IntPtr active,Action<Action> post,bool enabled,bool local){
  long now=watch.ElapsedMilliseconds;
  if(pending||now<next)return;
  next=now+350;
  foreach(var session in sessions.Values)if(now-session.Last>86400000)session.Busy=false;
  bool scan=now>=nextScan;
  // Only the single pending worker uses this dictionary. Reset drops
  // the reference without mutating a cache a worker might still read.
  if(scan){nextScan=now+1800;pageProjects=new Dictionary<Guid,string>();}
  var names=local?pageProjects:null;
  var targets=new HashSet<IntPtr>(tracked);
  if(!scan&&active==IntPtr.Zero&&targets.Count==0)return;
  int ticket=epoch;pending=true;
  Task.Run(()=>{
   var results=new Dictionary<IntPtr,Sample>();
   try{
    if(scan){targets.Clear();targets.UnionWith(Native.Hosts());}
    string ignored;
    if(active!=IntPtr.Zero&&!targets.Contains(active)&&Native.Match(active,out ignored))targets.Add(active);
    foreach(var h in targets){
     if(!Native.IsWindow(h)||!Native.Match(h,out ignored))continue;
     int pid=Native.Pid(h);
     try{results[h]=Read(h,pid,names);}catch(Exception){results[h]=new Sample(h,pid,"",-1);}
    }
   }finally{
    post(()=>{
     pending=false;
     if(epoch!=ticket)return;
     tracked.Clear();tracked.UnionWith(results.Keys);
     if(scan&&HostsChanged!=null)HostsChanged(results.Values.Select(x=>x.Process).Distinct().ToArray());
     ObserveWindows(results,watch.ElapsedMilliseconds,enabled,local);
    });
   }
  });
 }
 internal void ObserveWindows(Dictionary<IntPtr,Sample> results,long now,bool enabled,bool local){
  // A different page cannot confirm readiness for the page that was busy.
  // A disappearing window cancels its observation without reporting success.
  bool covered=Logging||now<ignoreUntil;
  foreach(var pair in windows.ToArray()){
   Sample sample;
   if(!results.TryGetValue(pair.Key.Item1,out sample)||sample.Process!=pair.Key.Item2||now-pair.Value.Last>86400000)
    windows.Remove(pair.Key);
   else if(covered&&!pair.Value.Reported&&pair.Value.State.Busy)pair.Value.Clear();
   else if(sample.Page!=pair.Key.Item3&&pair.Value.State.Busy){
    pair.Value.State.Observe(-1,now);pair.Value.Ready=DateTime.MinValue;
   }
  }
  foreach(var sample in results.Values){
   var key=Tuple.Create(sample.Handle,sample.Process,sample.Page);
   Window window;
   if(!windows.TryGetValue(key,out window)){
    if(sample.State!=1||covered)continue;
    windows[key]=window=new Window();
   }
   window.Last=now;
   // Give local lifecycle events time to arrive before reporting the button fallback.
   if(!window.Reported&&covered)continue;
   if(sample.State==1&&!window.State.Busy){
    window.Started=now;window.Began=DateTime.UtcNow;window.Ready=DateTime.MinValue;window.Project=sample.Project;
   }else if(window.State.Busy){
    if(sample.State!=0)window.Ready=DateTime.MinValue;
    else if(window.Ready==DateTime.MinValue)window.Ready=DateTime.UtcNow;
   }
   bool done=window.State.Observe(sample.State,now);
   if(sample.Project!=""&&window.Project!=sample.Project){
    window.Project=sample.Project;
    if(window.Reported&&ProjectFound!=null)ProjectFound(window.Number,window.Project);
   }
   if(!window.Reported&&(window.State.Busy||done)&&(!local||now-window.Started>=900)){
    window.Number=++serial;
    window.Reported=true;
    if(WindowEvent!=null)WindowEvent(new TaskEntry(window.Began,"start",Label("开始",window.Project)){WindowNumber=window.Number});
   }
   if(done&&window.Reported){
    // A named completion can arrive while a previously observed button
    // is still in the one-second ready check. Consume only a unique pair.
    if(local&&windows.Values.Count(w=>w.Reported)==1){
     var recent=sessions.Values.Where(s=>!s.Busy&&!s.Matched&&s.Project!=""&&
      (window.Project==""||window.Project==s.Project)&&s.Ended>=window.Began&&
      Math.Abs((window.Ready-s.Ended).TotalSeconds)<=2.5).Take(2).ToArray();
     if(recent.Length==1){
      recent[0].Matched=true;
      if(ProjectFound!=null)ProjectFound(window.Number,recent[0].Project);
      window.Clear();continue;
     }
    }
    window.Reported=false;
    if(WindowEvent!=null)WindowEvent(new TaskEntry(DateTime.UtcNow,"done",Label("结束",window.Project)){WindowNumber=window.Number});
    if(enabled)notify();
   }
  }
 }
 // Only inspect button labels and opaque runtime IDs, never the chat, title or input text.
 static Sample Read(IntPtr h,int pid,Dictionary<Guid,string> names){
  var root=AutomationElement.FromHandle(h);
  if(root==null)return new Sample(h,pid,"",-1);
  var filter=new OrCondition(
   new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
   new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),
   new PropertyCondition(SelectionItemPattern.IsSelectedProperty,true));
  var request=new CacheRequest();
  request.Add(AutomationElement.ControlTypeProperty);
  AutomationElementCollection controls;
  using(request.Activate())controls=root.FindAll(TreeScope.Descendants,filter);
  int state=-1;
  AutomationElement selected=null,edit=null;
  foreach(AutomationElement button in controls){
   var type=button.Cached.ControlType;
   if(type==ControlType.Edit){edit=button;continue;}
   if(type!=ControlType.Button){
    if(type==ControlType.TabItem||type==ControlType.TreeItem||type==ControlType.ListItem)selected=button;
    continue;
   }
   if(state==1)continue;
   var name=(button.Current.Name??"").Trim().ToLowerInvariant();
   if(name=="stop"||name=="停止"||name=="停止生成"||name=="停止响应"||name=="停止回答"||name=="停止工作"||
      name=="停止回复"||name=="停止运行"||name=="停止任务"||name=="stop generating"||name=="stop response"||
      name=="stop streaming"||name=="stop turn"||name=="stop task"||name=="stop working"||name=="停止生成回复")state=1;
   if(name=="send"||name=="发送"||name=="发送提示"||name=="发送消息"||name=="send prompt"||name=="send message"||
      name=="开始语音模式"||name=="使用语音模式"||name=="start voice mode"||name=="use voice mode"||name=="语音模式"||
      name=="voice mode"||name=="听写"||name=="dictate"||name=="开始听写"||name=="发送按钮")state=0;
  }
  var page=selected??edit;
  string project="";
  if(names!=null&&state==1&&selected!=null){
   // A selected page sometimes exposes its session ID. Never infer a
   // project from the foreground app, a conversation title or a file event.
   Guid id;
   try{
    if(Guid.TryParse(selected.Current.AutomationId,out id))project=ProjectIndex.PageName(ProjectIndex.FileName,id,names);
   }catch(ElementNotAvailableException){}
  }
  return new Sample(h,pid,page==null?"":String.Join(".",page.GetRuntimeId()),state,project);
 }
 public void Dispose(){Reset();}
}
}
