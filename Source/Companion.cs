using System;
using System.IO;
using System.Media;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace LumiMeter {
partial class Meter {
 static readonly RectangleF Portrait=new RectangleF(9,5,45,45);
 static readonly Bitmap Art=LoadPortrait();
 static Bitmap LoadPortrait(){
  using(var stream=typeof(Meter).Assembly.GetManifestResourceStream("Buddy.png"))
  using(var original=new Bitmap(stream)){
   var result=new Bitmap(192,192);
   using(var g=Graphics.FromImage(result)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.DrawImage(original,0,0,192,192);
   }
   return result;
  }
 }
 bool buddyDown;
 // Exact damped spring solution. Preserve velocity when reversing mid-bounce.
 double lastPose,holdUntil,squash,speed;
 internal RectangleF Pose(double now){
  if(now<lastPose){lastPose=now;squash=speed=holdUntil=0;}
  if(lastPose<holdUntil){
   Advance(Math.Min(holdUntil,now)-lastPose,1);
   lastPose=Math.Min(holdUntil,now);
  }
  Advance(now-lastPose,buddyDown?1:0);
  lastPose=now;
  float q=(float)Math.Max(-.36,Math.Min(1.25,squash));
  return new RectangleF(Portrait.X-2.3f*q,Portrait.Y+10*q,Portrait.Width+4.6f*q,Portrait.Height-10*q);
 }
 void Advance(double dt,double target){
  if(dt<=0)return;
  double decay=target>0?23:11,omega=target>0?34:28;
  double a=squash-target,b=(speed+decay*a)/omega;
  double c=Math.Cos(omega*dt),s=Math.Sin(omega*dt),e=Math.Exp(-decay*dt);
  double offset=e*(a*c+b*s);
  squash=target+offset;
  speed=omega*e*(b*c-a*s)-decay*offset;
 }
 SoundPlayer voice;
 int voiceLevel=-1;
 bool OverBuddy(Point point){return !cfg.BackgroundOnly&&cfg.Mode>=2&&Portrait.Contains(point.X/scale,point.Y/scale);}
 void Buddy(Graphics g){
  var state=g.Save();
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  g.DrawImage(Art,Pose(clock.Elapsed.TotalSeconds));
  g.Restore(state);
 }
 void PressBuddy(){
  double now=clock.Elapsed.TotalSeconds;Pose(now);holdUntil=now+.066;
  buddyDown=true;Cursor=Cursors.Default;Capture=true;Invalidate();
  if(cfg.SoundVolume==0)return;
  try{
   if(voice==null||voiceLevel!=cfg.SoundVolume){
    if(voice!=null)voice.Dispose();
    using(var input=new BinaryReader(typeof(Meter).Assembly.GetManifestResourceStream("Lumi.wav"))){
     var bytes=input.ReadBytes((int)input.BaseStream.Length);
     voice=new SoundPlayer(new MemoryStream(CompletionWatch.Scale(bytes,cfg.SoundVolume),false));
     voiceLevel=cfg.SoundVolume;
    }
   }
   if(!Sample)voice.Play();
  }catch(Exception){if(voice!=null)voice.Dispose();voice=null;}
 }
 void ReleaseBuddy(){
  if(!buddyDown)return;
  Pose(clock.Elapsed.TotalSeconds);buddyDown=false;Capture=false;Invalidate();
 }
 string lastPattern;
 string[] lines;
 double lineStart;
 internal static string[] SplitLines(string s){
  if(s.StartsWith("\n",StringComparison.Ordinal))return s.Split('\n').Select(x=>x.Trim()).Where(x=>x.Length>0).ToArray();
  return s.Split('|','｜','\r','\n').Select(x=>x.Trim()).Where(x=>x.Length>0).ToArray();
 }
 bool ShowLines{get{return Fresh&&Highlight!="sync";}}
 void ScrollLines(Graphics g){
  var box=new RectangleF(198,246,168,36);
  if(regions!=null)regions["phrases"]=box;
  var style=cfg.Get("phrases");
  double now=previewTime??clock.Elapsed.TotalSeconds;
  if(style.Pattern!=lastPattern){
   lastPattern=style.Pattern;lines=SplitLines(lastPattern);lineStart=now;
  }
  if(lines.Length==0)return;
  double t=Math.Max(0,now-lineStart);
  int index=(int)(t/5)%lines.Length;
  float u=lines.Length<2?0:(float)Math.Max(0,(t%5-4.35)/.65);
  u=u*u*(3-2*u);
  var state=g.Save();
  g.SetClip(box,CombineMode.Intersect);
  box.Y-=36*u;
  InkText(g,style,lines[index],box,hint,2);
  if(u>0){
   box.Y+=36;
   InkText(g,style,lines[(index+1)%lines.Length],box,hint,2);
  }
  g.Restore(state);
 }
}
}
