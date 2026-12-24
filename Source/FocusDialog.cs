using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace LumiMeter {
partial class Meter {
 internal const int MaxFocusMinutes=24*60;
 internal static int FocusMinutes(string hours,string minutes){
  int h,m;
  if(!int.TryParse(hours,NumberStyles.None,CultureInfo.InvariantCulture,out h)||h>24||
     !int.TryParse(minutes,NumberStyles.None,CultureInfo.InvariantCulture,out m)||m>59)return 0;
  int total=h*60+m;
  return total<=MaxFocusMinutes?total:0;
 }
 internal Form FocusDialog(){
  var f=new Form{Text=T("自定义专注时长"),Font=new Font(Font.FontFamily,Pixels(12),GraphicsUnit.Pixel),AutoScaleMode=AutoScaleMode.None,
   ClientSize=new Size(Pixels(318),Pixels(152)),BackColor=block,ForeColor=ink,
   FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,
   StartPosition=FormStartPosition.CenterScreen,TopMost=true,ShowInTaskbar=false};
  var inputs=new TextBox[2];
  for(int i=0;i<2;i++){
   int x=20+i*146;
   string unit=T(i==0?"小时":"分钟").Trim();
   inputs[i]=new TextBox{Name=i==0?"hours":"minutes",AccessibleName=unit,Text=i==0?"0":"25",
    TextAlign=HorizontalAlignment.Center,BackColor=bg,ForeColor=ink,
    Location=new Point(Pixels(x),Pixels(22)),Width=Pixels(76),TabIndex=i};
   f.Controls.Add(inputs[i]);
   f.Controls.Add(new Label{Text=unit,AutoSize=true,Location=new Point(Pixels(x+85),Pixels(25))});
  }
  var hintLabel=new Label{Text=T("请输入 1 分钟至 24 小时的时长"),ForeColor=hint,
   Bounds=new Rectangle(Pixels(20),Pixels(58),Pixels(280),Pixels(28))};
  var cancel=new Button{Text=T("取消"),DialogResult=DialogResult.Cancel,TabIndex=3,
   Bounds=new Rectangle(Pixels(101),Pixels(97),Pixels(90),Pixels(34)),FlatStyle=FlatStyle.Flat};
  var start=new Button{Text=T("开始计时"),DialogResult=DialogResult.OK,TabIndex=2,
   Bounds=new Rectangle(Pixels(201),Pixels(97),Pixels(97),Pixels(34)),FlatStyle=FlatStyle.Flat,
   BackColor=accent,ForeColor=block};
  start.FlatAppearance.BorderSize=0;
  cancel.FlatAppearance.BorderColor=rail;
  f.Controls.AddRange(new Control[]{hintLabel,start,cancel});
  f.AcceptButton=start;f.CancelButton=cancel;
  EventHandler validate=(s,e)=>{
   int duration=FocusMinutes(inputs[0].Text,inputs[1].Text);
   start.Enabled=duration>0;
   hintLabel.ForeColor=start.Enabled?hint:warn;
   f.Tag=duration;
  };
  foreach(var input in inputs){
   input.TextChanged+=validate;
   input.Enter+=(s,e)=>((TextBox)s).SelectAll();
  }
  validate(null,EventArgs.Empty);
  Desktop.TitleBar(f,!Pale);
  return f;
 }
 void CustomFocus(){
  modal=true;
  try{
   using(var dialog=FocusDialog()){
    if(dialog.ShowDialog()==DialogResult.OK)FocusTimer((int)dialog.Tag);
   }
  }finally{modal=false;}
 }
}
}
