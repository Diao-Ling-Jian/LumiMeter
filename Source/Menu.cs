using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Linq;
using System.Globalization;

namespace LumiMeter {
partial class Meter {
 ToolStripMenuItem Item(ToolStripItemCollection items,string title,Action act=null,bool selected=false){
  var it=new ToolStripMenuItem(T(title)){Name=title,Checked=selected};
  if(act!=null)it.Click+=(s,e)=>act();items.Add(it);return it;
 }
 void PeriodItems(ToolStripItemCollection items,bool simple){
  for(int index=0;index<3;index++){
   int k=index;
   if(k<2&&Single!=-1&&Single!=k)continue;
   Item(items,k==2?"剩余比例较少的一项":Period(k)+T("额度"),()=>{
    if(simple){cfg.Period=k;cfg.Mode=0;cfg.BackgroundOnly=false;}else cfg.NormalPeriod=k;
    Apply();
   },(simple?cfg.Period:cfg.NormalPeriod)==k);
  }
 }
 static void ClearItems(ToolStripItemCollection items){
  while(items.Count>0){var old=items[0];items.RemoveAt(0);old.Dispose();}
 }
 void FillThemes(ToolStripItemCollection colors){
  ClearItems(colors);
  CheckTheme();
  foreach(int value in new[]{1,0,2,3}){
   int k=value;if(k==0&&!PolarNight)continue;
   Item(colors,new[]{"极夜","经典","青松","星空"}[k],()=>{cfg.Theme=k;Apply();},activeTheme==k);
  }
 }
 void BuildMenu(){
  var m=menu.Items;
  ClearItems(m);
  var modes=Item(m,"模式").DropDownItems;
  var simple=Item(modes,"简约",null,cfg.Mode==0).DropDownItems;
  Item(modes,"正常",()=>ShowMode(1),cfg.Mode==1);
  Item(modes,"精彩",()=>ShowMode(2),cfg.Mode>=2);
  PeriodItems(simple,true);
  var palette=Item(m,"配色");
  FillThemes(palette.DropDownItems);
  palette.DropDownOpening+=(s,e)=>{
   if(palette.DropDownItems.Count!=(PolarNight?4:3)){
    FillThemes(palette.DropDownItems);
    var renderer=menu.Renderer as DesktopMenu;
    if(renderer!=null)renderer.Style(palette.DropDown,menu.Font,false);
   }
  };
  var style=Item(m,"位置").DropDownItems;
  Item(style,"独立置顶预览",SwitchPreview,preview);
  Item(style,"贴近边缘时吸附",()=>{cfg.Snap=!cfg.Snap;Save();},cfg.Snap);
  Item(style,"锁定位置",()=>{cfg.Lock=!cfg.Lock;Save();},cfg.Lock);
  Item(style,"回到右上方",()=>{if(preview)cfg.Free=new Position();else cfg.Follow=new Position();cfg.Lock=false;Apply();});
  Item(style,"3秒后绑定前台窗口",()=>{
   preview=false;bindTime=DateTime.UtcNow.AddSeconds(3);
   Notice(T("绑定窗口"),T("请在3秒内切换到 ChatGPT。"));
  });
  Item(style,"恢复自动识别 ChatGPT",()=>{preview=false;bound=lastSeen=IntPtr.Zero;bindTime=DateTime.MinValue;});
  var effects=Item(m,"动效").DropDownItems;
  var frames=Item(effects,"帧率").DropDownItems;
  Item(effects,"背景突出",()=>{cfg.BackgroundOnly=!cfg.BackgroundOnly;Apply();},cfg.BackgroundOnly);
  foreach(int value in FramePump.Rates){
   int rate=value;
   Item(frames,rate+" FPS",()=>{cfg.AnimationFps=rate;flow.Rate=rate;Save();},cfg.AnimationFps==rate);
  }
  m.Add(new ToolStripSeparator());
  var focus=Item(m,focusEnd>DateTime.UtcNow?T("专注中   ")+FocusClock():"专注计时").DropDownItems;
  foreach(int minutes in new[]{15,25,45,60}){int n=minutes;Item(focus,n+T("分钟"),()=>FocusTimer(n));}
  Item(focus,"自定义…",CustomFocus);
  if(focusEnd>DateTime.UtcNow)Item(focus,"结束计时",()=>FocusTimer(0));
  var notifications=Item(m,"提示").DropDownItems;
  var sound=Item(notifications,"提示音").DropDownItems;
  Item(sound,"启用提示音",()=>{cfg.CompletionSound=!cfg.CompletionSound;completion.MutePending();Save();},cfg.CompletionSound);
  sound.Add(new ToolStripSeparator());
  Item(sound,"默认",()=>SelectSound(false),!cfg.UseImportedSound);
  if(cfg.UseImportedSound||(!Sample&&File.Exists(Tone.PathName)))
   Item(sound,"已导入的提示音",()=>SelectSound(true),cfg.UseImportedSound);
  Item(sound,"导入…",ImportSound);
  sound.Add(new ToolStripSeparator());
  var volume=Item(sound,T("音量   ")+cfg.SoundVolume+"%");
  var slider=new VolumeSlider(cfg.SoundVolume,Pale){AccessibleName=T("提示音音量"),Size=new Size(Pixels(184),Pixels(34))};
  slider.ValueChanged+=(o,e)=>{
   cfg.SoundVolume=slider.Value;completion.Volume=slider.Value;volume.Text=T("音量   ")+slider.Value+"%";
  };
  var popup=(ToolStripDropDownMenu)volume.DropDown;
  popup.ShowImageMargin=false;popup.ShowCheckMargin=false;
  volume.DropDownItems.Add(new ToolStripControlHost(slider){AutoSize=false,Size=slider.Size,Margin=Padding.Empty});
  volume.DropDownClosed+=(o,e)=>Save();
  Item(sound,"试听",()=>completion.Play());
  var alerts=Item(notifications,"额度提醒").DropDownItems;
  Item(alerts,"检测到重置时通知",()=>{cfg.ResetNotice=!cfg.ResetNotice;Save();},cfg.ResetNotice);
  foreach(int value in new[]{30,20,10,5,0}){int n=value;Item(alerts,n>0?T("降至")+n+T("%时通知"):"关闭低额度通知",()=>{cfg.Alert=n;Save();},cfg.Alert==n);}
  var data=Item(m,"数据").DropDownItems;
  Item(data,"官方在线查询",()=>{cfg.Online=!cfg.Online;ClearData();Save();},cfg.Online);
  Item(data,"本地记录（额度后备与任务事件）",()=>{cfg.Local=!cfg.Local;StopFeed();completion.Reset();trace.Clear();traceOffset=0;generation++;log=null;nextLog=DateTime.MinValue;Save();InvalidateContent();},cfg.Local);
  Item(data,"手动填写剩余百分比",Manual,hand!=null);
  Item(data,"恢复内置组件",()=>{cfg.ChosenExe="";cli=DesktopCli.Bundled();processCli=null;ClearData();Save();},String.IsNullOrEmpty(cfg.ChosenExe));
  var normalPeriod=Item(data,"单仪表盘周期").DropDownItems;
  PeriodItems(normalPeriod,false);
  var refresh=Item(m,"刷新").DropDownItems;
  foreach(int sec in new[]{10,20,60}){int n=sec;Item(refresh,T("前台每")+n+T("秒查询"),()=>{cfg.Interval=n;nextRead=DateTime.MinValue;Save();InvalidateContent();},cfg.Interval==n);}
  refresh.Add(new ToolStripSeparator());
  Item(refresh,hand==null?"立即刷新":"立即刷新（退出手动）",RefreshNow);
  var folderMenu=Item(data,"文件监控").DropDownItems;
  Item(folderMenu,"监听工作目录",()=>{cfg.WatchFiles=!cfg.WatchFiles;if(cfg.WatchFiles)cfg.Local=true;StopFolder();Save();InvalidateContent();},cfg.Local&&cfg.WatchFiles);
  Item(folderMenu,"选择工作目录…",PickFolder);
  Item(folderMenu,"恢复自动选择",()=>{cfg.WatchFolder="";automatic=null;StopFolder();Save();InvalidateContent();});
  folderMenu.Add(new ToolStripMenuItem(FolderPath==""?T("尚未选择目录"):FolderPath){Enabled=false});
  Item(data,"选择官方 codex.exe…",PickCli);
  Item(data,"切换账号后重新连接",ClearData);

  bool enabled=StartupLink.Enabled;
  Item(m,"登录待命",()=>{
   if(!StartupLink.Set(!enabled,StartupLink.PathName))MessageBox.Show(T("无法更改启动文件夹。可按 Win + R 输入 shell:startup，手动添加或移除LumiMeter快捷方式。"),"LumiMeter");
   else {Notice(T("登录待命"),enabled?T("已关闭。下次需要手动打开 LumiMeter。"):T("退出后由 LumiStandby 等待 GPT 启动或重启。"));}
  },enabled);
  m.Add(new ToolStripSeparator());
  Item(m,"编辑",EditSurface);
  Item(m,"连接详情",Diagnostics);
  Item(m,"退出 LumiMeter",()=>{
   if(StartupLink.Enabled)try{ExitWatch.Arm();}
   catch(Exception){
    if(MessageBox.Show(T("待命启动失败。请检查同目录的 LumiStandby.exe。仍要退出吗？"),"LumiMeter",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
   }
   Application.Exit();
  });
  new DesktopMenu(!Pale).Style(menu,Font,true);
  popup.Padding=new Padding(Pixels(3),Pixels(4),Pixels(3),Pixels(4));
 }
 void PickFolder(){
  modal=true;
  try{
   using(var dlg=new FolderBrowserDialog{Description=T("选择工作目录。访问和修改可能来自其他应用，记录只保存在内存中。"),SelectedPath=FolderPath,ShowNewFolderButton=false}){
    if(dlg.ShowDialog()!=DialogResult.OK)return;
    string folder=dlg.SelectedPath;
    if(folder==Path.GetPathRoot(folder)){MessageBox.Show(T("请选择具体的工作文件夹。"),BuildInfo.Title);return;}
    StopFolder();cfg.WatchFolder=folder;cfg.WatchFiles=cfg.Local=true;trace.Clear();traceOffset=0;Save();PollFolder();InvalidateContent();
   }
  }finally{modal=false;}
 }
 void PickCli(){
  modal=true;
  try{using(var dlg=new OpenFileDialog{Title=T("仅选择来自 OpenAI 的可信 codex.exe"),Filter=T("Codex 官方组件|codex.exe"),CheckFileExists=true}){
   if(dlg.ShowDialog()!=DialogResult.OK||!String.Equals(Path.GetFileName(dlg.FileName),"codex.exe",StringComparison.OrdinalIgnoreCase))return;
   if(MessageBox.Show(T("LumiMeter将使用所选组件查询额度。请仅在确认来自 OpenAI 时继续。\n\n")+dlg.FileName,T("选择官方组件"),MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return;
   cfg.ChosenExe=dlg.FileName;ClearData();Save();
  }}finally{modal=false;}
 }
}
}


