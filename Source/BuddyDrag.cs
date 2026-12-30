using System;
using System.Drawing;
using System.Windows.Forms;

namespace LumiMeter {
// Resolve the destination every frame in case the attached panel moves.
sealed class BuddyReturn {
 readonly Point from;
 readonly double start,duration;
 internal static double Radius(int strength){return 6+.36*strength;}
 internal BuddyReturn(Point at,Point home,int side,double now,int strength=50){
  from=at;start=now;
  double dx=at.X-home.X,dy=at.Y-home.Y;
  duration=(.20+Math.Min(.26,.012*Math.Sqrt(dx*dx+dy*dy)/side))/(.5+strength*.01);
 }
 internal bool Tick(double now,Point home,out Point next){
  double t=Math.Max(0,(now-start)/duration);
  if(t>=1){next=home;return false;}
  double ease=t*t*(3-2*t);
  next=new Point(from.X+(int)Math.Round((home.X-from.X)*ease),from.Y+(int)Math.Round((home.Y-from.Y)*ease));
  return true;
 }
}
partial class Meter {
 BuddyWindow sprite;
 BuddyMotion flight;
 BuddyReturn magnet;
 bool leftHome,showMagnet;
 void MagnetRing(Graphics g,float x,float y){
  float r=(float)SnapRadius;
  using(var fill=new SolidBrush(Color.FromArgb(48,40,200,172)))
  using(var outline=new Pen(Color.FromArgb(210,15,65,75),3))
  using(var edge=new Pen(Color.FromArgb(100,245,210),1.5f)){
   g.FillEllipse(fill,x-r,y-r,2*r,2*r);
   g.DrawEllipse(outline,x-r,y-r,2*r,2*r);
   g.DrawEllipse(edge,x-r,y-r,2*r,2*r);
  }
 }
 Point grab,previousPointer;
 double previousTime,throwX,throwY,nextImpact;
 IntPtr flightHost;
 Rectangle flightDesk;
 Point BuddyHome{get{return PointToScreen(new Point(Pixels(Portrait.X),Pixels(Portrait.Y)));}}
 double SnapRadius{get{return BuddyReturn.Radius(cfg.MagnetStrength);}}
 double HomeDistance(Point at){
  Point home=BuddyHome;
  double dx=at.X-home.X,dy=at.Y-home.Y;
  return Math.Sqrt(dx*dx+dy*dy)/scale;
 }
 void GrabBuddy(Point point,Point offset){
  flight=null;magnet=null;grab=offset;previousPointer=point;
  leftHome=sprite!=null&&HomeDistance(sprite.Location)>=SnapRadius+10;
  previousTime=clock.Elapsed.TotalSeconds;throwX=throwY=0;
 }
 void DragBuddy(Point point){
  if(!cfg.BuddyImpact)return;
  int dx=point.X-previousPointer.X,dy=point.Y-previousPointer.Y;
  if(dx==0&&dy==0)return;
  if(sprite==null&&Math.Abs(dx)+Math.Abs(dy)<Pixels(5))return;
  double now=clock.Elapsed.TotalSeconds;
  double dt=Math.Max(.006,now-previousTime);
  double weight=Math.Exp(-dt/.035);
  throwX=weight*throwX+(1-weight)*dx/Math.Min(dt,.075);
  throwY=weight*throwY+(1-weight)*dy/Math.Min(dt,.075);
  previousPointer=point;previousTime=now;
  var at=new Point(point.X-grab.X,point.Y-grab.Y);
  // Arm only after leaving the portrait so the initial drag can escape.
  double distance=HomeDistance(at);
  if(distance>=SnapRadius+10)leftHome=true;
  if(sprite!=null&&leftHome&&distance<=SnapRadius){ReturnBuddy();return;}
  if(sprite!=null){sprite.Location=at;return;}
  var window=new BuddyWindow();
  window.MouseDown+=(s,e)=>{
   if(e.Button!=MouseButtons.Left||modal||!cfg.BuddyImpact)return;
   GrabBuddy(window.PointToScreen(e.Location),e.Location);
   buddyDown=true;window.Capture=true;PlayPress();
  };
  window.MouseMove+=(s,e)=>{if(buddyDown)DragBuddy(window.PointToScreen(e.Location));};
  window.MouseUp+=(s,e)=>{if(buddyDown&&e.Button==MouseButtons.Left)ThrowBuddy(window.PointToScreen(e.Location));};
  window.MouseCaptureChanged+=(s,e)=>{if(!window.Capture&&buddyDown&&sprite==window)DockBuddy();};
  try{
   if(!window.Open(this,Art,Pixels(45),at)||!buddyDown)return;
   sprite=window;Invalidate();
  }catch(System.ComponentModel.Win32Exception){ReleaseBuddy();}
  finally{if(sprite!=window)window.Dispose();}
 }
 IntPtr BuddyHost(Point point){
  if(!preview)return host;
  string ignored;
  var active=Native.GetForegroundWindow();
  if(Native.Match(active,out ignored)&&!Native.Frame(active).IsEmpty)return active;
  if(!Native.Frame(host).IsEmpty&&(host==bound||Native.Match(host,out ignored)))return host;
  IntPtr candidate=IntPtr.Zero;
  try{
   foreach(var h in Native.Hosts()){
    var frame=Native.Frame(h);
    if(frame.Width<120||frame.Height<60)continue;
    if(frame.Contains(point))return h;
    if(candidate==IntPtr.Zero&&frame.IntersectsWith(flightDesk))candidate=h;
   }
  }catch(System.ComponentModel.Win32Exception){}
  return candidate;
 }
 void ThrowBuddy(Point point){
  DragBuddy(point);
  ReleaseBuddy();
  if(sprite==null||magnet!=null)return;
  if(!cfg.BuddyImpact||HomeDistance(sprite.Location)<=SnapRadius){ReturnBuddy();return;}
  sprite.Capture=false;
  flightDesk=Screen.FromPoint(point).WorkingArea;
  flightHost=BuddyHost(point);
  var frame=Native.Frame(flightHost);
  double now=clock.Elapsed.TotalSeconds;
  double fade=Math.Max(0,1-(now-previousTime)/.1);
  flight=new BuddyMotion(sprite.Location,sprite.Width,frame.Contains(point),throwX*fade,throwY*fade,now);
  AnimateBuddy();
 }
 void ReturnBuddy(){
  flight=null;
  ReleaseBuddy();sprite.Capture=false;
  magnet=new BuddyReturn(sprite.Location,BuddyHome,sprite.Width,clock.Elapsed.TotalSeconds,cfg.MagnetStrength);
 }
 void AnimateBuddy(){
  if(sprite==null)return;
  if(!cfg.BuddyImpact&&magnet==null)ReturnBuddy();
  double now=clock.Elapsed.TotalSeconds;
  Point next;
  if(magnet!=null){
   if(!magnet.Tick(now,BuddyHome,out next)){DockBuddy();return;}
  }else{
   if(flight==null)return;
   if(!flight.Tick(now,flightDesk,Native.Frame(flightHost),cfg.ImpactLoss,
      cfg.MagnetFlight?BuddyHome:Point.Empty,cfg.MagnetFlight?SnapRadius*scale:0)){ReturnBuddy();return;}
   if(flight.Captured){sprite.Location=flight.Location;ReturnBuddy();return;}
   if(flight.Impact&&now>=nextImpact){nextImpact=now+.08;PlayImpact();}
   next=flight.Location;
  }
  if(sprite.Location!=next)sprite.Location=next;
 }
 void DockBuddy(){
  flight=null;magnet=null;
  var window=sprite;sprite=null;
  ReleaseBuddy();
  if(window!=null){window.Dispose();Invalidate();}
 }
}
}
