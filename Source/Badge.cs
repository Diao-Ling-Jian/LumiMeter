using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace LumiMeter {
partial class Meter {
 Color PlanInk {get{
  var plan=Current==null?"":Current.Plan;
  if(plan=="FREE")return Pale?Hex(0x42454B):Hex(0xF1F1F2);
  return plan=="PRO"?Hex(0x492a02):plan=="PLUS"?Hex(0x233047):ink;
 }}
 // Draw the light beneath the cached type so the moving highlight never hides text.
 void PlanBadge(Graphics g){
  string plan=Current==null?"":Current.Plan;
  if(String.IsNullOrEmpty(plan))return;
  if(plan=="FREE"){Box(g,142,17,64,22,11,Pale?Hex(0xE1E2E5):Hex(0x404146));return;}
  bool gold=plan=="PRO";
  if(!gold&&plan!="PLUS"){Box(g,142,17,64,22,11,muted);return;}
  var rect=new RectangleF(142,17,64,22);
  var state=g.Save();
  using(var path=Rounded(rect,11))
  using(var metal=new LinearGradientBrush(rect,Color.White,Color.Black,28f)){
   metal.InterpolationColors=new ColorBlend{
    Colors=gold?new[]{Hex(0xe4a732),Hex(0xffe08a),Hex(0xfff4be),Hex(0xf6c352),Hex(0xffe48e)}:
     new[]{Hex(0xa4b2c6),Hex(0xe0e7f0),Hex(0xf9fcff),Hex(0xb9c6d8),Hex(0xe1ebf7)},
    Positions=new[]{0f,.26f,.46f,.76f,1f}};
   g.FillPath(metal,path);
   g.SetClip(path,CombineMode.Intersect);
   double phase=((previewTime??clock.Elapsed.TotalSeconds)%3.6)/3.6;
   float x=120+110*(float)(phase/.52);
   if(phase<.52){
    using(var shine=new LinearGradientBrush(new PointF(x-15,23),new PointF(x+15,33),Color.Transparent,Color.White)){
     var clear=Color.FromArgb(0,Color.White);
     shine.InterpolationColors=new ColorBlend{Colors=new[]{clear,clear,Color.FromArgb(212,Color.White),clear,clear},Positions=new[]{0f,.17f,.5f,.83f,1f}};
     g.FillRectangle(shine,x-13,17,26,22);
    }
   }
   g.Restore(state);
   using(var pen=new Pen(gold?Hex(0xc8942a):Hex(0x98a8bf),.8f))g.DrawPath(pen,path);
   float pulse=(float)Math.Pow(.5+.5*Math.Cos((phase-.38)*Math.PI*4),4);
   Star(g,198,22,3.1f+1.7f*pulse,Color.FromArgb(150,gold?Hex(0xc68813):Hex(0x869bba)));
   Star(g,198,22,2.4f+1.6f*pulse,Color.White);
   Star(g,151,32,2.5f-1.1f*pulse,Color.White);
  }
 }
}
}
