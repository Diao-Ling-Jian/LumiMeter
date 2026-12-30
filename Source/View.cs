using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace LumiMeter {
partial class Meter {
 internal const int CW=446,CH=292,PanelRadius=20,CardRadius=16;
 Color bg,block,rail,ink,hint,accent,secondary,warn,muted;
 static Color Hex(int n){return Color.FromArgb((n>>16)&255,(n>>8)&255,n&255);}
 static readonly Color[] spectrum={Hex(0xff5b89),Hex(0xffac57),Hex(0xffdc62),Hex(0x52e3ad),Hex(0x23cce1),Hex(0x6894ff),Hex(0xc38bff)};
 void Colors(){
  activeTheme=EffectiveTheme;
  int[][] palette={
   new[]{0x101115,0x212227,0x393b42,0xf7f7f8,0xbdbfc8,0xacccff,0xc4c5df,0xffbf89,0x34353c},
   new[]{0xf9f9f9,0xffffff,0xe5e5e5,0x171717,0x5d5d5d,0x087f62,0x464646,0xad4600,0xeeeeee},
   new[]{0xe7faf1,0xf8fff9,0xcdebe0,0x0b423a,0x426a60,0x00745d,0x267049,0xa34c15,0xc6f2dc},
   new[]{0x13172e,0x222642,0x404566,0xf9f6ff,0xc4c9ef,0x94e4ff,0xe1b4ff,0xffca83,0x393d75}
  };
  var c=palette[activeTheme];bg=Hex(c[0]);block=Hex(c[1]);rail=Hex(c[2]);ink=Hex(c[3]);hint=Hex(c[4]);
  accent=Hex(c[5]);secondary=Hex(c[6]);warn=Hex(c[7]);muted=Hex(c[8]);BackColor=!Expanded&&cfg.Mode==1?block:bg;
 }
 int Pixels(double n){return (int)Math.Round(n*scale);}
 void SetScale(int dpi){
  float s=Math.Max(1f,Math.Min(3f,dpi/96f));
  if(Math.Abs(scale-s)>.01f){scale=s;LayoutCard();}
 }
 internal void LayoutCard(){
  if(cfg.BackgroundOnly||cfg.Mode<2||(sprite!=null&&sprite.Width!=Pixels(45)))DockBuddy();
  if(!cfg.BackgroundOnly){backgroundZoom=1;zoomOffset=PointF.Empty;}
  ClearStar();ReleaseLayer();Colors();UpdateFlow();
  ClientSize=Expanded?new Size(Pixels(CW),Pixels(CH)):cfg.Mode==1?new Size(Pixels(NormalWidth),Pixels(184)):
   Starlight?new Size(Pixels(204),Pixels(26)):new Size(Pixels(176),Pixels(10));
  var old=Region;
  using(var p=Rounded(new RectangleF(0,0,Width,Height),Pixels(!Expanded&&cfg.Mode==0?(Starlight?13:5):PanelRadius)))Region=new Region(p);
  if(old!=null)old.Dispose();
  InvalidateContent();
 }
 internal static GraphicsPath Rounded(RectangleF r,float radius){
  float d=Math.Min(Math.Min(r.Width,r.Height),radius*2);var p=new GraphicsPath();
  if(d<.1f){p.AddRectangle(r);return p;}
  p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 static void Box(Graphics g,float x,float y,float w,float h,float r,Color c){
  using(var p=Rounded(new RectangleF(x,y,w,h),r))using(var b=new SolidBrush(c))g.FillPath(b,p);
 }
 static void Dot(Graphics g,float x,float y,float r,Color c){using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,2*r,2*r);}
 static void Line(Graphics g,float x,float y,float end,float bottom,Color c,float thick=1){
  using(var pen=new Pen(c,thick)){pen.StartCap=pen.EndCap=LineCap.Round;g.DrawLine(pen,x,y,end,bottom);}
 }
 static readonly Color[] Pine={Hex(0x087965),Hex(0x07997c),Hex(0x12b69a),Hex(0x20c9a2),Hex(0x3ccf8a),Hex(0x73d967),Hex(0xa9e657)};
 static LinearGradientBrush Rainbow(RectangleF r,bool night=false,bool pine=false){
  var b=new LinearGradientBrush(r,Color.Red,Color.Blue,0f,false);
  b.InterpolationColors=new ColorBlend{Colors=pine?Pine:night?Aurora:spectrum,Positions=new float[]{0,.16f,.33f,.5f,.67f,.84f,1}};return b;
 }
 void Bar(Graphics g,float x,float y,float w,float h,double pct,bool stale){
  if(Starlight&&pct>=0){StarlightBar(g,x,y,w,h,pct,stale);return;}
  var rect=new RectangleF(x,y,w,h);Box(g,x,y,w,h,h/2,rail);
  if(pct<0){
   using(var p=Rounded(rect,h/2))using(var b=new HatchBrush(HatchStyle.WideUpwardDiagonal,Color.FromArgb(110,hint),rail))g.FillPath(b,p);return;
  }
  if(pct==0)return;
  var fill=new RectangleF(x,y,Math.Max(1,w*(float)pct/100f),h);
  using(var p=Rounded(fill,h/2))using(var b=Rainbow(fill,activeTheme==0,activeTheme==2)){
   g.FillPath(b,p);
   if(stale)using(var stripes=new HatchBrush(HatchStyle.WideDownwardDiagonal,Color.FromArgb(125,bg),Color.Transparent))g.FillPath(stripes,p);
  }
 }
 internal static Icon MakeIcon(){return Icon.ExtractAssociatedIcon(Application.ExecutablePath);}
 static string Fmt(double n){return n.ToString("0.##",CultureInfo.InvariantCulture);}
 static string Pct(double n){return n<0?"—":Fmt(n)+"%";}
 string Num(double? n){
  if(!n.HasValue)return "—";
  if(cfg.English)return n>=1000000?Fmt(n.Value/1000000)+"M":n>=1000?Fmt(n.Value/1000)+"K":Fmt(n.Value);
  return n>=100000000?Fmt(Math.Round(n.Value/100000000,1))+"亿":n>=10000?Fmt(Math.Round(n.Value/10000,1))+"万":n.Value.ToString("N0",CultureInfo.InvariantCulture);
 }
 string FocusClock(){
  return FormatFocus(focusEnd-DateTime.UtcNow);
 }
 internal static string FormatFocus(TimeSpan remaining){
  int seconds=(int)Math.Ceiling(Math.Max(0,remaining.TotalSeconds));
  string prefix=seconds>=3600?(seconds/3600).ToString("00")+":":"";
  return prefix+(seconds/60%60).ToString("00")+":"+(seconds%60).ToString("00");
 }
 string ResetText(int k,bool relative){
  var w=Current==null?null:Current.Slot[k];
  if(w==null||!w.Reset.HasValue)return "重置时间未知";
  var t=w.Reset.Value-DateTime.UtcNow;
  if(t.TotalSeconds<=0)return "已到期，等待更新";
  if(!relative)return w.Reset.Value.ToLocalTime().ToString("MM/dd HH:mm")+"重置";
  if(cfg.English)return t.Days>0?t.Days+"d "+t.Hours+"h":t.Hours>0?t.Hours+"h "+t.Minutes+"m":t.Minutes+"m "+t.Seconds.ToString("00")+"s";
  return (t.Days>0?t.Days+"天"+t.Hours+"小时":t.Hours>0?t.Hours+"小时"+t.Minutes+"分":t.Minutes+"分"+t.Seconds.ToString("00")+"秒")+"后重置";
 }
}
}
