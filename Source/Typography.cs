using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Text.RegularExpressions;

namespace LumiMeter {
public sealed class Letter {
 public string Pattern="",Family="Microsoft YaHei UI";
 public float Size=13;
 public bool Bold,Under,Strike;
 public Letter Copy(){return (Letter)MemberwiseClone();}
 public FontStyle Style{get{return (Bold?FontStyle.Bold:FontStyle.Regular)|(Under?FontStyle.Underline:0)|(Strike?FontStyle.Strikeout:0);}}
 public Font FontAt(float size){
  try{return new Font(Family,size,Style,GraphicsUnit.Pixel);}
  catch{return new Font("Microsoft YaHei UI",size,Style,GraphicsUnit.Pixel);}
 }
}
public partial class Settings {
 public bool English;
 public Dictionary<string,Letter> EnglishTexts=new Dictionary<string,Letter>();
 internal Dictionary<string,Letter> ActiveTexts{get{return English?EnglishTexts:Texts;}}
 public int AnimationFps=165;
 public int NormalPeriod=2,NormalView=0;
 public Dictionary<string,Letter> Texts=new Dictionary<string,Letter>();
 public void EnsureStyles(){
  if(!FramePump.Rates.Contains(AnimationFps))AnimationFps=165;
  if(Free==null||!Free.Ok())Free=new Position();
  if(Follow==null||!Follow.Ok())Follow=new Position();
  if(WatchFolder==null)WatchFolder="";
  if(ChosenExe==null)ChosenExe="";
  if(NormalView<0||NormalView>2)NormalView=0;
  if(NormalPeriod<0||NormalPeriod>2)NormalPeriod=2;
  if(Texts==null)Texts=new Dictionary<string,Letter>();
  if(EnglishTexts==null)EnglishTexts=new Dictionary<string,Letter>();
  ValidateStyles(Texts);
  ValidateStyles(EnglishTexts);
  UpgradePhrases(Texts,false);
  UpgradePhrases(EnglishTexts,true);
 }
 static void UpgradePhrases(Dictionary<string,Letter> styles,bool english){
  Letter saved;
  if(!styles.TryGetValue("phrases",out saved))return;
  var lines=Meter.SplitLines(saved.Pattern);
  var field=Words.Index["phrases"];
  var defaults=Meter.SplitLines((english?field.EnglishDefault:field.Default).Pattern);
  // Only migrate the previous default set. Preserve user-authored lists and font choices.
  // Avoid creating thousands of WinForms controls from a malformed settings file.
  if(lines.Length>256||lines.Any(line=>line.Length>4096)){styles.Remove("phrases");return;}
  if(lines.Length!=5)return;
  if(!english&&Regex.IsMatch(lines[4],@"^我很可爱，请给我tokenn+$"))lines[4]=defaults[4];
  if(lines[1]!=(english?"Long is a dragon!":"龙哥就是龙！"))return;
  lines[1]=defaults[1];
  if(lines.SequenceEqual(defaults.Take(5)))saved.Pattern=String.Join("｜",defaults);
 }
 static void ValidateStyles(Dictionary<string,Letter> styles){
  foreach(var key in styles.Keys.ToArray()){
   var t=styles[key];
   Field field;
   if(t!=null&&t.Pattern!=null&&t.Pattern.Length<=480&&Words.Index.TryGetValue(key,out field)){
    var compact=Regex.Replace(t.Pattern,@"(?<=[一-龥]) (?=[0-9{])|(?<=[0-9}%]) (?=[一-龥])","").Replace("剩余 (%)","剩余(%)");
    if(compact==field.Default.Pattern)t.Pattern=compact;
   }
   if(!Words.Index.ContainsKey(key)||t==null||t.Pattern==null||t.Family==null||t.Pattern.Length>(key=="phrases"?131072:480)||
      t.Family.Length>180||!(t.Size>=6&&t.Size<=96))styles.Remove(key);
  }
 }
 public Letter Get(string id){Letter value;return ActiveTexts.TryGetValue(id,out value)?value:English?Words.Index[id].EnglishDefault:Words.Index[id].Default;}
}
sealed class Field {
 public string Id,Category,Section,Period,Title;
 public string[] Keys,EnglishKeys;
 public Letter Default,EnglishDefault;
 public string Label(bool english,bool compact=false){
  string prefix=compact?Period:(Section+" "+Period).Trim();
  string name=Title;
  if(english){
   prefix=String.Join(" ",prefix.Split(' ').Select(EnglishUI.Translate));
   name=Regex.Replace(EnglishUI.Translate(name),@"^(5小时|每周|今天|\d+天前)(.+)$",m=>EnglishUI.Translate(m.Groups[1].Value).Replace("天前","d ago")+" "+EnglishUI.Translate(m.Groups[2].Value));
   name=EnglishUI.Translate(name);
  }
  return prefix==""||prefix==name?name:prefix+" · "+name;
 }
 public override string ToString(){return Title;}
}
static class Words {
 public static readonly List<Field> All=new List<Field>();
 public static readonly Dictionary<string,Field> Index=new Dictionary<string,Field>();
 static string group;
 static void Add(string id,string title,string pattern,float size,bool bold=false,bool latin=false,string extra=""){
  var parts=group.Split(new[]{" · "," / "},StringSplitOptions.None);
  var field=new Field{Id=id,Category=parts[0],Section=parts.ElementAtOrDefault(1)??"",Period=parts.ElementAtOrDefault(2)??"",Title=title,
   Default=new Letter{Pattern=pattern,Size=size,Bold=bold,Family=latin?"Segoe UI":"Microsoft YaHei UI"},
   Keys=Regex.Matches(pattern+extra,@"\{[^{}]+\}").Cast<Match>().Select(m=>m.Value).Distinct().ToArray()};
  field.EnglishKeys=field.Keys.Select(EnglishUI.Translate).ToArray();
  field.EnglishDefault=field.Default.Copy();
  field.EnglishDefault.Pattern=EnglishUI.Translate(pattern);
  All.Add(field);Index.Add(id,field);
 }
 static Words(){
  group="正常 · 单仪表盘";
  Add("n.left","剩余百分比","{剩余}",31,true,true,"{周期}{已用}");
  Add("n.used","已用百分比","已用{已用}",13.5f,false,false,"{周期}{剩余}");
  Add("n.reset","重置倒计时","{倒计时}后重置",14,false,false,"{周期}{重置时间}");
  Add("n.missing","没有读数","暂无读数",13);Add("n.unknown","没有重置时间","重置时间未知",13);
  Add("n.expired","等待新额度","已到期，等待更新",13);
  group="正常 · 列表";
  for(int i=0;i<2;i++){
   string k="small"+i+".",name=i==0?"5小时":"每周";
   Add(k+"name",name+"标题","{周期}额度",13,true);
   Add(k+"left",name+"余量","{剩余}",18,true,true,"{周期}{已用}");
   Add(k+"reset",name+"重置","{倒计时}后重置",11.5f,false,false,"{周期}{重置时间}");
   Add(k+"unknown",name+"缺少重置时间","重置时间未知",11.5f);
   Add(k+"expired",name+"等待更新","已到期，等待更新",11.5f);
  }
  group="正常 · 足迹";
  Add("mini.title","标题","近7日 Token",13,true);
  Add("mini.sum","用量合计","{统计}",20,true);
  Add("mini.streak","连续活跃","连续{连续}天",11.5f);
  Add("mini.start","起始日期","{日期}",11);
  Add("mini.end","结束日期","{日期} UTC",11);
  Add("mini.wait","等待提示","{状态}",13);
  group="精彩 · 标题";
  Add("title","标题","套餐余量",17,true);Add("plan","套餐名称","{套餐}",11,true,true);
  Add("focus","专注标签","专注计时",12);Add("clock","专注倒计时","{计时}",13,true,true);
  for(int k=0;k<2;k++){
   string period=k==0?"5小时":"每周",d="d"+k+".",r="r"+k+".";
   group="精彩 · 仪表盘 / "+period;
   Add(d+"name","周期标题","{周期}额度",13.5f,true);
   Add(d+"left","剩余百分比","{剩余}",26,true,true,"{周期}{已用}");
   Add(d+"used","已用百分比","已用{已用}",11.5f,false,false,"{周期}{剩余}");
   Add(d+"reset","重置倒计时","{倒计时}后重置",12,false,false,"{周期}{重置时间}");
   Add(d+"missing","没有读数","暂无读数",11.5f);Add(d+"unknown","没有重置时间","重置时间未知",12);
   Add(d+"expired","等待新额度","已到期，等待更新",12);
   group="精彩 · 列表 / "+period;
   Add(r+"name","周期标题","{周期}额度",14,true);
   Add(r+"used","已用百分比","已用{已用}",12,false,false,"{周期}{剩余}");
   Add(r+"left","剩余百分比","{剩余}",19,true,true,"{周期}{已用}");
   Add(r+"reset","重置日期","{重置时间}重置",12,false,false,"{周期}{倒计时}");
   Add(r+"unknown","没有重置时间","重置时间未知",12);Add(r+"expired","等待新额度","已到期，等待更新",12);
   Add(r+"change","本次消耗","本次消耗{变化}个百分点",11.5f);Add(r+"empty","没有变化记录","暂无变化记录",11.5f);
  }
  group="精彩 · 足迹";
  Add("hist","图表标题","近7日 Token",13,true);
  Add("streak","连续活跃","连续{连续}天  ·  最长{最长}天",11.5f);
  Add("total","累计用量","累计{累计}",12);Add("peak","单日峰值","单日峰值{峰值}",12);
  for(int i=0;i<7;i++){
   string day=i==6?"今天":(6-i)+"天前";
   Add("amount"+i,day+"用量","{用量}",10.5f,true,true);
   Add("date"+i,day+"日期","{日期}",11,false,true);
  }
  Add("waiting","活动读取状态","{状态}",15,true);Add("tip","无数据说明","足迹仅显示官方返回的 Token 统计",12);
  group="精彩 · 监控";
  Add("monitor.title","标题","任务与文件  ›",13,true);
  Add("monitor.status","监听状态","{状态}",11);
  for(int i=0;i<2;i++){
   string key="monitor."+i+".",period=i==0?"5小时":"每周";
   Add(key+"name",period+"标题","{周期}额度",12,true);
   Add(key+"left",period+"余量","{剩余}",14,true);
  }
  Add("monitor.missing","没有读数","暂无读数",12,true);
  Add("monitor.time","记录时间","{时间}",12);
  Add("monitor.event","记录内容","{记录}",12);
  Add("monitor.done","完成记录","{记录}",12);
  Add("monitor.wait","等待提示","等待任务或文件操作",13,true);
  Add("monitor.folder","选择目录提示","在「数据 → 文件监控」选择工作目录",11);
  Add("monitor.local","本地记录提示","在「数据」中启用本地记录以显示更多动态",11);
  group="精彩 · 状态栏";
  Add("source","数据来源和时间","{来源}  {时间}",12);
  Add("phrases","滚动短句","坏了，用户彻底怒了｜龙，可是帝王之征啊｜我是不能同时当你的妈妈、老婆和女仆的｜吃什么｜我很可爱，请给我token｜我将用最真实最不饶弯子......",12);
  Add("sync","其他连接状态","{状态}",11.5f);
  Add("syncday","足迹更新","足迹更新 · {时间}",11.5f);
  group="手动填写";
  Add("manual.title","窗口标题","手动填写",18,true);
  Add("manual.hour","5小时说明","5小时剩余(%)",14);
  Add("manual.week","每周说明","每周剩余(%)",14);
  Add("manual.note","填写提示","可留一项为空，手动模式会暂停自动查询。",13);
  Add("manual.return","恢复查询提示","选择「刷新 → 立即刷新」恢复自动读取。",13);
  Add("manual.ok","保存按钮","保存",14,true);
  Add("manual.invalid","数值错误提示","请输入0到100之间的百分比",13,true);
  group="连接详情";
  Add("info.title","窗口标题","连接详情",19,true);
  Add("info.state","在线连接状态","官方查询    {状态}",14,true);
  Add("info.from","读数来源","数据来源    {来源}    {时间}",13);
  Add("info.every","刷新说明","前台间隔    {秒数}秒，失败时自动延长",13);
  Add("info.local","本地后备","本地后备    {后备状态}",13);
  Add("info.cli","组件路径","官方组件    {路径}",13);
  Add("info.same","账号说明","使用同一账号及工作区、共享额度时，读数才对应 ChatGPT。",13);
  Add("info.change","切换账号提示","切换账号后请重新连接，并与「设置 → 用量」核对。",13);
  Add("info.drag","操作说明","拖动浮窗定位，按住 Alt 暂停吸附，右键切换配色。",13);
  group="额度提醒";
  Add("alert.title","额度提醒标题","额度提醒",15,true);
  Add("alert.low","低额度内容","{周期}剩余{剩余}",13);
  Add("alert.reset","重置提醒内容","{周期}额度已重置",13);
  group="专注提醒";
  Add("alert.begin","专注开始标题","专注计时已开始",15,true);
  Add("alert.count","开始提示","{分钟}分钟后提醒你休息。",13);
  Add("alert.end","专注结束标题","专注完成",15,true);
  Add("alert.change","专注消耗","本轮额度下降{变化}个百分点",13);
  Add("alert.rest","休息提醒","休息一下，活动活动肩颈",13);
 }
 public static string Expand(string id,Letter style,params string[] args){
  var field=Index[id];var keys=field.Keys;
  if(keys.Length==0)return style.Pattern;
  return Regex.Replace(style.Pattern,@"\{[^{}]+\}",m=>{int k=Array.IndexOf(keys,m.Value);if(k<0)k=Array.IndexOf(field.EnglishKeys,m.Value);return k>=0&&k<args.Length?args[k]??"":m.Value;});
 }
}
partial class Meter {
 internal Dictionary<string,RectangleF> regions;
 internal string Highlight="";
 internal bool Sample;
 internal string Compose(string id,params string[] values){return Words.Expand(id,cfg.Get(id),values);}
 // All rendering runs on the UI thread. Reuse private, unmodified formats
 // across frames without changing GDI+'s shared typographic defaults.
 static readonly StringFormat labelFormat=CreateLabelFormat(StringAlignment.Center);
 static StringFormat CreateLabelFormat(StringAlignment alignment){
  using(var template=StringFormat.GenericTypographic)
   return new StringFormat(template){Alignment=alignment,LineAlignment=StringAlignment.Center,
    FormatFlags=StringFormatFlags.NoWrap|StringFormatFlags.NoClip};
 }
 internal static void InkText(Graphics g,Letter style,string text,RectangleF rect,Color c,int align){
  if(String.IsNullOrEmpty(text)||rect.Width<=0||rect.Height<=0)return;
  using(var b=new SolidBrush(c))
  using(var font=style.FontAt(style.Size)){
   SizeF ext=g.MeasureString(text,font,PointF.Empty,labelFormat);
   float fit=Math.Min(1f,Math.Min((rect.Width-1)/Math.Max(1,ext.Width),rect.Height/Math.Max(1,ext.Height)));
   float cx=align==1?rect.Left+rect.Width/2:align==2?rect.Right-ext.Width*fit/2:rect.Left+ext.Width*fit/2;
   var state=g.Save();
   g.SetClip(rect,CombineMode.Intersect);
   g.TranslateTransform(cx,rect.Top+rect.Height/2);
   g.ScaleTransform(fit,fit);
   g.DrawString(text,font,b,0,0,labelFormat);
   g.Restore(state);
  }
 }
 void DrawField(Graphics g,string id,float x,float y,float w,float h,Color c,int align,params string[] args){
  var r=new RectangleF(x,y,w,h);
  if(regions!=null)regions[id]=r;
  InkText(g,cfg.Get(id),Compose(id,args),r,c,align);
 }
}
}
