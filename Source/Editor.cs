using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace LumiMeter {
partial class Meter {
 void EditSurface(){
  modal=true;
  try{
   using(var editor=new Designer(cfg)){
    if(editor.ShowDialog()!=DialogResult.OK)return;
    cfg.Texts=editor.Work.Texts;cfg.EnglishTexts=editor.Work.EnglishTexts;cfg.English=editor.Work.English;Apply();
   }
  }finally{modal=false;}
 }
 internal bool IsDark{get{return !Pale;}}
 internal static Meter Example(Settings s){
  var m=new Meter(s){Sample=true,regions=new Dictionary<string,RectangleF>()};
  var now=DateTime.UtcNow;
  m.online=new Reading{Source=Origin.Account,At=now,Plan="PLUS",Slot=new[]{
   new Limit{Left=72,Reset=now.AddMinutes(161)},new Limit{Left=56,Reset=now.AddHours(132)}}};
  m.baseline=new Reading{Source=Origin.Account,At=now,Slot=new[]{
   new Limit{Left=80,Reset=now.AddMinutes(161)},new Limit{Left=60,Reset=now.AddHours(132)}}};
  m.activity=new Activity{Total=1845060,Peak=512100,Streak=4,Longest=16};
  double[] series={82000,168000,42000,283500,105400,196200,264000};
  for(int i=0;i<7;i++)m.activity.Days[DateTime.UtcNow.Date.AddDays(i-6)]=series[i];
  return m;
 }

}
class Proof:Panel {
 public Proof(){DoubleBuffered=true;ResizeRedraw=true;}
}
sealed partial class Designer:Form {
 internal Settings Work;
 internal Meter Example;
 readonly ComboBox group=new ComboBox(),family=new ComboBox(),detail=new ComboBox();
 readonly ListBox fields=new ListBox();
 sealed class Section {
  internal string Name;
  internal Field[] Items;
  public override string ToString(){return Name;}
 }
 Section SelectedSection{get{return fields.SelectedItem as Section;}}
 readonly Proof preview=new Proof();
 internal TextBox pattern=new TextBox();
 internal NumericUpDown size=new NumericUpDown();
 readonly CheckBox bold=new CheckBox(),under=new CheckBox(),strike=new CheckBox();
 readonly Panel tokens=new Panel();
 readonly Label heading=new Label();
 readonly Color navy,blue,grey,line,paper,sidebar,selectedFill,brand;
 readonly List<Font> fonts=new List<Font>();
 Field current;
 bool loading,closed;
 float zoom;
 int ox,oy;

 string extraPage="";
 readonly FramePump pulse;
 internal string CurrentId {get{return current.Id;}}
 int U(float a){return (int)Math.Round(a*zoom);}
 Font F(float n,bool b=false){var f=new Font("Microsoft YaHei UI",n*zoom,b?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);fonts.Add(f);return f;}
 T Put<T>(T c,int x,int y,int w,int h) where T:Control {
  c.Bounds=new Rectangle(U(x),U(y),U(w),U(h));Controls.Add(c);return c;
 }
 Label Caption(string s,int x,int y,int w,int h,float n,bool b=false){
  return Put(new Label{Tag=s,Text=T(s),Font=F(n,b),ForeColor=b?navy:grey,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true},x,y,w,h);
 }
 Button ActionButton(string s,int x,int y,int w,Action click,bool primary=false){
  var b=Put(new Button{Tag=s,Text=T(s),Font=F(13,primary),FlatStyle=FlatStyle.Flat,BackColor=primary?blue:selectedFill,ForeColor=primary?paper:navy,Cursor=Cursors.Hand},x,y,w,34);
  b.FlatAppearance.BorderSize=0;Desktop.Curve(b,U(16));b.Click+=(o,e)=>click();return b;
 }
 void Flag(CheckBox box,string name,int left,int w){
  box.Tag=name;box.Text=T(name);box.Appearance=Appearance.Button;box.TextAlign=ContentAlignment.MiddleCenter;box.FlatStyle=FlatStyle.Flat;box.FlatAppearance.BorderSize=0;box.BackColor=sidebar;box.ForeColor=navy;
  box.FlatAppearance.CheckedBackColor=selectedFill;box.Cursor=Cursors.Hand;
  Put(box,left,474,w,31);Desktop.Curve(box,U(10));
  box.CheckedChanged+=(o,e)=>{box.ForeColor=box.Checked?blue:navy;Change();};
 }
 static readonly string[] categories=Words.All.Select(f=>f.Category).Distinct().ToArray();
 string T(string s){return Work.English?EnglishUI.Translate(s):s;}
 void Language(){
  string id=current.Id;
  Work.English=!Work.English;
  Text=BuildInfo.Title+"  ·  "+T("编辑");
  foreach(Control c in Controls)if(c.Tag is string)c.Text=T((string)c.Tag);
  group.Items.Clear();
  foreach(var key in categories)group.Items.Add(T(key));
  SelectField(id);
 }
 internal Designer(Settings source){
  Work=new Settings{Mode=1,NormalPeriod=1,Theme=source.Theme,AnimationFps=source.AnimationFps,Interval=source.Interval,English=source.English,EnglishTexts=source.EnglishTexts.ToDictionary(p=>p.Key,p=>p.Value.Copy()),Texts=source.Texts.ToDictionary(p=>p.Key,p=>p.Value.Copy())};
  Example=Meter.Example(Work);
  var now=DateTime.Today.AddHours(10).AddMinutes(18).ToUniversalTime();
  Example.AddTrace(new TaskEntry(now,"start","窗口 LumiMeter 开始"));
  Example.AddTrace(new TaskEntry(now.AddSeconds(23),"done","窗口 LumiMeter 结束"));
  bool dark=Example.IsDark;
  Desktop.TitleBar(this,dark);
  paper=dark?Color.FromArgb(33,33,33):Color.White;
  navy=blue=dark?Color.WhiteSmoke:Color.FromArgb(25,25,25);
  grey=dark?Color.FromArgb(188,188,188):Color.FromArgb(92,92,92);
  line=dark?Color.FromArgb(66,66,66):Color.FromArgb(226,226,226);
  sidebar=dark?Color.FromArgb(24,24,24):Color.FromArgb(249,249,249);
  selectedFill=dark?Color.FromArgb(55,55,55):Color.FromArgb(232,232,232);
  brand=dark?Color.FromArgb(87,207,167):Color.FromArgb(9,127,97);
  var work=Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
  float dpi;using(var g=Graphics.FromHwnd(IntPtr.Zero))dpi=g.DpiX/96f;
  zoom=Math.Max(.65f,Math.Min(Math.Max(1,dpi),Math.Min((work.Width-40)/908f,(work.Height-68)/610f)));
  AutoScaleMode=AutoScaleMode.None;Text=BuildInfo.Title+"  ·  "+T("编辑");TopMost=true;ShowInTaskbar=true;
  FormBorderStyle=FormBorderStyle.FixedDialog;MinimizeBox=false;MaximizeBox=false;
  StartPosition=FormStartPosition.Manual;
  Font=F(13);BackColor=paper;ForeColor=navy;
  ClientSize=new Size(U(908),U(610));Location=new Point(work.X+(work.Width-Width)/2,work.Y+(work.Height-Height)/2);
  Caption("编辑",22,13,211,36,20,true);
  Caption("预览   ·   示例数据",264,16,260,29,14,true);
  var note=Caption("点选预览中的文字即可编辑",582,16,302,29,12);note.TextAlign=ContentAlignment.MiddleRight;
  group.DropDownStyle=ComboBoxStyle.DropDownList;Put(group,22,61,211,30);
  foreach(var label in categories)group.Items.Add(T(label));
  group.SelectedIndexChanged+=(o,e)=>Populate();
  fields.BorderStyle=BorderStyle.None;fields.DrawMode=DrawMode.OwnerDrawFixed;fields.ItemHeight=U(34);fields.IntegralHeight=false;
  fields.DrawItem+=DrawList;
  Put(fields,22,103,211,392);
  fields.SelectedIndexChanged+=(o,e)=>PopulateDetail();
  Caption("绿点表示已修改",22,511,212,23,12);
  Put(preview,264,52,620,286);preview.BackColor=sidebar;Desktop.Curve(preview,U(16));preview.Paint+=PreviewPaint;
  preview.MouseClick+=(o,e)=>{if(e.Button!=MouseButtons.Left)return;string key=FindField(e.Location);if(key!=null)SelectField(key);};
  preview.MouseMove+=(o,e)=>preview.Cursor=FindField(e.Location)==null?Cursors.Default:Cursors.Hand;
  heading.Font=F(14,true);heading.TextAlign=ContentAlignment.MiddleLeft;Put(heading,264,346,436,29);
  detail.DropDownStyle=ComboBoxStyle.DropDownList;detail.MaxDropDownItems=12;
  detail.DrawMode=DrawMode.OwnerDrawFixed;detail.ItemHeight=U(21);
  detail.DrawItem+=DrawList;
  Put(detail,264,344,514,29);
  detail.SelectedIndexChanged+=(o,e)=>{
   var part=SelectedSection;
   if(part!=null&&detail.SelectedIndex>=0&&detail.SelectedIndex<part.Items.Length)Display(part.Items[detail.SelectedIndex]);
  };
  reset=ActionButton("还原此项",788,342,96,()=>{Work.ActiveTexts.Remove(current.Id);Display(current);RefreshFields();});
  reset.Height=U(29);
  Put(pattern,264,379,620,30);pattern.Font=F(14);pattern.MaxLength=480;pattern.TextChanged+=(o,e)=>Change();
  Put(tokens,264,409,620,30);
  Caption("字体",264,444,200,25,12);
  Caption("字号（像素）",546,444,114,25,12);
  Caption("样式",668,444,170,25,12);
  family.DropDownStyle=ComboBoxStyle.DropDownList;family.MaxDropDownItems=12;family.IntegralHeight=false;family.DropDownHeight=U(260);
  Put(family,264,475,265,29);
  using(var collection=new InstalledFontCollection()){
   foreach(var ff in collection.Families){using(ff){if(!ff.Name.StartsWith("@"))family.Items.Add(ff.Name);}}
  }
  family.SelectedIndexChanged+=(o,e)=>Change();
  size.Minimum=6;size.Maximum=96;size.DecimalPlaces=1;size.Increment=.5m;size.TextAlign=HorizontalAlignment.Center;
  Put(size,546,475,103,29);size.ValueChanged+=(o,e)=>Change();
  Flag(bold,"加粗",666,56);Flag(strike,"删除线",726,68);Flag(under,"下划线",798,86);
  help=Caption("留空可隐藏文字。内容超出区域时自动缩小，保留花括号变量即可更新读数。",264,511,620,24,12);
  ActionButton("语言",129,555,104,Language);
  ActionButton("全部还原",22,555,99,()=>{
   if(MessageBox.Show(this,T("还原所有浮窗文字及样式？取消保存仍能撤销。"),T("还原默认值"),MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
   Work.ActiveTexts.Clear();Display(current);RefreshFields();
  });
  ActionButton("样式应用到本组",264,555,145,()=>CopyStyle(false));
  ActionButton("样式应用到全部",418,555,145,()=>CopyStyle(true));
  CancelButton=ActionButton("取消",677,555,90,()=>{DialogResult=DialogResult.Cancel;Close();});
  ActionButton("保存修改",780,555,104,()=>{DialogResult=DialogResult.OK;Close();},true);
  foreach(Control c in Controls){
   if(c is Label&&c.Left<U(247)&&c.Top<U(542))c.BackColor=sidebar;
   if(c is ComboBox||c is TextBox||c is NumericUpDown||c is ListBox){
    c.ForeColor=navy;c.BackColor=c==fields?sidebar:paper;
   }
   var combo=c as ComboBox;if(combo!=null)combo.FlatStyle=FlatStyle.Flat;
  }
  pulse=new FramePump(this,Work.AnimationFps);
  pulse.Tick+=(o,e)=>{if(Visible&&!closed)preview.Refresh();};
  VisibleChanged+=(o,e)=>SyncPulse();
  SelectField(source.Mode==3?"monitor.title":source.Mode==2?new[]{"d0.left","r0.left","hist"}[source.Tab]:source.Mode==1?new[]{"n.left","small0.left","mini.title"}[source.NormalView]:"n.left");
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);using(var b=new SolidBrush(sidebar))e.Graphics.FillRectangle(b,0,0,U(247),U(542));using(var pen=new Pen(line)){e.Graphics.DrawLine(pen,U(247),0,U(247),U(542));e.Graphics.DrawLine(pen,0,U(542),ClientSize.Width,U(542));}
 }
 void DrawList(object sender,DrawItemEventArgs e){
  bool left=sender==fields;
  if(e.Index<0||e.Index>=(left?fields.Items.Count:detail.Items.Count))return;
  var section=left?(Section)fields.Items[e.Index]:SelectedSection;
  if(section==null||(!left&&e.Index>=section.Items.Length))return;
  bool modified=left?section.Items.Any(f=>Work.ActiveTexts.ContainsKey(f.Id)):Work.ActiveTexts.ContainsKey(section.Items[e.Index].Id);
  string label=left?section.Name:(string)detail.Items[e.Index];
  bool selected=(e.State&DrawItemState.Selected)!=0;
  using(var b=new SolidBrush(left?sidebar:paper))e.Graphics.FillRectangle(b,e.Bounds);
  if(selected)Desktop.Card(e.Graphics,e.Bounds.X+1,e.Bounds.Y+1,e.Bounds.Width-2,e.Bounds.Height-2,U(10),selectedFill,selectedFill);
  var r=e.Bounds;r.Inflate(-U(10),0);
  if(modified){
   using(var brush=new SolidBrush(brand))e.Graphics.FillEllipse(brush,r.Right-U(7),r.Top+r.Height/2-U(3),U(6),U(6));
   r.Width-=U(13);
  }
  TextRenderer.DrawText(e.Graphics,label,e.Font,r,selected?blue:navy,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
 }
 void RefreshFields(){fields.Invalidate();detail.Invalidate();preview.Invalidate();}
 void Populate(){
  if(group.SelectedIndex<0)return;
  fields.BeginUpdate();fields.Items.Clear();
  var items=Words.All.Where(f=>f.Category==categories[group.SelectedIndex]);
  foreach(var part in items.GroupBy(f=>f.Section==""?f.Id:f.Section)){
   var first=part.First();
   fields.Items.Add(new Section{Name=first.Section==""?first.Label(Work.English):T(first.Section),Items=part.ToArray()});
  }
  fields.EndUpdate();if(fields.Items.Count>0)fields.SelectedIndex=0;
 }
 void PopulateDetail(){
  var part=SelectedSection;
  if(part==null)return;
  bool grouped=part.Items[0].Section!="";
  heading.Visible=!grouped;
  detail.Visible=grouped;
  if(!grouped){Display(part.Items[0]);return;}
  detail.BeginUpdate();detail.Items.Clear();
  foreach(var field in part.Items)detail.Items.Add(field.Label(Work.English,true));
  detail.EndUpdate();detail.SelectedIndex=0;
 }
 internal void SelectField(string id){
  var f=Words.Index[id];group.SelectedItem=T(f.Category);
  fields.SelectedItem=fields.Items.Cast<Section>().First(s=>s.Items.Contains(f));
  if(f.Section!="")detail.SelectedIndex=Array.IndexOf(SelectedSection.Items,f);
 }
 internal void CopyStyle(bool all){
  var t=Work.Get(current.Id);
  foreach(var f in Words.All.Where(x=>all||x.Category==current.Category&&x.Section==current.Section)){
   var a=t.Copy();a.Pattern=Work.Get(f.Id).Pattern;Work.ActiveTexts[f.Id]=a;
  }
  RefreshFields();
 }
 void Display(Field f){
  loading=true;current=f;var s=Work.Get(f.Id);
  heading.Text=T("文字  /  ")+f.Label(Work.English);
  pattern.Text=s.Pattern;
  PhraseLayout(f.Id=="phrases");
  if(!family.Items.Contains(s.Family))family.Items.Add(s.Family);
  family.SelectedItem=s.Family;size.Value=(decimal)s.Size;
  bold.Checked=s.Bold;under.Checked=s.Under;strike.Checked=s.Strike;
  foreach(Control old in tokens.Controls.Cast<Control>().ToArray())old.Dispose();
  var caption=new Label{Text=f.Keys.Length>0?T("插入变量"):T("可直接输入自定义文字"),AutoSize=true,ForeColor=grey,Location=new Point(0,U(5))};
  tokens.Controls.Add(caption);int x=U(77);
  foreach(string key in f.Keys){
   string insert=T(key);
   var b=new Button{Text=insert,FlatStyle=FlatStyle.Flat,BackColor=sidebar,ForeColor=blue,Cursor=Cursors.Hand,
    Bounds=new Rectangle(x,0,U(99),U(27))};b.FlatAppearance.BorderSize=0;Desktop.Curve(b,U(10));
   b.Click+=(o,e)=>{pattern.SelectedText=insert;pattern.Focus();};tokens.Controls.Add(b);x+=U(104);
  }
  string id=f.Id;
  
  extraPage=id.StartsWith("info.")?"info":id.StartsWith("manual.")?"manual":id.StartsWith("alert.")?"alert":"";
  bool keepMonitor=Work.Mode==3&&(f.Section=="标题"||f.Section=="状态栏"&&id!="syncday");
  Work.Mode=f.Category=="正常"?1:f.Section=="监控"||keepMonitor?3:2;
  Work.NormalView=id.StartsWith("small")?1:id.StartsWith("mini.")?2:0;
  if(f.Section=="足迹"||id=="syncday")Work.Tab=2;
  else if(f.Section=="列表")Work.Tab=1;
  else Work.Tab=0;
  Example.Highlight=id;
  Example.regions.Clear();Example.LayoutCard();
  loading=false;SyncPulse();preview.Invalidate();
 }
 void SyncPulse(){if(!closed)pulse.Enabled=Visible&&extraPage==""&&(Work.Mode>=2||Work.Theme==3&&Work.NormalView!=2);}
 void Change(){
  if(loading||current==null||family.SelectedItem==null)return;
  Work.ActiveTexts[current.Id]=new Letter{Family=(string)family.SelectedItem,Pattern=pattern.Text,Size=(float)size.Value,
   Bold=bold.Checked,Under=under.Checked,Strike=strike.Checked};
  RefreshFields();
 }
 string FindField(Point pt){
  if(Example.scale<=0)return null;
  foreach(var entry in Example.regions)if(entry.Value.Contains((pt.X-ox)/Example.scale,(pt.Y-oy)/Example.scale))return entry.Key;
  return null;
 }
 void PreviewPaint(object sender,PaintEventArgs e){
  if(current==null)return;
  float w=Work.Mode==1?Meter.NormalWidth:Meter.CW,h=Work.Mode==1?184:Meter.CH;
  if(extraPage!=""){var dims=Meter.SubSize(extraPage);w=dims.Width;h=dims.Height;}
  float s=Math.Min((preview.Width-U(22))/w,(preview.Height-U(18))/h);
  ox=(int)((preview.Width-w*s)/2);oy=(int)((preview.Height-h*s)/2);
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  var state=g.Save();g.TranslateTransform(ox,oy);
  Example.CheckTheme();Example.scale=s;Example.regions.Clear();Example.online.At=DateTime.UtcNow;
  using(var rect=RoundPreview(w*s,h*s,14*s))using(var brush=new SolidBrush(Example.BackColor)){
   g.FillPath(brush,rect);g.SetClip(rect,CombineMode.Intersect);
  }
  if(extraPage!=""){g.ScaleTransform(s,s);Example.SubPanel(g,extraPage,true);}
  else Example.PaintCard(g);
  RectangleF zone;
  if(Example.regions.TryGetValue(current.Id,out zone)){
   using(var pen=new Pen(brand,1.4f*zoom/s)){
    pen.DashStyle=DashStyle.Dash;g.DrawRectangle(pen,zone.X,zone.Y,zone.Width,zone.Height);
   }
  }
  g.Restore(state);
 }
 static GraphicsPath RoundPreview(float w,float h,float d){
  var path=new GraphicsPath();path.AddArc(0,0,d,d,180,90);path.AddArc(w-d,0,d,d,270,90);path.AddArc(w-d,h-d,d,d,0,90);path.AddArc(0,h-d,d,d,90,90);path.CloseFigure();return path;
 }
 protected override void Dispose(bool disposing){
  if(disposing&&!closed){closed=true;pulse.Dispose();Example.Stop();Example.Dispose();foreach(var f in fonts)f.Dispose();}
  base.Dispose(disposing);
 }
}
}
