using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace LumiMeter {
partial class Meter {
 internal int? sampleHour=null;
 internal int sampleMinute=0;
 internal const int Sunrise=330,Noon=720,Sunset=1080;
 internal static bool Day(int h,int m=0){return IsDay(h*60+m);}
 static bool IsDay(double minute){return minute>=Sunrise&&minute<Sunset;}
 bool PolarNight{get{return (sampleHour??DateTime.Now.Hour)<5;}}
 int activeTheme;
 int EffectiveTheme{get{return cfg.Theme==0&&!PolarNight?1:cfg.Theme;}}
 internal void CheckTheme(){
  if(activeTheme==EffectiveTheme)return;
  ReleaseLayer();Colors();InvalidateContent();
 }
 bool Pale {get{return activeTheme==1||activeTheme==2;}}
 Color Glass {get{return Color.FromArgb(Pale?211:Starlight?164:201,block);}}
 static void Halo(Graphics g,float x,float y,float radius,Color center){
  using(var path=new GraphicsPath()){
   path.AddEllipse(x-radius,y-radius,2*radius,2*radius);
   using(var b=new PathGradientBrush(path)){
    b.CenterPoint=new PointF(x,y);b.CenterColor=center;b.SurroundColors=new[]{Color.FromArgb(0,center)};
    g.FillPath(b,path);
   }
  }
 }
 // Cache the broad radial gradients at display resolution. Only their
 // positions vary. Small glints and the moving foreground remain subpixel.
 readonly Bitmap[] glowMaps=new Bitmap[3];
 void Glow(Graphics g,int slot,float x,float y,float r,Color color){
  if(!cacheLights){Halo(g,x,y,r,color);return;}
  int half=Pixels(r)+1;
  if(glowMaps[slot]==null){
   var map=new Bitmap(2*half,2*half,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
   using(var b=Graphics.FromImage(map))Halo(b,half,half,half-1,color);
   glowMaps[slot]=map;
  }
  if(backgroundZoom>1&&!Starlight){
   g.DrawImage(glowMaps[slot],x-r,y-r,2*r,2*r);return;
  }
  var state=g.Save();g.ResetTransform();
  g.DrawImageUnscaled(glowMaps[slot],Pixels(x)-half,Pixels(y)-half);
  g.Restore(state);
 }
 float backgroundZoom=1;
 PointF zoomOffset;
 static float AnchorZoom(float cursor,float offset,float ratio,float zoom,float extent){
  return Math.Max(extent*(1-zoom),Math.Min(0,cursor+(offset-cursor)*ratio));
 }
 internal bool ZoomBackground(Point point,int delta,bool alt){
  if(!cfg.BackgroundOnly||!alt||delta==0||modal||down.HasValue||menu.Visible||quick.Visible||
     !ClientRectangle.Contains(point)||ViewAt(point)>=0)return false;
  float zoom=(float)Math.Min(6,Math.Max(1,backgroundZoom*Math.Pow(1.2,delta/120.0)));
  if(zoom<1.0001f)zoom=1;
  if(zoom==backgroundZoom)return true;
  float ratio=zoom/backgroundZoom;
  zoomOffset=new PointF(AnchorZoom(point.X/scale,zoomOffset.X,ratio,zoom,CW),
                        AnchorZoom(point.Y/scale,zoomOffset.Y,ratio,zoom,CH));
  backgroundZoom=zoom;
  ClearStar();TrackStar(point,previewTime??clock.Elapsed.TotalSeconds);Invalidate();
  return true;
 }
 PointF StarPoint(PointF point){
  return backgroundZoom==1?point:new PointF(point.X*backgroundZoom+zoomOffset.X,point.Y*backgroundZoom+zoomOffset.Y);
 }
 bool cacheLights;
 void Sky(Graphics g,bool cache){
  cacheLights=cache;
  // Keep the toolbar and star details at native DPI. In the sky theme only the star map zooms.
  GraphicsState state=null;
  if(backgroundZoom>1&&!Starlight){
   state=g.Save();g.TranslateTransform(zoomOffset.X,zoomOffset.Y);g.ScaleTransform(backgroundZoom,backgroundZoom);
  }
  double sec=previewTime??clock.Elapsed.TotalSeconds;
  double minute=sampleHour.HasValue?sampleHour.Value*60+sampleMinute:DateTime.Now.TimeOfDay.TotalMinutes;
  if(!Starlight&&IsDay(minute))Sun(g,sec,SunPosition(minute));
  else {Shower(g,sec);if(activeTheme==0)Moon(g,239,26,9);}
  if(state!=null)g.Restore(state);

 }
 // Local civil time. East is on the left and west on the right.
 internal static PointF SunPosition(double minute){
  double p=(minute-Noon)/(minute<=Noon?Noon-Sunrise:Sunset-Noon);
  p=Math.Max(-1,Math.Min(1,p));
  return new PointF(CW*.5f+(float)p*(CW*.5f-6),4+32*(float)Math.Pow(p,4));
 }
 void Shafts(Graphics g,double t,PointF sun){
  var gold=Pale?Hex(0xffaf2c):Hex(0xffcc71);
  using(var wash=new LinearGradientBrush(new Rectangle(0,0,CW,CH),Color.FromArgb(Pale?32:25,gold),Color.FromArgb(0,gold),90f))g.FillRectangle(wash,0,0,CW,CH);

  // Morning light points right, midday light falls vertically, evening light points left.
  float tilt=(CW*.5f-sun.X)/(CH-sun.Y);
  for(int i=0;i<10;i++){
   float dx=tilt+(i-4.5f)*.201f;
   float width=6+(i*13)%22;
   float top=sun.X, end=sun.X+dx*(CH-sun.Y);
   float reach=width*3.6f;
   var edge=Color.FromArgb(0,gold);
   var center=Color.FromArgb((int)((Pale?39:29)*(1+.43*Math.Sin(i*3.1+t*.73))),Pale?gold:Hex(0xffe1a9));
   using(var ray=new LinearGradientBrush(new Rectangle(0,-2,CW,CH+4),Color.FromArgb(center.A/2,center),edge,90f)){
    for(int n=1;n<=2;n++){
     float w=width*n/4,r=reach*n/2;
     g.FillPolygon(ray,new[]{new PointF(top-w,sun.Y),new PointF(top+w,sun.Y),new PointF(end+r,CH),new PointF(end-r,CH)});
    }
   }
  }
 }
 Bitmap sunField;
 void Sun(Graphics g,double t,PointF sun){
  float x=sun.X,y=sun.Y;
  // The broad sunbeams only need one logical sample per pixel.
  // Keep the moving sun and dust at native resolution.
  if(cacheLights&&scale>1){
   if(sunField==null)sunField=new Bitmap(CW,CH,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
   using(var rays=Graphics.FromImage(sunField)){
    rays.Clear(bg);rays.SmoothingMode=SmoothingMode.AntiAlias;
    Shafts(rays,t,sun);
   }
   var state=g.Save();
   g.CompositingMode=CompositingMode.SourceCopy;
   g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
   g.DrawImage(sunField,new Rectangle(0,0,CW,CH));
   g.Restore(state);
  }else Shafts(g,t,sun);
  Glow(g,2,x,y,116,Color.FromArgb(Pale?137:107,Pale?Hex(0xffaf2c):Hex(0xffcc71)));
  Halo(g,x,y,33,Color.FromArgb(200,255,244,171));
  Dot(g,x,y,8,Hex(0xfff8db));
  for(int i=0;i<39;i++){
   float v=(float)((i*.61803399+t*(.030+i%5*.006))%1);
   double phase=i*1.73+t*.85;
   float u=(float)((i*125.36+CW+9*Math.Sin(phase*.68)-19*v)%CW);
   float b=(float)((.55+.45*Math.Sin(phase))*Math.Sin(v*Math.PI));
   Dot(g,u,v*CH,.65f+1.12f*b,Color.FromArgb((int)(b*199),Pale?Hex(0xf49710):Hex(0xffefb1)));
  }
 }
 static readonly int[] meteorX={373,495,277,425,340,475},meteorY={-48,36,94,175,-21,102};
 void Shower(Graphics g,double t){
  var glow=activeTheme==2?Hex(0x27ba88):activeTheme==3?Hex(0x9362ff):activeTheme==0?Hex(0x462b9a):Pale?Hex(0x7164e7):Hex(0x5e57d8);
  var spark=activeTheme==2?Hex(0x138c67):Pale?Hex(0x6650cc):Hex(0xd3ecff);
  Glow(g,0,305+18*(float)Math.Sin(t*.55),15,242,Color.FromArgb(Pale?61:81,glow));
  Glow(g,1,30,303+17*(float)Math.Cos(t*.68),160,Color.FromArgb(Pale?35:55,activeTheme==0?Hex(0x2141a4):Hex(0x438cdd)));
  if(Starlight)Stars(g,t);
  else for(int i=0;i<66;i++){
   float x=(float)(CW*((i*.618033989+.07)%1)),y=(float)(CH*((i*.339246+i*i*.00137+.101)%1));
   float f=(float)(.5+.5*Math.Sin(t*(.8+.17*(i%6))+i*4.7));
   var c=Color.FromArgb((int)(41+f*124),spark);
   Dot(g,x,y,.48f+.66f*f,c);
   if(i%9==0){Line(g,x-2*f,y,x+2*f,y,c,.7f);Line(g,x,y-3*f,x,y+3*f,c,.7f);}
  }
  for(int i=0;i<meteorX.Length;i++){
   double cycle=(t+i*1.32+.81)/7.92;
   double p=(cycle-Math.Floor(cycle))*7.92/1.86;
   if(p>=1)continue;
   float x=(float)(meteorX[i]-390*p);
   float y=(float)(meteorY[i]+p*189);
   float life=(float)Math.Sin(Math.PI*p);
   float len=88+20*life;
   PointF head=new PointF(x,y),tail=new PointF(x+len,y-len*.485f);
   var c=Color.FromArgb((int)(life*247),Pale?Hex(0x5039ce):Color.White);
   using(var b=new LinearGradientBrush(tail,head,Color.FromArgb(0,glow),c)){
    g.FillPolygon(b,new[]{tail,new PointF(x-.65f,y-1.2f),new PointF(x+.65f,y+1.2f)});
   }
   Halo(g,x,y,8,Color.FromArgb((int)(164*life),spark));
   Dot(g,x,y,1.8f,c);
  }
 }
}
}
