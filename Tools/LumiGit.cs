using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

// Portable console for a version's adjacent checkout. Never search parent repositories.
static class LumiGit {
 static readonly string repo=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LumiMeter");
 static string Git(string args,bool capture=false){
  var info=new ProcessStartInfo("git.exe","--no-pager -c core.quotepath=false "+args){
   UseShellExecute=false,WorkingDirectory=repo,RedirectStandardOutput=capture
  };
  foreach(string key in new[]{"GIT_DIR","GIT_WORK_TREE","GIT_INDEX_FILE","GIT_COMMON_DIR"})info.EnvironmentVariables.Remove(key);
  if(capture)info.StandardOutputEncoding=Encoding.UTF8;
  using(var p=Process.Start(info)){
   string result=capture?p.StandardOutput.ReadToEnd().Trim():"";
   p.WaitForExit();
   if(p.ExitCode!=0)throw new InvalidOperationException("Git 操作未完成，请检查上方信息。");
   return result;
  }
 }
 static void CheckRepo(){
  if(!Directory.Exists(Path.Combine(repo,".git"))||!File.Exists(Path.Combine(repo,"Source","Meter.cs")))
   throw new IOException("未找到本版仓库。请将 LumiGit.exe 和 LumiMeter 仓库文件夹放在同一目录。");
  if(!String.Equals(Path.GetFullPath(Git("rev-parse --show-toplevel",true)),Path.GetFullPath(repo),StringComparison.OrdinalIgnoreCase))
   throw new IOException("仓库路径不一致，已停止操作。");
 }
 static void Status(){
  Git("status -sb");
  Git("log -1 --oneline --decorate");
 }
 static void CleanMain(){
  if(Git("branch --show-current",true)!="main"||Git("status --porcelain",true)!="")
   throw new InvalidOperationException("请先在仓库中切换到 main 并处理未提交的改动。");
 }
 static void Push(){
  CleanMain();
  Console.Write("输入当前版本标签（留空取消）  ");
  string tag=Console.ReadLine();
  if(String.IsNullOrWhiteSpace(tag))return;
  if(!Regex.IsMatch(tag,@"^[0-9]+\.[0-9]+(?:\.[0-9]+)?(?:Pre-[0-9]+)?$"))
   throw new ArgumentException("请输入版本号，例如 1.4 或 1.5Pre-1。");
  string head=Git("rev-parse HEAD",true);
  string reference="refs/tags/"+tag;
  string tagId=Git("rev-parse --verify "+reference,true);
  if(Git("rev-parse --verify "+reference+"^{commit}",true)!=head)
   throw new InvalidOperationException("标签未指向当前提交，已取消。");
  string destination=Git("remote get-url --push origin",true);
  Console.WriteLine("目标  "+Regex.Replace(destination,@"(?<=://)[^/]+@","")+"  main + "+tag);
  Console.WriteLine("提交  "+head);
  Console.Write("输入 PUSH 确认推送，其他输入取消  ");
  if(Console.ReadLine()!="PUSH"){Console.WriteLine("已取消。");return;}
  if(destination!=Git("remote get-url --push origin",true))throw new IOException("远端已改变，已取消。");
  Git("push --atomic origin "+head+":refs/heads/main "+tagId+":"+reference);
 }
 static int Main(string[] args){
  Console.OutputEncoding=new UTF8Encoding(false);
  bool interactive=args.Length==0;
  try{
   CheckRepo();
   Console.WriteLine("LumiGit  ·  "+repo);
   Status();
   if(!interactive)return args.Length==1&&args[0]=="--status"?0:2;
   for(;;){
    Console.WriteLine("\n1 本地状态    2 检查远端    3 仅快进拉取 main\n4 最近提交    5 查看标签    6 推送 main 和版本标签    0 退出");
    Console.Write("请选择  ");
    string key=Console.ReadLine();
    if(key==null||key=="0")return 0;
    try{
     CheckRepo();
     switch(key){
      case "1":Status();break;
      case "2":Git("ls-remote --heads --tags origin");break;
      case "3":
       CleanMain();
       Console.Write("输入 PULL 确认更新本版仓库，其他输入取消  ");
       if(Console.ReadLine()=="PULL")Git("pull --ff-only origin main");
       break;
      case "4":Git("log -15 --oneline --decorate");break;
      case "5":Git("tag --list --sort=-version:refname");break;
      case "6":Push();break;
     }
    }catch(Exception e){Console.WriteLine(e.Message);}
   }
  }catch(Exception e){
   Console.Error.WriteLine(e.Message);
   if(interactive){Console.WriteLine("请确认已安装 Git 并加入 PATH。按回车退出。");Console.ReadLine();}
   return 1;
  }
 }
}
