using System;
using System.Drawing;

namespace LumiMeter {
// All geometry is in physical screen pixels. Resolve the two axes separately so
// a fast throw cannot jump from one side of the host window to the other.
internal sealed class BuddyMotion {
 readonly int size;
 readonly double scale;
 internal readonly bool Inside;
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
 internal bool Tick(double now,Rectangle desktop,Rectangle frame){
  var wall=Rectangle.Intersect(desktop,frame);
  var bounds=Inside?wall:desktop;
  if(Inside||wall.Width<=0||wall.Height<=0)wall=Rectangle.Empty;
  if(!Fit(bounds,wall))return false;
  double elapsed=Math.Max(0,Math.Min(.1,now-last));last=now;
  int count=Math.Max(1,(int)Math.Ceiling(elapsed*240));
  double dt=elapsed/count;
  for(int i=0;i<count;i++){
   int left=bounds.Left,right=bounds.Right-size,top=bounds.Top,bottom=bounds.Bottom-size;
   if(!wall.IsEmpty&&y+size>wall.Top&&y<wall.Bottom){
    if(x>=wall.Right)left=wall.Right;else right=wall.Left-size;
   }
   x+=vx*dt;
   if(x<left||x>right){x=Clip(x,left,right);vx*=-.78;}
   if(!wall.IsEmpty&&x+size>wall.Left&&x<wall.Right){
    if(y>=wall.Bottom)top=wall.Bottom;else bottom=wall.Top-size;
   }
   vy+=1850*scale*dt;y+=vy*dt;
   if(y<top||y>bottom){
    y=Clip(y,top,bottom);
    vy=Math.Abs(vy)<90*scale||top==bottom?0:-.68*vy;
   }
   bool grounded=y==bottom&&vy==0;
   vx*=Math.Exp(-(grounded?4.2:.36)*dt);
   if(Math.Abs(vx)<9*scale||left==right)vx=0;
   if(!grounded||vx!=0)rest=-1;
   else if(rest<0)rest=now;
  }
  return rest<0||now-rest<3;
 }
}
}
