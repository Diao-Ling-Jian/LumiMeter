using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace LumiMeter {
partial class Meter {
 readonly Timer taskTimer=new Timer{Interval=200};
 readonly HostStarts hosts=new HostStarts();
 TaskFeed feed,desktopFeed;
 WorkspaceFeed workspace;
 DateTime folderRetry;
 string automatic;
 string FolderPath{
  get{
   if(!String.IsNullOrWhiteSpace(cfg.WatchFolder))return cfg.WatchFolder;
   try{return automatic??(automatic=WorkspaceFeed.DefaultFolder());}
   catch(System.IO.IOException){return "";}
   catch(UnauthorizedAccessException){return "";}
   catch(System.Security.SecurityException){return "";}
  }
 }
 void StopFolder(){
  if(workspace!=null)workspace.Dispose();
  workspace=null;folderRetry=DateTime.MinValue;
 }
 void PollFolder(){
  if(!cfg.Local||!cfg.WatchFiles)return;
  if(workspace==null&&DateTime.UtcNow>=folderRetry){
   folderRetry=DateTime.UtcNow.AddSeconds(10);
   try{if(FolderPath!="")workspace=new WorkspaceFeed(FolderPath);}
   catch(Exception){automatic=null;}
   InvalidateContent();
  }
  if(workspace!=null)workspace.Drain(AddTrace);
 }
 readonly List<TaskEntry> trace=new List<TaskEntry>();
 int traceOffset;
 const int RowsVisible=4;
 void InspectTrace(){
  if(trace.Count==0)return;
  modal=true;
  try{
   using(var dialog=new Form{Text=T("任务与文件 · 本地记录"),StartPosition=FormStartPosition.CenterScreen,TopMost=true,
     ShowInTaskbar=false,BackColor=block,Padding=new Padding(Pixels(16)),ClientSize=new Size(Pixels(480),Pixels(340))})
   using(var box=new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=block,ForeColor=ink,
     ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Font=Font,AccessibleName=T("最近任务与文件")}){
    var text=new System.Text.StringBuilder();
    foreach(var entry in trace)text.AppendLine(entry.Utc.ToLocalTime().ToString("HH:mm:ss")+"   "+TraceLabel(entry.Text)).AppendLine();
    box.Text=text.ToString();dialog.Controls.Add(box);Desktop.TitleBar(dialog,!Pale);
    dialog.Shown+=(s,e)=>{box.SelectionStart=box.TextLength;box.ScrollToCaret();};
    dialog.KeyPreview=true;dialog.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)dialog.Close();};
    dialog.ShowDialog();
   }
  }finally{modal=false;}
 }
 void StopFeed(){
  StopFolder();
  if(feed!=null)feed.Dispose();feed=null;
  if(desktopFeed!=null)desktopFeed.Dispose();desktopFeed=null;
 }
 void NameWindow(int number,string project){
  foreach(var row in trace){
   if(row.WindowNumber!=number)continue;
   row.Text="窗口 "+project+row.Text.Substring(row.Text.LastIndexOf(' '));
  }
  InvalidateContent();
 }
 void AcceptEvent(TaskEntry entry){
  if(!cfg.Local)return;
  if(entry.Kind!="file"&&!completion.Event(entry,cfg.CompletionSound))return;
  // Do not retain raw session or turn identifiers in the display history.
  AddTrace(new TaskEntry(entry.Utc,entry.Kind=="idle"?"done":entry.Kind,entry.Text){WindowNumber=entry.WindowNumber});
 }
 void HostsChanged(int[] ids){
  if(!hosts.Update(ids))return;
  lastSeen=IntPtr.Zero;nextRead=DateTime.MinValue;wasActive=false;
  if(!Visible)tick.Interval=200;
 }
 void PollTasks(){
  PollFolder();
  if(cfg.Local){
   if(feed==null)feed=new TaskFeed();
   if(!feed.Connected)feed.Connect(Logs.SessionRoot);
   feed.Poll(true,Post,AcceptEvent);
   if(desktopFeed==null)desktopFeed=new TaskFeed(true);
   if(!desktopFeed.Connected)desktopFeed.Connect(DesktopEvents.Root);
   desktopFeed.Poll(false,Post,AcceptEvent);
  }
  completion.Poll(preview?IntPtr.Zero:host,Post,cfg.CompletionSound,cfg.Local);
 }
 internal void AddTrace(TaskEntry entry){
  if(entry.Kind=="file"&&trace.Exists(x=>x.Kind=="file"&&x.Text==entry.Text&&Math.Abs((entry.Utc-x.Utc).TotalMilliseconds)<700))return;
  trace.Add(entry);
  if(trace.Count>100)trace.RemoveAt(0);
  ScrollTrace(traceOffset==0?0:1);
 }
 void ScrollTrace(int delta){
  traceOffset=Math.Max(0,Math.Min(trace.Count-RowsVisible,traceOffset+delta));InvalidateContent();
 }
 static void Caption(Graphics g,string label,float x,float y,float width,Color color,float size=12,bool bold=false,int align=0){
  InkText(g,new Letter{Size=size,Bold=bold},label,new RectangleF(x,y,width,20),color,align);
 }
 void MonitorQuota(Graphics g,bool bars){
  int single=Single;
  bool both=single==-1&&Current!=null;
  int count=both?2:1;
  for(int i=0;i<count;i++){
   int k=single>=0?single:i;
   float x=30+170*i,w=both?156:326;
   double value=k==0&&Highlight=="monitor.missing"?-1:P(k);
   if(bars)Bar(g,x,83,w,7,value,!Fresh);
   else{
    string key=k==0?"monitor.0.":"monitor.1.";
    if(value<0)DrawField(g,"monitor.missing",x,59,w-61,20,ink,0);
    else DrawField(g,key+"name",x,59,w-61,20,ink,0,Period(k));
    DrawField(g,key+"left",x+w-60,59,60,20,ink,2,Pct(value));
   }
  }
 }
 void MonitorBars(Graphics g){MonitorQuota(g,true);}
 void MonitorPanel(Graphics g){
  Desktop.Card(g,17,54,352,46,CardRadius,Glass,Color.FromArgb(30,ink));
  MonitorQuota(g,false);
  Desktop.Card(g,17,107,352,134,CardRadius,Glass,Color.FromArgb(30,ink));
  DrawField(g,"monitor.title",30,113,128,20,ink,0);
  string source=Sample?T("示例"):!cfg.Local?T("窗口检测"):(feed!=null&&feed.Connected)||(desktopFeed!=null&&desktopFeed.Connected)?T("本地监听"):T("本地记录未连接");
  if(!Sample&&cfg.Local&&cfg.WatchFiles)source=workspace==null?T("请选择监控目录"):!workspace.Ready?T("正在索引目录"):workspace.Limited?T("目录 · 部分监听"):T("目录监听中");
  string status=traceOffset>0?T("回看 · ")+traceOffset:completion.HasWork?T("处理中"):source;
  DrawField(g,"monitor.status",208,113,147,20,accent,2,status);
  Line(g,30,137,355,137,Color.FromArgb(95,rail));
  if(trace.Count==0||Highlight=="monitor.wait"||Highlight=="monitor.folder"||Highlight=="monitor.local"){
   DrawField(g,"monitor.wait",40,162,306,20,hint,1);
   bool folder=Highlight=="monitor.folder"||cfg.Local&&Highlight!="monitor.local";
   DrawField(g,folder?"monitor.folder":"monitor.local",26,186,334,20,hint,1);
   return;
  }
  int end=trace.Count-traceOffset,first=Math.Max(0,end-RowsVisible);
  for(int i=first;i<end;i++){
   var entry=trace[i];float y=143+23*(i-first);
   Color marker=entry.Kind=="folder"?warn:entry.Kind=="file"?secondary:entry.Kind=="cancel"?warn:entry.Kind=="done"?Hex(0x29b78b):accent;
   DrawField(g,"monitor.time",30,y,55,20,hint,0,entry.Utc.ToLocalTime().ToString("HH:mm:ss"));
   Dot(g,92,y+10,2.7f,marker);
   string text=TraceLabel(entry.Text);
   if(text.Length>34)text=entry.WindowNumber==0?text.Substring(0,33)+"…":text.Substring(0,23)+"…"+text.Substring(text.Length-10);
   DrawField(g,entry.Kind=="done"?"monitor.done":"monitor.event",103,y,249,20,ink,0,text);
  }
  // All sample timestamps use one style. Make both rows clickable in the editor.
  if(regions!=null)regions["monitor.time"]=new RectangleF(30,143,55,23*(end-first)-3);
  if(trace.Count>RowsVisible){
   float size=Math.Max(9,90f*RowsVisible/trace.Count);
   Box(g,360,144+(90-size)*(first/(float)(trace.Count-RowsVisible)),2,size,1,Color.FromArgb(120,hint));
  }
 }
}
}
