using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Globalization;
using System.Collections.Generic;

namespace LumiMeter {
partial class Meter:Form {
 readonly Settings cfg;
 readonly CompletionWatch completion;
 readonly SoundClip taskAudio,pressAudio,impactAudio;
 readonly Timer tick=new Timer();
 readonly ContextMenuStrip menu=new ContextMenuStrip(),quick=new ContextMenuStrip();
 readonly NotifyIcon tray=new NotifyIcon();
 readonly AccountPipe pipe;
 internal Reading online,log,hand,baseline,focusBase;
 internal Activity activity;
 internal string failure="",activityFailure="";
 string cli,processCli;
 internal DateTime focusEnd=DateTime.MinValue;
 DateTime lastStep,lastVisible,nextRead,nextLog,nextUsage,bindTime,lastNotice,lastPaint,manualRefresh;
 bool modalOpen,stepping;
 bool modal{get{return modalOpen;}set{modalOpen=value;UpdateFlow();}}
 volatile bool finished;
 bool preview,checkingLogs,wasActive,loggedError;
 int generation,failures,boundPid;
 IntPtr host,bound,lastSeen;
 bool hostOk;
 Rectangle hostArea;
 internal float scale=1;
 Point? down;Point origin;
 bool moving,deskDrop;
 static readonly string[] defaults={"5小时","每周"};
 string Period(Reading r,int k){
  var limit=r==null?null:r.Slot[k];
  if(limit==null||limit.Minutes==0)return T(defaults[k]);
  int n=limit.Minutes;
  if(n==10080)return T("每周");
  if(n%1440==0)return n/1440+T("天");
  if(n%60==0)return n/60+T("小时");
  return n+T("分钟");
 }
 string Period(int k){return Period(Current,k);}
 // -1 means two visible rows. -2 is a known plan without any usable window.
 int Single{
  get{
   var current=Current;
   if(current==null)return -1;
   bool a=current.P(0)>=0,b=current.P(1)>=0;
   if(a!=b)return a?0:1;
   return !a&&current.Plan!=""?-2:-1;
  }
 }
 internal Reading Current {get{return hand??(cfg.Online?online:null)??(cfg.Local?log:null);}}
 internal double P(int k){return Current==null?-1:Current.P(k);}
 int Chosen {get{return Current==null?0:Current.Choose(cfg.Mode==1?cfg.NormalPeriod:cfg.Mode==0?cfg.Period:2);}}
 internal bool Fresh {get{return hand==null&&cfg.Online&&online!=null&&failure==""&&
  online.At<=DateTime.UtcNow&&(DateTime.UtcNow-online.At).TotalSeconds<=cfg.Interval+18;}}
 string Source {
  get{
   if(hand!=null)return T("手动填写");
   if(Fresh)return T("官方查询");
   if(Current!=null)return Current.Source==Origin.Local?T("本地快照"):T("上次查询");
   if(pipe.Waiting)return T("正在查询");
   return T("暂无数据");
  }
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var cp=base.CreateParams;cp.ExStyle|=0x08000080;return cp;}}
 internal Meter(Settings settings){
  cfg=settings;cfg.EnsureStyles();cfg.CheckEffects();
  taskAudio=new SoundClip("任务提示","completion.wav",cfg.TaskTone,()=>Tone.Resource("levelup.wav"));
  pressAudio=new SoundClip("龙娘按压","press.wav",cfg.PressTone,()=>Tone.Resource("Lumi.wav"));
  impactAudio=new SoundClip("龙娘冲击","impact.wav",cfg.ImpactTone,Tone.Impact);
  completion=new CompletionWatch(PlayTask);
  AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
  TopMost=true;DoubleBuffered=true;Text=BuildInfo.Title;tray.Text=BuildInfo.Title;Font=new Font("Microsoft YaHei UI",9f);
  pipe=new AccountPipe(Post,Success,a=>{activity=a;activityFailure="";nextUsage=DateTime.UtcNow.AddMinutes(10);InvalidateContent();},
   Error,s=>{activityFailure=s;nextUsage=DateTime.UtcNow.AddMinutes(3);InvalidateContent();});
  flow=new FramePump(this,cfg.AnimationFps);
  flow.Tick+=(s,e)=>{if(!finished&&Visible&&!modal){AnimateBuddy();Refresh();}};
  VisibleChanged+=(s,e)=>{ClearStar();if(!Visible){HideMagnet();DockBuddy();}UpdateFlow();};
  LocationChanged+=(s,e)=>ClearStar();
  completion.HostsChanged=HostsChanged;
  completion.WindowEvent=AddTrace;
  completion.ProjectFound=NameWindow;
  MouseWheel+=(s,e)=>{
   if(ZoomBackground(e.Location,e.Delta,(ModifierKeys&Keys.Alt)!=0)){
    var handled=e as HandledMouseEventArgs;
    if(handled!=null)handled.Handled=true;
   }else if(!cfg.BackgroundOnly&&cfg.Mode==3)ScrollTrace(Math.Sign(e.Delta));
  };
  tick.Interval=260;tick.Tick+=(s,e)=>Step();
  Desktop.Curve(menu,DesktopMenu.Radius(Font));
  Desktop.Curve(quick,DesktopMenu.Radius(Font));
  quick.Closed+=(s,e)=>{lastSeen=IntPtr.Zero;SetHover(-1);};
  tray.ContextMenuStrip=menu;
  menu.Opening+=(s,e)=>{
   if(finished||modal){e.Cancel=true;return;}
   ClearStar();BuildMenu();
   // A freshly created ContextMenuStrip defaults to cancelled if it was empty.
   e.Cancel=menu.Items.Count==0;
  };
  menu.Font=Font;
  menu.Opened+=(s,e)=>InvalidateContent();
  menu.Closed+=(s,e)=>{lastSeen=IntPtr.Zero;SetHover(-1);InvalidateContent();};
  MouseDown+=Press;MouseMove+=Drag;MouseUp+=Release;
  MouseCaptureChanged+=(s,e)=>{if(!Capture)traceDrag=0;if(!Capture&&buddyDown)DockBuddy();if(!Capture&&down.HasValue){down=null;moving=false;}};
  MouseLeave+=(s,e)=>{ClearStar();SetHover(-1);Cursor=Cursors.Default;};
  LayoutCard();
 }
 void Post(Action a){
  if(finished||!IsHandleCreated||Disposing||IsDisposed)return;
  try{BeginInvoke(new Action(()=>{if(!finished)a();}));}
  catch(InvalidOperationException){} // Handle released after checking.
  catch(System.ComponentModel.InvalidAsynchronousStateException){}
 }
 internal void Start(bool first,bool silent){
  var unused=Handle;
  tray.Icon=MakeIcon();tray.Visible=true;
  foreach(var sound in new[]{taskAudio,pressAudio,impactAudio}){
   if(!sound.Options.Imported)continue;
   try{sound.Select(Tone.Read(sound.PathName));}
   catch(Exception){sound.Select(null);Save();Notice(T(sound.Name),T("无法加载已导入的声音，已恢复默认。"));}
  }
  if(!first&&!silent&&StartupLink.Enabled&&!StartupLink.Set(true,StartupLink.PathName))Notice(T("登录待命"),T("请关闭后重新勾选登录待命以更新快捷方式。"));
  if(first&&!silent){
   bool ok=StartupLink.Set(true,StartupLink.PathName);
   cfg.Save();
   Notice(BuildInfo.Title+T(" 已就绪"),ok?T("已启用登录待命。退出后由 LumiStandby 等待 GPT 重启，可在托盘取消。"):T("未能启用登录待命，可在托盘菜单中重试。"));
  }else if(!silent)Notice(BuildInfo.Title+T(" 已运行"),T("打开 ChatGPT 自动显示。右键托盘图标可设置位置。"));
  cli=DesktopCli.Bundled();
  taskTimer.Tick+=(s,e)=>{if(!finished)PollTasks();};
  taskTimer.Start();PollTasks();tick.Start();Step();
 }
 internal void Stop(){
  if(finished)return;
  finished=true;HideMagnet();DockBuddy();taskTimer.Dispose();StopFeed();completion.Dispose();CloseCustomNotice();flow.Stop();flow.Dispose();tick.Stop();pipe.Dispose();tray.Visible=false;
  if(tray.Icon!=null)tray.Icon.Dispose();
  taskAudio.Dispose();pressAudio.Dispose();impactAudio.Dispose();
  tray.Dispose();tick.Dispose();quick.Dispose();menu.Dispose();
 }
 void Notice(string title,string body){
  if(!tray.Visible)return;
  try{tray.ShowBalloonTip(5000,title,body,ToolTipIcon.Info);}catch{}
 }
 void Save(){
  if(!Sample&&!cfg.Save()&&!loggedError){loggedError=true;Notice(T("未能保存设置"),T("检查本地应用数据目录的写入权限。"));}
 }
 void Apply(){
  Save();LayoutCard();lastSeen=IntPtr.Zero;InvalidateContent();
 }
 void SwitchPreview(){preview=!preview;lastSeen=IntPtr.Zero;wasActive=false;InvalidateContent();if(!Sample)Step();}
 void Press(object sender,MouseEventArgs e){
  ClearStar();
  if(e.Button!=MouseButtons.Left||modal)return;
  if(BeginTraceDrag(e.Location))return;
  if(OverBuddy(e.Location)){
   GrabBuddy(PointToScreen(e.Location),new Point(e.X-Pixels(9),e.Y-Pixels(5)));
   PressBuddy();return;
  }
  pressTab=ViewAt(e.Location);pressPoint=e.Location;
  origin=Location;down=System.Windows.Forms.Cursor.Position;moving=false;Capture=true;
 }
 Rectangle Work(Screen screen){return Native.Inset(screen.WorkingArea,Pixels(6));}
 void Drag(object sender,MouseEventArgs e){
  if(traceDrag!=0){MoveTraceDrag(e.Location);return;}
  if(buddyDown){DragBuddy(PointToScreen(e.Location));return;}
  if(!down.HasValue){
   SetHover(ViewAt(e.Location));
   TrackStar(e.Location,previewTime??clock.Elapsed.TotalSeconds);
   return;
  }
  if(Math.Abs(e.X-pressPoint.X)+Math.Abs(e.Y-pressPoint.Y)>=Pixels(5))pressTab=-1;
  if(cfg.Lock)return;
  var pt=System.Windows.Forms.Cursor.Position;var dx=pt.X-down.Value.X;var dy=pt.Y-down.Value.Y;
  if(!moving&&Math.Abs(dx)+Math.Abs(dy)<Pixels(5))return;
  moving=true;Cursor=Cursors.Default;
  var area=Work(Screen.FromPoint(pt));
  var raw=new Point(origin.X+dx,origin.Y+dy);
  var win=preview?Rectangle.Empty:hostArea;
  int snap=cfg.Snap&&(ModifierKeys&Keys.Alt)==0?Pixels(18):0;
  Location=Position.Move(raw,Size,area,win,snap,out deskDrop);
 }
 void Release(object sender,MouseEventArgs e){
  if(traceDrag!=0){
   if(e.Button==MouseButtons.Left){MoveTraceDrag(e.Location);traceDrag=0;Capture=false;}
   return;
  }
  if(buddyDown){if(e.Button==MouseButtons.Left)ThrowBuddy(PointToScreen(e.Location));return;}
  if(e.Button!=MouseButtons.Left&&down.HasValue)return;
  bool click=e.Button==MouseButtons.Left&&down.HasValue&&!moving&&pressTab>=0&&pressTab==ViewAt(e.Location)&&
   Math.Abs(e.X-pressPoint.X)+Math.Abs(e.Y-pressPoint.Y)<Pixels(5);
  int target=pressTab;pressTab=-1;
  bool dragged=moving;
  down=null;moving=false;Capture=false;
  if(dragged){
   var screen=Screen.FromRectangle(Bounds);bool desk=deskDrop||preview;
   (preview?cfg.Free:cfg.Follow).Remember(Location,Size,desk?Work(screen):hostArea,desk,screen.DeviceName);
   Save();return;
  }
  if(click){ChooseView(target);return;}
  if(e.Button==MouseButtons.Right){
   FillThemes(quick.Items);
   new DesktopMenu(!Pale).Style(quick,Font,false);
   quick.Show(System.Windows.Forms.Cursor.Position);
  }
 }
 void Step(){
  if(stepping||finished||IsDisposed)return;
  stepping=true;
  try{StepCore();}finally{stepping=false;}
 }
 void StepCore(){
  CheckTheme();
  var now=DateTime.UtcNow;
  // Rebase absolute deadlines after a clock correction, without trusting future data.
  if(lastStep!=DateTime.MinValue&&now<lastStep.AddSeconds(-1)){
   nextRead=nextLog=nextUsage=manualRefresh=lastNotice=DateTime.MinValue;
   lastVisible=now;baseline=focusBase=null;activity=null;
   if(focusEnd!=DateTime.MinValue)focusEnd=now+(focusEnd-lastStep);
   if(bindTime!=DateTime.MinValue)bindTime=now.AddSeconds(3);
  }
  lastStep=now;
  if(focusEnd!=DateTime.MinValue&&now>=focusEnd)FinishFocus();
  pipe.CheckTimeout();
  if(modal||down.HasValue||traceDrag!=0)return;
  // NotifyIcon temporarily owns the foreground. Showing a previously hidden
  // topmost form here dismisses the shell menu on the first right click.
  bool active=menu.Visible?Visible:Follow();
  tick.Interval=active||bindTime!=DateTime.MinValue?200:850;
  if(!active){
   if(Visible)Hide();
   if((now-lastVisible).TotalSeconds>45&&pipe.Running){pipe.Dispose();nextRead=DateTime.MinValue;}
   wasActive=false;return;
  }
  lastVisible=now;
  if(!Visible)Show();
  if(hand==null){
   if(cfg.Online&&!pipe.Waiting&&(now>=nextRead||(!wasActive&&failure==""&&online!=null&&(now-online.At).TotalSeconds>=10))){
    string exe=cfg.ChosenExe;
    if(String.IsNullOrEmpty(exe)){
     if(!File.Exists(cli)&&!File.Exists(processCli))cli=DesktopCli.Bundled();
     exe=File.Exists(processCli)?processCli:cli;
    }
    pipe.Request(exe);
   }
   if(cfg.Local&&(!cfg.Online||failure!="")&&online==null&&!checkingLogs&&now>=nextLog)ReadLocal();
   if(ActivityPage&&Fresh&&now>=nextUsage&&pipe.CanRequestActivity)pipe.RequestActivity();
  }
  wasActive=true;
  if((now-lastPaint).TotalSeconds>=1||now<lastPaint){lastPaint=now;Invalidate();}
 }
 bool Follow(){
  var h=Native.GetForegroundWindow();
  if(bindTime!=DateTime.MinValue&&DateTime.UtcNow>=bindTime){
   bindTime=DateTime.MinValue;
   if(h!=IntPtr.Zero&&Native.Pid(h)!=Native.Pid(Handle)){bound=h;boundPid=Native.Pid(h);lastSeen=IntPtr.Zero;Notice(T("已绑定"),T("切换到该窗口时显示LumiMeter。"));}
  }
  if(bound!=IntPtr.Zero&&(!Native.IsWindow(bound)||Native.Pid(bound)!=boundPid)){bound=IntPtr.Zero;lastSeen=IntPtr.Zero;}
  var anchor=preview?cfg.Free:cfg.Follow;
  Screen screen=Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==anchor.ScreenId)??Screen.PrimaryScreen;
  if(!preview){
   if(h==IntPtr.Zero){lastSeen=IntPtr.Zero;return false;}
   if((h==Handle||quick.Visible)&&host!=IntPtr.Zero&&Native.IsWindow(host))h=host;
   if(h!=lastSeen){
    lastSeen=h;string exe=null;
    hostOk=bound==IntPtr.Zero?Native.Match(h,out exe):bound==h;
    if(exe!=null)processCli=exe;
   }
   if(!hostOk||h==IntPtr.Zero)return false;
   host=h;
   var frame=Native.Frame(host);if(frame.Width<120||frame.Height<60)return false;
   if(!anchor.Desktop)screen=Screen.FromHandle(host);
   SetScale(Native.Dpi(host));
   hostArea=Native.Inset(Rectangle.Intersect(frame,Screen.FromHandle(host).WorkingArea),Pixels(8));
  }else{SetScale(Native.Dpi(Handle));}
  var area=preview||anchor.Desktop?Work(screen):hostArea;
  if(area.Width<Width||area.Height<Height)area=Work(screen);
  var point=anchor.Place(area,Size);if(Location!=point)Location=point;
  return true;
 }
 void ReadLocal(){
  int ticket=generation;checkingLogs=true;nextLog=DateTime.UtcNow.AddSeconds(45);
  Task.Run(()=>{Reading r=null;try{r=Logs.Latest();}catch{}
   Post(()=>{checkingLogs=false;if(ticket==generation&&cfg.Local){log=r;InvalidateContent();}});
  });
 }
 void Success(Reading r){
  DateTime now=DateTime.UtcNow;
  bool continuous=online!=null&&online.At<=now&&failure==""&&(now-online.At).TotalMinutes<3&&online.Plan==r.Plan;
  List<NoticeLine> alert=new List<NoticeLine>();
  if(continuous){
   for(int k=0;k<2;k++){
    if(r.P(k)<0||online.Slot[k]==null||online.Slot[k].Minutes!=r.Slot[k].Minutes)continue;
    if(online.Slot[k].SameWindow(r.Slot[k])){
     if(cfg.Alert>0&&online.P(k)>cfg.Alert&&r.P(k)<=cfg.Alert)alert.Add(new NoticeLine("alert.low",Period(r,k),Pct(r.P(k))));
    }else if(cfg.ResetNotice&&online.Slot[k].Reset.HasValue&&r.Slot[k].Reset.HasValue&&
             online.Slot[k].Reset.Value<=now.AddMinutes(1)&&r.Slot[k].Reset>online.Slot[k].Reset)alert.Add(new NoticeLine("alert.reset",Period(r,k)));
   }
  }else{baseline=null;focusBase=null;activity=null;nextUsage=DateTime.MinValue;}
  // Track each window independently. Do not mutate the Reading used for focus.
  if(baseline==null)baseline=new Reading{Source=Origin.Account,At=now,Plan=r.Plan};
  for(int k=0;k<2;k++){
   var before=baseline.Slot[k];var after=r.Slot[k];
   if(before==null||!before.SameWindow(after)||before.Left<after.Left)baseline.Slot[k]=after;
  }
  if(alert.Count>0&&(now-lastNotice).TotalSeconds>5){DisplayNotice("alert.title",alert.ToArray());lastNotice=now;}
  online=r;failure="";failures=0;nextRead=now.AddSeconds(cfg.Interval);
  InvalidateContent();
 }
 void Error(string why){
  failure=why;activity=null;baseline=focusBase=null;failures=Math.Min(failures+1,5);
  nextRead=DateTime.UtcNow.AddSeconds(Math.Max(why.Contains("受限")?120:cfg.Interval,15*(1<<failures)));
  InvalidateContent();
 }
 void RefreshNow(){
  if(DateTime.UtcNow<manualRefresh)return;
  manualRefresh=DateTime.UtcNow.AddSeconds(3);
  hand=null;nextRead=nextLog=nextUsage=DateTime.MinValue;activityFailure="";InvalidateContent();
 }
 void ClearData(){
  StopFeed();completion.Reset();ClearTrace();
  CloseCustomNotice();manualRefresh=DateTime.MinValue;
  generation++;pipe.Dispose();online=log=baseline=hand=focusBase=null;activity=null;
  activityFailure=failure="";failures=0;nextRead=nextLog=nextUsage=DateTime.MinValue;InvalidateContent();
 }
 internal void FocusTimer(int mins){
  if(mins<0||mins>MaxFocusMinutes)return;
  if(mins==0){focusEnd=DateTime.MinValue;focusBase=null;InvalidateContent();return;}
  focusEnd=DateTime.UtcNow.AddMinutes(mins);focusBase=Fresh?online:null;
  DisplayNotice("alert.begin",new NoticeLine("alert.count",mins.ToString()));InvalidateContent();
 }
 void FinishFocus(){
  focusEnd=DateTime.MinValue;int k=Single>=0?Single:0;var delta=Fresh?Reading.Change(focusBase,online,k):null;
  var detail=delta.HasValue?new NoticeLine("alert.change",Fmt(delta.Value)):new NoticeLine("alert.rest");
  DisplayNotice("alert.end",detail);focusBase=null;InvalidateContent();
 }
}
static class Program {
 [STAThread] public static void Main(string[] args){
  try{if(!Native.SetProcessDpiAwarenessContext(new IntPtr(-4)))Native.SetProcessDPIAware();}catch{Native.SetProcessDPIAware();}
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  bool silent=args.Contains("--standby")||args.Contains("--watch");
  bool firstOwner;
  using(var single=new System.Threading.Mutex(true,ExitWatch.MainMutex,out firstOwner)){
   if(!firstOwner){if(!silent){bool unused;string msg=" 已在托盘中运行。请右键托盘仪表盘图标打开菜单。";MessageBox.Show(BuildInfo.Title+(Settings.Read(out unused).English?EnglishUI.Translate(msg):msg),"LumiMeter");}return;}
   bool first;var conf=Settings.Read(out first);
   using(var meter=new Meter(conf)){try{meter.Start(first,silent);Application.Run();}finally{meter.Stop();}}
  }
 }
}
}
