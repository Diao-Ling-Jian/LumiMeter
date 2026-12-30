using System;
using System.IO;
using System.Linq;
using System.Media;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using LumiMeter;

static partial class Smoke {
 static ToolStripItemCollection Sub(ToolStripItemCollection items,string name){
  return ((ToolStripMenuItem)items[name]).DropDownItems;
 }
 static VolumeSlider SliderFor(ToolStripItemCollection items,string name){
  return (VolumeSlider)((ToolStripControlHost)Sub(items,name)[0]).Control;
 }
 static void SoundFeatures(){
  var json=new JavaScriptSerializer();
  var cfg=json.Deserialize<Settings>(@"{""SoundVolume"":27,""UseImportedSound"":true,""CompletionSound"":false}");
  using(var m=Meter.Example(cfg)){
   Check(!cfg.CompletionSound&&cfg.UseImportedSound&&cfg.PressTone.Volume==27&&cfg.ImpactTone.Volume==27,"migrate shared volume");
   var task=Get<SoundClip>(m,"taskAudio");
   var press=Get<SoundClip>(m,"pressAudio");
   var impact=Get<SoundClip>(m,"impactAudio");
   Check(new[]{task.PathName,press.PathName,impact.PathName}.Distinct().Count()==3&&
    Path.GetFileName(task.PathName)=="completion.wav","separate imports keep task file");
   var wave=Tone.Impact();
   Check(Tone.Normalize(wave).SequenceEqual(wave)&&wave.Skip(44).Any(x=>x!=0),"built-in impact");
   Check(task.Play(true)==0&&task.Play(true,true)>0,"task mute and explicit audition");
   Run(m,"PlayImpact");
   var original=Get<SoundPlayer>(impact,"player");
   Check(((MemoryStream)original.Stream).ToArray().SequenceEqual(Tone.Scale(wave,27)),"impact playback at selected level");
   Run(m,"PlayImpact");Check(original==Get<SoundPlayer>(impact,"player"),"reuse impact buffer");
   press.Select(wave);impact.Select(Tone.Resource("Lumi.wav"));
   Run(m,"BuildMenu");
   var menu=Get<ContextMenuStrip>(m,"menu").Items;
   var sounds=Sub(menu,"声音");
   var pressMenu=Sub(sounds,"龙娘按压");
   var impactMenu=Sub(sounds,"龙娘冲击");
   var taskMenu=Sub(sounds,"任务提示");
   foreach(var selection in new[]{pressMenu,impactMenu,taskMenu})
    Check(selection["导入…"]!=null&&selection["默认"]!=null&&selection["已导入的声音"]!=null&&selection["试听"]!=null,"channel actions");
   SliderFor(pressMenu,"音量").Value=35;
   SliderFor(impactMenu,"音量").Value=18;
   SliderFor(taskMenu,"音量").Value=72;
   Check(cfg.SoundVolume==72&&cfg.PressTone.Volume==35&&cfg.ImpactTone.Volume==18,"independent levels");
   Run(m,"PlayPress");
   var sample=Get<SoundPlayer>(press,"player");
   Check(((MemoryStream)sample.Stream).ToArray().SequenceEqual(Tone.Scale(wave,35)),"press plays imported PCM");
   impactMenu["默认"].PerformClick();
   Check(!cfg.ImpactTone.Imported&&cfg.PressTone.Imported&&cfg.UseImportedSound,"default is per channel");
   pressMenu["启用声音"].PerformClick();taskMenu["启用声音"].PerformClick();
   Check(cfg.CompletionSound&&!cfg.PressTone.Enabled&&cfg.ImpactTone.Enabled&&press.Play(true)==0,"independent mutes");
   Run(m,"PlayTask");Run(m,"PlayImpact");
   Check(Get<SoundClip>(m,"playing")==task,"automatic impacts do not interrupt task notifications");
   impactMenu["试听"].PerformClick();Run(m,"PlayPress");
   Check(Get<SoundClip>(m,"playing")==impact,"explicit audition takes priority");
   var physics=Sub(Sub(menu,"动效"),"龙娘冲击");
   Check(cfg.BuddyImpact&&cfg.ImpactLoss==54,"impact defaults");
   var magnets=Sub(physics,"磁吸");
   Check(!cfg.MagnetFlight,"flight capture opt in");
   magnets["弹射过程复原"].PerformClick();
   var magnet=(VolumeSlider)((ToolStripControlHost)magnets["磁吸强度"]).Control;
   Check(magnet.Value==50&&cfg.MagnetStrength==50,"original magnet default");
   magnet.Value=83;
   Check(cfg.MagnetStrength==83&&cfg.ImpactLoss==54,"independent magnet slider");
   var slider=SliderFor(physics,"碰撞能量损耗");
   slider.Value=-1;
   Check(cfg.ImpactLoss==0&&physics["碰撞能量损耗"].Text.EndsWith("0%"),"lossless endpoint");
   slider.Value=101;
   Check(cfg.ImpactLoss==100&&cfg.ImpactTone.Volume==18,"full loss distinct from volume");
   physics["启用龙娘冲击"].PerformClick();
   var copy=json.Deserialize<Settings>(json.Serialize(cfg));copy.CheckEffects();
   Check(copy.MagnetFlight&&copy.MagnetStrength==83&&!copy.BuddyImpact&&copy.ImpactLoss==100&&copy.ImpactTone.Volume==18&&!copy.ImpactTone.Imported&&copy.ImpactTone.Enabled&&
    copy.PressTone.Imported&&copy.PressTone.Volume==35&&!copy.PressTone.Enabled&&
    copy.CompletionSound&&copy.UseImportedSound&&copy.SoundVolume==72,"save all effects options");
   copy.MagnetStrength=150;copy.ImpactLoss=-10;copy.ImpactTone=null;copy.PressTone.Volume=999;copy.CheckEffects();
   Check(copy.MagnetStrength==100&&copy.ImpactLoss==0&&copy.ImpactTone.Volume==72&&copy.PressTone.Volume==100,"invalid channel isolated");
   cfg.English=true;Run(m,"BuildMenu");
   Check(menu["声音"].Text=="Sound"&&Sub(menu,"声音")["任务提示"].Text=="Task alert"&&
    Sub(Sub(menu,"动效"),"龙娘冲击")["碰撞能量损耗"].Text=="Collision energy loss   100%","English sound and impact options");
   var label=typeof(Meter).GetMethod("TraceLabel",flags);
   Check((string)label.Invoke(m,new object[]{"窗口 LumiMeter 开始"})=="Window LumiMeter started"&&
    (string)label.Invoke(m,new object[]{"窗口 项目未知 结束"})=="Window Unknown project finished","translated project labels");
  }
 }
}
