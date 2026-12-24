using System;
using System.IO;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;

namespace LumiMeter {
// Windows directory notifications do not identify the originating process.
// Keep them visibly separate from events reported by the desktop client.
internal sealed class WorkspaceFeed:IDisposable {
 const int Capacity=8192;
 readonly string root;
 readonly ConcurrentDictionary<string,long> stamps=new ConcurrentDictionary<string,long>(StringComparer.OrdinalIgnoreCase);
 readonly ConcurrentQueue<TaskEntry> queue=new ConcurrentQueue<TaskEntry>();
 readonly Dictionary<string,DateTime> last=new Dictionary<string,DateTime>(StringComparer.OrdinalIgnoreCase);
 readonly object gate=new object();
 FileSystemWatcher changes;
 Timer timer;
 int checking,index;
 string[] paths=new string[0];
 volatile bool closed;
 internal volatile bool Ready,Limited;
 internal string Root{get{return root;}}
 internal static string DefaultFolder(){
  for(var d=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);d!=null;d=d.Parent)
   if(d.Name.Equals("ChatGPT工作区",StringComparison.OrdinalIgnoreCase))return d.FullName;
  foreach(var drive in DriveInfo.GetDrives()){
   if(drive.DriveType!=DriveType.Fixed)continue;
   var folder=Path.Combine(drive.RootDirectory.FullName,"ChatGPT工作区");
   if(Directory.Exists(folder))return folder;
  }
  return "";
 }
 internal WorkspaceFeed(string folder){
  root=Path.GetFullPath(folder).TrimEnd('\\');
  if(root.Length<3||!Directory.Exists(root))throw new DirectoryNotFoundException();
  changes=new FileSystemWatcher(root){
   IncludeSubdirectories=true,InternalBufferSize=32768,
   NotifyFilter=NotifyFilters.FileName|NotifyFilters.LastWrite|NotifyFilters.Size
  };
  changes.Created+=(s,e)=>Record("新增",e.FullPath);
  changes.Deleted+=(s,e)=>Record("删除",e.FullPath);
  changes.Changed+=(s,e)=>Record("修改",e.FullPath);
  changes.Renamed+=(s,e)=>Record("移动",e.FullPath,e.OldFullPath);
  changes.Error+=(s,e)=>{Limited=true;};
  try{changes.EnableRaisingEvents=true;}
  catch{changes.Dispose();throw;}
  timer=new Timer(Scan,null,0,300);
 }
 static bool Skip(string name){
  return name.StartsWith(".",StringComparison.Ordinal)||name.StartsWith("~$")||
   name.Equals("node_modules",StringComparison.OrdinalIgnoreCase)||name.Equals("__pycache__",StringComparison.OrdinalIgnoreCase)||
   name.Equals("auth.json",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".tmp",StringComparison.OrdinalIgnoreCase);
 }
 bool Ignored(string file){
  return !file.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase)||file.Substring(root.Length+1).Split('\\').Any(Skip);
 }
 void Remember(string file){
  if(stamps.Count>=Capacity){Limited=true;return;}
  try{stamps.TryAdd(file,File.GetLastAccessTimeUtc(file).Ticks);}
  catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void Record(string verb,string file,string old=null){
  if(closed)return;
  try{
   long unused;
   if(old!=null)stamps.TryRemove(old,out unused);
   if(Ignored(file))return;
   if(verb=="删除")stamps.TryRemove(file,out unused);
   else if(verb!="访问"){
    if(Directory.Exists(file))return;
    Remember(file);
   }
   string name=Path.GetFileName(file);
   if(old!=null){
    if(Ignored(old))verb="新增";
    else{
     string prior=Path.GetFileName(old);
     if(prior==name)name=Path.GetFileName(Path.GetDirectoryName(file))+"/"+name;
     name=prior+" → "+name;
    }
   }
   lock(gate){
    var now=DateTime.UtcNow;
    DateTime prior;
    if(last.TryGetValue(file,out prior)&&(now-prior).TotalMilliseconds<350&&(verb=="修改"||verb=="访问"))return;
    if(last.Count>2048)last.Clear();
    last[file]=now;
    queue.Enqueue(new TaskEntry(now,"folder","目录 · "+verb+"  "+name));
    TaskEntry ignored;
    while(queue.Count>150)queue.TryDequeue(out ignored);
   }
  }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
  catch(NotSupportedException){Limited=true;}
  catch(System.Security.SecurityException){Limited=true;}
 }
 void Index(){
  var todo=new Queue<string>();todo.Enqueue(root);
  int dirs=0;
  while(!closed&&todo.Count>0&&stamps.Count<Capacity&&dirs++<2048){
   var dir=todo.Dequeue();
   try{
    foreach(var item in new DirectoryInfo(dir).EnumerateFileSystemInfos()){
     if(closed||stamps.Count>=Capacity)break;
     if(Skip(item.Name)||(item.Attributes&FileAttributes.ReparsePoint)!=0)continue;
     if((item.Attributes&FileAttributes.Directory)!=0)todo.Enqueue(item.FullName);
     else Remember(item.FullName);
    }
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  if(todo.Count>0||stamps.Count>=Capacity)Limited=true;
 }
 void Scan(object unused){
  if(closed||Interlocked.Exchange(ref checking,1)!=0)return;
  try{
   if(!Ready){Index();Ready=true;}
   if(index>=paths.Length){paths=stamps.Keys.ToArray();index=0;}
   int end=Math.Min(paths.Length,index+640);
   for(;!closed&&index<end;index++){
    string file=paths[index];long before;
    if(!stamps.TryGetValue(file,out before))continue;
    try{
     long access=File.GetLastAccessTimeUtc(file).Ticks;
     if(access>before&&stamps.TryUpdate(file,access,before)&&before>0)Record("访问",file);
    }catch(IOException){}catch(UnauthorizedAccessException){}
   }
  }catch(Exception){Limited=true;}
  finally{Interlocked.Exchange(ref checking,0);}
 }
 internal void Drain(Action<TaskEntry> emit){
  TaskEntry item;
  for(int i=0;i<100&&queue.TryDequeue(out item);i++)emit(item);
 }
 public void Dispose(){closed=true;timer.Dispose();changes.Dispose();}
}
}
