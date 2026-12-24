using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace LumiMeter {
sealed class QuietNotice:Form {
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x080800A0;return cp;}}
 public QuietNotice(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;Opacity=.98;}
}
sealed class NoticeLine{
 public string Key;public string[] Args;
 public NoticeLine(string key,params string[] args){Key=key;Args=args;}
}
partial class Meter {
 QuietNotice popup;
 readonly Timer popupTimer=new Timer{Interval=6000};
 void CloseCustomNotice(){
  popupTimer.Stop();
  if(popup!=null){popup.Close();popup.Dispose();popup=null;}
  if(finished)popupTimer.Dispose();
 }
 void Dismiss(object sender,EventArgs args){CloseCustomNotice();}
 void DisplayNotice(string title,params NoticeLine[] details){
  if(!tray.Visible)return;
  string body=String.Join(cfg.English?", ":"，",details.Select(d=>Compose(d.Key,d.Args)).Where(x=>x.Length>0));
  if(Compose(title)==""&&body=="")return;
  if(!Visible){
   Notice(Compose(title),body.Length==0?" ":body);return;
  }
  CloseCustomNotice();
  var area=Screen.FromControl(this).WorkingArea;
  int height=50+details.Length*31;
  var p=new QuietNotice{ClientSize=new Size(Pixels(330),Pixels(height)),BackColor=block};
  popup=p;
  int left=Math.Max(area.Left+5,Math.Min(Right-p.Width,area.Right-p.Width-5));
  int top=Bottom+p.Height+12<area.Bottom?Bottom+6:Math.Max(area.Top,Top-p.Height-6);
  p.Location=new Point(left,top);p.StartPosition=FormStartPosition.Manual;
  using(var path=Rounded(p.ClientRectangle,Pixels(14)))p.Region=new Region(path);
  p.Paint+=(s,e)=>{
   var g=e.Graphics;g.ScaleTransform(scale,scale);g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
   DrawField(g,title,17,8,296,33,accent,0);
   for(int j=0;j<details.Length;j++)DrawField(g,details[j].Key,17,40+j*31,296,31,ink,0,details[j].Args);
  };
  p.Click+=Dismiss;p.Show();popupTimer.Tick-=Dismiss;popupTimer.Tick+=Dismiss;popupTimer.Start();
 }
 internal static Size SubSize(string kind){
  return kind=="manual"?new Size(410,263):kind=="alert"?new Size(406,300):new Size(552,342);
 }
 internal void SubPanel(Graphics g,string kind,bool error){
  g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
  if(kind=="alert"){
   int y=8;
   foreach(var n in new[]{new NoticeLine("alert.title"),new NoticeLine("alert.low",T("5小时"),"20%"),new NoticeLine("alert.reset",T("每周")),
    new NoticeLine("alert.begin"),new NoticeLine("alert.count","25"),new NoticeLine("alert.end"),new NoticeLine("alert.change","4"),new NoticeLine("alert.rest")}){
    bool heading=n.Key=="alert.title"||n.Key=="alert.begin"||n.Key=="alert.end";
    DrawField(g,n.Key,22,y,362,34,heading?accent:ink,0,n.Args);y+=35;
   }return;
  }
  if(kind=="manual"){
   Desktop.Card(g,232,51,154,34,11,muted,rail);
   Desktop.Card(g,232,93,154,34,11,muted,rail);
   DrawField(g,"manual.title",22,9,365,36,ink,0);
   DrawField(g,"manual.hour",22,53,202,32,ink,0);
   DrawField(g,"manual.week",22,95,202,32,ink,0);
   DrawField(g,"manual.note",22,137,365,29,hint,0);
   DrawField(g,"manual.return",22,166,365,29,hint,0);
   if(error)DrawField(g,"manual.invalid",22,211,235,35,warn,0);
   if(Sample){

    Box(g,268,210,116,38,19,ink);
    DrawField(g,"manual.ok",269,210,114,38,bg,1);
   }return;
  }
  string state=hand!=null?T("手动模式"):!cfg.Online?T("已停用在线查询"):failure!=""?T(failure):pipe.Waiting?T("正在查询"):Fresh?T("已连接"):T("等待 ChatGPT 前台窗口");
  string path=String.IsNullOrEmpty(cfg.ChosenExe)?processCli??cli:cfg.ChosenExe;
  string stamp=Current==null?T("无"):Current.At.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
  Desktop.Card(g,10,46,532,171,16,muted,Color.FromArgb(18,ink));
  DrawField(g,"info.title",21,7,510,40,ink,0);
  DrawField(g,"info.state",21,53,510,30,accent,0,Sample?T("已连接"):state);
  DrawField(g,"info.from",21,86,510,29,ink,0,Sample?T("示例数据"):Source,Sample?"12/20 10:18":stamp);
  DrawField(g,"info.every",21,117,510,29,ink,0,cfg.Interval.ToString());
  DrawField(g,"info.local",21,148,510,29,ink,0,cfg.Local?T("允许"):T("关闭"));
  DrawField(g,"info.cli",21,179,510,33,ink,0,Sample?@"ChatGPT\resources\codex.exe":path??T("未找到"));
  Line(g,21,222,529,222,rail);
  DrawField(g,"info.same",21,230,510,31,hint,0);
  DrawField(g,"info.change",21,264,510,31,hint,0);
  DrawField(g,"info.drag",21,298,510,31,hint,0);
 }
 Form Auxiliary(string kind,Func<bool> error){
  var dim=SubSize(kind);
  var dialog=new Form{AutoScaleMode=AutoScaleMode.None,Text=Compose(kind+".title"),StartPosition=FormStartPosition.CenterScreen,TopMost=true,
   FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=block,ClientSize=new Size(Pixels(dim.Width),Pixels(dim.Height))};
  Desktop.TitleBar(dialog,!Pale);
  dialog.Paint+=(s,e)=>{e.Graphics.ScaleTransform(scale,scale);SubPanel(e.Graphics,kind,error());};
  dialog.KeyPreview=true;dialog.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)dialog.Close();};
  return dialog;
 }
 void Diagnostics(){
  modal=true;try{using(var f=Auxiliary("info",()=>false))f.ShowDialog();}finally{modal=false;}
 }
 void Manual(){
  modal=true;
  try{
   bool error=false;
   using(var f=Auxiliary("manual",()=>error))
   using(var font=new Font("Segoe UI",Pixels(15),FontStyle.Regular,GraphicsUnit.Pixel)){
    var inputs=new TextBox[2];
    for(int i=0;i<2;i++){
     inputs[i]=new TextBox{Left=Pixels(241),Top=Pixels(58+42*i),Width=Pixels(136),BorderStyle=BorderStyle.None,BackColor=muted,ForeColor=ink,TextAlign=HorizontalAlignment.Center,Font=font,MaxLength=12,AccessibleName=T(defaults[i])+T("剩余(%)")};
     f.Controls.Add(inputs[i]);
    }
    var ok=new Button{FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,BackColor=ink,AccessibleName=T("保存"),Bounds=new Rectangle(Pixels(268),Pixels(210),Pixels(116),Pixels(38))};
    ok.FlatAppearance.BorderSize=0;Desktop.Curve(ok,Pixels(19));
    ok.Paint+=(s,e)=>{
     var g=e.Graphics;g.ScaleTransform(scale,scale);
     InkText(g,cfg.Get("manual.ok"),Compose("manual.ok"),new RectangleF(1,0,114,38),bg,1);
    };
    ok.Click+=(s,e)=>{
     var sample=new Reading{At=DateTime.UtcNow,Source=Origin.Hand};error=false;
     for(int i=0;i<2;i++){
      if(String.IsNullOrWhiteSpace(inputs[i].Text))continue;
      double n;if(!Double.TryParse(inputs[i].Text,NumberStyles.Float,CultureInfo.CurrentCulture,out n)||!(n>=0&&n<=100)){error=true;break;}
      sample.Slot[i]=new Limit{Left=Math.Round(n,2)};
     }
     if(error||sample.Slot.All(x=>x==null)){error=true;f.Invalidate();return;}
     ClearData();hand=sample;InvalidateContent();f.Close();
    };
    f.Controls.Add(ok);f.AcceptButton=ok;f.ShowDialog();
   }
  }finally{modal=false;}
 }
}
}
