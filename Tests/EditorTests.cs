using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LumiMeter;

static partial class Smoke {
 static void EditorFeatures(){
  var cfg=new Settings{Mode=3,Theme=1};
  using(var editor=new Designer(cfg)){
   var groups=Get<ComboBox>(editor,"group");
   var sections=Get<ListBox>(editor,"fields");
   var detail=Get<ComboBox>(editor,"detail");
   var preview=Get<Proof>(editor,"preview");
   Func<string> names=()=>String.Join("/",sections.Items.Cast<object>().Select(x=>x.ToString()));
   Check(editor.CurrentId=="monitor.title"&&editor.Work.Mode==3,"monitor opens its own editor");
   Check(names()=="标题/仪表盘/列表/足迹/监控/状态栏","expanded sections");
   Check(detail.Items.Count==13,"monitor fields");
   Save(editor,"edit-monitor");
   editor.SelectField("title");editor.SelectField("source");
   Check(editor.Work.Mode==3,"shared title and footer keep monitor preview");
   foreach(var f in Words.All.Where(x=>x.Section=="监控")){
    editor.SelectField(f.Id);
    using(var image=Capture(preview)){
     RectangleF r;
     Check(editor.Example.regions.TryGetValue(f.Id,out r),"monitor preview "+f.Id);
     var x=Get<int>(editor,"ox")+(r.X+r.Width/2)*editor.Example.scale;
     var y=Get<int>(editor,"oy")+(r.Y+r.Height/2)*editor.Example.scale;
     var key=typeof(Designer).GetMethod("FindField",flags).Invoke(editor,new object[]{new Point((int)x,(int)y)});
     Check(f.Id.Equals(key),"monitor hit "+f.Id);
    }
   }
   editor.SelectField("monitor.event");editor.pattern.Text="动态 · {记录}";
   Check(editor.Example.Compose("monitor.event","修改文档")=="动态 · 修改文档","monitor event template");
   editor.size.Value=17;editor.CopyStyle(false);
   Check(editor.Work.Get("monitor.time").Size==17&&editor.Work.Get("monitor.time").Pattern=="{时间}"&&
    !editor.Work.Texts.ContainsKey("source")&&cfg.Texts.Count==0,"style only selected section");
   groups.SelectedItem="正常";
   Check(names()=="单仪表盘/列表/足迹","normal sections");
   sections.SelectedIndex=1;
   Check(detail.Items.Count==10&&editor.CurrentId=="small0.name","normal list entries");
   detail.SelectedIndex=7;
   Check(editor.CurrentId=="small1.reset"&&editor.Work.NormalView==1,"weekly field selection");
   editor.SelectField("r1.left");
   Check(sections.SelectedIndex==2&&detail.Items.Count==16&&detail.Text.Contains("每周"),"both list periods");
   editor.SelectField("phrases");
   Check(sections.SelectedIndex==5&&detail.Right<Get<Button>(editor,"add").Left,"phrase controls fit");
   editor.SelectField("monitor.event");Run(editor,"Language");
   Check(names()=="Title/Gauge/List/History/Monitor/Footer"&&editor.CurrentId=="monitor.event"&&
    editor.Example.Compose("monitor.event","event")=="event","English monitor editor");
   Run(editor,"Language");
   Check(editor.pattern.Text=="动态 · {记录}","keep edited monitor text");
   editor.SelectField("info.title");
   Check(sections.Items.Count==9&&editor.CurrentId=="info.title","other categories unchanged");
  }
 }
}
