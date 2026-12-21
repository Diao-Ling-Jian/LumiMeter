using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string, object>;

namespace LumiMeter {
enum Origin { Account, Local, Hand }
sealed class Limit {
 public int Minutes;
 public double Left;
 public DateTime? Reset;
 public bool Valid {get{return Left>=0 && Left<=100 && (!Reset.HasValue || Reset.Value>DateTime.UtcNow);}}
 public bool SameWindow(Limit other){
  return other!=null&&Minutes==other.Minutes&&Reset.HasValue&&other.Reset.HasValue&&Math.Abs((Reset.Value-other.Reset.Value).TotalSeconds)<90;
 }
}
sealed class Reading {
 public DateTime At;
 public Origin Source;
 public Limit[] Slot=new Limit[2];
 public string Plan="";
 public double P(int k){var w=Slot[k];return w!=null&&w.Valid?w.Left:-1;}
 public int Choose(int pref){
  if(P(0)<0&&P(1)>=0)return 1;
  if(P(1)<0&&P(0)>=0)return 0;
  if(pref<2)return pref;
  return P(0)<0&&P(1)>=0 || P(1)>=0&&P(1)<P(0)?1:0;
 }
 public static double? Change(Reading start,Reading now,int k){
  if(start==null||now==null||start.Source!=Origin.Account||now.Source!=Origin.Account||
     start.P(k)<0||now.P(k)<0||!start.Slot[k].SameWindow(now.Slot[k])||start.P(k)<now.P(k))return null;
  return Math.Round(start.P(k)-now.P(k),2);
 }
}
sealed class Activity {
 public double? Streak,Longest,Peak,Total;
 public SortedDictionary<DateTime,double> Days=new SortedDictionary<DateTime,double>();
 public DateTime At=DateTime.UtcNow;
}
static class Decode {
 public static Map Json(string line){return new JavaScriptSerializer{MaxJsonLength=2097152}.Deserialize<Map>(line);}
 public static object V(Map m,string key){object v;return m!=null&&m.TryGetValue(key,out v)?v:null;}
 public static Map Obj(Map m,string key){return V(m,key) as Map;}
 public static string Str(Map m,string key){return V(m,key) as string??"";}
 public static double? Num(Map m,string key){
  object v=V(m,key);if(!(v is int||v is long||v is decimal||v is double))return null;
  double d=Convert.ToDouble(v,CultureInfo.InvariantCulture);
  return double.IsInfinity(d)||double.IsNaN(d)||d<0?(double?)null:d;
 }
 public static Reading Account(Map result){
  Map all=Obj(result,"rateLimitsByLimitId"),single=Obj(result,"rateLimits");
  Map bucket=Obj(all,"codex");
  if(bucket==null && (all==null||all.Count==0||Str(single,"limitId")=="codex"))bucket=single;
  var reading=Bucket(bucket,Origin.Account,DateTime.UtcNow);
  if(reading!=null&&reading.Plan!="")return reading;
  string id=Str(single,"limitId");
  string fallback=id==""||id=="codex"?Str(single,"planType"):"";
  if(fallback=="")fallback=Str(result,"planType");
  if(fallback=="")return reading;
  var planOnly=Bucket(new Map{{"planType",fallback}},Origin.Account,DateTime.UtcNow);
  if(reading==null)return planOnly;
  if(planOnly!=null)reading.Plan=planOnly.Plan;
  return reading;
 }
 static Reading Bucket(Map b, Origin src,DateTime at){
  bool log=src==Origin.Local;
  string id=Str(b,log?"limit_id":"limitId");
  if(b==null||id!="codex"&&(log||id.Length!=0))return null;
  var r=new Reading{At=at,Source=src};
  string plan=Str(b,log?"plan_type":"planType").ToLowerInvariant();
  if(new[]{"plus","pro","free","business","go","enterprise","edu","team"}.Contains(plan))r.Plan=plan.ToUpperInvariant();
  var windows=new List<Limit>();
  foreach(string key in new[]{"primary","secondary"}){
   var w=Obj(b,key);double? mins=Num(w,log?"window_minutes":"windowDurationMins");
   double? used=Num(w,log?"used_percent":"usedPercent"),reset=Num(w,log?"resets_at":"resetsAt");
   if(!mins.HasValue||mins<1||mins>int.MaxValue||mins.Value%1!=0||!used.HasValue||used>100)continue;
   if(reset>253402300799d)continue;
   int duration=(int)mins.Value;
   if(windows.Any(item=>item.Minutes==duration))continue;
   var limit=new Limit{Minutes=duration,Left=Math.Round(100-used.Value,2),
    Reset=reset.HasValue?DateTimeOffset.FromUnixTimeSeconds((long)reset).UtcDateTime:(DateTime?)null};
   if(limit.Valid)windows.Add(limit);
  }
  // Preserve the weekly slot for weekly-only accounts.
  int slot=windows.Count==1&&windows[0].Minutes==10080?1:0;
  foreach(var window in windows.OrderBy(item=>item.Minutes))r.Slot[slot++]=window;
  return windows.Count==0&&r.Plan==""?null:r;
 }
 public static Activity Usage(Map result){
  var s=Obj(result,"summary");var a=new Activity{Streak=Num(s,"currentStreakDays"),Longest=Num(s,"longestStreakDays"),
   Peak=Num(s,"peakDailyTokens"),Total=Num(s,"lifetimeTokens")};
  var days=V(result,"dailyUsageBuckets") as System.Collections.IList;
  if(days!=null)foreach(var raw in days){
   var day=raw as Map;DateTime dt;double? n=Num(day,"tokens");
   if(n.HasValue&&DateTime.TryParseExact(Str(day,"startDate"),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out dt))
    a.Days[dt]=n.Value;
  }
  return a.Days.Count==0&&a.Streak==null&&a.Total==null&&a.Peak==null&&a.Longest==null?null:a;
 }
 public static Reading Log(string line){
  if(line.Length>65536||!line.StartsWith("{\"timestamp\"",StringComparison.Ordinal)||
     line.IndexOf("\"type\":\"token_count\"",0,Math.Min(200,line.Length),StringComparison.Ordinal)<0)return null;
  try{
   var row=Json(line);var payload=Obj(row,"payload");DateTimeOffset t;
   if(Str(row,"type")!="event_msg"||Str(payload,"type")!="token_count"||
      !DateTimeOffset.TryParse(Str(row,"timestamp"),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out t)||
      t.UtcDateTime>DateTime.UtcNow.AddMinutes(2))return null;
   return Bucket(Obj(payload,"rate_limits"),Origin.Local,t.UtcDateTime);
  }catch{return null;}
 }
}
static class Logs {
 // Bound disk work to recent file tails. No log text is retained.
 internal static Reading FromTail(byte[] bytes,int length){
  Reading best=null;
  using(var sr=new StreamReader(new MemoryStream(bytes,0,length,false))){
   string line;while((line=sr.ReadLine())!=null){
    var x=Decode.Log(line);
    if(x!=null&&(best==null||best.At<x.At))best=x;
   }
  }
  return best;
 }
 internal static string SessionRoot{get{
  var home=Environment.GetEnvironmentVariable("CODEX_HOME");
  if(String.IsNullOrEmpty(home))home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
  return Path.Combine(home,"sessions");
 }}
 public static Reading Latest(){
  Reading best=null;
  for(int i=0;i<=8;i++){
   var day=new DirectoryInfo(Path.Combine(SessionRoot,DateTime.Today.AddDays(-i).ToString("yyyy/MM/dd",CultureInfo.InvariantCulture)));
   if(!day.Exists)continue;
   foreach(var f in day.GetFiles("*.jsonl").OrderByDescending(x=>x.LastWriteTimeUtc).Take(8)){
    if(best!=null&&f.LastWriteTimeUtc<best.At.AddMinutes(-2))continue;
    try{using(var file=new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
     long end=file.Length;
     int length=(int)Math.Min(1048576L,end);
     file.Position=end-length;
     var tail=new byte[length];int offset=0;
     while(offset<length){
      int got=file.Read(tail,offset,length-offset);if(got==0)break;
      offset+=got;
     }
     var found=FromTail(tail,offset);
     if(found!=null&&(best==null||best.At<found.At))best=found;
    }}catch(IOException){}catch(UnauthorizedAccessException){}
   }
  }
  if(best!=null)for(int k=0;k<2;k++)
   if(best.Slot[k]!=null&&!best.Slot[k].Reset.HasValue&&(DateTime.UtcNow-best.At).TotalMinutes>=best.Slot[k].Minutes)best.Slot[k]=null;
  return best!=null&&(best.Slot.Any(x=>x!=null&&x.Valid)||best.Plan!=""&&(DateTime.UtcNow-best.At).TotalMinutes<5)?best:null;
 }
}
}
