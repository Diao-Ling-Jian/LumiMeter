using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LumiMeter {
// WinForms can relay pointer messages to an ancestor of an open drop-down.
// Hit-test its visible descendants first, even when the child opens back over it.
sealed class MenuLayer:NativeWindow {
 readonly ToolStripDropDown menu;
 internal MenuLayer(ToolStripDropDown owner){
  menu=owner;
  menu.HandleCreated+=(s,e)=>AssignHandle(menu.Handle);
  menu.HandleDestroyed+=(s,e)=>ReleaseHandle();
  if(menu.IsHandleCreated)AssignHandle(menu.Handle);
  menu.Opened+=(s,e)=>Align();
 }
 internal static int Side(int left,int right,int width,Rectangle area,bool preferLeft){
  bool fitsLeft=left-width>=area.Left,fitsRight=right+width<=area.Right;
  if(fitsLeft&&(preferLeft||!fitsRight))return left-width;
  if(fitsRight)return right;
  return Math.Max(area.Left,Math.Min(area.Right-width,preferLeft?left-width:right));
 }
 // ToolStripDropDown re-applies the owner item's default position on a
 // managed Bounds change, including its gap over the grandparent menu.
 [DllImport("user32.dll")]
 static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
 internal static bool Place(ToolStripDropDown popup,Point at){
  const uint keepSizeOrderAndFocus=0x1|0x4|0x10;
  return SetWindowPos(popup.Handle,IntPtr.Zero,at.X,at.Y,0,0,keepSizeOrderAndFocus);
 }
 void Align(){
  var parent=menu.OwnerItem==null?null:menu.OwnerItem.Owner as ToolStripDropDown;
  if(parent==null)return;
  var ancestor=parent.OwnerItem==null?null:parent.OwnerItem.Owner as ToolStripDropDown;
  bool left=ancestor==null?menu.Left<parent.Left:parent.Left<ancestor.Left;
  var area=Screen.FromControl(parent).WorkingArea;
  int x=Side(parent.Left,parent.Right,menu.Width,area,left);
  if(menu.Left!=x)Place(menu,new Point(x,menu.Top));
 }
 internal static bool Covered(ToolStripDropDown owner,Point screen){
  foreach(ToolStripItem item in owner.Items){
   var branch=item as ToolStripDropDownItem;
   if(branch==null||!branch.HasDropDownItems||!branch.DropDown.Visible)continue;
   var child=branch.DropDown;
   if(child.Bounds.Contains(screen)&&(child.Region==null||child.Region.IsVisible(child.PointToClient(screen))))return true;
   if(Covered(child,screen))return true;
  }
  return false;
 }
 protected override void WndProc(ref Message m){
  // Preserve mouse leave, keyboard navigation and genuine outside clicks.
  if((m.Msg>=0x200&&m.Msg<=0x209)||m.Msg==0x2a1){
   int p=unchecked((int)m.LParam.ToInt64());
   var point=new Point((short)p,(short)(p>>16));
   if(menu.ClientRectangle.Contains(point)&&Covered(menu,menu.PointToScreen(point)))return;
  }
  base.WndProc(ref m);
 }
}
}
