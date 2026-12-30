using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LumiMeter {
// A per-pixel alpha window. Upload the sprite once, then move the HWND only.
sealed class BuddyWindow:Form {
 [StructLayout(LayoutKind.Sequential,Pack=1)]
 struct Blend {public byte Op,Flags,Alpha,Format;}
 [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr window,IntPtr dest,ref Point at,ref Size size,IntPtr src,ref Point origin,int key,ref Blend blend,int flags);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 protected override bool ShowWithoutActivation{get{return true;}}
 readonly bool clickThrough;
 protected override CreateParams CreateParams{get{
  var p=base.CreateParams;p.ExStyle|=0x08080080;
  if(clickThrough)p.ExStyle|=0x20; // WS_EX_TRANSPARENT on a layered window
  return p;
 }}
 internal BuddyWindow(bool preview=false){
  clickThrough=preview;
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
 }
 internal bool Render(Form owner,int side,Point at,Action<Graphics> draw){
  var size=new Size(side,side);
  // UpdateLayeredWindow alone does not refresh WinForms' cached bounds.
  Bounds=new Rectangle(at,size);
  using(var image=new Bitmap(side,side,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(image)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.SmoothingMode=SmoothingMode.AntiAlias;
    draw(g);
   }
   IntPtr dc=CreateCompatibleDC(IntPtr.Zero);
   if(dc==IntPtr.Zero)return false;
   IntPtr bitmap=IntPtr.Zero,old=IntPtr.Zero;
   try{
    bitmap=image.GetHbitmap(Color.FromArgb(0));
    old=SelectObject(dc,bitmap);
    var origin=Point.Empty;var blend=new Blend{Alpha=255,Format=1};
    if(old==IntPtr.Zero||!UpdateLayeredWindow(Handle,IntPtr.Zero,ref at,ref size,dc,ref origin,0,ref blend,2))return false;
   }finally{
    if(old!=IntPtr.Zero)SelectObject(dc,old);
    if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);
    DeleteDC(dc);
   }
  }
  if(!Visible)Show(owner);
  return true;
 }
}
}
