using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LumiMeter {
static class DesktopCli {
 const string Family="OpenAI.Codex_2p2nqsd0c76g0";
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int GetPackagesByPackageFamily(string family, ref uint count,IntPtr names,ref uint chars,IntPtr data);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int GetPackagePathByFullName(string packageName,ref uint length,StringBuilder path);
 public static string Bundled(){
  IntPtr names=IntPtr.Zero,buf=IntPtr.Zero;
  try{
   uint count=0,len=0;GetPackagesByPackageFamily(Family,ref count,IntPtr.Zero,ref len,IntPtr.Zero);
   if(count>0&&count<256&&len>0&&len<100000){
    names=Marshal.AllocHGlobal((int)count*IntPtr.Size);buf=Marshal.AllocHGlobal((int)len*2);
    if(GetPackagesByPackageFamily(Family,ref count,names,ref len,buf)==0){
     for(int i=0;i<count;i++){
      string full=Marshal.PtrToStringUni(Marshal.ReadIntPtr(names,IntPtr.Size*i));
      uint n=32768;var path=new StringBuilder((int)n);
      if(GetPackagePathByFullName(full,ref n,path)!=0)continue;
      var file=Path.Combine(path.ToString(),"app","resources","codex.exe");
      if(File.Exists(file))return file;
     }
    }
   }
  }catch{}finally{if(names!=IntPtr.Zero)Marshal.FreeHGlobal(names);if(buf!=IntPtr.Zero)Marshal.FreeHGlobal(buf);}
  return null;
 }
 // Outside a registered package only accept an automatic path under the protected WindowsApps directory.
 public static string FromProcessDir(string appDir){
  if(String.IsNullOrEmpty(appDir))return null;
  try{
   var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsApps","OpenAI.Codex_");
   var path=Path.GetFullPath(appDir).TrimEnd('\\');
   if(!path.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!path.EndsWith(@"__2p2nqsd0c76g0\app",StringComparison.OrdinalIgnoreCase))return null;
   var cli=Path.Combine(path,"resources","codex.exe");
   return File.Exists(cli)?cli:null;
  }catch{return null;}
 }
}
sealed class AccountPipe:IDisposable {
 readonly Action<Action> post;
 readonly Action<Reading> onReading;
 readonly Action<Activity> onActivity;
 readonly Action<string> onError;
 readonly Action<string> onActivityError;
 Process process;
 Task writes=Task.FromResult(true);
 int serial=1,query,usage;
 readonly Stopwatch elapsed=Stopwatch.StartNew();
 long queryDeadline,usageDeadline;
 internal bool CanRequestActivity{get{return process!=null&&query!=1&&usage==0;}}
 public bool Waiting {get{return query!=0;}}
 public bool LoadingActivity {get{return usage!=0;}}
 public bool Running {get{return process!=null;}}
 public AccountPipe(Action<Action> marshal,Action<Reading> data,Action<Activity> activity,Action<string> error,Action<string> other){
  post=marshal;onReading=data;onActivity=activity;onError=error;onActivityError=other;
 }
 public void Request(string exe){
  if(Waiting)return;
  if(process!=null){Query();return;}
  if(String.IsNullOrEmpty(exe)||!File.Exists(exe)){onError("未找到官方 codex.exe");return;}
  try{
   var p=new Process{StartInfo=new ProcessStartInfo(exe,"app-server"){
    CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,
    RedirectStandardError=true,StandardOutputEncoding=new UTF8Encoding(false),
    WorkingDirectory=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)}};
   p.OutputDataReceived+=(s,e)=>{string line=e.Data;post(()=>{if(process==p)Receive(line);});};
   p.ErrorDataReceived+=(s,e)=>{}; // No diagnostics, account details or conversation text are persisted.
   process=p;p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();
   query=1;queryDeadline=elapsed.ElapsedMilliseconds+18000;
   Send(@"{""method"":""initialize"",""id"":1,""params"":{""clientInfo"":{""name"":""lumi_meter"",""title"":""LumiMeter"",""version"":""" + BuildInfo.Version + @".0""}}}");
  }catch{Fail("官方组件启动失败");}
 }
 void Send(string text){
  // Serialize protocol writes outside the UI thread. The timer can still time out
  // a peer that has stopped reading. Never propagate failures across sessions.
  var target=process;
  var bytes=Encoding.ASCII.GetBytes(text+"\n");
  writes=writes.ContinueWith(previous=>{
   try{
    var stream=target.StandardInput.BaseStream;
    stream.Write(bytes,0,bytes.Length);stream.Flush();
   }catch{
    post(()=>{if(process==target)Fail("连接已中断");});
   }
  },TaskScheduler.Default);
 }
 void Query(){
  query=++serial;queryDeadline=elapsed.ElapsedMilliseconds+14000;
  Send("{\"method\":\"account/rateLimits/read\",\"id\":"+query+"}");
 }
 public void RequestActivity(){
  if(!CanRequestActivity)return;
  usage=++serial;usageDeadline=elapsed.ElapsedMilliseconds+15000;
  Send("{\"method\":\"account/usage/read\",\"id\":"+usage+"}");
 }
 public void CheckTimeout(){
  if(query!=0&&elapsed.ElapsedMilliseconds>=queryDeadline){Fail("查询超时");return;}
  if(usage!=0&&elapsed.ElapsedMilliseconds>=usageDeadline){usage=0;onActivityError("活动查询超时");}
 }
 void Receive(string line){
  if(line==null){Fail("官方组件已关闭");return;}
  Map msg;try{msg=Decode.Json(line);}catch{return;}
  var id=Decode.Num(msg,"id");
  var body=Decode.Obj(msg,"result");var error=Decode.Obj(msg,"error");string method=Decode.Str(msg,"method");
  if(method=="account/rateLimits/updated"){
   if(query==1)return;
   var incoming=Decode.Account(Decode.Obj(msg,"params"));
   if(incoming!=null)onReading(incoming);
   return;
  }
  if(id==null||id<=0)return;
  if(id==usage){
   usage=0;var act=Decode.Usage(body);
   if(act!=null)onActivity(act);else onActivityError(error==null?"官方暂无活动数据":"当前组件暂不支持足迹");
   return;
  }
  if(id!=query)return;
  if(error!=null||body==null){
   string m=Decode.Str(error,"message").ToLowerInvariant();
   Fail(m.Contains("auth")||m.Contains("sign in")||m.Contains("login")||m.Contains("401")?"请检查 Codex 登录":m.Contains("429")?"查询受限，稍后重试":"官方查询失败");return;
  }
  if(id==1){
   query=0;Send("{\"method\":\"initialized\"}");if(process!=null)Query();return;
  }
  query=0;var read=Decode.Account(body);
  if(read==null){Fail("未返回对应额度");return;}
  onReading(read);
 }
 void Fail(string reason){Dispose();onError(reason);}
 public void Dispose(){
  var p=process;process=null;query=0;usage=0;if(p==null)return;
  var pending=writes;writes=Task.FromResult(true);
  pending.ContinueWith(previous=>{try{p.StandardInput.Close();}catch{}},TaskScheduler.Default);
  Task.Run(()=>{try{if(!p.WaitForExit(2500))p.Kill();}catch{}finally{p.Dispose();}});
 }
}
}
