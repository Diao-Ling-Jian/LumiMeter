using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;

namespace LumiMeter {
// Resolve a desktop notification even if its session file predates the watcher.
// The Windows SQLite library opens the client's index read-only on the feed worker.
internal static class ProjectIndex {
 internal static string FileName{get{return Path.Combine(Path.GetDirectoryName(Logs.SessionRoot),"state_5.sqlite");}}
 const string Library="winsqlite3.dll";
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport(Library)] static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport(Library,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int sqlite3_prepare16_v2(IntPtr db,string sql,int size,out IntPtr statement,IntPtr tail);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport(Library,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int sqlite3_bind_text16(IntPtr statement,int index,string value,int bytes,IntPtr destructor);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport(Library)] static extern int sqlite3_step(IntPtr statement);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport(Library)] static extern IntPtr sqlite3_column_text16(IntPtr statement,int column);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport(Library)] static extern int sqlite3_finalize(IntPtr statement);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 [DllImport(Library)] static extern int sqlite3_close(IntPtr db);
 static string Column(IntPtr statement,int index){
  return Marshal.PtrToStringUni(sqlite3_column_text16(statement,index))??"";
 }
 static string PathKey(string path){
  path=path.Replace('/','\\').TrimEnd('\\');
  if(path.StartsWith(@"\\?\UNC\",StringComparison.OrdinalIgnoreCase))return @"\\"+path.Substring(8);
  return path.StartsWith(@"\\?\",StringComparison.Ordinal)?path.Substring(4):path;
 }
 internal static string SafeName(string name){
  return String.IsNullOrWhiteSpace(name)||name.Length>255||name=="."||name==".."||
   name.Any(c=>Char.IsControl(c)||c=='\\'||c=='/')?"":name;
 }
 // Cache successful matches for just one host scan. A missing index row
 // must be retried promptly, since desktop notifications can arrive first.
 internal static string PageName(string file,Guid id,Dictionary<Guid,string> names){
  string name;
  if(names.TryGetValue(id,out name))return name;
  name=Lookup(file,id.ToString());
  if(name!="")names[id]=name;
  return name;
 }
 internal static string Lookup(string file,string session){
  if(String.IsNullOrWhiteSpace(session)||!File.Exists(file))return "";
  IntPtr db=IntPtr.Zero,query=IntPtr.Zero;
  try{
   const int readOnly=1;
   if(sqlite3_open_v2(Encoding.UTF8.GetBytes(file+"\0"),out db,readOnly,IntPtr.Zero)!=0)return "";
   const string sql="SELECT t.cwd,p.name,r.path,rp.name FROM threads t "+
    "LEFT JOIN projects p ON t.project_id=p.id LEFT JOIN project_roots r ON 1=1 "+
    "LEFT JOIN projects rp ON rp.id=r.project_id WHERE t.id=?1";
   if(sqlite3_prepare16_v2(db,sql,-1,out query,IntPtr.Zero)!=0)return "";
   if(sqlite3_bind_text16(query,1,session,-1,new IntPtr(-1))!=0)return "";
   int longest=0;
   string cwd="",name="";
   while(sqlite3_step(query)==100){
    cwd=PathKey(Column(query,0));
    string direct=Column(query,1);
    if(!String.IsNullOrWhiteSpace(direct)){name=direct;break;}
    string root=PathKey(Column(query,2)),candidate=Column(query,3);
    if(root.Length>longest&&!String.IsNullOrWhiteSpace(candidate)&&
       (cwd+"\\").StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase)){
     longest=root.Length;name=candidate;
    }
   }
   if(name=="")name=Path.GetFileName(cwd);
   return SafeName(name);
  }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}catch(ArgumentException){}
  finally{
   if(query!=IntPtr.Zero)sqlite3_finalize(query);
   if(db!=IntPtr.Zero)sqlite3_close(db);
  }
  return "";
 }
 internal static void Resolve(List<TaskEntry> batch,string file){
  foreach(var group in batch.Where(e=>e.Session!=""&&e.Kind!="file"&&e.Kind!="idle").GroupBy(e=>e.Session)){
   string name=Lookup(file,group.Key);
   if(name=="")continue;
   foreach(var entry in group)entry.Project=name;
  }
 }
}
}
