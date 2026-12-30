using System;
using System.Collections.Generic;
using LumiMeter;
using Sample=LumiMeter.CompletionWatch.Sample;

static partial class Smoke {
 static void MonitorFeatures(){
  var time=DateTime.UtcNow;
  int signals=0;
  var rows=new List<string>();
  using(var monitor=new CompletionWatch(()=>signals++)){
   monitor.WindowEvent=e=>rows.Add(e.Text);
   Action<long,Sample[]> scan=(now,samples)=>{
    var result=new Dictionary<IntPtr,Sample>();
    foreach(var sample in samples)result.Add(sample.Handle,sample);
    monitor.ObserveWindows(result,now,true,false);
   };
   IntPtr first=(IntPtr)4,second=(IntPtr)9;
   var a=new Sample(first,12,"page-a",1,"LumiMeter");
   var b=new Sample(second,12,"page-b",1,"星 空");
   var readyA=new Sample(first,12,"page-a",0);
   var readyB=new Sample(second,12,"page-b",0);
   var other=new Sample(first,12,"page-c",0);
   scan(0,new[]{a,readyB});
   scan(400,new[]{readyB,a});
   scan(1500,new[]{readyB,other});
   scan(3200,new[]{readyB,other});
   Check(monitor.HasWork&&rows.Count==1&&rows[0]=="窗口 LumiMeter 开始"&&signals==0,"switching to an idle window or page");
   scan(3600,new[]{a,b});
   scan(4000,new[]{b,readyA});
   scan(4800,new[]{other,b});
   scan(5100,new[]{b,readyA});
   Check(rows.Count==2&&rows[1]=="窗口 星 空 开始"&&signals==0,"page switch resets only that readiness interval");
   scan(6100,new[]{readyA,b});
   Check(rows.Count==3&&rows[2]=="窗口 LumiMeter 结束"&&signals==1&&monitor.HasWork,"first window ends independently");
   scan(6600,new[]{readyB,readyA});
   scan(7600,new[]{readyB,readyA});
   Check(rows.Count==4&&rows[3]=="窗口 星 空 结束"&&signals==2&&!monitor.HasWork,"second window ends once");
   scan(8100,new[]{a});
   scan(8600,new[]{new Sample(first,13,"page-a",0)});
   scan(9700,new[]{new Sample(first,13,"page-a",0)});
   Check(rows.Count==5&&rows[4]=="窗口 LumiMeter 开始"&&!monitor.HasWork&&signals==2,"handle reuse or disappearance is not completion");

   monitor.Reset();rows.Clear();
   var start=new TaskEntry(time,"start","","turn-a"){Session="private-A"};
   var done=new TaskEntry(time.AddSeconds(3),"done","","turn-a"){Session="private-A"};
   var extra=new TaskEntry(time.AddSeconds(1),"active",""){Session="private-B"};
   var idle=new TaskEntry(time.AddSeconds(4),"idle",""){Session="private-B"};
   var buttons=new Dictionary<IntPtr,Sample>{{first,a}};
   monitor.ObserveWindows(buttons,0,true,true);
   Check(monitor.Event(start,false)&&start.Text=="窗口 项目未知 开始","local start wins race with button");
   buttons[first]=other;monitor.ObserveWindows(buttons,500,true,true);monitor.ObserveWindows(buttons,1800,true,true);
   Check(!monitor.Event(new TaskEntry(time.AddSeconds(1),"idle",""){Session="private-C"},true)&&
    !monitor.Event(new TaskEntry(time.AddSeconds(1),"idle",""){Session="private-A"},true)&&
    monitor.HasWork&&signals==2&&rows.Count==0,"idle page cannot finish a tracked turn");
   Check(monitor.Event(extra,false)&&extra.Text=="窗口 项目未知 开始"&&monitor.Event(done,false)&&done.Text=="窗口 项目未知 结束"&&monitor.HasWork,"per-session labels");
   Check(!monitor.Event(done,true)&&monitor.Event(idle,false)&&idle.Text=="窗口 项目未知 结束"&&!monitor.HasWork,"ignore duplicate finish");
   Check(!monitor.Event(new TaskEntry(time.AddSeconds(4),"done","","turn-b"){Session="private-B"},true),"no duplicate from alternate feed");
   var next=new TaskEntry(time.AddSeconds(5),"start","","turn-c"){Session="private-A"};
   var cancel=new TaskEntry(time.AddSeconds(6),"cancel","任务已中止","turn-c"){Session="private-A"};
   Check(monitor.Event(next,false)&&next.Text==start.Text&&!monitor.Event(done,true)&&monitor.HasWork&&
    monitor.Event(cancel,true)&&cancel.Text=="窗口 项目未知 中止"&&!monitor.HasWork,"same session number and late previous turn");
   var line=time.ToString("o")+" info [AppServerConnection] response_routed conversationId=opaque method=turn/start errorCode=null turnId=null";
   var parsed=DesktopEvents.Parse(line,time.AddMinutes(-1));
   Check(parsed!=null&&parsed.Turn==""&&monitor.Event(parsed,false)&&parsed.Text=="窗口 项目未知 开始","no synthetic null turn ID");

   monitor.Reset();rows.Clear();
   buttons[first]=a;
   monitor.ObserveWindows(buttons,0,true,true);
   monitor.ObserveWindows(buttons,1000,true,true);
   var delayed=new TaskEntry(DateTime.UtcNow,"start","","late"){Session="delayed",Project="LumiMeter"};
   Check(rows.Count==1&&!monitor.Event(delayed,false)&&monitor.HasWork,"late start after button fallback");
   buttons[first]=readyA;
   monitor.ObserveWindows(buttons,1300,true,true);monitor.ObserveWindows(buttons,2400,true,true);
   var finished=new TaskEntry(DateTime.UtcNow,"done","","late"){Session="delayed"};
   Check(monitor.Event(finished,false)&&finished.Text=="窗口 LumiMeter 结束"&&!monitor.HasWork&&signals==2&&rows.Count==1,"one finish for a late log");
   monitor.Reset();rows.Clear();
   scan(0,new[]{a});scan(400,new[]{readyA});scan(1500,new[]{readyA});
   var replay=new TaskEntry(DateTime.UtcNow,"done","","echo"){Session="echo"};
   Check(rows.Count==2&&signals==3&&!monitor.Event(replay,true),"late completion after button fallback");
   Check(monitor.Event(new TaskEntry(DateTime.UtcNow,"done","","other"){Session="unrelated"},false),"unrelated finish is not globally muted");
  }
 }
}
