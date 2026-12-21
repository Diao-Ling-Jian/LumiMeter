using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace LumiMeter {
partial class Meter {
 static readonly Color[] Aurora={Hex(0x8584ff),Hex(0x82caff),Hex(0x74efef),Hex(0x84b6ff),Hex(0x9886ff),Hex(0xc694ff),Hex(0xffb2ef)};
 static void Star(Graphics g,float x,float y,float r,Color c){
  PointF[] tips=new PointF[8];
  for(int i=0;i<8;i++){
   double t=i*Math.PI/4;
   float k=i%2==0?r:r*.28f;
   tips[i]=new PointF(x+k*(float)Math.Cos(t),y+k*1.2f*(float)Math.Sin(t));
  }
  using(var b=new SolidBrush(c))g.FillPolygon(b,tips);
 }
 static void Moon(Graphics g,float x,float y,float r){
  Halo(g,x,y,r*3.5f,Color.FromArgb(58,132,130,255));
  var s=g.Save();
  g.TranslateTransform(x,y);g.ScaleTransform(r/10,r/10);
  using(var p=new GraphicsPath()){
   p.AddBezier(1,-10,-12,-10,-14,8,-1,10);
   p.AddBezier(-1,10,4,11,9,8,10,4);
   p.AddBezier(10,4,0,7,-4,-3,1,-10);
   p.CloseFigure();
   using(var b=new LinearGradientBrush(new PointF(0,-11),new PointF(0,11),Hex(0xfffdef),Hex(0xb9caff)))g.FillPath(b,p);
  }
  Star(g,6,-5,2.7f,Hex(0xf6f0ff));Star(g,13,-10,1.6f,Hex(0xbcb0ff));
  g.Restore(s);
 }
 void NightCard(Graphics g){
  using(var wash=new LinearGradientBrush(new Rectangle(0,0,NormalWidth,184),Hex(0x111024),Hex(0x05060c),68f))g.FillRectangle(wash,0,0,NormalWidth,184);
  Halo(g,130,-22,121,Color.FromArgb(49,76,53,175));
  if(cfg.NormalView!=0)return;
  Moon(g,22,21,7);
  Star(g,160,28,2.25f,Hex(0xc6ddff));
  Star(g,168,35,1.3f,Hex(0x8c9aff));
  for(int j=0;j<26;j++){
   float x=8+(j*31.95f)%174, y=5+(j*37.6f)%135;
   if(Math.Pow(x-100,2)+Math.Pow(y-76,2)>4900)Dot(g,x,y,.7f,Color.FromArgb(147,161,180,255));
  }
 }
}
}
