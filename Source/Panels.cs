using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using System.Globalization;
using System.Windows.Forms;
namespace LumiMeter {
partial class Meter {
 // The hue follows the angle. GDI+ draws the track and both round ends at the device DPI.
 static readonly Lazy<Bitmap> sweep=new Lazy<Bitmap>(()=>BuildSpectrum(false));
 static readonly Lazy<Bitmap> moonSweep=new Lazy<Bitmap>(()=>BuildSpectrum(true));
 static Bitmap BuildSpectrum(bool night){
  int n=256;
  var bmp=new Bitmap(n,n,PixelFormat.Format32bppArgb);
  var bits=bmp.LockBits(new Rectangle(0,0,n,n),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
  var pixels=new int[n*n];
  var colors=night?new[]{Hex(0x8192ff),Hex(0x92c9ff),Hex(0x74f0ef),Hex(0x84c6ff),Hex(0x9383ff),Hex(0xb792ff),Hex(0xf39afa),Hex(0xffcde4)}:new[]{Hex(0xffaf55),Hex(0xff708e),Hex(0xff996f),Hex(0xffdd65),Hex(0x5bd9a1),Hex(0x27cfda),Hex(0x669afa),Hex(0xad80fd)};
  double[] stops={0,.13,.23,.34,.48,.56,.81,1};
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){
   double a=(Math.Atan2(y-127.5,x-127.5)*180/Math.PI+215)%360;
   double u=a>305?0:Math.Min(1,a/250);
   int j=1;while(j<stops.Length-1&&stops[j]<u)j++;
   double blend=(u-stops[j-1])/(stops[j]-stops[j-1]);var c=colors[j-1];var d=colors[j];
   pixels[y*n+x]=Color.FromArgb((int)Math.Round(c.R+(d.R-c.R)*blend),(int)Math.Round(c.G+(d.G-c.G)*blend),(int)Math.Round(c.B+(d.B-c.B)*blend)).ToArgb();
  }
  System.Runtime.InteropServices.Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);bmp.UnlockBits(bits);return bmp;
 }
 void Gauge(Graphics g,float cx,float cy,float radius,float width,double val){
  var rect=new RectangleF(cx-radius,cy-radius,radius*2,radius*2);
  using(var pen=new Pen(rail,width)){pen.StartCap=pen.EndCap=LineCap.Round;g.DrawArc(pen,rect,145,250);}
  if(val<=0)return;
  var outer=RectangleF.Inflate(rect,width,width);
  using(Brush brush=activeTheme==2?(Brush)Rainbow(outer,false,true):Starlight?(Brush)ThemeBrush(outer):new TextureBrush(activeTheme==0?moonSweep.Value:sweep.Value,WrapMode.Clamp)){
   var texture=brush as TextureBrush;
   if(texture!=null){texture.TranslateTransform(outer.X,outer.Y);texture.ScaleTransform(outer.Width/256,outer.Height/256);}
   using(var pen=new Pen(brush,width)){
    pen.StartCap=pen.EndCap=LineCap.Round;
    g.DrawArc(pen,rect,145,(float)val*2.5f);
   }
  }
  if(!Starlight)return;
  double time=Phase;int count=(int)Math.Ceiling(val*radius/210);
  for(int i=0;i<count;i++){
   double z=(i*.61803398875+time/(Math.PI*2)*(i%2+1))%1;
   double angle=(145+val*2.5*z)*Math.PI/180;
   double r=radius+width*.27*Math.Sin(2*time+i*7);
   float x=cx+(float)(r*Math.Cos(angle)),y=cy+(float)(r*Math.Sin(angle));
   double light=(.6+.4*Math.Sin(3*time+i*2.4))*Math.Min(1,Math.Min(z,1-z)*12);
   Dot(g,x,y,1.5f,Color.FromArgb((int)(light*52),Color.White));
   Dot(g,x,y,.7f,Color.FromArgb((int)(light*250),Color.White));
  }
 }
 void DrawReset(Graphics g,int k,string id,float x,float y,float w,float h,Color c,int align,bool absolute){
  var s=Current==null?null:Current.Slot[k];
  if(s==null||!s.Reset.HasValue||Highlight==id+"unknown"){DrawField(g,id+"unknown",x,y,w,h,c,align);return;}
  if(!s.Valid||Highlight==id+"expired"){DrawField(g,id+"expired",x,y,w,h,c,align);return;}
  string date=s.Reset.Value.ToLocalTime().ToString("MM/dd HH:mm");
  string countdown=ResetText(k,true).Replace("后重置","");
  if(Sample&&s.Minutes==0){countdown=k==1?T("5天12小时"):T("2小时41分");date=k==1?"12/25 14:00":"12/20 04:41";}
  DrawField(g,id+"reset",x,y,w,h,c,align,absolute?date:countdown,Period(k),absolute?countdown:date);
 }
 void Normal(Graphics g){
  int k=Chosen;double p=P(k);
  Gauge(g,96,85,61,10.5f,p);
  DrawField(g,"n.left",43,55,106,42,ink,1,Pct(p),Period(k),p<0?"—":Pct(100-p));
  if(p<0||Highlight=="n.missing")DrawField(g,"n.missing",43,97,106,23,hint,1);
  else DrawField(g,"n.used",43,97,106,23,hint,1,Pct(100-p),Period(k),Pct(p));
  DrawReset(g,k,"n.",3,141,186,33,secondary,1,false);
  if(!Fresh&&p>=0)Dot(g,96,132,2.4f,warn);
 }
 void Header(Graphics g){
  DrawField(g,"title",58,12,80,32,ink,0);

  DrawField(g,"plan",143,15,62,26,PlanInk,1,Current==null?"":Current.Plan);
  bool running=focusEnd>DateTime.UtcNow||Highlight=="clock";
  Desktop.Card(g,265,12,104,32,16,running?ink:block,rail);
  var fc=running?block:ink;
  using(var pen=new Pen(fc,1.55f))g.DrawEllipse(pen,277,22,12,12);
  Line(g,283,24,283,28,fc,1.4f);Line(g,283,28,286,30,fc,1.4f);
  DrawField(g,running?"clock":"focus",294,15,68,26,fc,1,Sample?"18:20":FocusClock());
  Navigation(g);
 }
 void SingleDial(Graphics g,int k){
  Desktop.Card(g,17,57,352,181,CardRadius,Glass,Color.FromArgb(30,ink));
  if(k<0){
   Gauge(g,193,151,67,11,-1);
   DrawField(g,"d0.missing",132,130,122,42,hint,1);
   return;
  }
  double val=P(k);string id="d"+k+".";
  DrawField(g,id+"name",84,58,218,24,ink,1,Period(k));
  if(!Starlight)Gauge(g,193,155,67,11,val);
  var style=cfg.Get(id+"left").Copy();
  style.Size*=1.35f;
  var rect=new RectangleF(136,118,114,48);
  if(regions!=null)regions[id+"left"]=rect;
  InkText(g,style,Compose(id+"left",Pct(val),Period(k),Pct(100-val)),rect,ink,1);
  DrawField(g,id+"used",141,166,104,23,hint,1,Pct(100-val),Period(k),Pct(val));
  DrawReset(g,k,id,71,202,244,29,secondary,1,false);
 }
 void Dials(Graphics g){
  int single=Single;
  if(single!=-1){SingleDial(g,single);return;}
  for(int k=0;k<2;k++){
   int x=17+k*181,cx=x+85;double val=P(k);string id="d"+k+".";
   Desktop.Card(g,x,57,171,181,CardRadius,Glass,Color.FromArgb(30,ink));
   DrawField(g,id+"name",x+6,64,159,27,ink,1,Period(k));
   if(!Starlight)Gauge(g,cx,150,51,9,val);
   DrawField(g,id+"left",cx-43,123,86,35,ink,1,Pct(val),Period(k),val<0?"—":Pct(100-val));
   if(val<0||Highlight==id+"missing")DrawField(g,id+"missing",cx-43,158,86,21,hint,1);
   else DrawField(g,id+"used",cx-43,158,86,21,hint,1,Pct(100-val),Period(k),Pct(val));
   DrawReset(g,k,id,x+5,200,161,29,k==0?accent:secondary,1,false);
  }
 }
 void Rows(Graphics g){
  int single=Single;
  if(single==-2){SingleDial(g,single);return;}
  for(int k=0;k<2;k++){
   if(single>=0&&single!=k)continue;
   int y=single>=0?104:57+k*95;double val=P(k);string id="r"+k+".";
   Desktop.Card(g,17,y,352,86,CardRadius,Glass,Color.FromArgb(30,ink));
   DrawField(g,id+"name",32,y+5,94,30,ink,0,Period(k));
   DrawField(g,id+"used",129,y+5,116,30,hint,0,val<0?"—":Pct(100-val),Period(k),Pct(val));
   DrawField(g,id+"left",249,y+3,104,32,ink,2,Pct(val),Period(k),val<0?"—":Pct(100-val));
   if(!Starlight)Bar(g,33,y+39,319,8,val,!Fresh);
   DrawReset(g,k,id,33,y+53,158,26,hint,0,true);
   var d=Fresh?Reading.Change(baseline,online,k):null;
   if(d.HasValue&&Highlight!=id+"empty")DrawField(g,id+"change",194,y+53,159,26,accent,2,Fmt(d.Value));
   else DrawField(g,id+"empty",194,y+53,159,26,accent,2);
  }
 }
 void History(Graphics g){
  Desktop.Card(g,17,57,352,181,CardRadius,Glass,Color.FromArgb(30,ink));
  if(activity==null||!Fresh||Highlight=="waiting"||Highlight=="tip"){
   string why=hand!=null?T("手动模式下无法读取足迹"):!cfg.Online?T("请先开启官方查询"):!Fresh?T("等待官方额度连接"):activityFailure!=""?T(activityFailure):T("正在读取活动记录");
   DrawField(g,"waiting",28,107,330,41,ink,1,why);DrawField(g,"tip",28,150,330,37,hint,1);return;
  }
  var a=activity;
  DrawField(g,"hist",31,61,128,33,ink,0);
  DrawField(g,"streak",162,61,191,33,accent,2,Num(a.Streak),Num(a.Longest));
  var dates=Enumerable.Range(0,7).Select(i=>DateTime.UtcNow.Date.AddDays(i-6)).ToArray();
  double max=Math.Max(1,dates.Select(d=>a.Days.ContainsKey(d)?a.Days[d]:0).Max());
  for(int j=0;j<7;j++){
   int x=55+j*46;double amount;bool has=a.Days.TryGetValue(dates[j],out amount);
   float h=has&&amount>0?Math.Max(3,(float)(amount/max)*50):0;
   Box(g,x-11,169-h,22,h>0?h:2,h>0?5:1,h==0?rail:j==6?accent:secondary);
   string value=!has?"—":amount>=1e9?(amount/1e9).ToString("0.#")+"B":amount>=1e6?(amount/1e6).ToString("0.#")+"M":amount>=1e3?(amount/1e3).ToString("0.#")+"k":amount.ToString("0");
   DrawField(g,"amount"+j,x-22,147-h,44,20,has?ink:hint,1,value);
   DrawField(g,"date"+j,x-22,172,44,24,hint,1,dates[j].ToString("M/d",CultureInfo.InvariantCulture));
  }
  Line(g,32,199,353,199,rail);
  DrawField(g,"total",32,201,157,31,ink,0,Num(a.Total));DrawField(g,"peak",193,201,160,31,hint,2,Num(a.Peak));
 }
 void Footer(Graphics g){
  Dot(g,25,265,3.5f,Fresh?(Pale?Hex(0x109675):Hex(0x59d9a8)):warn);
  string time=Current==null?"":Current.At.ToLocalTime().ToString(Current.At.ToLocalTime().Date==DateTime.Today?"HH:mm:ss":"MM/dd HH:mm");

  if(cfg.Mode==2&&cfg.Tab==2&&activity!=null&&Fresh)
   DrawField(g,"syncday",36,246,160,36,hint,0,Sample?"10:18":activity.At.ToLocalTime().ToString("HH:mm"));
  else DrawField(g,"source",36,246,160,36,hint,0,Sample?T("示例数据"):Source,Sample?"10:18:36":time);
  if(!ShowLines)DrawField(g,"sync",198,246,168,36,warn,2,hand!=null?T("已暂停自动查询"):!cfg.Online?T("在线已关"):failure!=""?T(failure):pipe.Waiting?T("连接中…"):T("等待更新"));
 }
 // Compose labels and panels once per clock second or on a data, layout or input change.
 // The background and any moving gauge/bar are rendered directly every frame.
 Bitmap foreground;

