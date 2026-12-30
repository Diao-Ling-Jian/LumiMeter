using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LumiMeter {
partial class Meter {
 const float BodyLeft=103,BodyWidth=249,TrackTop=144,TrackHeight=88;
 float traceX,traceMaxX,traceGrab;
 RectangleF traceBottom,traceRight;
 int traceDrag;

 void ClearTrace(){
  trace.Clear();traceOffset=0;traceX=traceMaxX=0;
  traceRight=traceBottom=RectangleF.Empty;
 }
 void PaintTrace(Graphics g){
  int end=trace.Count-traceOffset,first=Math.Max(0,end-RowsVisible);
  float width=BodyWidth;
  var lines=new string[end-first];
  var overflow=new float[lines.Length];
  var normal=cfg.Get("monitor.event");
  var done=cfg.Get("monitor.done");
  using(var regular=normal.FontAt(normal.Size))
  using(var completed=done.FontAt(done.Size))
  using(var brush=new SolidBrush(ink))
  using(var fmt=new StringFormat(StringFormat.GenericTypographic){
   LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap|StringFormatFlags.NoClip}){
   // Measure the same strings and fonts we draw. Long names scroll under
   // the clip, while timestamps and status dots remain fixed.
   for(int i=first;i<end;i++){
    bool finishedRow=trace[i].Kind=="done";
    string key=finishedRow?"monitor.done":"monitor.event";
    string text=Compose(key,TraceLabel(trace[i].Text));
    lines[i-first]=text;
    float measured=g.MeasureString(text,finishedRow?completed:regular,PointF.Empty,fmt).Width+3;
    overflow[i-first]=Math.Max(0,measured-BodyWidth);
    width=Math.Max(width,measured);
   }
   traceMaxX=width-BodyWidth;traceX=Math.Min(traceX,traceMaxX);
   for(int i=first;i<end;i++){
    var entry=trace[i];float y=142+23*(i-first);
    Color marker=entry.Kind=="folder"?warn:entry.Kind=="file"?secondary:entry.Kind=="cancel"?warn:entry.Kind=="done"?Hex(0x29b78b):accent;
    DrawField(g,"monitor.time",30,y,55,20,hint,0,entry.Utc.ToLocalTime().ToString("HH:mm:ss"));
    Dot(g,92,y+10,2.7f,marker);
    bool finishedRow=entry.Kind=="done";
    var box=new RectangleF(BodyLeft,y,BodyWidth,20);
    if(regions!=null)regions[finishedRow?"monitor.done":"monitor.event"]=box;
    var state=g.Save();
    g.SetClip(box,CombineMode.Intersect);
    float shift=Math.Min(traceX,overflow[i-first]);
    g.DrawString(lines[i-first],finishedRow?completed:regular,brush,BodyLeft-shift,y+10,fmt);
    g.Restore(state);
   }
  }
  if(regions!=null)regions["monitor.time"]=new RectangleF(30,142,55,23*(end-first)-3);
  traceBottom=traceRight=RectangleF.Empty;
  if(traceMaxX>0){
   float size=Math.Max(16,BodyWidth*BodyWidth/width);
   traceBottom=new RectangleF(BodyLeft+(BodyWidth-size)*traceX/traceMaxX,234,size,2.5f);
  }
  if(trace.Count>RowsVisible){
   float size=Math.Max(12,TrackHeight*RowsVisible/trace.Count);
   traceRight=new RectangleF(359,TrackTop+(TrackHeight-size)*first/(trace.Count-RowsVisible),2.5f,size);
  }
  PaintThumb(g,traceBottom,1);PaintThumb(g,traceRight,2);
 }
 void PaintThumb(Graphics g,RectangleF r,int axis){
  if(!r.IsEmpty)Box(g,r.X,r.Y,r.Width,r.Height,1.25f,Color.FromArgb(traceDrag==axis?230:145,hint));
 }
 bool BeginTraceDrag(Point point){
  if(cfg.Mode!=3||cfg.BackgroundOnly||trace.Count==0)return false;
  float x=point.X/scale,y=point.Y/scale;
  if(!traceRight.IsEmpty&&x>=353&&x<=368&&y>=TrackTop-3&&y<=TrackTop+TrackHeight+3){
   traceDrag=2;
   traceGrab=y>=traceRight.Top&&y<=traceRight.Bottom?y-traceRight.Top:traceRight.Height/2;
  }else if(!traceBottom.IsEmpty&&x>=BodyLeft&&x<=BodyLeft+BodyWidth&&y>=230&&y<=241){
   traceDrag=1;
   traceGrab=x>=traceBottom.Left&&x<=traceBottom.Right?x-traceBottom.Left:traceBottom.Width/2;
  }else return false;
  Capture=true;MoveTraceDrag(point);return true;
 }
 void MoveTraceDrag(Point point){
  if(traceDrag==1){
   float ratio=(point.X/scale-BodyLeft-traceGrab)/(BodyWidth-traceBottom.Width);
   traceX=traceMaxX*Math.Max(0,Math.Min(1,ratio));
  }else if(traceDrag==2){
   float ratio=(point.Y/scale-TrackTop-traceGrab)/(TrackHeight-traceRight.Height);
   int range=Math.Max(0,trace.Count-RowsVisible);
   traceOffset=range-(int)Math.Round(range*Math.Max(0,Math.Min(1,ratio)));
  }
  InvalidateContent();
 }
}
}
