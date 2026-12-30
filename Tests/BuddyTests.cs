using System;
using System.Drawing;
using System.Windows.Forms;
using LumiMeter;

static partial class Smoke {
 static void BuddyFeatures(){
  var desk=new Rectangle(0,0,900,585);
  var frame=new Rectangle(300,90,420,390);
  // Drop through 400 px. The first rebound height directly measures
  // retained energy, independent of the selected animation cadence.
  foreach(int hz in FramePump.Rates)foreach(int loss in new[]{0,25,54,75,99}){
   var fall=new BuddyMotion(new Point(100,140),45,false,0,0,0);
   int peak=540,hits=0;
   for(int i=1;i<=2*hz;i++){
    fall.Tick(i/(double)hz,desk,frame,loss);
    if(fall.Impact&&++hits==2)break;
    if(hits==1)peak=Math.Min(peak,fall.Location.Y);
   }
   Check(hits==2&&Math.Abs(peak-(140+4*loss))<=1,"rebound height "+loss+"% at "+hz);
  }
  foreach(bool inside in new[]{true,false}){
   var flight=new BuddyMotion(new Point(inside?350:80,150),45,inside,2800,-900,0);
   int hits=0;
   for(int i=1;i<=90*60;i++){
    if(!flight.Tick(i/60.0,desk,frame,0))throw new Exception("lossless throw stopped");
    var bounds=new Rectangle(flight.Location,new Size(45,45));
    if(!desk.Contains(bounds)||(inside?!frame.Contains(bounds):frame.IntersectsWith(bounds)))throw new Exception("lossless throw crossed frame");
    if(i>80*60&&flight.Impact)hits++;
   }
   Check(hits>10,"lossless motion sustained");
  }
  var wall=new BuddyMotion(new Point(240,310),45,false,800,0,0);
  Check(wall.Tick(.05,desk,frame,100)&&wall.Impact&&wall.Location.X==255,"no reflection at full loss");
  Check(wall.Tick(.1,desk,frame,100)&&!wall.Impact&&wall.Location.X==255&&wall.Location.Y>310,"slide along wall");
  var floor=new BuddyMotion(new Point(100,530),45,false,900,800,0);
  Check(floor.Tick(.05,desk,frame,100)&&floor.Impact&&floor.Location.Y==540,"stop on landing");
  var stopped=floor.Location;
  Check(floor.Tick(3.049,desk,frame,100)&&!floor.Impact&&floor.Location==stopped&&!floor.Tick(3.051,desk,frame,100),"rest three seconds without repeated sound");
  var dropped=new BuddyMotion(new Point(100,540),45,false,800,0,0);
  Check(dropped.Tick(.1,desk,frame,100)&&dropped.Location.X==100,"full loss on ground release");
  Check(dropped.Tick(.2,desk,frame,0)&&dropped.Location.Y<540,"switch to lossless at rest");
  var gap=new BuddyMotion(new Point(100,0),45,true,0,0,0);
  Check(gap.Tick(.1,desk,new Rectangle(0,0,600,45),0)&&gap.Location.X>100,"lossless narrow gap");
  foreach(int rate in FramePump.Rates)foreach(int miss in new[]{0,15,35,50,125,127})foreach(int strength in new[]{0,50,100}){
   var shot=new BuddyMotion(new Point(60,150),45,false,3200,0,0);
   double radius=BuddyReturn.Radius(strength);
   for(int i=1;i<=rate/20&&!shot.Captured;i++)shot.Tick(i/(double)rate,desk,frame,0,new Point(120,150-miss),radius);
   Check(shot.Captured==(miss<radius),"flight radius at "+rate);
  }
  var home=new Point(9,5);
  Check(BuddyReturn.Radius(0)==6&&BuddyReturn.Radius(50)==24&&BuddyReturn.Radius(100)==126,"magnet radii");
  for(int strength=1;strength<=100;strength++)
   Check(BuddyReturn.Radius(strength)>BuddyReturn.Radius(strength-1),"magnet grows at "+strength);
  foreach(float scale in new[]{1f,1.5f,2f,3f}){
   var near=new Point((int)(40*scale),0);
   Check(BuddyReturn.OutwardThrow(near,Point.Empty,scale,500*scale,0)&&
    !BuddyReturn.OutwardThrow(near,Point.Empty,scale,-500*scale,0)&&
    !BuddyReturn.OutwardThrow(near,Point.Empty,scale,100*scale,0)&&
    !BuddyReturn.OutwardThrow(new Point((int)(24*scale),0),Point.Empty,scale,900*scale,0),"outward flick or docking at "+scale);
  }
  var toss=new BuddyMotion(new Point(130,150),45,false,3200,0,0,true);
  var origin=new Point(100,150);
  Check(toss.Tick(.02,desk,frame,0,origin,126)&&!toss.Captured&&toss.Location.X<226,"launch inside extended range");
  Check(toss.Tick(.035,desk,frame,0,origin,126)&&!toss.Captured&&toss.Location.X>226,"exit extended range");
  Check(toss.Tick(.06,desk,frame,0,origin,126)&&toss.Captured,"capture on re-entry");
  var shortToss=new BuddyMotion(new Point(200,150),45,false,3200,0,0,true);
  Check(shortToss.Tick(.02,desk,frame,0,new Point(170,150),126)&&shortToss.Captured,"rebound inside extended range");
  // Both ends of a single step are outside the magnet, only the contact is inside.
  foreach(var velocity in new[]{new Point(3200,0),new Point(0,3200),new Point(2200,2200)}){
   var start=new Point(849,534);
   var target=new Point(velocity.X==0?849:859,velocity.Y==0?534:544);
   var fastBounce=new BuddyMotion(start,45,false,velocity.X,velocity.Y,0);
   Check(fastBounce.Tick(1.0/240,desk,frame,0,target,6)&&fastBounce.Captured,"capture at wall or corner "+velocity);
  }
  Point slow,normal,fast;
  var far=new Point(450,0);
  new BuddyReturn(far,Point.Empty,45,0,0).Tick(.1,Point.Empty,out slow);
  new BuddyReturn(far,Point.Empty,45,0,50).Tick(.1,Point.Empty,out normal);
  new BuddyReturn(far,Point.Empty,45,0,100).Tick(.1,Point.Empty,out fast);
  Check(slow.X>normal.X&&normal.X>fast.X,"stronger magnet returns faster");
  var pull=new BuddyReturn(stopped,home,45,1);
  Point at;
  Check(pull.Tick(1,home,out at)&&at==stopped,"magnet starts at current location");
  Check(pull.Tick(1.12,home,out at)&&at.Y>home.Y&&at.Y<stopped.Y,"magnet draws intermediate frames");
  home.Offset(-80,20);
  Check(!pull.Tick(1.5,home,out at)&&at==home,"return follows panel");
  if(output==null)return;
  var settings=new Settings{Mode=2,BuddyImpact=false};
  using(var m=Meter.Example(settings)){
   m.StartPosition=FormStartPosition.Manual;m.Location=new Point(-4000,-4000);m.Opacity=0;m.Show();
   Mouse(m,0x201,25,20);Mouse(m,0x200,125,80);
   Check(Get<bool>(m,"buddyDown")&&Get<BuddyWindow>(m,"sprite")==null,"press only when disabled");
   Mouse(m,0x202,125,80);
   settings.BuddyImpact=true;
   Mouse(m,0x201,25,20);Mouse(m,0x200,125,80);Mouse(m,0x200,32,24);
   Check(!m.Capture&&!Get<bool>(m,"buddyDown")&&Get<BuddyReturn>(m,"magnet")!=null,"drag home engages magnet");
   Mouse(m,0x202,32,24);
   var window=Get<BuddyWindow>(m,"sprite");
   Set(m,"magnet",new BuddyReturn(window.Location,home,45,-1));
   Run(m,"AnimateBuddy");
   Check(window.IsDisposed&&Get<BuddyWindow>(m,"sprite")==null&&Get<BuddyMotion>(m,"flight")==null,"manual return closes sprite");
   settings.MagnetStrength=100;
   Mouse(m,0x201,25,20);Mouse(m,0x200,185,20);Mouse(m,0x200,152,20);
   Check(Get<bool>(m,"buddyDown")&&Get<BuddyReturn>(m,"magnet")==null,"manual return outside 126");
   Mouse(m,0x200,151,20);
   Check(!Get<bool>(m,"buddyDown")&&Get<BuddyReturn>(m,"magnet")!=null,"manual return at 126");
   Mouse(m,0x202,151,20);Run(m,"DockBuddy");
   settings.MagnetStrength=50;
   Mouse(m,0x201,25,20);Mouse(m,0x202,125,80);
   settings.BuddyImpact=false;Run(m,"AnimateBuddy");
   Check(Get<BuddyMotion>(m,"flight")==null&&Get<BuddyReturn>(m,"magnet")!=null,"turning off recalls in-flight buddy");
   m.Hide();
  }
 }
}
