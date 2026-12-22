using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LumiMeter {
internal static class FileActivity {
 static readonly Regex command=new Regex(
  @"(?:^|[;\r\n|&])\s*(?<verb>tesseract|Get-Content|Set-Content|Add-Content|Out-File|Move-Item|Rename-Item|Remove-Item|Copy-Item|New-Item|Import-Csv|Export-Csv|Get-FileHash|Get-Item|cat|mv|cp|rm|type|move|copy|ren)\s+"+
  @"(?:(?:-LiteralPath|-Path|-FilePath|-Force|-Raw|--)\s+)*(?<src>""[^""\r\n]+""|'[^'\r\n]+'|[^\s;|&]+)"+
  @"(?:\s+(?:(?:-Destination|-NewName)\s+)?(?<dst>""[^""\r\n]+""|'[^'\r\n]+'|[^\s;|&]+))?",
  RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(80));
 static string Name(string path){
  if(String.IsNullOrWhiteSpace(path))return "";
  path=path.Trim().Trim('"','\'');
  if(path.Length>2048||path.StartsWith("-")||path.Contains("$")||path.Contains("://")||path.IndexOfAny(Path.GetInvalidPathChars())>=0)return "";
  return Path.GetFileName(path.TrimEnd('\\','/'));
 }
 static void Emit(List<TaskEntry> list,DateTime time,string verb,string path,string dest="",bool failed=false){
  string name=Name(path),target=Name(dest);
  if(name=="")return;
  if(target!=""&&target==name)target=Name(Path.GetDirectoryName(dest.Trim('"','\'')))+"/"+target;
  string label=(failed?"未完成 · ":"")+verb+"  "+name+(target==""?"":" → "+target);
  if(!list.Any(e=>e.Text==label))list.Add(new TaskEntry(time,"file",label));
 }
 static void Shell(List<TaskEntry> list,DateTime time,string text,bool failed){
  if(text.Length>32768)return;
  try{
   foreach(Match m in command.Matches(text)){
    string verb="查看";
    switch(m.Groups["verb"].Value.ToLowerInvariant()){
     case "tesseract":verb="识别";break;
     case "move-item":case "move":case "mv":verb="移动";break;
     case "rename-item":case "ren":verb="重命名";break;
     case "copy-item":case "copy":case "cp":verb="复制";break;
     case "new-item":verb="新增";break;
     case "rm":case "remove-item":verb="删除";break;
     case "set-content":case "out-file":case "add-content":case "export-csv":verb="写入";break;
    }
    Emit(list,time,verb,m.Groups["src"].Value,verb=="移动"||verb=="重命名"||verb=="复制"?m.Groups["dst"].Value:"",failed);
   }
  }catch(RegexMatchTimeoutException){}
 }
 static IEnumerable<string> CommandArgs(IList args){
  var words=args.OfType<string>().ToArray();
  int index=Array.FindIndex(words,x=>new[]{"-command","-c","/c","-lc"}.Contains(x.ToLowerInvariant()));
  return words.Skip(index+1);
 }
 internal static void Append(List<TaskEntry> list,Map item,DateTime time){
  string kind=Decode.Str(item,"type"),status=Decode.Str(item,"status");
  bool failed=(status!=""&&status!="completed"&&status!="success"&&status!="succeeded")||Decode.Num(item,"exit_code")>0;
  if(kind=="FileChange"){
   var changes=Decode.Obj(item,"changes");
   if(changes!=null)foreach(var pair in changes){
    var info=pair.Value as Map;
    string dest=Decode.Str(info,"move_path"),op=Decode.Str(info,"type").ToLowerInvariant();
    Emit(list,time,dest!=""?"移动":op=="add"?"新增":op=="delete"?"删除":"修改",pair.Key,dest,failed);
   }
  }else if(kind=="OCR"||kind=="ImageRecognition")Emit(list,time,"识别",Decode.Str(item,"path"),"",failed);
  else if(kind=="ImageView"||kind=="FileRead")Emit(list,time,"查看",Decode.Str(item,"path"),"",failed);
  else if(kind=="CommandExecution"){
   var parsed=Decode.V(item,"parsed_cmd") as IList;
   if(parsed!=null)foreach(var raw in parsed){
    var part=raw as Map;
    string path=Decode.Str(part,"path");
    if(Decode.Str(part,"type")=="read")Emit(list,time,"查看",path==""?Decode.Str(part,"name"):path,"",failed);
    else Shell(list,time,Decode.Str(part,"cmd"),failed);
   }
   if(list.Count==0){
    var args=Decode.V(item,"command") as IList;
    Shell(list,time,args==null?Decode.Str(item,"command"):String.Join(" ",CommandArgs(args)),failed);
   }
  }else if(kind=="McpToolCall")AppendTool(list,item,time,failed);
 }
 internal static void AppendTool(List<TaskEntry> list,Map item,DateTime time,bool failed){
  string tool=Decode.Str(item,"tool");
  if(tool=="")tool=Decode.Str(item,"name");
  int sep=tool.LastIndexOf("__",StringComparison.Ordinal);
  if(sep>=0)tool=tool.Substring(sep+2);
  Map args=Decode.Obj(item,"arguments");
  string raw=Decode.Str(item,"arguments");
  if(args==null&&raw.Length>0&&raw.Length<65536&&raw.TrimStart().StartsWith("{"))args=Decode.Json(raw);
  if(args==null)return;
  string path=new[]{"path","file_path","image_path","file","input_path"}.Select(k=>Decode.Str(args,k)).FirstOrDefault(v=>v!="");
  switch(tool.ToLowerInvariant()){
   case "read_file":case "open_file":case "view_image":case "read_text_file":case "read_image":Emit(list,time,"查看",path,"",failed);break;
   case "ocr":case "ocr_image":case "recognize_text":case "recognize_image":case "extract_text":Emit(list,time,"识别",path,"",failed);break;
   case "edit_file":case "write_file":Emit(list,time,"写入",path,"",failed);break;
   case "move_file":Emit(list,time,"移动",Decode.Str(args,"source"),Decode.Str(args,"destination"),failed);break;
   case "exec_command":Shell(list,time,Decode.Str(args,"cmd"),failed);break;
  }
 }
}
}
