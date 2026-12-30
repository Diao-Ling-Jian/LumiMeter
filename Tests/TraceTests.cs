using LumiMeter;
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

static partial class Smoke {
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("winsqlite3.dll")] static extern int sqlite3_open_v2(byte[] path,out IntPtr handle,int flags,IntPtr vfs);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("winsqlite3.dll")] static extern int sqlite3_exec(IntPtr db,byte[] sql,IntPtr callback,IntPtr data,IntPtr error);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport("winsqlite3.dll")] static extern int sqlite3_close(IntPtr db);
 static void TestProjectLookup(){
  var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".sqlite");
  try{
   IntPtr db;
   int code=sqlite3_open_v2(Encoding.UTF8.GetBytes(file+"\0"),out db,6,IntPtr.Zero);
   try{
    Check(code==0,"test index created");
    string sql=@"CREATE TABLE projects(id TEXT,name TEXT);
    CREATE TABLE project_roots(project_id TEXT,path TEXT);
    CREATE TABLE threads(id TEXT,cwd TEXT,project_id TEXT);
    INSERT INTO projects VALUES('a','显示名 A'),('b','显示名 B');
    INSERT INTO project_roots VALUES('a','D:\工作区'),('b','D:\工作区\deep');
    INSERT INTO threads VALUES('s1','\\?\D:\工作区\deep\sub',NULL),('s2','D:\工作区\deep','a'),('s3','D:\工作区外\other',NULL);";
    Check(sqlite3_exec(db,Encoding.UTF8.GetBytes(sql+"\0"),IntPtr.Zero,IntPtr.Zero,IntPtr.Zero)==0,"fixture project records");
   }finally{if(db!=IntPtr.Zero)sqlite3_close(db);}
   Check(ProjectIndex.Lookup(file,"s1")=="显示名 B"&&ProjectIndex.Lookup(file,"s2")=="显示名 A","nested and explicitly named projects");
   Check(ProjectIndex.Lookup(file,"s3")=="other"&&ProjectIndex.Lookup(file,"unknown")=="","root boundary and unknown ID");
  }finally{if(File.Exists(file))File.Delete(file);}
 }
 static void TraceFeatures(){
  TestProjectLookup();
  var cfg=new Settings{Mode=3,Theme=3,Lock=true,CompletionSound=false};
  using(var m=Meter.Example(cfg)){
   var rows=Get<List<TaskEntry>>(m,"trace");
   var watch=Get<CompletionWatch>(m,"completion");
   var h=(IntPtr)42;
   var samples=new Dictionary<IntPtr,CompletionWatch.Sample>();
   samples[h]=new CompletionWatch.Sample(h,11,"one",1);
   watch.ObserveWindows(samples,0,false,true);
   watch.ObserveWindows(samples,1000,false,true);
   Check(rows.Count==1&&rows[0].Text=="窗口 项目未知 开始","no synthetic number during fallback");
   Run(m,"AcceptEvent",new TaskEntry(DateTime.UtcNow,"done","","finish"){Session="s1",Project="LumiMeter"});
   samples[h]=new CompletionWatch.Sample(h,11,"one",0);
   watch.ObserveWindows(samples,1450,false,true);
   watch.ObserveWindows(samples,2500,false,true);
   Check(rows.Count==2&&rows[0].Text=="窗口 LumiMeter 开始"&&rows[1].Text=="窗口 LumiMeter 结束","named completion plus delayed button readiness");
   Run(m,"ClearTrace");
   foreach(string id in new[]{"monitor.time","monitor.event","monitor.done"}){
    var style=cfg.Get(id);
    Check(style.Size==12&&!style.Bold&&style.Family=="Microsoft YaHei UI","consistent default "+id);
   }
   DateTime t=DateTime.Today.AddHours(10).AddMinutes(38);
   for(int i=0;i<15;i++)m.AddTrace(new TaskEntry(t.AddSeconds(i),"folder","目录 · 修改  示例"+i+".txt"));
   m.AddTrace(new TaskEntry(t.AddSeconds(15),"start","窗口 LumiMeter 开始"));
   m.AddTrace(new TaskEntry(t.AddSeconds(16),"done","窗口 LumiMeter 结束"));
   m.AddTrace(new TaskEntry(t.AddSeconds(17),"folder","目录 · 访问  AGENTS.md"));
   m.AddTrace(new TaskEntry(t.AddSeconds(18),"folder","目录 · 访问  社会心理学第10版_16章课件_案例精讲版_复习资料.zip"));
   foreach(float scale in new[]{1f,1.25f,1.5f,2f}){
    m.scale=scale;m.LayoutCard();
    using(var b=Capture(m)){
     Check(Get<float>(m,"traceMaxX")>30&&!Get<RectangleF>(m,"traceRight").IsEmpty,"overflow at "+scale);
    }
    if(output==null)continue;
    m.StartPosition=FormStartPosition.Manual;m.Location=new Point(-5000,-5000);m.Opacity=0;m.Show();
    var location=m.Location;
    Action<int,float,float> send=(msg,x,y)=>Mouse(m,msg,(int)Math.Round(x*scale),(int)Math.Round(y*scale));
    if(scale==2)Save(m,"trace-left");
    using(var before=new Bitmap(370,242))
    using(var after=new Bitmap(370,242)){
     using(var g=Graphics.FromImage(before))Run(m,"PaintTrace",g);
     send(0x201,109,235);send(0x200,358,235);send(0x202,358,235);
     using(var g=Graphics.FromImage(after))Run(m,"PaintTrace",g);
     int changes=0;
     for(int y=142;y<230;y++)for(int x=30;x<352;x++){
      if(before.GetPixel(x,y)==after.GetPixel(x,y))continue;
      if(y<211||x<103)throw new Exception("fixed columns or short row shifted");
      changes++;
     }
     Check(changes>100,"only overflowing row scrolled");
    }
    Check(Get<float>(m,"traceX")==Get<float>(m,"traceMaxX")&&Get<float>(m,"traceX")>0&&!m.Capture,"drag to full suffix");
    if(scale==2)Save(m,"trace-right");
    send(0x201,360,227);send(0x200,360,120);send(0x202,360,120);
    Check(Get<int>(m,"traceOffset")==rows.Count-4&&m.Location==location,"drag history to oldest");
    using(var b=Capture(m))Check(Get<RectangleF>(m,"traceBottom").IsEmpty&&Get<float>(m,"traceX")==0,"short rows reset horizontal scroll");
    send(0x201,360,148);send(0x200,360,246);send(0x202,360,246);
    Check(Get<int>(m,"traceOffset")==0&&m.Location==location&&!m.Capture,"drag to newest");
    m.Hide();
   }
  }
 }
}
