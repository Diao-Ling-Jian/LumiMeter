using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LumiMeter {
internal static class Tone {
 internal static string PathName {get{return Path.Combine(Settings.Folder,"completion.wav");}}
 const int MaxBytes=8*1024*1024;
 internal static byte[] Read(string path){
  using(var file=File.OpenRead(path)){
   if(file.Length<44||file.Length>MaxBytes)throw new InvalidDataException();
   using(var reader=new BinaryReader(file)){
    var bytes=reader.ReadBytes((int)file.Length);
    return Normalize(bytes);
   }
  }
 }
 // Only keep PCM data. Strip metadata and skip padded ancillary RIFF chunks.
 internal static byte[] Normalize(byte[] b){
  if(b.Length<44||b.Length>MaxBytes)throw new InvalidDataException();
  using(var r=new BinaryReader(new MemoryStream(b,false))){
   if(r.ReadUInt32()!=0x46464952||r.ReadUInt32()!=b.Length-8||r.ReadUInt32()!=0x45564157)throw new InvalidDataException();
   ushort channels=0,bits=0;int hz=0,start=0,count=0;
   while(r.BaseStream.Position+8<=b.Length){
    uint id=r.ReadUInt32();int len=r.ReadInt32();
    long pos=r.BaseStream.Position;
    if(len<0||pos+len>b.Length)throw new InvalidDataException();
    if(id==0x20746d66){
     if(len<16||r.ReadUInt16()!=1)throw new InvalidDataException();
     channels=r.ReadUInt16();hz=r.ReadInt32();r.ReadUInt32();r.ReadUInt16();bits=r.ReadUInt16();
    }else if(id==0x61746164){start=(int)pos;count=len;}
    r.BaseStream.Position=pos+len+(len&1);
   }
   if((channels!=1&&channels!=2)||(bits!=8&&bits!=16)||hz<8000||hz>96000||count<=0)throw new InvalidDataException();
   int frame=channels*bits/8;
   if(count%frame!=0||count>hz*frame*15)throw new InvalidDataException();
   using(var result=new MemoryStream())
   using(var w=new BinaryWriter(result)){
    w.Write(0x46464952);w.Write(36+count+(count&1));w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);
    w.Write((ushort)1);w.Write(channels);w.Write(hz);w.Write(hz*frame);w.Write((ushort)frame);w.Write(bits);
    w.Write(0x61746164);w.Write(count);w.Write(b,start,count);if((count&1)!=0)w.Write((byte)0);
    return result.ToArray();
   }
  }
 }
 internal static void Store(string path,byte[] data){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllBytes(temp,data);
   if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
partial class Meter {
 void SelectSound(bool imported){
  try{
   var bytes=imported?Tone.Read(Tone.PathName):null;
   completion.SetSound(bytes);cfg.UseImportedSound=imported;Save();
  }catch(Exception){MessageBox.Show(T("无法读取已有提示音，请重新导入。"),T("提示音"));}
 }
 void ImportSound(){
  modal=true;
  try{
   using(var picker=new OpenFileDialog{Title=T("导入提示音 · PCM WAV，最长15秒"),Filter=T("PCM 音频 (*.wav)|*.wav"),RestoreDirectory=true}){
    if(picker.ShowDialog()!=DialogResult.OK)return;
    var data=Tone.Read(picker.FileName);
    Tone.Store(Tone.PathName,data);
    completion.SetSound(data);cfg.UseImportedSound=true;Save();
    Notice(T("已选用导入的提示音"),cfg.CompletionSound?T("将在工作完成后播放。"):T("提示音当前已关闭，可在「提示 → 提示音」中启用。"));
   }
  }catch(InvalidDataException){
   MessageBox.Show(T("请选择15秒以内、8 MB 以下的 PCM WAV 文件，支持8或16位、单声道或双声道，采样率8–96 kHz。"),T("无法导入提示音"));
  }catch(Exception){MessageBox.Show(T("请检查文件是否可读取，以及本地设置目录是否可写。"),T("无法导入提示音"));}
  finally{modal=false;}
 }
}
}
