using System;
using System.Drawing;

namespace LumiMeter {
// All geometry is in physical screen pixels. Resolve the two axes separately so
// a fast throw cannot jump from one side of the host window to the other.
internal sealed class BuddyMotion {
 readonly int size;
 readonly double scale;
 internal readonly bool Inside;
 internal bool Impact{get;private set;}
 double x,y,vx,vy,last,rest=-1;
 internal Point Location{get{return new Point((int)Math.Round(x),(int)Math.Round(y));}}
 internal BuddyMotion(Point start,int side,bool inside,double dx,double dy,double now){
  size=side;scale=side/45.0;Inside=inside;
  x=start.X;y=start.Y;last=now;
  double limit=Math.Max(1,Math.Sqrt(dx*dx+dy*dy)/(3200*scale));
  vx=dx/limit;vy=dy/limit;
 }
 static double Clip(double n,double lo,double hi){return Math.Max(lo,Math.Min(n,hi));}
 bool Fit(Rectangle bounds,Rectangle wall){
  if(bounds.Width<size||bounds.Height<size)return false;
  double ox=x,oy=y;
  x=Clip(x,bounds.Left,bounds.Right-size);y=Clip(y,bounds.Top,bounds.Bottom-size);
  if(!wall.IsEmpty&&x<wall.Right&&x+size>wall.Left&&y<wall.Bottom&&y+size>wall.Top){
   // A release straddling the border, or a moving window covering the sprite.
   double best=double.PositiveInfinity,px=x,py=y;
   if(wall.Left-size>=bounds.Left){best=x+size-wall.Left;px=wall.Left-size;}
   if(wall.Right+size<=bounds.Right&&wall.Right-x<best){best=wall.Right-x;px=wall.Right;}
   if(wall.Top-size>=bounds.Top&&y+size-wall.Top<best){best=y+size-wall.Top;px=x;py=wall.Top-size;}
   if(wall.Bottom+size<=bounds.Bottom&&wall.Bottom-y<best){best=wall.Bottom-y;px=x;py=wall.Bottom;}
   if(double.IsInfinity(best))return false;
   x=px;y=py;
  }
  if(x!=ox||y!=oy)rest=-1;
  return true;
 }
 internal bool Captured{get;private set;}
 internal bool Tick(double now,Rectangle desktop,Rectangle frame,int loss=54,Point home=default(Point),double radius=0){
  Captured=false;
  Impact=false;
  var wall=Rectangle.Intersect(desktop,frame);
  var bounds=Inside?wall:desktop;
  if(Inside||wall.Width<=0||wall.Height<=0)wall=Rectangle.Empty;
  if(!Fit(bounds,wall))return false;
  double elapsed=Math.Max(0,Math.Min(.1,now-last));last=now;
  int count=Math.Max(1,(int)Math.Ceiling(elapsed*240));
  // Loss is measured in kinetic energy, proportional to speed squared.
  double dt=elapsed/count,g=1850*scale,bounce=Math.Sqrt(1-Clip(loss,0,100)/100);
  for(int i=0;i<count;i++){
   double startX=x,startY=y;
   int left=bounds.Left,right=bounds.Right-size,top=bounds.Top,bottom=bounds.Bottom-size;
   if(!wall.IsEmpty&&y+size>wall.Top&&y<wall.Bottom){
    if(x>=wall.Right)left=wall.Right;else right=wall.Left-size;
   }
   bool supported=y==bottom||!wall.IsEmpty&&y+size==wall.Top&&x+size>wall.Left&&x<wall.Right;
   if(left==right||bounce==0&&vy>=0&&supported)vx=0;
   x+=vx*dt;
   if(x<left||x>right){
    double edge=x<left?left:right;
    x=Clip(edge+(edge-x)*bounce,left,right);
    vx*=-bounce;Impact=true;
   }
   if(!wall.IsEmpty&&x+size>wall.Left&&x<wall.Right){
    if(y>=wall.Bottom)top=wall.Bottom;else bottom=wall.Top-size;
   }
   // A lossless drop directly on the floor needs an initial impulse.
   // In a gap only one sprite high we can still move horizontally.
   bool launch=bounce==1&&y==bottom&&Math.Abs(vx)<9*scale&&Math.Abs(vy)<60*scale;
   if(top==bottom){
    vy=0;
    if(launch&&left!=right)vx=420*scale;
   }else if(launch)vy=-420*scale;
   if(y!=bottom||vy!=0){
    double next=y+(vy+.5*g*dt)*dt;
    if(next<top||next>bottom){
     // Integrate up to contact and then use the rest of this step for
     // the rebound. Discarding it slowly drains even a lossless flight.
     double edge=next<top?top:bottom;
     double speed=Math.Sqrt(Math.Max(0,vy*vy+2*g*(edge-y)));
     double hit=next<top?-speed:speed;
     double remaining=Clip(dt-(hit-vy)/g,0,dt);
     Impact=true;
     vy=-hit*bounce;
     if(edge==bottom&&bounce<1&&Math.Abs(vy)<60*scale){
      y=bottom;vy=0;
     }else{
      y=Clip(edge+(vy+.5*g*remaining)*remaining,top,bottom);
      vy+=g*remaining;
     }
    }else{y=next;vy+=g*dt;}
   }
   // Sweep each physics step so even the smallest radius catches fast throws.
   if(radius>0){
    double dx=x-startX,dy=y-startY,hx=home.X-startX,hy=home.Y-startY;
    double length=dx*dx+dy*dy;
    double t=length==0?0:Clip((hx*dx+hy*dy)/length,0,1);
    double rx=hx-t*dx,ry=hy-t*dy;
    if(rx*rx+ry*ry<=radius*radius){Captured=true;return true;}
   }
   bool grounded=y==bottom&&vy==0;
   if(grounded&&bounce<1){
    vx*=Math.Exp(-4.2*dt);
    if(bounce==0||Math.Abs(vx)<9*scale)vx=0;
   }
   if(!grounded||vx!=0)rest=-1;
   else if(rest<0)rest=now;
  }
  return rest<0||now-rest<3;
 }
}
}
