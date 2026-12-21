using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace LumiMeter {
partial class Meter {
 readonly FramePump flow;
 readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
 internal double? previewTime=null;
 bool Starlight{get{return activeTheme==3;}}
 double Phase{get{return (previewTime??clock.Elapsed.TotalSeconds)*Math.PI/4;}}
 void UpdateFlow(){if(!finished)flow.Enabled=Visible&&!modal&&(cfg.Mode==2||Starlight&&!ActivityPage);}
 LinearGradientBrush ThemeBrush(RectangleF r){
  if(!Starlight)return Rainbow(r);
  float z=(float)Math.Sin(Phase)*.17f;
  var b=new LinearGradientBrush(r,Color.Blue,Color.Purple,0f);
  b.InterpolationColors=new ColorBlend{Colors=new[]{Hex(0x278fcc),Hex(0x6385ff),Hex(0xc689ff),Hex(0x9260f8),Hex(0x536aea)},
   Positions=new float[]{0,.28f+z,.50f+z,.74f+z,1}};
  return b;
 }
 internal void StarlightBar(Graphics g,float x,float y,float w,float h,double pct,bool stale){
  double t=Phase;
  float radius=h/2, knob=x+radius+(w-h)*(float)(pct/100),cy=y+radius;
  var r=new RectangleF(x,y,w,h);
  var state=g.Save();
  using(var path=Rounded(r,radius)){
   bool list=cfg.Mode==1||cfg.Mode==2;
   if(list)using(var track=new SolidBrush(rail))g.FillPath(track,path);
   g.SetClip(path,CombineMode.Intersect);
   // Draw the moving gradient and particles only up to the fixed thumb.
   if(list)g.SetClip(new RectangleF(x,y,pct<=0?0:knob-x,h),CombineMode.Intersect);
   using(var b=ThemeBrush(r))g.FillRectangle(b,r);
   using(var b=new LinearGradientBrush(r,Color.FromArgb(25,Color.White),Color.FromArgb(36,58,20,160),90f))g.FillRectangle(b,r);
   for(int i=0;i<(int)(w/10)+2;i++){
    double phase=2.399963*i;
    float u=(float)((i*.61803399+t/(Math.PI*2)*(i%2+1))%1);
    float v=(float)(.5+.39*Math.Sin(phase+t*(1+i%3)));
    float px=x+w*u,py=y+h*v;
    float a=(float)(.5+.5*Math.Cos(t*3+phase*4));
    float size=(.45f+.85f*a)*Math.Min(1.3f,h/20f);
    Dot(g,px,py,2.35f*size,Color.FromArgb((int)(28*a),Color.White));
    Dot(g,px,py,size,Color.FromArgb(48+(int)(166*a),Color.White));
    if(i%7==2)Dot(g,px+1.1f*size,py+size*3,.65f*size,Color.FromArgb(135,Color.White));
   }
   if(stale)using(var hatch=new HatchBrush(HatchStyle.WideDownwardDiagonal,Color.FromArgb(60,Color.White),Color.Transparent))g.FillRectangle(hatch,r);
   if(!list)using(var veil=new SolidBrush(Color.FromArgb(210,244,244,255)))g.FillRectangle(veil,knob,y,x+w-knob,h);
  }
  g.Restore(state);
  Dot(g,knob,cy+.5f,radius+1.6f,Color.FromArgb(30,45,41,90));
  Dot(g,knob,cy,radius+.65f,Color.White);
  using(var pen=new Pen(Hex(0xe5e4ed),.8f))g.DrawEllipse(pen,knob-radius-.65f,cy-radius-.65f,h+1.3f,h+1.3f);
 }
}
}
