using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Globalization;

namespace LumiMeter {
static partial class SeasonalSky {
 internal static string DisplayName(Star star,bool english){
  if(english)return star.Name;
  string name;
  switch(star.Name){
   case "Sirius":name="天狼星";break;
   case "Betelgeuse":name="参宿四";break;
   case "Rigel":name="参宿七";break;
   case "Aldebaran":name="毕宿五";break;
   case "Capella":name="五车二";break;
   case "Pollux":name="北河三";break;
   case "Procyon":name="南河三";break;
   case "Vega":name="织女星";break;
   case "Altair":name="牛郎星";break;
   case "Deneb":name="天津四";break;
   case "Arcturus":name="大角星";break;
   case "Spica":name="角宿一";break;
   case "Denebola":name="五帝座一";break;
   case "Regulus":name="轩辕十四";break;
   case "Fomalhaut":name="北落师门";break;
   default:return star.Name;
  }
  return name+"  "+star.Name;
 }
 internal static string Coordinates(Star star,bool english){
  int ra=(int)Math.Round(star.Ra/Rad*240)%86400;
  int dec=(int)Math.Round(Math.Abs(star.Dec)/Rad*3600);
  return String.Format(CultureInfo.InvariantCulture,
   (english?"RA ":"赤经 ")+"{0:00}h{1:00}m{2:00}s    "+(english?"Dec ":"赤纬 ")+"{3}{4:00}°{5:00}′{6:00}″",
   ra/3600,ra/60%60,ra%60,star.Dec<0?"−":"+",dec/3600,dec/60%60,dec%60);
 }
}
partial class Meter {
 int starIndex=-1;
 double starSince;
 Bitmap starCard;
 void ClearStar(){
  starIndex=-1;
  if(starCard!=null){starCard.Dispose();starCard=null;}
 }
 internal void TrackStar(Point point,double now){
  int nearest=-1;
  if(cfg.BackgroundOnly&&Starlight&&skyFitted&&lights!=null&&!modal&&!down.HasValue&&
     !menu.Visible&&!quick.Visible&&ViewAt(point)<0){
   float best=7*7;
   for(int i=0;i<lights.Length;i++){
    var p=StarPoint(lights[i].Point);
    if(p.X<0||p.X>=392||p.Y<0||p.Y>=CH)continue;
    float dx=p.X-point.X/scale,dy=p.Y-point.Y/scale,d=dx*dx+dy*dy;
    if(d<best){best=d;nearest=i;}
   }
  }
  if(nearest==starIndex)return;
  ClearStar();starIndex=nearest;starSince=now;
 }
 internal int HighlightedHip(double now){
  return starIndex>=0&&now-starSince>=2?lights[starIndex].Hip:0;
 }
 const int InfoWidth=246,InfoHeight=122;
 Bitmap StarCard(SeasonalSky.Light light){
  var s=light.Data;
  bool en=cfg.English;
  var card=new Bitmap(Pixels(InfoWidth),Pixels(InfoHeight));
  using(var g=Graphics.FromImage(card)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
   g.ScaleTransform(scale,scale);
   Desktop.Card(g,1,1,InfoWidth-2,InfoHeight-2,13,Color.FromArgb(247,Hex(0x171c38)),Color.FromArgb(115,light.Color));
   Dot(g,17,20,3.5f,light.Color);
   Caption(g,SeasonalSky.DisplayName(s,en),28,10,137,ink,14,true);
   Caption(g,"HIP "+s.Hip,167,10,65,accent,11,false,2);
   Caption(g,(en?"Constellation  ":"星座  ")+s.Constellation,14,32,155,hint,11);
   Caption(g,"J2000",172,32,60,hint,11,false,2);
   Caption(g,SeasonalSky.Coordinates(s,en),14,50,218,ink,12);
   Line(g,14,74,232,74,rail);
   Caption(g,(en?"Distance  ":"距离  ")+Fmt(s.Parsecs*3.26156)+(en?" ly":" 光年"),14,78,113,ink,11.5f);
   Caption(g,(en?"App. mag  ":"视星等  ")+Fmt(s.Mag),127,78,105,ink,11.5f,false,2);
   Caption(g,(en?"Spectrum  ":"光谱型  ")+s.Spectrum,14,96,141,hint,11);
   Caption(g,"B−V  "+s.BV.ToString("0.000",CultureInfo.InvariantCulture),156,96,76,hint,11,false,2);
  }
  return card;
 }
 internal static float StarReveal(double elapsed){
  double t=Math.Max(0,Math.Min(1,(elapsed-2)/.28));
  return (float)(t*t*(3-2*t));
 }
 void DrawStarInfo(Graphics g){
  double now=previewTime??clock.Elapsed.TotalSeconds;
  if(!Starlight||HighlightedHip(now)==0)return;
  float reveal=StarReveal(now-starSince);
  var light=lights[starIndex];var p=StarPoint(light.Point);
  if(starCard==null)starCard=StarCard(light);
  float radius=6+3*reveal;
  Halo(g,p.X,p.Y,17,Color.FromArgb((int)(180*reveal),light.Color));
  using(var pen=new Pen(Color.FromArgb((int)(255*reveal),accent),1.2f))
   g.DrawEllipse(pen,p.X-radius,p.Y-radius,radius*2,radius*2);
  Dot(g,p.X,p.Y,Math.Max(2.6f,light.Radius),Color.FromArgb((int)(255*reveal),Color.White));
  float x=Math.Max(12,Math.Min(380-InfoWidth,p.X-InfoWidth/2));
  float y=p.Y<CH/2?p.Y+14:p.Y-14-InfoHeight;
  var state=g.Save();g.ResetTransform();
  if(reveal>=1)g.DrawImageUnscaled(starCard,Pixels(x),Pixels(y));
  else using(var fade=new ImageAttributes()){
   fade.SetColorMatrix(new ColorMatrix{Matrix33=reveal});
   float shrink=.055f*(1-reveal);
   var target=new Rectangle(Pixels(x+InfoWidth*shrink/2),Pixels(y+(p.Y<CH/2?-1:1)*6*(1-reveal)+InfoHeight*shrink/2),
    Pixels(InfoWidth*(1-shrink)),Pixels(InfoHeight*(1-shrink)));
   g.DrawImage(starCard,target,0,0,starCard.Width,starCard.Height,GraphicsUnit.Pixel,fade);
  }
  g.Restore(state);
 }
}
}