 long layerSecond=-1;
 void InvalidateContent(){layerSecond=-1;Invalidate();}
 void ReleaseLayer(){
  for(int i=0;i<glowMaps.Length;i++)if(glowMaps[i]!=null){glowMaps[i].Dispose();glowMaps[i]=null;}
  if(sunField!=null){sunField.Dispose();sunField=null;}
  if(foreground!=null){foreground.Dispose();foreground=null;}
  layerSecond=-1;
 }
 protected override void Dispose(bool disposing){
  if(disposing){
   Stop();ClearStar();ReleaseLayer();
  }
  base.Dispose(disposing);
 }
 void Outline(Graphics g,int w,int h,int radius){
  using(var path=Rounded(new RectangleF(.5f,.5f,w-1,h-1),radius))
  using(var pen=new Pen(Color.FromArgb(36,ink)))g.DrawPath(pen,path);
 }
 void Content(Graphics g){
  Outline(g,CW,CH,PanelRadius);Header(g);if(cfg.Mode==3)MonitorPanel(g);else if(cfg.Tab==0)Dials(g);else if(cfg.Tab==1)Rows(g);else History(g);Footer(g);
 }
 void PaintLayer(Graphics g){
  long now=DateTime.UtcNow.Ticks/TimeSpan.TicksPerSecond;
  if(foreground!=null&&foreground.Size!=ClientSize)ReleaseLayer();
  if(foreground==null){
   foreground=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format32bppPArgb);
  }
  if(layerSecond!=now){
   using(var fg=Graphics.FromImage(foreground)){
    fg.Clear(Color.Transparent);fg.SmoothingMode=SmoothingMode.AntiAlias;
    fg.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
    fg.ScaleTransform(scale,scale);
    Content(fg);
   }
   layerSecond=now;
  }
  var state=g.Save();g.ResetTransform();g.DrawImageUnscaled(foreground,0,0);g.Restore(state);
 }
 internal void PaintCard(Graphics g,bool cache=false){
  g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
  g.ScaleTransform(scale,scale);
  if(cfg.BackgroundOnly){
   Sky(g,cache);DrawStarInfo(g);Navigation(g);return;
  }
  if(cfg.Mode==0){if(Starlight)Bar(g,2,2,200,22,P(Chosen),!Fresh);else Bar(g,0,0,176,10,P(Chosen),!Fresh);return;}
  if(cfg.Mode==1){if(activeTheme==0)NightCard(g);NormalPage(g);Outline(g,NormalWidth,184,PanelRadius);return;}
  Sky(g,cache);
  PlanBadge(g);Buddy(g);
  if(cache)PaintLayer(g);else Content(g);
  if(magnetPreview)MagnetRing(g,Portrait.X+Portrait.Width/2f,Portrait.Y+Portrait.Height/2f,(float)SnapRadius,1);
  if(ShowLines)ScrollLines(g);
  if(cfg.Mode==3){MonitorBars(g);return;}
  if(Starlight&&Single!=-1){
   int single=Single;
   if(single>=0&&cfg.Tab==0)Gauge(g,193,155,67,11,P(single));
   if(single>=0&&cfg.Tab==1)Bar(g,33,140,319,14,P(single),!Fresh);
  }else if(Starlight)for(int k=0;k<2;k++){
   if(cfg.Tab==0)Gauge(g,102+181*k,150,51,9,P(k));
   else if(cfg.Tab==1)Bar(g,33,93+95*k,319,14,P(k),!Fresh);
  }
 }
 protected override void OnPaint(PaintEventArgs e){PaintCard(e.Graphics,true);base.OnPaint(e);}
}
}

