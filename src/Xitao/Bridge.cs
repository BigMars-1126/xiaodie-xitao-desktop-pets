using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Runtime.InteropServices;

public sealed class Bridge:IDisposable{
 static readonly string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string program=Path.Combine(local,@"Programs\DeepSeek Harness\DeepSeek Harness.exe");
 static string runtime=>Path.Combine(Path.GetDirectoryName(program),@"resources\runtime\primary-runtime\dependencies\node\bin\node.exe");
 Process reader;
 bool open,stopped;
 double lastScan=-120,lastSpawn=-120;
 public string info="等待连接";
 volatile string data;
 public static long Now=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
 public static bool Running(bool show=false){
  bool found=false;var procs=Process.GetProcessesByName("DeepSeek Harness");
  foreach(var proc in procs){
   using(proc){
    try{
     found=true;
     if(!File.Exists(program)){
      string path=proc.MainModule.FileName;
      if(File.Exists(path))program=path;
     }
     IntPtr h=proc.MainWindowHandle;
     if(show&&h!=IntPtr.Zero){
      if(IsIconic(h))ShowWindowAsync(h,9);
      SetForegroundWindow(h);show=false;
      returnShown=true;
     }
    }catch{}
   }
  }
  return found;
 }
 static bool returnShown;
 [DllImport("user32")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32")] static extern bool ShowWindowAsync(IntPtr h,int cmd);
 [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h);
 public static bool Focus(){
  returnShown=false;Running(true);
  if(returnShown)return true;
  try{
   if(File.Exists(program)){Process.Start(new ProcessStartInfo(program){WorkingDirectory=Path.GetDirectoryName(program),UseShellExecute=true});return true;}
  }catch{}
  return false;
 }
 void Start(double t){
  lastSpawn=t;data=null;Stop();
  if(!File.Exists(runtime)){data="fault";return;}
  try{
   var pi=new ProcessStartInfo(runtime,"-e \""+GL.Resource("watch").Replace("\"","\\\"")+"\""){
    CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(runtime)
   };
   pi.EnvironmentVariables.Remove("NODE_OPTIONS");pi.EnvironmentVariables.Remove("NODE_PATH");
   var r=reader=new Process{StartInfo=pi};
   r.OutputDataReceived+=(a,b)=>{if(!stopped&&reader==a&&b.Data!=null)data=b.Data;};
   r.ErrorDataReceived+=(a,b)=>{};
   r.Start();r.BeginOutputReadLine();r.BeginErrorReadLine();

  }catch{data="fault";Stop();}
 }
 public void Tick(double t,Stage view){
  if(t-lastScan>1.6){
   lastScan=t;open=Running();
   if(!open&&reader!=null){Stop();lastSpawn=-120;}
   if(open&&(reader==null||reader.HasExited)&&t-lastSpawn>6)Start(t);
  }
  string raw=data;
  string state="off";int count=0;double elapsed=0;
  if(open){
   state=raw==null?(t-lastSpawn>6?"fault":"link"):raw.Split(' ')[0];
   if(reader==null||reader.HasExited)state="fault";
   if(raw!=null&&state!="fault"){
    var bits=raw.Split(' ');
    if(bits.Length>=4&&long.TryParse(bits[2],out long unix)){
     int.TryParse(bits[1],out count);
     elapsed=Math.Max(0,(Now-unix)*.001);
    }
   }
  }
  view.SetState(state,count,elapsed,t);
  info=state=="off"?"请打开 DeepSeek Harness":state=="fault"?"读取异常 · 正在重连":state=="absent"?"等待本地会话":state=="link"?"正在连接":"已连接 · 本地会话";
 }
 void Stop(){
  if(reader==null)return;var r=reader;reader=null;
  try{r.StandardInput.Close();if(!r.WaitForExit(470))r.Kill();}catch{}finally{r.Dispose();}
 }
 public void Dispose(){stopped=true;Stop();}
}