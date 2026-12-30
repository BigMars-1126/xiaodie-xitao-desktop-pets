using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

public sealed class Bridge:IDisposable{
 static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
 const string DesktopApp=@"shell:AppsFolder\OpenAI.Codex_2p2nqsd0c76g0!App";
 [DllImport("user32")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32")] static extern bool ShowWindowAsync(IntPtr h,int mode);
 [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h);
 public static bool Focus(){
  try{
   using(var c=Follow.Find())if(c!=null){
    using(var p=Process.GetProcessById(c.Id)){
     var h=p.MainWindowHandle;
     if(h!=IntPtr.Zero){
      if(IsIconic(h))ShowWindowAsync(h,9);
      if(SetForegroundWindow(h))return true;
     }
    }
   }
  }catch{}
  // A tray-only window may not have a visible HWND. Let the installed
  // ChatGPT package handle activation in that case.
  try{
   using(var p=Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),DesktopApp){UseShellExecute=false})){return p!=null;}
  }catch{return false;}
 }
 readonly object sync=new object();
 double next;
 int generation;
 bool pending,closed;
 Follow.Client client;
 long launched;
 ChatStatus result=new ChatStatus("link");
 public string info="正在连接 ChatGPT";
 static long Now=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();

 void Poll(int epoch){
  ChatStatus value;
  try{
   long boot;
   lock(sync){
    if(closed||epoch!=generation){pending=false;return;}
    if(client!=null&&client.WaitOne(0)){client.Dispose();client=null;}
    if(client==null){
     client=Follow.Find();
     if(client!=null)using(var proc=Process.GetProcessById(client.Id))
      launched=new DateTimeOffset(proc.StartTime).ToUnixTimeSeconds();
    }
    boot=client==null?0:launched;
   }
   value=boot==0?new ChatStatus("off"):ChatStatus.Read(Root,Now,boot);
  }catch{value=new ChatStatus("fault");}
  lock(sync){
   if(!closed&&generation==epoch)result=value;
   pending=false;
  }
 }
 public void Tick(double t,Stage view){
  ChatStatus status;
  lock(sync){
   if(closed)return;
   if(t>=next&&!pending){
    int epoch=generation;next=t+1.1;pending=true;
    ThreadPool.QueueUserWorkItem(_=>Poll(epoch));
   }
   status=result;
  }
  if(view.state==status.Key&&view.count==status.Active&&view.gptStatus&&status==shown)return;
  shown=status;view.gptStatus=true;
  view.SetState(status.Key,status.Active,status.Start>0?Math.Max(0,Now-status.Start):0,t);
  switch(status.Key){
   case "off":info="ChatGPT 未启动";break;
   case "link":info="正在连接 ChatGPT";break;
   case "absent":info="ChatGPT 在线 · 暂无本地任务数据";break;
   case "fault":info="ChatGPT 状态未同步 · 正在重试";break;
   default:info=status.Active>1?"ChatGPT · "+status.Active+" 个任务，显示最新任务":"ChatGPT · "+view.Label;break;
  }
 }
 ChatStatus shown;
 public void Disconnect(){
  lock(sync){
   generation++;if(client!=null){client.Dispose();client=null;}
   next=0;launched=0;shown=null;result=new ChatStatus("link");info="正在连接 ChatGPT";
  }
 }
 public void Dispose(){lock(sync)closed=true;Disconnect();}
}