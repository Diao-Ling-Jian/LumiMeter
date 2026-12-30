using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using LumiMeter;

static partial class Smoke {
 static void ProjectAndMenus(){
  var cfg=new Settings{Mode=3,CompletionSound=false};
  using(var meter=Meter.Example(cfg))
  using(var feed=new TaskFeed()){
   var trace=Get<List<TaskEntry>>(meter,"trace");
   string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".jsonl");
   string id=Path.GetFileNameWithoutExtension(path);
   var json=new JavaScriptSerializer();
   var meta=json.Serialize(new{type="session_meta",payload=new{cwd=@"D:\工作区\星 空\",originator="Codex Desktop",base_instructions=new string('x',30000)}});
   Check(TaskFeed.ProjectName(meta)=="星 空"&&TaskFeed.ProjectName("{\"cwd\":\"abc\"}")=="","only session metadata, never path");
   var now=DateTime.UtcNow;
   Run(meter,"AcceptEvent",new TaskEntry(now,"start",""){Session=id});
   try{
    File.WriteAllText(path,meta+"\n"+EventLine(new{type="task_started",turn_id="a"})+"\n");
    var entries=feed.ReadNew(path,true,true);
    Run(meter,"AcceptEvent",entries.First());
    Check(trace.Count==1&&trace[0].Text=="窗口 星 空 开始","metadata alone backfills an existing desktop event");
    var start=entries.Last();
    Run(meter,"AcceptEvent",start);
    Check(trace.Count==1&&trace[0].Text=="窗口 星 空 开始","late metadata relabels desktop start");
    Run(meter,"AcceptEvent",new TaskEntry(now,"start","","b"){Session="other",Project="LumiMeter"});
    File.AppendAllText(path,EventLine(new{type="task_complete",turn_id="a"})+"\n");
    Run(meter,"AcceptEvent",feed.ReadNew(path,true).Single());
    Run(meter,"AcceptEvent",new TaskEntry(DateTime.UtcNow,"done","","b"){Session="other"});
    Check(trace.Count==4&&trace[1].Text=="窗口 LumiMeter 开始"&&trace[2].Text=="窗口 星 空 结束"&&trace[3].Text=="窗口 LumiMeter 结束","two projects retain correct labels");
    Run(meter,"AcceptEvent",new TaskEntry(now,"project",""){Session="third",Project="新项目"});
    Run(meter,"AcceptEvent",new TaskEntry(now,"start",""){Session="third"});
    Check(trace.Count==5&&trace[4].Text=="窗口 新项目 开始","desktop event resolves previously observed session");
    cfg.English=true;
    Check((string)typeof(Meter).GetMethod("TraceLabel",flags).Invoke(meter,new object[]{trace[2].Text})=="Window 星 空 finished","spaces in project name");
    cfg.English=false;
   }finally{if(File.Exists(path))File.Delete(path);}
   var area=new Rectangle(-1000,0,1000,800);
   Check(MenuLayer.Side(-500,-300,160,area,true)==-660&&MenuLayer.Side(-500,-300,160,area,false)==-300,"cascade direction");
   Check(MenuLayer.Side(-920,-800,160,area,true)==-800&&MenuLayer.Side(-180,-10,190,area,false)==-370,"reverse at edges");
   if(output==null)return;
   var root=Get<ContextMenuStrip>(meter,"menu");
   root.Opacity=0;root.Show(new Point(310,45));
   var sounds=(ToolStripMenuItem)root.Items["声音"];
   sounds.DropDown.Opacity=0;sounds.ShowDropDown();
   var impact=(ToolStripMenuItem)sounds.DropDownItems["龙娘冲击"];
   impact.DropDown.Opacity=0;impact.ShowDropDown();
   var popup=impact.DropDown;
   var lower=root.Items["数据"].Bounds;
   var at=new Point(lower.Left+lower.Width/2,lower.Top+lower.Height/2);
   var screen=root.PointToScreen(at);
   Check(popup.Left==sounds.DropDown.Right||popup.Right==sounds.DropDown.Left,"adjacent cascade");
   Check(MenuLayer.Place(popup,new Point(screen.X-48,screen.Y-23)),"force popup over main menu");
   Check(MenuLayer.Covered(root,screen)&&!MenuLayer.Covered(popup,screen),"deepest child covers root");
   int hits=0;
   root.Items["数据"].MouseDown+=(s,e)=>hits++;
   Mouse(root,0x200,at.X,at.Y);Mouse(root,0x201,at.X,at.Y);Mouse(root,0x202,at.X,at.Y);
   Check(hits==0&&!root.Items["数据"].Selected&&popup.Visible&&sounds.DropDown.Visible,"overlapped root cannot steal hover");
   int topHits=0;
   popup.Items["启用声音"].MouseDown+=(s,e)=>topHits++;
   Mouse(popup,0x201,48,23);
   Check(topHits==1&&hits==0,"topmost sound setting alone receives click");
   impact.HideDropDown();
   Mouse(root,0x200,at.X,at.Y);Mouse(root,0x201,at.X,at.Y);Mouse(root,0x202,at.X,at.Y);
   Check(!MenuLayer.Covered(root,screen)&&hits==1,"uncovered root receives pointer");
   root.Close();
  }
 }
}
