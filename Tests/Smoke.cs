using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using LumiMeter;

static partial class Smoke {
 static int assertions;
 static string output;
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static T Get<T>(object o,string name){return (T)o.GetType().GetField(name,flags).GetValue(o);}
 static void Set(object o,string name,object value){o.GetType().GetField(name,flags).SetValue(o,value);}
 static void Run(object o,string method,params object[] args){o.GetType().GetMethod(method,flags).Invoke(o,args);}
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);assertions++;}
 static Bitmap Capture(Control c){
  var b=new Bitmap(c.Width,c.Height);
  c.DrawToBitmap(b,new Rectangle(Point.Empty,c.Size));return b;
 }
 static void Save(Control c,string name){
  if(output==null)return;
  var form=c as Form;
  if(form!=null&&!(form is Meter)){
   form.StartPosition=FormStartPosition.Manual;form.Location=new Point(-5000,-5000);
   form.Opacity=0;form.ShowInTaskbar=false;form.Show();form.Update();
   var origin=form.PointToScreen(Point.Empty);
   using(var all=Capture(form))
   using(var client=all.Clone(new Rectangle(origin.X-form.Left,origin.Y-form.Top,form.ClientSize.Width,form.ClientSize.Height),PixelFormat.Format32bppArgb))
    client.Save(Path.Combine(output,name+".png"),ImageFormat.Png);
   form.Hide();
  }else using(var b=Capture(c))b.Save(Path.Combine(output,name+".png"),ImageFormat.Png);
 }
 static Reading Sample(double hour,double week,int reset){
  return new Reading{At=DateTime.UtcNow,Plan="PLUS",Source=Origin.Account,Slot=new[]{
   new Limit{Left=hour,Reset=DateTime.UtcNow.AddMinutes(reset)},
   new Limit{Left=week,Reset=DateTime.UtcNow.AddDays(4)}}};
 }
 static void PreRelease(){
  var settings=new Settings{Mode=2,Theme=3};
  int[] seasons={3,3,0,0,0,1,1,1,1,2,2,3};
  for(int i=0;i<12;i++)Check(SeasonalSky.Season(i+1)==seasons[i],"month "+i);
  var anchors=new[]{new[]{69673,65474,57632},new[]{91262,97649,102098},new[]{677,113963,1067,113881},new[]{27989,25336,25930,24436,27366,26727,26311,32349}};
  using(var m=Meter.Example(settings)){
   m.scale=2;m.previewTime=1;m.sampleHour=11;
   for(int i=0;i<4;i++){
    var lights=SeasonalSky.Project(i);
    foreach(int hip in anchors[i])Check(lights.Any(l=>l.Hip==hip),"missing star "+hip);
    m.sampleMonth=new[]{3,6,10,12}[i];m.LayoutCard();
    using(var b=Capture(m))Check(Get<int>(m,"skySeason")==i,"rendered season");
    Save(m,"season-"+i);
   }
   foreach(float scale in new[]{1f,1.25f,1.5f,2f}){
    m.scale=scale;m.LayoutCard();
    int row=0;
    foreach(int key in new[]{6,0,1,2,5,3}){
     var r=m.SideKey(key);
     Check(r==new RectangleF(396,7+48*row,38,38),"uniform shortcut size and spacing");
     Check(m.ViewAt(new Point((int)(415*scale),(int)((26+48*row)*scale)))==key,"button center");
     row++;
    }
    Func<int,int> hit=y=>m.ViewAt(new Point((int)(415*scale),(int)(y*scale)));
    Check(hit(261)==3&&hit(212)==5&&hit(25)==6,"side keys");
    Check(m.ViewAt(new Point((int)(380*scale),(int)(28*scale)))==-1,"pin aligned with rail");
    Run(m,"ChooseView",hit(212));Check(settings.Mode==3,"monitor shortcut");
    Run(m,"ChooseView",hit(65));Check(settings.Mode==2&&settings.Tab==0,"back to expanded");
    Run(m,"ChooseView",hit(25));Run(m,"BuildMenu");
    var menu=Get<ContextMenuStrip>(m,"menu").Items;
    var pin=((ToolStripMenuItem)menu["位置"]).DropDownItems[0] as ToolStripMenuItem;
    Check(pin.Text=="独立置顶预览"&&pin.Checked,"pin state");
    pin.PerformClick();Check(!Get<bool>(m,"preview"),"unpin via menu");
    Check(menu["额度提醒"]!=null&&((ToolStripMenuItem)menu["数据"]).DropDownItems["额度提醒"]==null&&menu["提示"]==null,"alerts moved");
    Check(((ToolStripMenuItem)menu["刷新"]).DropDownItems[1] is ToolStripMenuItem,"intervals first");
   }
   settings.English=true;Run(m,"BuildMenu");
   Check(Get<ContextMenuStrip>(m,"menu").Items["编辑"].Text=="Edit","translated menu");
   Check(m.Compose("alert.low","5h","20%")=="5h: 20% left","English variables");
   Check((string)typeof(Meter).GetMethod("TraceLabel",flags).Invoke(m,new object[]{"目录 · 访问  修改.txt"})=="Folder · Access  修改.txt","preserve file names");
   Save(m,"expanded-en");
   m.Stop();
  }
  settings.English=false;
  Check(Words.All.Count==117&&Words.Index.Count==117,"original fields plus monitor");
  using(var editor=new Designer(settings)){
   var groups=Get<ComboBox>(editor,"group");
   Check(String.Join("/",groups.Items.Cast<string>())=="正常/精彩/手动填写/连接详情/额度提醒/专注提醒","groups");
   Check(Meter.SplitLines(editor.Work.Get("phrases").Pattern).SequenceEqual(new[]{"坏了，用户彻底怒了","龙，可是帝王之征啊","我是不能同时当你的妈妈、老婆和女仆的","吃什么","我很可爱，请给我token","我将用最真实最不饶弯子......"}),"default phrases");
   using(var image=new Bitmap(420,45))using(var graphics=Graphics.FromImage(image)){
    var longLine="长长长长长长长长长长长长长长尾";
    Meter.InkText(graphics,new Letter{Size=30},longLine,new RectangleF(0,0,160,40),Color.White,0);
    int top=40,bottom=0,right=0;
    for(int px=0;px<420;px++)for(int py=0;py<40;py++)if(image.GetPixel(px,py).A>0){
     top=Math.Min(top,py);bottom=Math.Max(bottom,py);right=px;
    }
    Check(right>145&&right<160&&bottom-top>4&&bottom-top<17,"long phrase shrinks to fit");
   }
   editor.SelectField("title");editor.pattern.Text="自定义";
   Run(editor,"Language");
   Check(editor.Controls.Cast<Control>().Any(c=>c.Text=="Language")&&editor.pattern.Text=="Quota left","live language");
   editor.pattern.Text="My quota";
   foreach(var f in Words.All){
    editor.SelectField(f.Id);
    string rendered=Words.Expand(f.Id,f.EnglishDefault,f.Keys.Select(x=>"ok").ToArray());
    Check(!rendered.Contains("{")&&!System.Text.RegularExpressions.Regex.IsMatch(rendered+f.Label(true)+f.EnglishDefault.Pattern,"[一-龥]"),"translation "+f.Id+" "+f.Label(true)+" "+rendered);
    Check(editor.CurrentId==f.Id,"English field "+f.Id);
   }
   editor.SelectField("d0.left");Save(editor,"edit-en");
   Run(editor,"Language");editor.SelectField("title");
   Check(editor.pattern.Text=="自定义","saved Chinese");
   Save(editor,"edit-zh");
   var json=new JavaScriptSerializer();
   var copy=json.Deserialize<Settings>(json.Serialize(editor.Work));copy.EnsureStyles();copy.English=true;
   Check(copy.Get("title").Pattern=="My quota","saved English");
  }
 }
 static void Data(){
  var json=@"{""rateLimits"":{""limitId"":""codex"",""primary"":{""windowDurationMins"":300,""usedPercent"":24},""secondary"":{""windowDurationMins"":10080,""usedPercent"":98}}}";
  var r=Decode.Account(Decode.Json(json));
  Check(r.P(0)==76&&r.P(1)==2&&r.Choose(2)==1,"decode");
  Check(Decode.Account(Decode.Json(json.Replace("codex","other")))==null,"other limits");
  Check(Decode.Account(Decode.Json(json.Replace(":24",":142").Replace(":98",":-1")))==null,"invalid limits");
  Check(Decode.Account(null)==null&&Decode.Usage(null)==null,"empty response");
  r.Slot[0].Reset=DateTime.UtcNow.AddSeconds(-1);Check(r.P(0)==-1,"expired");
  var bytes=Encoding.UTF8.GetBytes("{\"timestamp\":\"2025-01-01T00:00:00Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"rate_limits\":{\"limit_id\":\"codex\",\"primary\":{\"window_minutes\":300,\"used_percent\":36}}}}\n{\"partial\":");
  Check(Logs.FromTail(bytes,bytes.Length).P(0)==64&&Logs.FromTail(bytes,3)==null,"incomplete line");
  var settings=new Settings{AnimationFps=0,NormalView=44,NormalPeriod=-1,Texts=null};
  settings.EnsureStyles();
  Check(settings.NormalView==0&&settings.Texts.Count==0&&settings.NormalPeriod==2&&settings.AnimationFps==165,"invalid preferences");
  var path=Path.Combine(Path.GetTempPath(),"rm-smoke-"+Guid.NewGuid().ToString("N")+".json");
  try{
   Check(settings.SaveTo(path),"create settings");settings.AnimationFps=120;
   Check(settings.SaveTo(path),"update settings");
   using(var locked=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None)){
    settings.AnimationFps=60;Check(!settings.SaveTo(path),"locked settings");
   }
   Check(new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(path)).AnimationFps==120,"preserve prior settings");
  }finally{if(File.Exists(path))File.Delete(path);}
  int errors=0,reads=0,activityErrors=0;
  using(var pipe=new AccountPipe(a=>a(),r1=>reads++,a=>{},e=>errors++,e=>activityErrors++)){
   Check(!pipe.CanRequestActivity,"no activity without connection");
   Set(pipe,"query",1);Run(pipe,"Receive","{\"method\":\"account/rateLimits/updated\",\"params\":"+json+"}");
   Check(reads==0,"ignore early push");
   Set(pipe,"queryDeadline",-1L);pipe.CheckTimeout();pipe.CheckTimeout();Check(errors==1&&!pipe.Waiting,"one timeout");
   Set(pipe,"usage",14);Set(pipe,"usageDeadline",-1L);pipe.CheckTimeout();pipe.CheckTimeout();
   Check(activityErrors==1&&!pipe.LoadingActivity,"usage timeout");
   Run(pipe,"Receive","{\"id\":14,\"result\":"+json+"}");Check(reads==0,"late response");
  }
 }
 static void Focus(){
  Check(Meter.FocusMinutes("0","01")==1&&Meter.FocusMinutes("23","59")==1439&&Meter.FocusMinutes("24","00")==1440,"focus bounds");
  Check(Meter.FocusMinutes("24","1")==0&&Meter.FocusMinutes("0","0")==0&&Meter.FocusMinutes("0","60")==0&&
   Meter.FocusMinutes("1.5","0")==0&&Meter.FocusMinutes("-1","0")==0&&Meter.FocusMinutes("","0")==0,"invalid durations");
  Check(Meter.FormatFocus(TimeSpan.FromMinutes(1440))=="24:00:00"&&Meter.FormatFocus(TimeSpan.FromSeconds(3600))=="01:00:00"&&
   Meter.FormatFocus(TimeSpan.FromSeconds(3599))=="59:59"&&Meter.FormatFocus(TimeSpan.FromSeconds(.01))=="00:01","focus formats");
  var s=new Settings{Theme=3,Mode=2};
  using(var m=Meter.Example(s)){
   Run(m,"BuildMenu");
   var menu=Get<ContextMenuStrip>(m,"menu");
   Check(((ToolStripMenuItem)menu.Items["专注计时"]).DropDownItems["自定义…"]!=null,"custom entry");
   m.FocusTimer(1440);DateTime end=m.focusEnd;
   Check(end>DateTime.UtcNow.AddMinutes(1439)&&end<=DateTime.UtcNow.AddDays(1),"full day");
   m.FocusTimer(1441);Check(m.focusEnd==end,"invalid input leaves timer alone");
   foreach(bool en in new[]{false,true}){
    s.English=en;
    using(var dialog=m.FocusDialog()){
     dialog.Controls["hours"].Text="24";
     Check(!((Button)dialog.AcceptButton).Enabled,"reject over 24h");
     dialog.Controls["minutes"].Text="00";
     Check(((Button)dialog.AcceptButton).Enabled&&(int)dialog.Tag==1440,"allow full day");
     Save(dialog,en?"focus-en":"focus");
     if(output!=null){
      dialog.BeginInvoke(new Action(()=>{if(en)dialog.CancelButton.PerformClick();else dialog.AcceptButton.PerformClick();}));
      Check(dialog.ShowDialog()==(en?DialogResult.Cancel:DialogResult.OK),"modal focus accept and cancel");
     }
    }
    Run(m,"BuildMenu");
    Check(((ToolStripMenuItem)menu.Items[5]).DropDownItems["结束计时"]!=null,"end timer");
   }
   m.FocusTimer(0);Check(m.focusEnd==DateTime.MinValue&&m.focusBase==null,"clear timer");
   m.Stop();
  }
 }
 static void Background(){
  var s=new Settings{Mode=3,Theme=3};
  using(var m=Meter.Example(s)){
   m.sampleMonth=12;m.previewTime=0;
   Run(m,"BuildMenu");
   var menu=Get<ContextMenuStrip>(m,"menu");
   var effects=(ToolStripMenuItem)menu.Items["动效"];
   effects.DropDownItems["背景突出"].PerformClick();
   Check(s.BackgroundOnly&&new JavaScriptSerializer().Deserialize<Settings>(new JavaScriptSerializer().Serialize(s)).BackgroundOnly,"persist background");
   Check(m.ViewAt(new Point(100,135))==-1,"hidden monitor");
   Check(!(bool)typeof(Meter).GetMethod("OverBuddy",flags).Invoke(m,new object[]{new Point(25,25)}),"hidden portrait");
   for(int season=0;season<4;season++){
    var lights=SeasonalSky.Project(season,true);
    Check(lights.Length==SeasonalSky.Project(season).Length&&lights.All(l=>l.Point.X<384&&l.Point.Y>10&&l.Point.Y<282&&
     l.Data.Name!=""&&l.Data.Spectrum!=""&&l.Data.Constellation!=""),"full star field clear of rail");
   }
   var sirius=SeasonalSky.Project(3,true).Single(l=>l.Hip==32349);
   Check(SeasonalSky.DisplayName(sirius.Data,false)=="天狼星  Sirius"&&SeasonalSky.Coordinates(sirius.Data,true)=="RA 06h45m09s    Dec −16°42′58″","Sirius coordinates");
   foreach(float scale in new[]{1f,1.25f,1.5f,2f}){
    m.scale=scale;m.LayoutCard();m.regions.Clear();
    using(var b=Capture(m))Check(m.regions.Count==0,"no foreground fields");
    var p=Point.Round(new PointF(sirius.Point.X*scale,sirius.Point.Y*scale));
    m.TrackStar(p,0);m.TrackStar(new Point(p.X+1,p.Y),1);
    Check(m.HighlightedHip(1.999)==0&&m.HighlightedHip(2)==32349,"two second dwell");
    m.previewTime=2.3;
    using(var image=Capture(m))Check(Get<Bitmap>(m,"starCard")!=null,"draw cached info");
    if(scale==2)Save(m,"star-info");
    Run(m,"OnMouseLeave",EventArgs.Empty);
    Check(m.HighlightedHip(8)==0&&Get<Bitmap>(m,"starCard")==null,"dismiss on leave");
    m.TrackStar(p,0);m.TrackStar(new Point((int)(415*scale),(int)(26*scale)),1);
    Check(m.HighlightedHip(4)==0,"shortcut cancels dwell");
   }
   Save(m,"background");
   Check(Meter.StarReveal(2)==0&&Meter.StarReveal(2.14)>.49&&Meter.StarReveal(2.14)<.51&&Meter.StarReveal(2.3)==1,"smooth star reveal");
   Point anchor=Point.Round(new PointF(sirius.Point.X*m.scale,sirius.Point.Y*m.scale));
   Check(!m.ZoomBackground(anchor,120,false)&&!m.ZoomBackground(new Point(830,52),120,true),"plain wheel and toolbar");
   Check(m.ZoomBackground(anchor,120,true)&&Math.Abs(Get<float>(m,"backgroundZoom")-1.2f)<.001,"zoom step");
   Check(m.HighlightedHip(4.31)==32349,"zoom keeps selected position");
   m.previewTime=4.44;
   using(var b=Capture(m))Check(Get<Bitmap>(m,"starCard")!=null,"intermediate animation frame");
   m.previewTime=4.7;
   Save(m,"zoom");
   Check(m.ZoomBackground(anchor,7200,true)&&Get<float>(m,"backgroundZoom")==6,"zoom limit");
   var target=SeasonalSky.Project(3,true).Single(l=>l.Hip==24436);
   m.ZoomBackground(anchor,-7200,true);
   Check(Get<float>(m,"backgroundZoom")==1&&Get<PointF>(m,"zoomOffset")==PointF.Empty,"reset map");
   m.ZoomBackground(anchor,120,true);
   var q=Point.Round(new PointF(anchor.X+(target.Point.X*m.scale-anchor.X)*1.2f,anchor.Y+(target.Point.Y*m.scale-anchor.Y)*1.2f));
   m.TrackStar(q,5);
   Check(m.HighlightedHip(7)==24436,"hit testing another star after zoom");
   m.ZoomBackground(anchor,-120,true);Run(m,"OnMouseLeave",EventArgs.Empty);
   var mouse=new MouseEventArgs(MouseButtons.None,0,(int)(sirius.Point.X*m.scale),(int)(sirius.Point.Y*m.scale),0);
   m.previewTime=null;
   Run(m,"OnMouseMove",mouse);
   var clock=Get<Stopwatch>(m,"clock");
   Check(m.HighlightedHip(clock.Elapsed.TotalSeconds)==0,"mouse event starts dwell");
   if(output!=null){
    Thread.Sleep(2050);
    using(var b=Capture(m))Check(m.HighlightedHip(clock.Elapsed.TotalSeconds)==32349&&Get<Bitmap>(m,"starCard")!=null,"stationary pointer highlights star");
   }
   Run(m,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,mouse.X,mouse.Y,0));
   Check(m.HighlightedHip(clock.Elapsed.TotalSeconds+3)==0,"drag cancels hover");
   Run(m,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,mouse.X,mouse.Y,0));
   s.English=true;Run(m,"BuildMenu");
   var toggle=(ToolStripMenuItem)((ToolStripMenuItem)menu.Items["动效"]).DropDownItems["背景突出"];
   Check(toggle.Checked&&toggle.Text=="Background only","translated background state");
   toggle.PerformClick();Check(!s.BackgroundOnly&&s.Mode==3,"restore monitor");
   Run(m,"OnMouseMove",mouse);
   Check(m.HighlightedHip(clock.Elapsed.TotalSeconds+3)==0,"no star hover in regular mode");
   for(int mode=0;mode<4;mode++){
    s.Mode=mode;s.Theme=mode;m.LayoutCard();var size=m.Size;
    toggle.PerformClick();m.regions.Clear();
    Check(m.ZoomBackground(new Point(300,200),240,true),"all themes support zoom");
    using(var b=Capture(m))Check(m.Width==892&&m.regions.Count==0&&m.ViewAt(new Point(830,532))==3,"background from every mode");
    toggle.PerformClick();Check(Get<float>(m,"backgroundZoom")==1&&m.Size==size&&s.Mode==mode,"return to original mode");
   }
   toggle.PerformClick();Run(m,"ChooseView",1);Check(!s.BackgroundOnly&&s.Mode==2&&s.Tab==1,"shortcut exits background");
   m.Stop();
  }
 }
 static void Logic(Meter m,Settings s){
  Check(!typeof(Meter).GetFields(flags).Any(x=>x.FieldType==typeof(ToolTip))&&!Words.Index.Keys.Any(x=>x.StartsWith("tip.")),"no hover popup");
  Run(m,"ClearData");Run(m,"Success",Sample(66,72,101));Run(m,"Success",Sample(99,68,295));
  Check(Reading.Change(m.baseline,m.online,0)==0&&Reading.Change(m.baseline,m.online,1)==4,"independent windows");
  m.focusBase=m.online;Run(m,"ClearData");
  Check(m.focusBase==null&&m.online==null&&m.baseline==null,"switch account");
  for(int i=0;i<14;i++)Run(m,"Error","test");
  Check(Get<int>(m,"failures")==5&&Get<DateTime>(m,"nextRead")>DateTime.UtcNow.AddSeconds(470),"bounded backoff");
  Run(m,"RefreshNow");var limit=Get<DateTime>(m,"manualRefresh");Run(m,"RefreshNow");
  Check(limit==Get<DateTime>(m,"manualRefresh"),"refresh debounce");
  Set(m,"modalOpen",true);
  Set(m,"lastStep",DateTime.UtcNow.AddHours(1));Run(m,"Step");
  Check(Get<DateTime>(m,"manualRefresh")==DateTime.MinValue,"clock rollback");
  Set(m,"modalOpen",false);
  Check(Get<NotifyIcon>(m,"tray").Text==BuildInfo.Title,"tray");
  foreach(int minute in new[]{299,300,329,330,1079,1080,1439,0}){
   s.Theme=0;m.sampleHour=minute/60;m.sampleMinute=minute%60;m.LayoutCard();Run(m,"BuildMenu");
   bool day=minute>=300;
   var items=Get<ContextMenuStrip>(m,"menu").Items;
   var colors=((ToolStripMenuItem)items[1]).DropDownItems;
   Check(colors[0].Text=="经典"&&colors.Count==(day?3:4)&&colors[1].Text==(day?"青松":"极夜"),"theme order");
   Check(s.Theme==0&&Get<int>(m,"activeTheme")== (day?1:0),"time");
   var notifications=((ToolStripMenuItem)items["声音"]).DropDownItems;
   Check(notifications.Count==3&&notifications[0].Text=="任务提示"&&notifications[1].Text=="龙娘按压"&&notifications[2].Text=="龙娘冲击","notification sections");
   var choices=((ToolStripMenuItem)notifications["任务提示"]).DropDownItems;
   Check(choices[0].Text=="启用声音"&&choices[2].Text=="默认"&&choices[3].Text=="导入…","sound menu");
   choices[0].PerformClick();Check(!s.CompletionSound,"mute");choices[0].PerformClick();
   s.UseImportedSound=true;choices[2].PerformClick();Check(!s.UseImportedSound&&s.CompletionSound,"default");
   Check(items[3].Text=="动效"&&items[items.Count-2].Text=="连接详情"&&items[items.Count-3].Text=="编辑","menu");
  }
  for(int i=0;i<3;i++){Run(m,"SetHover",i);Check(m.Cursor==Cursors.Default,"pointer");}
  Run(m,"SetHover",-1);
  var effects=((ToolStripMenuItem)Get<ContextMenuStrip>(m,"menu").Items["动效"]).DropDownItems;
  Check(effects.Count==3&&effects["背景突出"]!=null,"background submenu");
  foreach(ToolStripMenuItem item in ((ToolStripMenuItem)effects["帧率"]).DropDownItems){
   item.PerformClick();Check(item.Text==s.AnimationFps+" FPS"&&Get<FramePump>(m,"flow").Rate==s.AnimationFps,"rate");
  }
 }
 static Reading Free(int minutes,int used){
  var payload=new{rateLimits=new{limitId="codex",planType="free",primary=new{windowDurationMins=minutes,usedPercent=used}}};
  return Decode.Account(Decode.Json(new JavaScriptSerializer().Serialize(payload)));
 }
 static void FreeScenes(){
  var s=new Settings{Mode=2,Theme=0};
  using(var m=Meter.Example(s)){
   try{
    m.sampleHour=2;m.scale=1.5f;m.previewTime=0;
    foreach(int minutes in new[]{15,60,300,1440,10080,43200,43201}){
     var r=Free(minutes,28);m.online=r;
     int k=minutes==10080?1:0;
     Check(r.Plan=="FREE"&&r.P(k)==72&&r.Slot[k].Minutes==minutes&&r.Choose(1-k)==k,"single "+minutes);
    }
    Check(Free(43200,100).P(0)==0,"real zero");
    var missing=Decode.Account(Decode.Json(@"{""rateLimits"":{""limitId"":""codex"",""planType"":""free""}}"));
    Check(missing.Plan=="FREE"&&missing.P(0)<0&&missing.P(1)<0,"free plan only");
    var split=Decode.Account(Decode.Json(@"{""rateLimits"":{""planType"":""free""},""rateLimitsByLimitId"":{""codex"":{""secondary"":{""windowDurationMins"":43200,""usedPercent"":25}}}}"));
    Check(split.Plan=="FREE"&&split.P(0)==75,"separate plan and quota");
    Check(Free(0,10).Plan=="FREE"&&Free(30,101).P(0)<0,"invalid readings preserve plan");
    var mixed=Decode.Account(Decode.Json(@"{""rateLimits"":{""planType"":""free"",""primary"":{""windowDurationMins"":43200,""usedPercent"":60},""secondary"":{""windowDurationMins"":60,""usedPercent"":10}}}"));
    Check(mixed.P(0)==90&&mixed.P(1)==40,"different periods");
    m.online=missing;m.LayoutCard();Save(m,"free-empty");
    m.online=Free(43200,28);m.online.Slot[0].Reset=DateTime.UtcNow.AddDays(18).AddHours(5);
    m.LayoutCard();Save(m,"free-month");
    foreach(int theme in new[]{0,1,2,3}){
     s.Theme=theme;m.LayoutCard();m.regions.Clear();m.previewTime=0;
     using(var a=Capture(m)){
      Check(m.regions["d0.left"].Left+m.regions["d0.left"].Width/2==193&&!m.regions.ContainsKey("d1.left"),"centered");
      m.previewTime=1.5;
      using(var b=Capture(m)){
       bool stable=true;
       for(int y=31;y<54;y++)for(int x=226;x<296;x++)if(a.GetPixel(x,y)!=b.GetPixel(x,y))stable=false;
       Check(stable,"static badge");
      }
     }
    }
    s.Theme=0;s.Tab=1;m.LayoutCard();Save(m,"free-list");
    s.Tab=2;m.LayoutCard();Save(m,"free-history");
   }finally{m.Stop();}
  }
 }
 static string EventLine(object payload){
  return new JavaScriptSerializer().Serialize(new{timestamp=DateTime.UtcNow.ToString("o"),type="event_msg",payload=payload});
 }
 static void BackgroundTests(){
  string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  var queue=new System.Collections.Concurrent.ConcurrentQueue<Action>();
  var rows=new List<string>();int signals=0;
  try{
   using(var feed=new TaskFeed(true))
   using(var audio=new CompletionWatch(()=>signals++)){
    feed.Connect(dir);
    string path=Path.Combine(dir,"codex-desktop-example.log");
    Action<string> append=s=>File.AppendAllText(path,DateTime.UtcNow.ToString("o")+" info "+s+"\n",new UTF8Encoding(false));
    Action<int> pump=ms=>{
     var timer=Stopwatch.StartNew();
     while(timer.ElapsedMilliseconds<ms){
      feed.Poll(false,queue.Enqueue,entry=>{if(audio.Event(entry,true))rows.Add(entry.Kind);});
      Action a;while(queue.TryDequeue(out a))a();
      Application.DoEvents();Thread.Sleep(10);
     }
    };
    append("[AppServerConnection] response_routed conversationId=A method=turn/start errorCode=null");
    append("[electron-message-handler] chatgpt_conversation_refetch_completed conversationId=B statusAfter=idle");
    append("[electron-message-handler] chatgpt_conversation_refetch_completed conversationId=C statusAfter=active-tpp-turn");
    pump(450);
    Check(audio.HasWork&&rows.SequenceEqual(new[]{"start","active"})&&signals==0,"unrelated page idle");
    append("[desktop-notifications] received turn-complete conversationId=A rendererWindowFocused=false turnId=T1");
    append("[desktop-notifications] received turn-complete conversationId=A rendererWindowFocused=false turnId=T1");
    pump(1450);
    Check(audio.HasWork&&signals==1,"background completion while another session runs");
    append("[electron-message-handler] chatgpt_conversation_refetch_completed conversationId=C statusAfter=idle");
    pump(1450);
    Check(!audio.HasWork&&signals==2&&rows.Count==4,"second session finished");
    Check(!audio.Event(new TaskEntry(DateTime.UtcNow,"done","","T1"){Session="A"},true),"duplicate from session log");
   }
  }finally{if(File.Exists(Path.Combine(dir,"codex-desktop-example.log")))File.Delete(Path.Combine(dir,"codex-desktop-example.log"));Directory.Delete(dir);}
  var settings=new Settings{Mode=1,CompletionSound=false};
  using(var meter=Meter.Example(settings)){
   try{
    var watcher=Get<CompletionWatch>(meter,"completion");
    Run(meter,"AcceptEvent",new TaskEntry(DateTime.UtcNow,"start","开始","test"));
    settings.Mode=2;settings.Tab=2;
    Run(meter,"AcceptEvent",new TaskEntry(DateTime.UtcNow,"file","查看文件"));
    Check(watcher.HasWork&&!meter.Visible,"hidden muted running");
    Run(meter,"AcceptEvent",new TaskEntry(DateTime.UtcNow,"done","完成","test"));
    settings.Mode=3;meter.LayoutCard();
    Check(!watcher.HasWork&&Get<List<TaskEntry>>(meter,"trace").Count==3,"retained history across views");
   }finally{meter.Stop();}
  }
 }
 static void WorkspaceTests(){
  string dir=Path.Combine(Path.GetTempPath(),"LumiIO-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  string file=Path.Combine(dir,"笔记.txt"),moved=Path.Combine(dir,"归档.txt"),picture=Path.Combine(dir,"图像.png");
  var cfg=new Settings{Mode=3,Theme=1,WatchFolder=dir,WatchFiles=true,Local=true};
  try{
   File.WriteAllText(file,"demo");
   using(var image=new Bitmap(8,8))image.Save(picture,ImageFormat.Png);
   using(var meter=Meter.Example(cfg)){
    try{
     meter.scale=1.5f;meter.sampleHour=12;meter.LayoutCard();
     Run(meter,"PollFolder");
     var watch=Get<WorkspaceFeed>(meter,"workspace");
     Check(watch!=null&&SpinWait.SpinUntil(()=>watch.Ready,4000),"watch directory");
     var entries=Get<List<TaskEntry>>(meter,"trace");
     Action<int> pump=ms=>{
      var sw=Stopwatch.StartNew();
      while(sw.ElapsedMilliseconds<ms){Run(meter,"PollFolder");Thread.Sleep(20);}
     };
     pump(380);Check(entries.Count==0,"no phantom access");
     File.ReadAllText(file);
     pump(680);
     using(var image=Image.FromFile(picture))Check(image.Width==8,"image open");
     pump(680);
     Console.WriteLine("Read signals: "+String.Join(", ",entries.Select(e=>e.Text)));
     File.AppendAllText(file," addition");pump(580);
     Check(entries.Any(e=>e.Text.Contains("修改  笔记.txt")),"real modification");
     File.Move(file,moved);pump(580);
     Check(entries.Any(e=>e.Text.Contains("笔记.txt → 归档.txt")),"real rename");
     Console.WriteLine("Directory panel: "+String.Join(", ",entries.Select(e=>e.Text)));
     Save(meter,"workspace");
     File.Delete(moved);pump(580);
     Check(entries.Any(e=>e.Text.Contains("删除  归档.txt")),"real deletion");
     File.WriteAllText(file,"new");pump(580);
     Check(entries.Any(e=>e.Text.Contains("新增  笔记.txt")),"real creation");
    }finally{meter.Stop();}
   }
  }finally{
   foreach(var name in new[]{file,moved,picture})if(File.Exists(name))File.Delete(name);
   Directory.Delete(dir);
  }
  int round=0,launch=0;
  bool ok=ExitWatch.Watch(new[]{5},()=>round==0?new[]{5}:round==1?new int[0]:new[]{8},()=>round<4,()=>round++,()=>launch++);
  Check(ok&&launch==1&&round==2,"wait for restart without reopening immediately");
  Check(!ExitWatch.Watch(new int[0],()=>new[]{7},()=>false,()=>{},()=>launch++)&&launch==1,"disabled watcher");
 }
 static void TaskTests(){
  WorkspaceTests();
  BackgroundTests();
  var starts=new HostStarts();
  Check(!starts.Update(new int[0])&&starts.Update(new[]{7})&&!starts.Update(new[]{7,7})&&starts.Update(new[]{8})&&!starts.Update(new int[0])&&starts.Update(new[]{9}),"launch and restart");
  var begin=DateTime.UtcNow.AddSeconds(-1);
  string ocr=new JavaScriptSerializer().Serialize(new{timestamp=DateTime.UtcNow.ToString("o"),type="response_item",payload=new{type="function_call",name="ocr_image",arguments="{\"image_path\":\"data/page.png\"}"}});
  Check(TaskEntry.Parse(ocr,begin,true).Single().Text=="识别  page.png","ocr tool event");
  Check(TaskEntry.Parse(ocr,begin,false).Count==0,"ignore tool events for notifications");
  Check(TaskEntry.Parse(EventLine(new{type="view_image_tool_call",path="doc.png"}),begin,true).Single().Text=="查看  doc.png","image tool");
  var patch=EventLine(new{type="patch_apply_end",changes=new{report=new{type="update"}}});
  Check(TaskEntry.Parse(patch,begin,true).Single().Text=="修改  report","patch event");
  string change=EventLine(new{type="item_completed",item=new{type="FileChange",status="completed",changes=new{demo=new{type="update",unified_diff="hidden"}}}});
  Check(TaskEntry.Parse(change,begin,true).Single().Text=="修改  demo","file label only");
  Check(TaskEntry.Parse(change,begin,false).Count==0,"monitor disabled");
  Check(TaskEntry.Parse(EventLine(new{type="item_completed",item=new{type="Reasoning"}}),begin,true).Count==0,"skip nonpublic items");
  string note=EventLine(new{type="item_completed",item=new{type="AgentMessage",phase="commentary",content=new[]{new{text="公开进度"}}}});
  Check(TaskEntry.Parse(note,begin,true).Count==0,"files only");
  var moved=EventLine(new{type="item_completed",item=new{type="FileChange",status="completed",changes=new{demo=new{type="update",move_path="renamed.txt"}}}});
  Check(TaskEntry.Parse(moved,begin,true).Single().Text=="移动  demo → renamed.txt","file moved");
  var cmd=EventLine(new{type="item_completed",item=new{type="CommandExecution",exit_code=0,parsed_cmd=new[]{new{type="unknown",cmd="Get-Content 'a b.txt'; Move-Item a.txt -Destination b.txt; Set-Content c.txt hello"}}}});
  Check(TaskEntry.Parse(cmd,begin,true).Select(x=>x.Text).SequenceEqual(new[]{"查看  a b.txt","移动  a.txt → b.txt","写入  c.txt"}),"file commands");
  Check(TaskEntry.Parse(note,DateTime.UtcNow.AddSeconds(2),true).Count==0,"no replay");
  Check(TaskEntry.Parse(EventLine(new{type="task_complete",turn_id="sub",root_turn_id="parent"}),begin,true).Count==0,"skip subagent");
  Check(CompletionWatch.Remaining(begin,begin.AddMilliseconds(250))==750,"one second deadline");
  string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  string file=Path.Combine(dir,"test.jsonl");
  var queue=new System.Collections.Concurrent.ConcurrentQueue<Action>();
  var timer=new Stopwatch();var times=new List<long>();
  try{
   using(var feed=new TaskFeed())
   using(var audio=new CompletionWatch(()=>times.Add(timer.ElapsedMilliseconds))){
    feed.Connect(dir);Check(feed.Connected,"connect test watch");
    timer.Start();
    string done=EventLine(new{type="task_complete",turn_id="bg"});
    File.WriteAllText(file,done.Substring(0,16),new UTF8Encoding(false));
    Check(feed.ReadNew(file,true).Count==0,"partial record");
    File.AppendAllText(file,done.Substring(16)+"\n"+done+"\n");
    // No active window. Drive the actual file watcher, dispatcher and timer.
    while(timer.ElapsedMilliseconds<4500&&(times.Count==0||timer.ElapsedMilliseconds<times[0]+300)){
     feed.Poll(false,queue.Enqueue,e=>audio.Event(e,true));
     Action a;while(queue.TryDequeue(out a))a();
     Application.DoEvents();Thread.Sleep(8);
    }
    Check(times.Count==1&&times[0]>=960&&times[0]<4500,"one background completion");
    Console.WriteLine("Background event to playback callback (ms): "+times[0]);
    audio.Event(new TaskEntry(DateTime.UtcNow,"cancel","","stop"),true);
    audio.Event(new TaskEntry(DateTime.UtcNow,"done","","off"),false);
    Check(Get<List<System.Windows.Forms.Timer>>(audio,"scheduled").Count==0,"no cancelled or disabled notification");
    audio.Event(new TaskEntry(DateTime.UtcNow,"done","","other"),true);
    audio.Reset();
    Check(Get<List<System.Windows.Forms.Timer>>(audio,"scheduled").Count==0,"cancel pending");
   }
  }finally{if(File.Exists(file))File.Delete(file);Directory.Delete(dir);}
  var cfg=new Settings{Mode=3,Theme=1};
  using(var m=Meter.Example(cfg)){
   try{
    m.scale=1.5f;m.sampleHour=12;m.LayoutCard();m.online=Sample(76,58,30);
    Check(m.Width==669&&m.Height==438&&m.ViewAt(new Point(125,235))==4,"monitor layout");
    Run(m,"BuildMenu");
    var modes=(ToolStripMenuItem)Get<ContextMenuStrip>(m,"menu").Items[0];
    Check(modes.DropDownItems.Count==3&&modes.DropDownItems["监控"]==null,"no duplicate monitor menu");
    var t=DateTime.Today.AddHours(10).AddMinutes(18);
    m.AddTrace(new TaskEntry(t,"start","窗口 LumiMeter 开始"));
    m.AddTrace(new TaskEntry(t.AddSeconds(5),"file","查看  README.md"));
    m.AddTrace(new TaskEntry(t.AddSeconds(18),"file","修改  Completion.cs"));
    m.AddTrace(new TaskEntry(t.AddSeconds(23),"done","窗口 LumiMeter 结束"));
    Save(m,"monitor");
    m.online=Free(43200,28);m.sampleHour=2;cfg.Theme=0;m.LayoutCard();Save(m,"polar");
    Run(m,"ChooseView",2);Check(cfg.Mode==2&&cfg.Tab==2,"monitor to history");
    m.regions.Clear();
    using(var history=Capture(m))Check(m.regions.ContainsKey("syncday"),"history shows activity update");
    Run(m,"ChooseView",5);m.regions.Clear();
    using(var monitor=Capture(m))Check(cfg.Mode==3&&m.regions.ContainsKey("source")&&!m.regions.ContainsKey("syncday"),
     "monitor restores data source after history");
   }finally{m.Stop();}
  }
 }
 static void Scenes(){
  TaskTests();
  FreeScenes();
  Check(Meter.SplitLines(" 甲｜乙 | |丙").SequenceEqual(new[]{"甲","乙","丙"})&&Meter.SplitLines(" ｜ ").Length==0,"custom phrases");
  var prior=Meter.SunPosition(330);
  for(int minute=331;minute<=1080;minute++){
   var point=Meter.SunPosition(minute);
   if(point.X<=prior.X||(minute<=720?point.Y>prior.Y:point.Y<prior.Y))throw new Exception("solar trajectory "+minute+" "+prior+" -> "+point);
   prior=point;
  }
  Check(Meter.SunPosition(720).X==Meter.CW/2&&Meter.SunPosition(720).Y==4,"solar noon");
  var s=new Settings{Mode=2,Theme=1};
  using(var m=Meter.Example(s)){
   try{
    foreach(int theme in new[]{1,0,2,3})foreach(int h in new[]{9,2})foreach(int tab in new[]{0,1,2}){
     s.Theme=theme;s.Tab=tab;m.sampleHour=h;m.previewTime=0;m.LayoutCard();
     Check(m.ViewAt(new Point((int)(415*m.scale),(int)((65+54*tab)*m.scale)))==tab,"side view");
     Check(m.ViewAt(new Point((int)(190*m.scale),(int)(70*m.scale)))==-1,"old tabs removed");
     using(var a=Capture(m)){
      m.previewTime=.81;
      using(var b=Capture(m)){
       int changes=0;for(int x=0;x<m.Width;x+=3)for(int y=0;y<m.Height;y+=3)if(a.GetPixel(x,y)!=b.GetPixel(x,y))changes++;
       Check(changes>50,"sky");
       if(theme==3&&tab==1)for(int x=290;x<340;x++)for(int y=95;y<104;y++)Check(a.GetPixel(x,y)==b.GetPixel(x,y),"spent track");
      }
     }
    }
    m.scale=1.5f;m.previewTime=.72;
    foreach(int theme in new[]{0,1,2,3}){
     s.Theme=theme;s.Tab=0;m.sampleHour=2;m.LayoutCard();
     foreach(string plan in new[]{"PLUS","PRO"}){
      m.online.Plan=plan;m.LayoutCard();m.previewTime=0;
      using(var a=Capture(m)){
       m.previewTime=1.34;
       using(var b=Capture(m)){
        int delta=0;
        for(int x=220;x<300;x++)for(int y=32;y<51;y++)if(a.GetPixel(x,y)!=b.GetPixel(x,y))delta++;
        Check(delta>20,"badge motion");
        var color=b.GetPixel(225,39);
        Check(plan=="PRO"?color.R>color.B+35:color.B>=color.R,"badge color");
       }
      }
     }
    }
    s.Theme=1;s.Tab=0;
    foreach(int hour in new[]{8,12,17}){m.sampleHour=hour;m.LayoutCard();Save(m,"sun-"+hour);}
    for(int i=0;i<4;i++){
     m.online.Plan=i==0||i==3?"PRO":"PLUS";s.Theme=i;s.Tab=i==2?2:i==3?1:0;m.sampleHour=i==1||i==2?10:2;m.LayoutCard();
     Save(m,new[]{"night","classic","pine","starlight"}[i]);
    }
    for(int mode=0;mode<=1;mode++)for(int index=0;index<3;index++)for(int theme=0;theme<4;theme++){
     s.Theme=theme;s.Mode=mode;s.NormalView=index;s.Period=index;m.LayoutCard();
     if(mode==1)Check(m.ViewAt(new Point((int)(220*m.scale),(int)(155*m.scale)))==3,"normal settings");
     using(var b=Capture(m))Check(b.Width>100,"compact");
     if(theme==1&&mode==1&&index==0)Save(m,"normal");
    }
    m.scale=1;s.Mode=2;s.Theme=1;s.Tab=0;m.LayoutCard();
    using(var form=GetAux(m,"info"))Save(form,"connection");
    using(var form=GetAux(m,"manual"))Save(form,"manual");
    using(var designer=new Designer(s)){
     foreach(var field in Words.All){
      designer.SelectField(field.Id);Check(designer.CurrentId==field.Id,"editor "+field.Id);
      using(var b=Capture(Get<Proof>(designer,"preview"))){}
     }
     designer.SelectField("phrases");Save(designer,"editor");
     Check(designer.sentences.Count==6,"split existing phrases");
     designer.InsertPhrase();Check(designer.sentences.Count==7,"new card");
     designer.sentences[6].Text="单独输入|测试";
     Check(Meter.SplitLines(designer.Work.Get("phrases").Pattern).Last()=="单独输入|测试","literal pipe");
     var json=new JavaScriptSerializer();
     var roundTrip=json.Deserialize<Settings>(json.Serialize(designer.Work));
     roundTrip.EnsureStyles();
     Check(Meter.SplitLines(roundTrip.Get("phrases").Pattern).Last()=="单独输入|测试","saved single sentence");
     designer.InsertPhrase();Check(designer.sentences.Count==8,"scrollable cards");
     designer.RemovePhrase(designer.sentences[7]);
     designer.RemovePhrase(designer.sentences[6]);Check(designer.sentences.Count==6,"remove card");
     designer.SelectField("title");designer.SelectField("phrases");
     Check(designer.sentences.Count==6,"restore cards");
     designer.pattern.Text="第一句｜第二句";
     Check(designer.Work.Get("phrases").Pattern=="第一句｜第二句","editable lines");
     var example=designer.Example;
     example.scale=1;example.LayoutCard();example.previewTime=0;
     designer.Work.Tab=2;example.regions.Clear();
     using(var first=Capture(example)){
      Check(example.regions.ContainsKey("phrases")&&example.regions.ContainsKey("syncday")&&
       !example.regions["phrases"].IntersectsWith(example.regions["syncday"]),"history footer");
      // Compare only the text. The sky changes continuously behind it.
      Func<double,Bitmap> phrase=t=>{
       example.previewTime=t;
       var layer=new Bitmap(example.Width,example.Height);
       using(var g=Graphics.FromImage(layer))Run(example,"ScrollLines",g);
       return layer;
      };
      using(var initial=phrase(0))using(var same=phrase(5))using(var next=phrase(7)){
       int changed=0,diff=0;
       for(int x=300;x<366;x++)for(int y=254;y<274;y++){
        if(initial.GetPixel(x,y)!=same.GetPixel(x,y))changed++;
        if(initial.GetPixel(x,y)!=next.GetPixel(x,y))diff++;
       }
       Check(changed==0&&diff>25,"seven second phrase interval");
      }
     }
     designer.pattern.Text="";
     using(var empty=Capture(example))Check(Get<string[]>(example,"lines").Length==0,"hidden when empty");
    }
    Logic(m,s);
    if(output!=null){
     m.sampleHour=2;s.Theme=1;m.LayoutCard();
     m.StartPosition=FormStartPosition.Manual;m.Location=new Point(-4000,-4000);m.Opacity=0;m.Show();
     var menu=Get<ContextMenuStrip>(m,"menu");
     menu.Opacity=0;menu.Show(new Point(25,25));menu.Update();
     Save(menu,"menu");
     var effects=(ToolStripMenuItem)menu.Items["动效"];
     effects.DropDown.Opacity=0;effects.ShowDropDown();
     Save(effects.DropDown,"effects");
     var impact=(ToolStripMenuItem)effects.DropDownItems["龙娘冲击"];
     impact.DropDown.Opacity=0;impact.ShowDropDown();Save(impact.DropDown,"impact");
     var magnetMenu=(ToolStripMenuItem)impact.DropDownItems["磁吸"];
     magnetMenu.DropDown.Opacity=0;magnetMenu.ShowDropDown();Save(magnetMenu.DropDown,"magnet");
     var track=(VolumeSlider)((ToolStripControlHost)magnetMenu.DropDownItems["磁吸强度"]).Control;
     Check(track.Visible&&!Get<bool>(m,"magnetPreview"),"inline slider opens without overlay");
     int mid=track.Height/2;
     Mouse(track,0x201,2,mid);
     var bounds=magnetMenu.DropDown.Bounds;
     Check(track.Capture&&s.MagnetStrength==0&&magnetMenu.DropDown.Visible,"magnet slider pointer down");
     for(int i=1;i<=40;i++){
      Mouse(track,0x200,track.Width*(i<=20?i:40-i)/20,mid);
      Application.DoEvents();
      Check(track.Capture&&magnetMenu.DropDown.Visible&&magnetMenu.DropDown.Bounds==bounds&&Get<bool>(m,"magnetPreview"),"continuous slider drag "+i);
     }
     Mouse(track,0x200,track.Width/2,mid);
     Check(s.MagnetStrength==50&&Get<bool>(m,"magnetPreview"),"magnet pointer drag through middle");
     Mouse(track,0x200,track.Width-2,mid);
     Mouse(track,0x202,track.Width-2,mid);
     Check(!track.Capture&&s.MagnetStrength==100&&magnetMenu.DropDown.Visible,"magnet slider pointer up");
     Save(magnetMenu.DropDown,"magnet-range");
     var diagram=(ToolStripControlHost)magnetMenu.DropDownItems[3];
     Check(Get<bool>(m,"magnetPreview")&&BuddyReturn.Radius(s.MagnetStrength)==126,"panel range");
     Check(magnetMenu.DropDown.ClientRectangle.Contains(diagram.Bounds),"live magnet preview");
     using(var chart=Capture(diagram.Control)){
      int x=chart.Width/2;
      Check(chart.GetPixel(x,0)==chart.GetPixel(0,0)&&chart.GetPixel(x,6)!=chart.GetPixel(0,0)&&
       chart.GetPixel(x,chart.Height-1)==chart.GetPixel(0,0),"max range fits miniature");
     }
     magnetMenu.HideDropDown();Check(!Get<bool>(m,"magnetPreview"),"hide range");
     var loss=(ToolStripMenuItem)impact.DropDownItems["碰撞能量损耗"];
     loss.DropDown.Opacity=0;loss.ShowDropDown();
     Check(loss.DropDown.Visible&&loss.DropDown.ClientRectangle.Contains(loss.DropDownItems[0].Bounds),"impact slider fits");
     menu.Close();Run(m,"ShowMagnet");
     m.Hide();Check(!Get<bool>(m,"magnetPreview"),
      "hide panel also removes magnet preview");
     var quick=Get<ContextMenuStrip>(m,"quick");quick.Opacity=0;
     foreach(int mode in new[]{0,1,2}){
      s.Mode=mode;m.sampleHour=2;m.LayoutCard();
      Run(m,"Release",m,new MouseEventArgs(MouseButtons.Right,1,5,5,0));
      Check(quick.Visible&&!menu.Visible&&quick.Items.Count==4,"right click quick palette");
      if(mode==2)Save(quick,"palette");
      quick.Items[2].PerformClick();quick.Close();
      Check(s.Theme==2&&s.Mode==mode,"quick theme applied");
      s.Theme=1;
     }
     m.sampleHour=10;m.LayoutCard();
     Run(m,"Release",m,new MouseEventArgs(MouseButtons.Right,1,5,5,0));
     Check(quick.Items.Count==3&&quick.Items[0].Text=="经典","day palette");quick.Close();
     m.sampleHour=2;m.LayoutCard();
     using(var icon=Meter.MakeIcon())using(var b=icon.ToBitmap())b.Save(Path.Combine(output,"tray.png"));
     var face=new MouseEventArgs(MouseButtons.Left,1,31,24,0);
     Run(m,"Press",m,face);
     Check(Get<bool>(m,"buddyDown")&&Get<System.Media.SoundPlayer>(Get<SoundClip>(m,"pressAudio"),"player")!=null,"press loads voice");
     using(var embedded=typeof(Meter).Assembly.GetManifestResourceStream("Lumi.wav"))
     using(var wav=new BinaryReader(embedded)){
      var expected=Tone.Scale(wav.ReadBytes((int)embedded.Length),s.PressTone.Volume);
      var player=Get<System.Media.SoundPlayer>(Get<SoundClip>(m,"pressAudio"),"player");
      Check(((MemoryStream)player.Stream).ToArray().SequenceEqual(expected),"embedded press audio");
     }
     Run(m,"Release",m,face);
     Check(!Get<bool>(m,"buddyDown")&&!m.Capture,"portrait release");
     double start=Get<Stopwatch>(m,"clock").Elapsed.TotalSeconds;
     Check(m.Cursor==Cursors.Default,"default pointer");
     Check(m.Pose(start+.050).Height<43,"quick press squash");
     Check(Math.Abs(m.Pose(start+1).Height-45)<.01,"spring settles");
     var gear=new MouseEventArgs(MouseButtons.Left,1,415,261,0);
     Run(m,"Press",m,gear);Run(m,"Release",m,gear);
     Check(menu.Visible&&s.Tab==0,"gear opens settings");
     var sounds=((ToolStripMenuItem)((ToolStripMenuItem)menu.Items["声音"]).DropDownItems["任务提示"]).DropDownItems;
     var vol=sounds.OfType<ToolStripMenuItem>().First(x=>x.Text.StartsWith("音量"));
     var bar=(VolumeSlider)((ToolStripControlHost)vol.DropDownItems[0]).Control;
     Run(bar,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,bar.Width/2,15,0));
     Check(s.SoundVolume==50&&vol.Text.Contains("50%"),"slider midpoint");
     Run(bar,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,1,bar.Width,15,0));
     Run(bar,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,bar.Width,15,0));
     Check(s.SoundVolume==100,"slider drag");
     Run(bar,"OnKeyDown",new KeyEventArgs(Keys.Home));Check(s.SoundVolume==0,"slider home");
     bar.Value=62;Save(bar,"volume");menu.Close();
     foreach(int theme in new[]{0,1,2,3}){
      s.Theme=theme;m.LayoutCard();menu.Show(new Point(25,25));menu.Update();
      var notifications=(ToolStripMenuItem)menu.Items["声音"];
      notifications.DropDown.Opacity=0;notifications.ShowDropDown();
      if(theme==1)Save(notifications.DropDown,"notifications");
      var soundMenu=(ToolStripMenuItem)notifications.DropDownItems["任务提示"];
      var volumeMenu=soundMenu.DropDownItems.OfType<ToolStripMenuItem>().First(x=>x.Text.StartsWith("音量"));
      soundMenu.DropDown.Opacity=0;volumeMenu.DropDown.Opacity=0;
      soundMenu.ShowDropDown();volumeMenu.ShowDropDown();volumeMenu.DropDown.Update();
      Check(volumeMenu.DropDown.Visible&&volumeMenu.DropDown.ClientRectangle.Contains(volumeMenu.DropDownItems[0].Bounds),"volume popup");
      Save(volumeMenu.DropDown,"volume-"+theme);
      volumeMenu.HideDropDown();soundMenu.HideDropDown();notifications.HideDropDown();
      var exit=menu.Items[menu.Items.Count-1];
      foreach(bool hover in new[]{false,true}){
       if(hover)exit.Select();
       using(var snap=Capture(menu)){
        var box=Rectangle.Intersect(exit.Bounds,menu.ClientRectangle);int reds=0;
        for(int x=box.Left+30;x<box.Right-5;x++)for(int y=box.Top+4;y<box.Bottom-4;y++)
         if(snap.GetPixel(x,y).ToArgb()==Color.FromArgb(255,116,123).ToArgb())reds++;
        Check(reds>0,"exit red");
        var backdrop=snap.GetPixel(box.Right-18,box.Top+box.Height/2);
        Check(backdrop.ToArgb()==(hover?Color.FromArgb(87,40,53):Color.FromArgb(73,35,47)).ToArgb(),"contrast background");
       }
      }
      menu.Close();
     }
    }
   }finally{m.Stop();m.Stop();}
  }
 }
 static Form GetAux(Meter m,string key){
  return (Form)typeof(Meter).GetMethod("Auxiliary",flags).Invoke(m,new object[]{key,new Func<bool>(()=>false)});
 }
 // A local protocol fixture. No real server, settings or account are touched.
 static int Simulator(){
  // Redirected .NET Framework stdin can include a BOM on UTF-8 consoles.
  Console.SetIn(new StreamReader(Console.OpenStandardInput(),Encoding.UTF8,true));
  Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
  var js=new JavaScriptSerializer();
  string line;
  while((line=Console.ReadLine())!=null){
   var m=Decode.Json(line);var id=Decode.Num(m,"id");
   string method=Decode.Str(m,"method");
   if(method=="initialized")continue;
   if(method=="initialize")Console.WriteLine("{\"id\":1,\"result\":{}}");
   else if(method=="account/rateLimits/read"){
    Console.WriteLine("not-json");
    Console.WriteLine("{\"id\":999999,\"result\":{}}");
    Console.WriteLine(js.Serialize(new{id=id,result=new{rateLimits=new{limitId="codex",primary=new{windowDurationMins=300,usedPercent=19}}}}));
   }else if(method=="account/usage/read"){
    Console.WriteLine(js.Serialize(new{id=id,result=new{summary=new{currentStreakDays=6}}}));
   }else return 2;
  }
  return 0;
 }
 static void Integration(){
  var queue=new System.Collections.Concurrent.ConcurrentQueue<Action>();
  int reads=0,usage=0,errors=0;
  using(var pipe=new AccountPipe(queue.Enqueue,r=>{Check(r.P(0)==81,"wire value");reads++;},a=>{Check(a.Streak==6,"usage value");usage++;},e=>errors++,e=>errors++)){
   string exe=Application.ExecutablePath;
   pipe.Request(exe);pipe.Request(exe);
   var watch=Stopwatch.StartNew();
   bool requested=false;
   while(usage==0&&errors==0&&watch.ElapsedMilliseconds<8000){
    Action a;if(queue.TryDequeue(out a))a();else Thread.Sleep(4);
    if(!requested&&reads>0&&pipe.CanRequestActivity){
     requested=true;pipe.RequestActivity();pipe.RequestActivity();
    }
   }
   Check(errors==0&&reads==1&&usage==1,"server exchange");
   pipe.Dispose();Check(!pipe.Running&&!pipe.Waiting&&!pipe.LoadingActivity,"disconnect");
  }
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr buttons,IntPtr position);
 static void Mouse(Control control,int msg,int x,int y){
  SendMessage(control.Handle,msg,new IntPtr(msg==0x202?0:1),new IntPtr((y<<16)|x));
 }
 static void Bounce(){
  var desk=new Rectangle(-1200,0,1200,860);
  var frame=new Rectangle(-900,80,640,540);
  foreach(int hz in FramePump.Rates)foreach(int side in new[]{45,68,90,135})foreach(bool inside in new[]{true,false}){
   var motion=new BuddyMotion(new Point(inside?-550:-1080,250),side,inside,8000,-1000,0);
   bool reflected=false,finished=false;
   int last=motion.Location.X;
   for(int i=0;i<20*hz;i++){
    if(!motion.Tick(i/(double)hz,desk,frame)){finished=true;break;}
    var r=new Rectangle(motion.Location,new Size(side,side));
    if(!desk.Contains(r)||(inside?!frame.Contains(r):frame.IntersectsWith(r)))throw new Exception("crossed window edge "+r);
    if(r.X<last)reflected=true;
    last=r.X;
   }
   Check(reflected&&finished,"reflection, damping and return "+hz+" "+side+" "+inside);
  }
  var rest=new BuddyMotion(new Point(-710,575),45,true,0,0,0);
  Check(rest.Tick(0,desk,frame)&&rest.Tick(2.999,desk,frame)&&!rest.Tick(3,desk,frame),"three full seconds at rest");
  var moved=new BuddyMotion(new Point(-920,120),45,false,0,0,0);
  Check(moved.Tick(0,desk,frame)&&moved.Location.X==-945,"straddling outside release");
  frame.Offset(-100,0);
  Check(moved.Tick(.01,desk,frame)&&!frame.IntersectsWith(new Rectangle(moved.Location,new Size(45,45))),"moving obstacle");
  Check(!moved.Tick(.02,desk,desk),"no space outside maximized host");
  if(output==null)return;
  using(var m=Meter.Example(new Settings{Mode=2,Lock=true,SoundVolume=0})){
   m.StartPosition=FormStartPosition.Manual;m.Location=new Point(-4000,-4000);m.Opacity=0;m.Show();
   var before=m.Location;
   Mouse(m,0x201,25,20);
   Mouse(m,0x200,26,20);
   Check(Get<bool>(m,"buddyDown")&&Get<BuddyWindow>(m,"sprite")==null,"tap tolerance");
   Mouse(m,0x200,125,80);
   var sprite=Get<BuddyWindow>(m,"sprite");
   Check(sprite!=null&&sprite.Visible&&m.Location==before&&sprite.Width==45,"layered sprite with locked panel");
   Mouse(m,0x202,125,80);
   Check(Get<BuddyMotion>(m,"flight")!=null&&!Get<bool>(m,"buddyDown"),"throw on release");
   Mouse(sprite,0x201,25,20);
   Check(Get<BuddyMotion>(m,"flight")==null&&Get<bool>(m,"buddyDown"),"catch during flight");
   Mouse(sprite,0x202,25,20);
   Check(Get<BuddyMotion>(m,"flight")!=null,"second throw");
   m.Hide();Check(sprite.IsDisposed&&Get<BuddyWindow>(m,"sprite")==null,"hide returns buddy");
  }
 }
 static void Animation(){
  var settings=new Settings{Mode=2,Theme=3,AnimationFps=120};
  using(var m=Meter.Example(settings)){
   var pump=Get<FramePump>(m,"flow");
   try{
    m.Location=new Point(-4000,-4000);m.Opacity=0;m.Show();
    var menu=Get<ContextMenuStrip>(m,"menu");
    menu.Opacity=0;menu.Show(new Point(20,20));Check(menu.Visible,"first open");
    int count=0;var sw=Stopwatch.StartNew();
    m.Paint+=(o,e)=>{count++;if(sw.ElapsedMilliseconds>550)pump.Stop();};
    while(sw.ElapsedMilliseconds<700&&pump.Enabled){Application.DoEvents();Thread.Sleep(1);}

    Check(menu.Visible&&count>2,"animation with open menu");
    m.hand=m.online;Set(m,"nextRead",DateTime.UtcNow.AddMinutes(-1));
    Run(m,"Step");
    Check(m.Visible&&menu.Visible&&Get<DateTime>(m,"lastStep")>DateTime.UtcNow.AddSeconds(-2),"menu keeps polling");
    Console.WriteLine("Animated paints with menu: "+count);
    menu.Close();m.Hide();Check(!pump.Enabled,"stop when hidden");
    for(int i=0;i<12;i++){
     menu.Show(new Point(20,20));Check(menu.Visible&&menu.Items.Count==15&&menu.Items["数据"]!=null,"reopen");
     Set(m,"preview",true);Run(m,"Step");
     Check(!m.Visible&&menu.Visible,"opening tray settings keeps a hidden panel hidden");
     menu.Close();
    }
    m.Show();Check(pump.Enabled,"resume");
    Set(m,"moving",true);
    int before=count;sw.Restart();
    while(sw.ElapsedMilliseconds<350){Application.DoEvents();Thread.Sleep(1);}
    Check(count-before>2,"paint during drag");
    Console.WriteLine("Paints while moving: "+(count-before));
    Set(m,"moving",false);
    typeof(Meter).GetProperty("modal",flags).SetValue(m,true,null);
    Check(!pump.Enabled,"no modal background rendering");
    typeof(Meter).GetProperty("modal",flags).SetValue(m,false,null);
    Check(pump.Enabled,"resume after modal");
    m.Hide();Check(!pump.Enabled,"hide again");
   }finally{m.Stop();}
  }
 }
 [STAThread]static int Main(string[] args){
  try{
   if(args.Length==1&&args[0]=="app-server")return Simulator();
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(args.Length>0){output=args[0];Directory.CreateDirectory(output);}
   string wav=Path.Combine(Path.GetTempPath(),"rm-audio-"+Guid.NewGuid().ToString("N")+".wav");
   try{
    using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("levelup.wav"))
    using(var br=new BinaryReader(stream)){
     var bytes=Tone.Normalize(br.ReadBytes((int)stream.Length));
     Check(Tone.Scale(bytes,100).SequenceEqual(bytes),"full volume");
     Check(Tone.Scale(bytes,0).Skip(44).All(x=>x==0),"mute");
     var half=Tone.Scale(bytes,50);
     Check(Enumerable.Range(0,1000).All(i=>BitConverter.ToInt16(half,44+i*2)==BitConverter.ToInt16(bytes,44+i*2)/2),"half");
     Tone.Store(wav,bytes);Tone.Store(wav,bytes);
     Check(Tone.Read(wav).SequenceEqual(bytes),"wav copy");
     bytes[16]=255;bytes[17]=255;bytes[18]=255;bytes[19]=127;
     try{Tone.Normalize(bytes);throw new Exception("malformed header");}catch(InvalidDataException){}
    }
   }finally{if(File.Exists(wav))File.Delete(wav);}
   var sound=new CompletionState();
   Check(!sound.Observe(1,0)&&!sound.Observe(0,500)&&!sound.Observe(0,1499)&&!sound.Observe(1,1900),"pause");
   Check(!sound.Observe(0,5000)&&!sound.Observe(-1,7000)&&!sound.Observe(0,7500)&&!sound.Observe(0,8499)&&sound.Observe(0,8500)&&!sound.Observe(0,13000),"once");
   Check(!sound.Observe(1,14000)&&!sound.Observe(0,14500)&&!sound.Observe(0,25000),"resume after sleep");
   using(var audio=new System.Media.SoundPlayer(Assembly.GetExecutingAssembly().GetManifestResourceStream("levelup.wav"))){audio.Load();Check(audio.IsLoadCompleted,"audio");}
   var old=new Settings();old.Texts["n.used"]=new Letter{Pattern="已用 {已用}",Bold=true};
   old.EnsureStyles();Check(old.Texts["n.used"].Pattern=="已用{已用}"&&old.Texts["n.used"].Bold,"spacing migration");
   old.Texts["phrases"]=new Letter{Pattern="坏了，用户彻底怒了｜龙哥就是龙！｜我是不能同时当你的妈妈、老婆和女仆的｜吃什么｜我很可爱，请给我tokennnnnnnnnnnnnnnnnnnnnnn",Bold=true};
   old.EnsureStyles();
   Check(old.Get("phrases").Pattern==Words.Index["phrases"].Default.Pattern&&old.Get("phrases").Bold,"previous phrases migrate");
   old.Texts["phrases"].Pattern="保留自定义｜其他短句";old.EnsureStyles();
   Check(old.Get("phrases").Pattern=="保留自定义｜其他短句","keep custom phrases");
   old.Texts["phrases"].Pattern=String.Join("｜",Enumerable.Repeat("x",257));
   old.Follow=null;old.Free=new Position{X=double.NaN};old.WatchFolder=null;old.EnsureStyles();
   Check(!old.Texts.ContainsKey("phrases")&&old.Follow.Ok()&&old.Free.Ok()&&old.WatchFolder=="","damaged preferences isolated");
   var closing=Meter.Example(new Settings());closing.Dispose();closing.Dispose();
   Check(Get<bool>(closing,"finished"),"disposing form stops background work");
   TraceFeatures();ProjectAndMenus();BuddyFeatures();SoundFeatures();MonitorFeatures();EditorFeatures();Bounce();PreRelease();Background();Focus();Data();Integration();Scenes();if(output!=null)Animation();Console.WriteLine("PASS "+assertions+" assertions. "+BuildInfo.Title);return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
