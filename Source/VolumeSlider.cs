using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace LumiMeter {
sealed class VolumeSlider:Control {
 int level;
 bool dragging;
 public event EventHandler ValueChanged;
 public int Value {
  get{return level;}
  set{
   int n=Math.Max(0,Math.Min(100,value));
   if(n==level)return;
   level=n;AccessibleDescription=n+"%";Invalidate();
   if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);
  }
 }
 public VolumeSlider(int initial,bool light){
  DoubleBuffered=true;ResizeRedraw=true;TabStop=true;
  AccessibleDescription="0%";AccessibleRole=AccessibleRole.Slider;
  BackColor=light?Color.White:Color.FromArgb(40,40,42);
  ForeColor=light?Color.FromArgb(32,32,34):Color.WhiteSmoke;
  Cursor=Cursors.Hand;Value=initial;
 }
 float Inset{get{return Height*.4f;}}
 void Seek(int x){Value=(int)Math.Round(100*(x-Inset)/Math.Max(1,Width-2*Inset));}
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);
  if(e.Button==MouseButtons.Left){Focus();Capture=true;dragging=true;Seek(e.X);}
 }
 protected override void OnMouseMove(MouseEventArgs e){
  base.OnMouseMove(e);
  if(dragging&&Capture)Seek(e.X);
 }
 protected override void OnMouseUp(MouseEventArgs e){
  if(e.Button==MouseButtons.Left&&dragging){dragging=false;Capture=false;}
  base.OnMouseUp(e);
 }
 protected override void OnMouseCaptureChanged(EventArgs e){
  if(!Capture)dragging=false;
  base.OnMouseCaptureChanged(e);
 }
 protected override bool IsInputKey(Keys key){
  var k=key&Keys.KeyCode;
  return (k>=Keys.End&&k<=Keys.Down)||base.IsInputKey(key);
 }
 protected override void OnKeyDown(KeyEventArgs e){
  switch(e.KeyCode){
   case Keys.Home:Value=0;break;
   case Keys.End:Value=100;break;
   case Keys.Left:case Keys.Down:Value--;break;
   case Keys.Right:case Keys.Up:Value++;break;
   default:base.OnKeyDown(e);return;
  }
  e.Handled=true;
 }
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  float y=Height*.5f,x=Inset+(Width-2*Inset)*Value/100f,r=Height*.205f;
  using(var track=new Pen(Color.FromArgb(40,ForeColor),Height*.113f))
  using(var fill=new SolidBrush(ForeColor)){
   track.StartCap=track.EndCap=LineCap.Round;
   g.DrawLine(track,Inset,y,Width-Inset,y);
   track.Color=ForeColor;
   if(Value>0)g.DrawLine(track,Inset,y,x,y);
   if(Focused&&ShowFocusCues){
    using(var ring=new Pen(Color.FromArgb(110,ForeColor),Height*.04f))
     g.DrawEllipse(ring,x-r*1.48f,y-r*1.48f,r*2.96f,r*2.96f);
   }
   g.FillEllipse(fill,x-r,y-r,2*r,2*r);
  }
 }
}
}
