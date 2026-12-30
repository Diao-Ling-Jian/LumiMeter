using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Globalization;
using System.Threading.Tasks;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LumiMeter {
internal sealed class TaskEntry {
 internal DateTime Utc;
 internal string Kind,Text,Turn,Session="",Project="";
 internal int WindowNumber;
 internal TaskEntry(DateTime utc,string kind,string text,string turn=""){
  Utc=utc;Kind=kind;Text=text;Turn=turn==null||turn=="null"||turn=="undefined"?"":turn;
 }
 // Only lifecycle and file metadata reach the panel.
 internal static List<TaskEntry> Parse(string line,DateTime since,bool show){
  var entries=new List<TaskEntry>();
  if(line.Length>2097152)return entries;
  bool call=show&&line.Contains("\"response_item\"")&&line.Contains("\"function_call\"");
  if(!call&&!line.Contains("\"event_msg\""))return entries;
  if(!show&&line.IndexOf("\"task_started\"",StringComparison.Ordinal)<0&&
     line.IndexOf("\"task_complete\"",StringComparison.Ordinal)<0&&
     line.IndexOf("\"task_failed\"",StringComparison.Ordinal)<0&&
     line.IndexOf("\"turn_aborted\"",StringComparison.Ordinal)<0)return entries;
  try{
   Map row=Decode.Json(line),p=Decode.Obj(row,"payload");
   DateTimeOffset stamp;
   if(!DateTimeOffset.TryParse(Decode.Str(row,"timestamp"),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out stamp))return entries;
   DateTime time=stamp.UtcDateTime;
   if(time<since||time>DateTime.UtcNow.AddSeconds(3))return entries;
   string type=Decode.Str(p,"type"),id=Decode.Str(p,"turn_id"),root=Decode.Str(p,"root_turn_id");
   if(Decode.Str(row,"type")!="event_msg"){
    if(call&&Decode.Str(row,"type")=="response_item"&&type=="function_call")
     FileActivity.AppendTool(entries,p,time,false);
    return entries;
   }
   if(root!=""&&root!=id&&type!="item_completed")return entries;
   if(type=="task_started"||type=="task_complete"||type=="turn_aborted"||type=="task_failed"){
    bool start=type=="task_started",done=type=="task_complete";
    entries.Add(new TaskEntry(time,start?"start":done?"done":"cancel",start?"开始处理任务":done?"任务已完成":type=="turn_aborted"?"任务已中止":"任务失败",id));
   }else if(show&&type=="item_completed"){
    var item=Decode.Obj(p,"item");
    FileActivity.Append(entries,item,time);
   }else if(show&&(type=="exec_command_end"||type=="patch_apply_end"||type=="view_image_tool_call"||type=="ocr_result")){
    p["type"]=type=="exec_command_end"?"CommandExecution":type=="patch_apply_end"?"FileChange":type=="ocr_result"?"OCR":"ImageView";
    FileActivity.Append(entries,p,time);
   }
  }catch(ArgumentException){}catch(InvalidOperationException){}catch(FormatException){}
  return entries;
 }
}

// The watcher queues paths only. The worker reads new complete JSONL records off the UI thread.
internal sealed class TaskFeed:IDisposable {
 readonly ConcurrentDictionary<string,byte> dirty=new ConcurrentDictionary<string,byte>(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,long> offsets=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,string> projects=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 // The first JSON line may include very long instructions. Decode only
 // individual JSON strings from the bounded session metadata prefix.
 static string Metadata(string header,string field){
  if(!header.Contains("\"session_meta\""))return "";
  var match=Regex.Match(header,"\""+field+"\"\\s*:\\s*(\"(?:[^\"\\\\]|\\\\.)*\")");
  if(!match.Success)return "";
  try{return new JavaScriptSerializer().Deserialize<string>(match.Groups[1].Value)??"";}
  catch(ArgumentException){}catch(InvalidOperationException){}catch(FormatException){}
  return "";
 }
 internal static string ProjectName(string header){
  try{
   string path=Metadata(header,"cwd");
   string name=Path.GetFileName(path.TrimEnd('\\','/'));
   return ProjectIndex.SafeName(name);
  }catch(ArgumentException){}
  return "";
 }
 readonly DateTime since=DateTime.UtcNow;
 readonly bool desktop;
 readonly string filter;
 internal TaskFeed(bool desktopLog=false){desktop=desktopLog;filter=desktop?"codex-desktop*.log":"*.jsonl";}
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
   watcher=new FileSystemWatcher(root,filter){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.FileName|NotifyFilters.LastWrite|NotifyFilters.Size};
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
   if(!f.Exists){offsets.Remove(pair.Key);projects.Remove(pair.Key);}
   else if(f.Length!=pair.Value)dirty[pair.Key]=0;
  }
  if(DateTime.UtcNow<nextDiscover)return;
  nextDiscover=DateTime.UtcNow.AddSeconds(5);
  foreach(var day in new[]{DateTime.Today,DateTime.UtcNow.Date,DateTime.Today.AddDays(-1),DateTime.UtcNow.Date.AddDays(-1)}.Distinct()){
   var folder=new DirectoryInfo(Path.Combine(directory,day.ToString("yyyy/MM/dd",CultureInfo.InvariantCulture)));
   if(!folder.Exists)continue;
   foreach(var file in folder.EnumerateFiles(filter).Where(f=>f.LastWriteTimeUtc>=since).OrderByDescending(f=>f.LastWriteTimeUtc).Take(24))
    if(!offsets.ContainsKey(file.FullName))dirty[file.FullName]=0;
  }
 }
 void Changed(object sender,FileSystemEventArgs e){if(!closed)dirty[e.FullPath]=0;}
 internal List<TaskEntry> ReadNew(string path,bool show,bool includeMetadata=false){
  var result=new List<TaskEntry>();
  using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
   long pos,end=f.Length;
   string project="";bool discovered=false;
   if(!desktop&&end>0&&(!projects.TryGetValue(path,out project)||!offsets.TryGetValue(path,out pos)||pos>end)){
    byte[] prefix=new byte[(int)Math.Min(16384,end)];
    int count=f.Read(prefix,0,prefix.Length);
    string header=Encoding.UTF8.GetString(prefix,0,count).Split('\n')[0];
    int instructions=header.IndexOf("\"base_instructions\"",StringComparison.Ordinal);
    if(instructions>=0)header=header.Substring(0,instructions);
    // A CLI session in a folder named Desktop is still a CLI session.
    if(header.Contains("\"session_meta\"")&&header.Contains("\"originator\"")){
     string origin=Metadata(header,"originator");
     if(origin.IndexOf("desktop",StringComparison.OrdinalIgnoreCase)<0&&
        origin.IndexOf("chatgpt",StringComparison.OrdinalIgnoreCase)<0)return result;
    }
    project=ProjectName(header);discovered=project!="";
   }
   if(!offsets.TryGetValue(path,out pos)||pos>end)pos=0;
   const int cap=2097152;
   bool cut=end-pos>cap;
   if(cut)pos=end-cap;
   if(pos==end)return result;
   f.Position=pos;
   var bytes=new byte[(int)(end-pos)];
   int n=0,got;
   while(n<bytes.Length&&(got=f.Read(bytes,n,bytes.Length-n))>0)n+=got;
   string session=Path.GetFileNameWithoutExtension(path);
   Guid guid;
   if(session.Length>=36&&Guid.TryParse(session.Substring(session.Length-36),out guid))session=guid.ToString();
   int start=0;
   for(int i=0;i<n;i++)if(bytes[i]==10){
    if(start==0&&includeMetadata&&discovered)
     result.Add(new TaskEntry(DateTime.MinValue,"project",""){Project=project,Session=session});
    if(!cut){
     string line=Encoding.UTF8.GetString(bytes,start,i-start);
     if(desktop){
      var entry=DesktopEvents.Parse(line,since);
      if(entry!=null)result.Add(entry);
     }else{
      foreach(var entry in TaskEntry.Parse(line,since,show)){
       entry.Session=session;entry.Project=project;
       result.Add(entry);
      }
     }
    }
    cut=false;start=i+1;
   }
   if(offsets.Count>=128&&!offsets.ContainsKey(path)){
    var oldest=offsets.Keys.First();offsets.Remove(oldest);projects.Remove(oldest);
   }
   if(!desktop&&start>0)projects[path]=project;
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
     try{batch.AddRange(ReadNew(path,show,true));}
     catch(IOException){if(File.Exists(path))dirty[path]=0;}
     catch(UnauthorizedAccessException){}
    }
    if(batch.Count>0&&String.Equals(directory,desktop?DesktopEvents.Root:Logs.SessionRoot,StringComparison.OrdinalIgnoreCase))
     ProjectIndex.Resolve(batch,ProjectIndex.FileName);
   }finally{
    post(()=>{busy=false;if(!closed)foreach(var entry in batch.OrderBy(e=>e.Utc))receive(entry);});
   }
  });
 }
 public void Dispose(){closed=true;if(watcher!=null)watcher.Dispose();watcher=null;}
}
}
