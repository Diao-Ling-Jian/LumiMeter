using System;
using System.Collections.Generic;
using System.Drawing;

namespace LumiMeter {
static partial class SeasonalSky {
 const double Rad=Math.PI/180;
 internal struct Star {
  internal readonly int Hip;
  internal readonly double Ra,Dec,Parsecs,Mag,BV;
  internal readonly string Name,Constellation,Spectrum;
  internal Star(int hip,double ra,double dec,double pc,double mag,double bv,string name,string constellation,string spectrum){
   Name=name;Constellation=constellation;Spectrum=spectrum;
   Hip=hip;Ra=ra*15*Rad;Dec=dec*Rad;Parsecs=pc;Mag=mag;BV=bv;
  }
 }
 internal struct Light {
  internal Star Data;
  internal int Hip{get{return Data.Hip;}}
  internal PointF Point;
  internal Color Color;
  internal float Radius;
  internal double Phase,Rate;
 }
 internal static int Season(int month){
  return month<3||month==12?3:month<=5?0:month<=9?1:2;
 }
 // Fixed northern-sky views. Stereographic projection, east to the left.
 // Distance cancels in a direction projection. Apparent magnitude already
 // includes distance attenuation, so it must not be applied a second time.
 internal static Light[] Project(int season,bool backgroundOnly=false){
  double ra=new[]{13,19.6,0,5.15}[season]*15*Rad;
  double dec=new[]{16,24,23,5}[season]*Rad;
  double north=Math.Sin(dec),equator=Math.Cos(dec);
  var result=new List<Light>();
  foreach(var star in catalog){
   double r=star.Parsecs*Math.Cos(star.Dec);
   double x=r*Math.Cos(star.Ra-ra),y=r*Math.Sin(star.Ra-ra),z=star.Parsecs*Math.Sin(star.Dec);
   double forward=equator*x+north*z;
   if(forward<=0)continue;
   double scale=570/(star.Parsecs+forward);
   var p=new PointF((float)(Meter.CW*.5-y*scale),(float)(Meter.CH*.5-(equator*z-north*x)*scale));
   if(p.X<2||p.X>Meter.CW-2||p.Y<2||p.Y>Meter.CH-2)continue;
   // Fit the same field of view between the rounded corners and the shortcuts.
   if(backgroundOnly){
    const float fit=372f/Meter.CW;
    p=new PointF(10+p.X*fit,Meter.CH*.5f+(p.Y-Meter.CH*.5f)*fit);
   }
   result.Add(new Light{Data=star,Point=p,Color=Tint(star.BV),
    Radius=(float)(.49+1.28*Math.Pow(10,-.19*star.Mag)),Phase=star.Hip%97,Rate=.8+star.Hip%9*.17});
  }
  return result.ToArray();
 }
 // Approximate sRGB ramp from blue-white through solar white to red-orange.
 static Color Tint(double bv){
  double t=Math.Max(0,Math.Min(1,(bv+.3)/.9));
  double u=Math.Max(0,Math.Min(1,(bv-.6)/1.2));
  return Color.FromArgb((int)(150+105*t),(int)(191+58*t-95*u),(int)(255-25*t-126*u));
 }
}
partial class Meter {
 int skySeason=-1;
 bool skyFitted;
 SeasonalSky.Light[] lights;
 internal int? sampleMonth=null;
 static readonly int[] orion={27989,25336,25930,24436,27366,26727,27989,26727,26311,25930};
 PointF[] outline;
 void Stars(Graphics g,double seconds){
  int season=SeasonalSky.Season(sampleMonth??DateTime.Now.Month);
  if(skySeason!=season||skyFitted!=cfg.BackgroundOnly){
   ClearStar();skyFitted=cfg.BackgroundOnly;
   lights=SeasonalSky.Project(season,skyFitted);
   outline=null;
   if(season==3){
    outline=Array.ConvertAll(orion,hip=>Array.Find(lights,l=>l.Hip==hip).Point);
   }
   skySeason=season;
  }
  var state=backgroundZoom>1?g.Save():null;
  if(state!=null)g.SetClip(new RectangleF(0,0,392,CH),System.Drawing.Drawing2D.CombineMode.Intersect);
  if(outline!=null)using(var pen=new Pen(Color.FromArgb(95,174,207,255),.75f)){
   if(state==null)g.DrawLines(pen,outline);
   else for(int i=1;i<outline.Length;i++)g.DrawLine(pen,StarPoint(outline[i-1]),StarPoint(outline[i]));
  }
  float size=(float)Math.Sqrt(backgroundZoom);
  foreach(var light in lights){
   var p=StarPoint(light.Point);
   float x=p.X,y=p.Y;
   if(state!=null&&(x<0||x>=392||y<0||y>=CH))continue;
   float wave=(float)(.5+.5*Math.Sin(seconds*light.Rate+light.Phase));
   float r=size*light.Radius*(.88f+.24f*wave);
   if(light.Radius>1){
    Dot(g,x,y,3*r,Color.FromArgb(23,light.Color));
    Dot(g,x,y,1.7f*r,Color.FromArgb(51,light.Color));
   }
   Dot(g,x,y,r,Color.FromArgb((int)(108+146*wave),light.Color));
  }
  if(state!=null)g.Restore(state);
 }
}
}
