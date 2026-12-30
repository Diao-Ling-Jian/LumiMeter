using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace LumiMeter {
// Read only lifecycle fields from desktop logs. No conversation text is displayed.
internal static class DesktopEvents {
 internal static string Root{
  get{
   string local=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","Local");
   string packaged=Path.Combine(local,"Packages","OpenAI.Codex_2p2nqsd0c76g0","LocalCache","Local","Codex","Logs");
   return Directory.Exists(packaged)?packaged:Path.Combine(local,"Codex","Logs");
  }
 }
 static string Value(string line,string key){
  int start=line.IndexOf(" "+key+"=",StringComparison.Ordinal);
  if(start<0)return "";
  start+=key.Length+2;
  int end=line.IndexOf(' ',start);
  return (end<0?line.Substring(start):line.Substring(start,end-start)).Trim();
 }
 internal static TaskEntry Parse(string line,DateTime since){
  if(line.Length<30||line.Length>16384)return null;
  string kind=null;
  if(line.Contains("[AppServerConnection] response_routed ")&&Value(line,"method")=="turn/start"&&Value(line,"errorCode")=="null")kind="start";
  else if(line.Contains("[desktop-notifications] received turn-complete "))kind="done";
  else if(line.Contains("] chatgpt_conversation_refetch_completed ")){
   string state=Value(line,"statusAfter");
   if(state=="active-tpp-turn")kind="active";
   else if(state=="idle")kind="idle";
   else if(state=="error")kind="cancel";
  }
  if(kind==null)return null;
  DateTimeOffset ts;
  int space=line.IndexOf(' ');
  if(space<10||!DateTimeOffset.TryParse(line.Substring(0,space),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out ts)||
     ts.UtcDateTime<since||ts.UtcDateTime>DateTime.UtcNow.AddSeconds(3))return null;
  string conversation=Value(line,"conversationId");
  if(conversation=="null"||conversation=="undefined"||!Regex.IsMatch(conversation,@"^[a-zA-Z0-9_-]{1,128}$"))return null;
  string turn=Value(line,"turnId");
  if(!Regex.IsMatch(turn,@"^[a-zA-Z0-9_-]{1,128}$"))turn="";
  return new TaskEntry(ts.UtcDateTime,kind,kind=="start"||kind=="active"?"开始处理任务":kind=="cancel"?"任务中止":"任务已完成",turn){Session=conversation};
 }
}
}
