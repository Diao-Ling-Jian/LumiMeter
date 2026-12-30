using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace LumiMeter {
// Shared shapes for the overlay, preference windows and context menus.
static class Desktop {
 internal static void Curve(Control c,int radius){
  Action update=()=>{
   if(c.Width<2||c.Height<2)return;
   using(var path=Meter.Rounded(c.ClientRectangle,radius)){
    var old=c.Region;c.Region=new Region(path);if(old!=null)old.Dispose();
   }
  };
  c.SizeChanged+=(o,e)=>update();update();
  var menu=c as ToolStripDropDown;
  if(menu!=null)new MenuLayer(menu);
 }
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 internal static void TitleBar(Form f,bool dark){
  f.HandleCreated+=(o,e)=>{
   int val=dark?1:0;
   try{DwmSetWindowAttribute(f.Handle,20,ref val,4);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
  };
 }
 internal static void Card(Graphics g,float x,float y,float w,float h,float radius,Color fill,Color stroke){
  using(var path=Meter.Rounded(new RectangleF(x,y,w,h),radius)){
   using(var b=new SolidBrush(fill))g.FillPath(b,path);
   using(var pen=new Pen(stroke,1))g.DrawPath(pen,path);
  }
 }
}
sealed class DesktopMenu:ToolStripProfessionalRenderer {
 readonly Color paper,ink,hover,line,red;
 internal static int Radius(Font font){return Math.Max(9,font.Height*3/4);}
 static int Shift(ToolStripItem m){return m.Tag is string?Math.Max(4,m.Font.Height*3/8):0;}
 public DesktopMenu(bool dark){
  paper=dark?Color.FromArgb(40,40,42):Color.White;
  ink=dark?Color.WhiteSmoke:Color.FromArgb(30,30,31);
  hover=dark?Color.FromArgb(64,64,67):Color.FromArgb(242,242,242);
  line=dark?Color.FromArgb(75,75,76):Color.FromArgb(225,225,225);
  red=Color.FromArgb(255,116,123);
  RoundedEdges=false;
 }
 public void Style(ToolStripDropDown menu,Font font,bool root){
  menu.BackColor=paper;menu.ForeColor=ink;menu.Font=font;menu.Renderer=this;
  int u=Math.Max(1,font.Height/4);
  menu.Padding=new Padding(u,2*u,u,2*u);
  foreach(ToolStripItem item in menu.Items){
   var m=item as ToolStripMenuItem;
   if(m==null)continue;
   m.Padding=new Padding(u+2,u+2,(root?5:3)*u,u+2);
   m.Margin=new Padding(0,m==menu.Items[0]?u:1,0,m==menu.Items[menu.Items.Count-1]?u:1);
   if(root)m.Tag=Symbol(m.Name);
   if(m.HasDropDownItems)Style(m.DropDown,font,false);
  }
  if(!(menu is ContextMenuStrip)&&menu.Region==null)Desktop.Curve(menu,Radius(font));
 }
 static string Symbol(string label){
  if(label.StartsWith("专注"))return "\uE916";
  switch(label){
   case "模式":return "\uE8A9";
   case "配色":return "\uE790";
   case "位置":return "\uE7C2";
   case "动效":return "\uE9D9";
   case "声音":return "\uE767";
   case "额度提醒":return "\uEA8F";
   case "数据":return "\uE9D2";
   case "刷新":return "\uE72C";
   case "登录待命":return "\uE7E8";
   case "编辑":return "\uE70F";
   case "连接详情":return "\uE946";
   default:return "\uE7E8";
  }
 }
 protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(paper);}
 protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
 protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=Meter.Rounded(new RectangleF(.5f,.5f,e.ToolStrip.Width-1,e.ToolStrip.Height-1),Radius(e.ToolStrip.Font)))
  using(var b=new Pen(line))e.Graphics.DrawPath(b,p);
 }
 protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
  var m=e.Item as ToolStripMenuItem;if(m==null)return;
  int inset=Math.Max(4,m.Font.Height/3);
  int width=Math.Min(m.Width,e.ToolStrip.ClientSize.Width-m.Bounds.Left)-2*inset-1;
  if(width<1)return;
  int radius=Radius(m.Font)-inset+1;
  if(m.Name.StartsWith("退出")){
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   bool hot=m.Selected||m.Pressed;
   Desktop.Card(e.Graphics,inset,0,width,m.Height-1,radius,hot?Color.FromArgb(87,40,53):Color.FromArgb(73,35,47),hot?red:Color.FromArgb(73,35,47));
   return;
  }
  if(m.Selected||m.Pressed){
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var path=Meter.Rounded(new RectangleF(inset,0,width,m.Height-1),radius))
   using(var b=new SolidBrush(hover))e.Graphics.FillPath(b,path);
  }
 }
 protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
  var m=e.Item as ToolStripMenuItem;
  e.TextColor=e.Item.Name.StartsWith("退出")?red:ink;
  if(m!=null&&m.Tag is string&&!m.Checked){
   using(var f=new Font("Segoe MDL2 Assets",e.TextFont.Size+1))
    TextRenderer.DrawText(e.Graphics,(string)m.Tag,f,new Rectangle(Shift(m),0,e.TextRectangle.Left,m.Height),e.TextColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
  }
  var area=e.TextRectangle;
  area.X+=Shift(e.Item);area.Y=0;area.Height=e.Item.Height;
  TextRenderer.DrawText(e.Graphics,e.Text,e.TextFont,area,e.TextColor,
    TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
 }
 protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e){
  var r=e.ImageRectangle;float x=r.Left+r.Width*.5f+Shift(e.Item)+r.Width*.125f,y=r.Top+r.Height*.5f,u=r.Width/16f;
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=new Pen(ink,1.8f*u))e.Graphics.DrawLines(p,new[]{new PointF(x-5*u,y),new PointF(x-1*u,y+4*u),new PointF(x+6*u,y-4*u)});
 }
 protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){
  var r=e.ArrowRectangle;float x=r.Left+r.Width/2f,y=r.Top+r.Height/2f,u=e.Item.Height/10f;
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var pen=new Pen(ink,Math.Max(1,u*.44f)))e.Graphics.DrawLines(pen,new[]{new PointF(x-u/2,y-u),new PointF(x+u/2,y),new PointF(x-u/2,y+u)});
 }
 protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
  int y=e.Item.Height/2;
  using(var p=new Pen(line))e.Graphics.DrawLine(p,9,y,e.Item.Width-9,y);
 }
}
}
