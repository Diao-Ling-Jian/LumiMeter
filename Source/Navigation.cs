using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace LumiMeter {
partial class Meter {
 internal const int NormalWidth=248;
 int pressTab=-1,hoverTab=-1;
 Point pressPoint;
 bool ActivityPage{get{return cfg.Mode==1?cfg.NormalView==2:cfg.Mode==2&&cfg.Tab==2;}}
 const int SettingsKey=3,TraceKey=4,MonitorKey=5,PinKey=6;
 static readonly int[] normalKeys={0,1,2,SettingsKey};
 static readonly int[] expandedKeys={PinKey,0,1,2,MonitorKey,SettingsKey};
 int[] SideKeys{get{return cfg.Mode>=2?expandedKeys:normalKeys;}}
 RectangleF SideKey(int i){
  if(cfg.Mode==1)return new RectangleF(203,12+i*42,34,34);
  if(i==PinKey)return new RectangleF(396,9,38,38);
  int row=i==SettingsKey?4:i==MonitorKey?3:i;
  return new RectangleF(396,46+row*49,38,38);
 }
 internal int ViewAt(Point point){
  float x=point.X/scale,y=point.Y/scale;
  if(cfg.Mode==3&&new RectangleF(17,107,352,134).Contains(x,y))return TraceKey;
  foreach(int i in SideKeys){
   if(cfg.Mode!=0&&SideKey(i).Contains(x,y))return i;
  }
  return -1;
 }
 void SetHover(int index){
  Cursor=Cursors.Default;
  if(hoverTab==index)return;
  hoverTab=index;InvalidateContent();
 }
 void ChooseView(int index){
  if(index==PinKey&&cfg.Mode>=2){SwitchPreview();return;}
  if(index==MonitorKey&&cfg.Mode>=2){cfg.Mode=3;Apply();return;}
  if(index==TraceKey&&cfg.Mode==3){InspectTrace();return;}
  if(index==SettingsKey&&cfg.Mode!=0){
   var r=SideKey(SettingsKey);
   menu.Show(PointToScreen(new Point(Pixels((int)r.Right+5),Pixels((int)r.Y))));
   return;
  }
  if(index<0||index>2||cfg.Mode==0)return;
  if(cfg.Mode==1)cfg.NormalView=index;else {cfg.Tab=index;cfg.Mode=2;}
  Save();UpdateFlow();InvalidateContent();
 }
 void Navigation(Graphics g){
  if(cfg.Mode>=2)Line(g,384,20,384,CH-20,Color.FromArgb(140,rail));
  else Line(g,191,22,191,162,Color.FromArgb(125,rail));
  foreach(int i in SideKeys){
   var r=SideKey(i);bool active=i==PinKey?preview:i==MonitorKey?cfg.Mode==3:i==SettingsKey?menu.Visible:cfg.Mode!=3&&(cfg.Mode==2?cfg.Tab:cfg.NormalView)==i;
   Color fg=active?ink:hint;
   Box(g,r.X,r.Y,r.Width,r.Height,9,active?Color.FromArgb(30,ink):hoverTab==i?Color.FromArgb(16,ink):Color.Transparent);
   float x=r.X+r.Width/2,y=r.Y+r.Height/2;
   using(var pen=new Pen(fg,1.8f)){
    pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
    if(i==PinKey){
     var state=g.Save();g.TranslateTransform(x,y+4);g.RotateTransform(preview?0:35);
     var pin=new[]{new PointF(-4,-7),new PointF(4,-7),new PointF(3,-1),new PointF(6,2),new PointF(-6,2),new PointF(-3,-1)};
     if(preview)using(var brush=new SolidBrush(fg))g.FillPolygon(brush,pin);
     g.DrawPolygon(pen,pin);g.DrawLine(pen,0,2,0,8);g.Restore(state);
    }else if(i==MonitorKey){
     g.DrawLines(pen,new[]{new PointF(x-9,y),new PointF(x-5,y),new PointF(x-2,y-7),
      new PointF(x+2,y+7),new PointF(x+5,y),new PointF(x+9,y)});
    }else if(i==0){
     g.DrawArc(pen,x-8,y-7,16,16,143,254);
     g.DrawLine(pen,x,y+1,x+4.1f,y-3.2f);Dot(g,x,y+1,1.7f,fg);
    }else if(i==1){
     for(int j=-1;j<=1;j++){
      Dot(g,x-7,y+j*5,1.25f,fg);g.DrawLine(pen,x-2.5f,y+j*5,x+7,y+j*5);
     }
    }else if(i==SettingsKey){
     var teeth=new PointF[32];
     for(int j=0;j<teeth.Length;j++){
      double angle=(j-.5)*Math.PI/16;
      float radius=j%4<2?8.8f:6.9f;
      teeth[j]=new PointF(x+radius*(float)Math.Cos(angle),y+radius*(float)Math.Sin(angle));
     }
     g.DrawPolygon(pen,teeth);
     g.DrawEllipse(pen,x-2.8f,y-2.8f,5.6f,5.6f);
    }else{
     Box(g,x-8,y,3.8f,7,1.6f,fg);Box(g,x-1.9f,y-7,3.8f,14,1.6f,fg);
     Box(g,x+4.2f,y-3,3.8f,10,1.6f,fg);
    }
   }
  }
 }
 void NormalPage(Graphics g){
  if(cfg.NormalView==0)Normal(g);
  else if(cfg.NormalView==1)CompactRows(g);
  else CompactHistory(g);
  Navigation(g);
 }
 void CompactRows(Graphics g){
  int single=Single;
  if(single==-2){DrawField(g,"n.missing",12,70,167,42,hint,1);return;}
  for(int i=0;i<2;i++){
   if(single>=0&&single!=i)continue;
   int y=single>=0?54:12+84*i;var id="small"+i+".";double v=P(i);
   DrawField(g,id+"name",16,y,86,29,ink,0,Period(i));
   DrawField(g,id+"left",103,y,74,29,ink,2,Pct(v),Period(i),v<0?"—":Pct(100-v));
   if(Starlight)Bar(g,17,y+32,158,13,v,!Fresh);
   else Bar(g,17,y+34,158,8,v,!Fresh);
   DrawReset(g,i,id,16,y+49,160,22,hint,0,false);
  }
  if(single==-1)Line(g,17,92,175,92,rail);
 }
 void CompactHistory(Graphics g){
  DrawField(g,"mini.title",16,10,161,26,ink,0);
  if(activity==null||!Fresh||Highlight=="mini.wait"){
   string why=hand!=null?T("手动模式，足迹已暂停"):!cfg.Online?T("请先开启官方查询"):!Fresh?T("等待官方额度连接"):activityFailure!=""?T(activityFailure):T("正在读取活动记录");
   DrawField(g,"mini.wait",12,70,167,42,hint,1,why);return;
  }
  var a=activity;
  var days=Enumerable.Range(0,7).Select(i=>DateTime.UtcNow.Date.AddDays(i-6)).ToArray();
  var measured=days.Where(k=>a.Days.ContainsKey(k)).Select(k=>a.Days[k]).ToArray();
  double max=measured.Length==0?1:Math.Max(1,measured.Max());
  string summary=measured.Length==0?T("暂无记录"):Num(measured.Sum());
  DrawField(g,"mini.sum",16,35,164,32,accent,0,summary);
  DrawField(g,"mini.streak",16,67,162,20,hint,0,Num(a.Streak));
  for(int k=0;k<7;k++){
   int x=18+k*23;double n;
   if(!a.Days.TryGetValue(days[k],out n)){Line(g,x+3,141,x+15,141,hint,2);continue;}
   float h=Math.Max(3,(float)(n/max)*50);
   Box(g,x,144-h,17,h,4,k==6?accent:secondary);
  }
  DrawField(g,"mini.start",16,148,68,24,hint,0,days[0].ToString("M/d",CultureInfo.InvariantCulture));
  DrawField(g,"mini.end",86,148,93,24,hint,2,days[6].ToString("M/d",CultureInfo.InvariantCulture));
 }
}
}
