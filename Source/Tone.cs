using System;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace LumiMeter {
internal static class Tone {
 internal static byte[] Scale(byte[] original,int percent){
  var data=Normalize(original);
  int end=44+BitConverter.ToInt32(data,40);
  if(data[34]==8){
   for(int i=44;i<end;i++)data[i]=(byte)(128+(data[i]-128)*percent/100);
  }else for(int i=44;i<end;i+=2){
   int sample=BitConverter.ToInt16(data,i)*percent/100;
   data[i]=(byte)sample;data[i+1]=(byte)(sample>>8);
  }
  return data;
 }
 internal static byte[] Resource(string name){
  using(var reader=new BinaryReader(typeof(Tone).Assembly.GetManifestResourceStream(name)))
   return reader.ReadBytes((int)reader.BaseStream.Length);
 }
 static void PcmHeader(BinaryWriter w,int count,int hz,ushort channels,ushort bits){
  int frame=channels*bits/8;
  w.Write(0x46464952);w.Write(36+count+(count&1));w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);
  w.Write((ushort)1);w.Write(channels);w.Write(hz);w.Write(hz*frame);w.Write((ushort)frame);w.Write(bits);
  w.Write(0x61746164);w.Write(count);
 }
 // Short damped impact, generated once on first use. No output device or file needed.
 internal static byte[] Impact(){
  const int rate=22050,count=rate/8;
  using(var stream=new MemoryStream())
  using(var w=new BinaryWriter(stream)){
   PcmHeader(w,count*2,rate,1,16);
   for(int i=0;i<count;i++){
    double t=(double)i/rate;
    double pulse=Math.Sin(2*Math.PI*(170*t+3.1*(1-Math.Exp(-85*t))));
    w.Write((short)(17500*pulse*Math.Exp(-56*t)*(1-Math.Exp(-2200*t))));
   }
   return stream.ToArray();
  }
 }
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
   using(var result=new MemoryStream(44+count+(count&1)))
   using(var w=new BinaryWriter(result)){
    PcmHeader(w,count,hz,channels,bits);
    w.Write(b,start,count);if((count&1)!=0)w.Write((byte)0);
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
public sealed class SoundOptions {
 public bool Enabled=true,Imported;
 public int Volume=-1;
 internal void Normalize(int previous){
  Volume=Volume==-1?previous:Position.Clamp(Volume,0,100);
 }
}

internal sealed class SoundClip:IDisposable {
 internal readonly string Name,PathName;
 internal readonly SoundOptions Options;
 readonly Func<byte[]> builtin;
 byte[] selected;
 SoundPlayer player;
 int level=-1;
 double duration;
 internal SoundClip(string name,string file,SoundOptions options,Func<byte[]> source){
  Name=name;PathName=Path.Combine(Settings.Folder,file);Options=options;builtin=source;
 }
 internal void Select(byte[] wave){
  Dispose();selected=wave;Options.Imported=wave!=null;
 }
 internal double Play(bool silent,bool audition=false){
  if((!Options.Enabled&&!audition)||Options.Volume==0)return 0;
  try{
   if(player==null||level!=Options.Volume){
    Dispose();
    var pcm=Tone.Scale(selected??builtin(),Options.Volume);
    duration=BitConverter.ToInt32(pcm,40)/(double)BitConverter.ToInt32(pcm,28);
    player=new SoundPlayer(new MemoryStream(pcm,false));
    level=Options.Volume;
   }
   if(!silent)player.Play();
   return duration;
  }catch(Exception){Dispose();return 0;}
 }
 internal void Stop(){
  if(player!=null)player.Stop();
 }
 public void Dispose(){
  if(player!=null){player.Dispose();player=null;}
 }
}

partial class Meter {
 // PlaySound has a single voice per process. Give task notifications priority.
 double priorityUntil;
 SoundClip playing;
 void PlaySound(SoundClip clip,bool audition=false){
  bool priority=clip==taskAudio||audition;
  if(!priority&&clock.Elapsed.TotalSeconds<priorityUntil)return;
  double seconds=clip.Play(Sample,audition);
  if(seconds<=0)return;
  playing=clip;
  priorityUntil=priority?clock.Elapsed.TotalSeconds+seconds:0;
 }
 void StopSound(SoundClip clip){
  if(playing!=clip)return;
  playing=null;priorityUntil=0;
  if(!Sample)clip.Stop();
 }
 void PlayTask(){PlaySound(taskAudio);}
 void PlayPress(){PlaySound(pressAudio);}
 void PlayImpact(){PlaySound(impactAudio);}
 void SelectSound(SoundClip clip,bool imported){
  try{
   var data=imported?Tone.Read(clip.PathName):null;
   StopSound(clip);clip.Select(data);Save();
  }catch(Exception){MessageBox.Show(T("无法读取已有声音，请重新导入。"),T(clip.Name));}
 }
 void ImportSound(SoundClip clip){
  modal=true;
  try{
   using(var picker=new OpenFileDialog{Title=T(clip.Name)+" · "+T("导入声音 · PCM WAV，最长15秒"),Filter=T("PCM 音频 (*.wav)|*.wav"),RestoreDirectory=true}){
    if(picker.ShowDialog()!=DialogResult.OK)return;
    var data=Tone.Read(picker.FileName);
    Tone.Store(clip.PathName,data);
    StopSound(clip);clip.Select(data);Save();
    Notice(T(clip.Name),clip.Options.Enabled?T("已选用导入的声音"):T("已导入，当前声音仍为关闭状态。"));
   }
  }catch(InvalidDataException){
   MessageBox.Show(T("请选择15秒以内、8 MB 以下的 PCM WAV 文件，支持8或16位、单声道或双声道，采样率8–96 kHz。"),T("无法导入声音"));
  }catch(Exception){MessageBox.Show(T("请检查文件是否可读取，以及本地设置目录是否可写。"),T("无法导入声音"));}
  finally{modal=false;}
 }
}
}
