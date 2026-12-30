using System;
using System.Drawing;
using System.Windows.Forms;

namespace LumiMeter {
partial class Meter {
 BuddyWindow sprite;
 BuddyMotion flight;
 Point grab,previousPointer;
 double previousTime,throwX,throwY;
 IntPtr flightHost;
 Rectangle flightDesk;
 void GrabBuddy(Point point,Point offset){
  flight=null;grab=offset;previousPointer=point;
  previousTime=clock.Elapsed.TotalSeconds;throwX=throwY=0;
 }
 void DragBuddy(Point point){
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
  if(sprite!=null){sprite.Location=at;return;}
  var window=new BuddyWindow();
  window.MouseDown+=(s,e)=>{
   if(e.Button!=MouseButtons.Left||modal)return;
   GrabBuddy(window.PointToScreen(e.Location),e.Location);
   buddyDown=true;window.Capture=true;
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
  if(sprite==null)return;
  sprite.Capture=false;
  flightDesk=Screen.FromPoint(point).WorkingArea;
  flightHost=BuddyHost(point);
  var frame=Native.Frame(flightHost);
  double now=clock.Elapsed.TotalSeconds;
  double fade=Math.Max(0,1-(now-previousTime)/.1);
  flight=new BuddyMotion(sprite.Location,sprite.Width,frame.Contains(point),throwX*fade,throwY*fade,now);
  AnimateBuddy();
 }
 void AnimateBuddy(){
  if(flight==null)return;
  var frame=Native.Frame(flightHost);
  if(!flight.Tick(clock.Elapsed.TotalSeconds,flightDesk,frame)){DockBuddy();return;}
  var next=flight.Location;
  if(sprite.Location!=next)sprite.Location=next;
 }
 void DockBuddy(){
  flight=null;
  var window=sprite;sprite=null;
  ReleaseBuddy();
  if(window!=null){window.Dispose();Invalidate();}
 }
}
}
