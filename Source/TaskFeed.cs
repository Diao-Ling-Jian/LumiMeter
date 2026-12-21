using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Threading.Tasks;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LumiMeter {
internal sealed class TaskEntry {
 internal DateTime Utc;
 internal string Kind,Text,Turn;
 internal TaskEntry(DateTime utc,string kind,string text,string turn=""){
  Utc=utc;Kind=kind;Text=text;Turn=turn;
 }
 // Only public progress and explicitly allowed activity metadata reach the panel.
 internal static List<TaskEntry> Parse(string line,DateTime since,bool show){
  var entries=new List<TaskEntry>();
  if(line.Length>2097152||line.IndexOf("\"event_msg\"",StringComparison.Ordinal)<0)return entries;
  if(!show&&line.IndexOf("\"task_started\"",StringComparison.Ordinal)<0&&
     line.IndexOf("\"task_complete\"",StringComparison.Ordinal)<0&&
     line.IndexOf("\"task_failed\"",StringComparison.Ordinal)<0&&
     line.IndexOf("\"turn_aborted\"",StringComparison.Ordinal)<0)return entries;
  try{
   Map row=Decode.Json(line),p=Decode.Obj(row,"payload");
   DateTimeOffset stamp;
   if(Decode.Str(row,"type")!="event_msg"||!DateTimeOffset.TryParse(Decode.Str(row,"timestamp"),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out stamp))return entries;
   DateTime time=stamp.UtcDateTime;
   if(time<since||time>DateTime.UtcNow.AddSeconds(3))return entries;
   string type=Decode.Str(p,"type"),id=Decode.Str(p,"turn_id"),root=Decode.Str(p,"root_turn_id");
   if(root!=""&&root!=id)return entries;
   if(type=="task_started"||type=="task_complete"||type=="turn_aborted"||type=="task_failed"){
    bool start=type=="task_started",done=type=="task_complete";
    entries.Add(new TaskEntry(time,start?"start":done?"done":"cancel",start?"开始处理任务":done?"任务已完成":type=="turn_aborted"?"任务已中止":"任务失败",id));
   }else if(show&&type=="item_completed"){
    var item=Decode.Obj(p,"item");
    string kind=Decode.Str(item,"type"),status=Decode.Str(item,"status");
    if(kind=="AgentMessage"&&Decode.Str(item,"phase")=="commentary"){
     var parts=Decode.V(item,"content") as IList;
     if(parts!=null)foreach(var part in parts){
      string text=Decode.Str(part as Map,"text").Replace('\n',' ').Replace('\r',' ').Trim();
      if(text!="")entries.Add(new TaskEntry(time,"note",text.Length>500?text.Substring(0,499)+"…":text));
     }
    }else if(kind=="FileChange"){
     Map changes=Decode.Obj(item,"changes");
     if(changes!=null)foreach(var change in changes){
      string action=Decode.Str(change.Value as Map,"type").ToLowerInvariant();
      string label=status!="completed"?"变更未完成":action=="add"?"新增":action=="delete"?"删除":"修改";
      entries.Add(new TaskEntry(time,"file",label+"  "+Path.GetFileName(change.Key)));
     }
    }else if(kind=="CommandExecution"){
     var code=Decode.V(item,"exit_code");
     entries.Add(new TaskEntry(time,"tool",code==null?"命令执行结束":"命令结束 · 退出码 "+(code is int?code.ToString():"—")));
    }else if(kind=="McpToolCall"||kind=="ImageView"||kind=="Extension"){
     entries.Add(new TaskEntry(time,"tool",kind=="ImageView"?"查看图片":kind=="Extension"?"扩展操作结束":status=="failed"?"工具调用失败":"工具调用结束"));
    }
   }
  }catch(ArgumentException){}catch(InvalidOperationException){}catch(FormatException){}
  return entries;
 }
}

// The watcher queues paths only. The worker reads new complete JSONL records off the UI thread.
internal sealed class TaskFeed:IDisposable {
 readonly ConcurrentDictionary<string,byte> dirty=new ConcurrentDictionary<string,byte>(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,long> offsets=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
 readonly DateTime since=DateTime.UtcNow;
 FileSystemWatcher watcher;
 bool busy;
 volatile bool closed;
 internal bool Connected{get{return watcher!=null;}}
 DateTime retry,nextCheck,nextDiscover;
 volatile bool reconnect;
 string directory;
 internal void Connect(string root){
  if(closed||watcher!=null||DateTime.UtcNow<retry)return;
  retry=DateTime.UtcNow.AddSeconds(4);
  try{
   if(!Directory.Exists(root))return;
   watcher=new FileSystemWatcher(root,"*.jsonl"){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.FileName|NotifyFilters.LastWrite|NotifyFilters.Size};
   watcher.Changed+=Changed;watcher.Created+=Changed;watcher.Renamed+=Changed;
   directory=root;
   watcher.Error+=(s,e)=>{reconnect=true;};
   watcher.EnableRaisingEvents=true;
  }catch(Exception){if(watcher!=null)watcher.Dispose();watcher=null;}
 }
 // Some applications buffer file notifications while keeping a session open.
 // Recheck only recent logs and files already touched during this run.
 void CheckFiles(){
  foreach(var pair in offsets.ToArray()){
   var f=new FileInfo(pair.Key);
   if(!f.Exists)offsets.Remove(pair.Key);
   else if(f.Length!=pair.Value)dirty[pair.Key]=0;
  }
  if(DateTime.UtcNow<nextDiscover)return;
  nextDiscover=DateTime.UtcNow.AddSeconds(5);
  foreach(var day in new[]{DateTime.Today,DateTime.UtcNow.Date}.Distinct()){
   var folder=new DirectoryInfo(Path.Combine(directory,day.ToString("yyyy/MM/dd",CultureInfo.InvariantCulture)));
   if(!folder.Exists)continue;
   foreach(var file in folder.EnumerateFiles("*.jsonl").Where(f=>f.LastWriteTimeUtc>=since).OrderByDescending(f=>f.LastWriteTimeUtc).Take(24))
    if(!offsets.ContainsKey(file.FullName))dirty[file.FullName]=0;
  }
 }
 void Changed(object sender,FileSystemEventArgs e){if(!closed)dirty[e.FullPath]=0;}
 internal List<TaskEntry> ReadNew(string path,bool show){
  var result=new List<TaskEntry>();
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   long pos,end=f.Length;
   if(!offsets.TryGetValue(path,out pos)||pos>end)pos=0;
   const int cap=2097152;
   bool cut=end-pos>cap;
   if(cut)pos=end-cap;
   if(pos==end)return result;
   f.Position=pos;
   var bytes=new byte[(int)(end-pos)];
   int n=0,got;
   while(n<bytes.Length&&(got=f.Read(bytes,n,bytes.Length-n))>0)n+=got;
   int start=0;
   for(int i=0;i<n;i++)if(bytes[i]==10){
    if(!cut)result.AddRange(TaskEntry.Parse(Encoding.UTF8.GetString(bytes,start,i-start),since,show));
    cut=false;start=i+1;
   }
   if(offsets.Count>=128&&!offsets.ContainsKey(path))offsets.Remove(offsets.Keys.First());
   offsets[path]=pos+start;
  }
  return result;
 }
 internal void Poll(bool show,Action<Action> post,Action<TaskEntry> receive){
  if(closed||busy||watcher==null)return;
  if(reconnect){
   reconnect=false;watcher.Dispose();watcher=null;retry=nextDiscover=DateTime.MinValue;return;
  }
  bool check=DateTime.UtcNow>=nextCheck;
  if(!check&&dirty.IsEmpty)return;
  if(check)nextCheck=DateTime.UtcNow.AddMilliseconds(600);
  busy=true;
  Task.Run(()=>{
   var batch=new List<TaskEntry>();
   try{
    if(check)try{CheckFiles();}catch(IOException){}catch(UnauthorizedAccessException){}
    foreach(var path in dirty.Keys.Take(16)){
     byte ignored;if(!dirty.TryRemove(path,out ignored))continue;
     try{batch.AddRange(ReadNew(path,show));}
     catch(IOException){if(File.Exists(path))dirty[path]=0;}
     catch(UnauthorizedAccessException){}
    }
   }finally{
    post(()=>{busy=false;if(!closed)foreach(var entry in batch.OrderBy(e=>e.Utc))receive(entry);});
   }
  });
 }
 public void Dispose(){closed=true;if(watcher!=null)watcher.Dispose();watcher=null;}
}
}
