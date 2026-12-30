using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

internal static class Follow {
 internal const string PetMutex=@"Local\XitaoPet_36E15A";
 internal const string Wake=PetMutex+"_Wake";
 internal const string ClosePet=PetMutex+"_ClientExited";
 const string Gate=PetMutex+"_Follow";
 const string Quit=Gate+"_Stop";
 internal const string ProcessName="DeepSeek Harness";
 internal const string PetName="汐桃";
 internal const string ClientName="DeepSeek";
 internal const string MenuLabel="跟随 "+ClientName+" 启动和退出";
 // Preserve the shortcut name from the previous start-only release.
 internal static string Link=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),PetName+" · 跟随 "+ClientName+" 启动.lnk");
 internal static bool Enabled=>File.Exists(Link);
 static readonly int session=Process.GetCurrentProcess().SessionId;

 delegate bool WindowCallback(IntPtr hwnd,IntPtr parameter);
 [DllImport("user32")] static extern bool EnumWindows(WindowCallback f,IntPtr p);
 [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder s,int n);
 [DllImport("kernel32",SetLastError=true)] static extern SafeWaitHandle OpenProcess(uint access,bool inherit,int pid);
 [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool QueryFullProcessImageName(SafeWaitHandle h,int flags,StringBuilder file,ref int size);

 // A real process handle stays attached to the same process even when a PID
 // is recycled. It remains valid when the application destroys its last window.
 internal sealed class Client:WaitHandle {
  internal readonly int Id;
  internal Client(int id,SafeWaitHandle handle){Id=id;SafeWaitHandle=handle;}
 }
 static Client Pin(int id){
  const uint Sync=0x100000,QueryLimited=0x1000;
  var h=OpenProcess(Sync|QueryLimited,false,id);
  try{
   if(h.IsInvalid)return null;
   int count=32768;var file=new StringBuilder(count);
   if(!QueryFullProcessImageName(h,0,file,ref count)||
      !string.Equals(Path.GetFileName(file.ToString()),ProcessName+".exe",StringComparison.OrdinalIgnoreCase))return null;
   var c=new Client(id,h);h=null;
   if(!c.WaitOne(0))return c;
   c.Dispose();return null;
  }finally{if(h!=null)h.Dispose();}
 }
 internal static Client Find(){
  var ids=new HashSet<int>();
  foreach(var p in Process.GetProcessesByName(ProcessName))using(p){
   try{if(p.SessionId==session)ids.Add(p.Id);}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
  }
  if(ids.Count==0)return null;
  // Only the UI process owns the top-level Electron window or tray host.
  // Renderers, crash handlers and the Harness service have the same filename.
  var owners=new HashSet<int>();
  var buf=new StringBuilder(128);
  EnumWindows((h,unused)=>{
   GetWindowThreadProcessId(h,out int pid);
   if(ids.Contains(pid)&&GetClassName(h,buf,buf.Capacity)>0){
    var kind=buf.ToString();
    if(kind=="Chrome_WidgetWin_1"||kind.EndsWith("Electron_NotifyIconHostWindow",StringComparison.Ordinal))
     owners.Add(pid);
   }
   return true;
  },IntPtr.Zero);
  foreach(int id in owners){var c=Pin(id);if(c!=null)return c;}
  return null;
 }
 static bool Signal(string name){
  if(!EventWaitHandle.TryOpenExisting(name,out var e))return false;
  using(e)return e.Set();
 }
 static void Launch(string args){
  var pi=new ProcessStartInfo(Application.ExecutablePath,args){
   WorkingDirectory=Application.StartupPath,UseShellExecute=false
  };
  using(var p=Process.Start(pi)){}
 }
 static void ShowPet(){if(!Signal(Wake))Launch("");}
 static void EndPet(WaitHandle stop){
  if(!Enabled||stop.WaitOne(0)||!Signal(ClosePet))return;
  // A new session must not wake the old window mid-shutdown.
  if(Mutex.TryOpenExisting(PetMutex,out var old))using(old){
   bool acquired=false;
   try{acquired=old.WaitOne(3000);}catch(AbandonedMutexException){acquired=true;}
   finally{if(acquired)old.ReleaseMutex();}
  }
 }
 internal static void Run(){
  using(var gate=new Mutex(true,Gate,out bool leader)){
   if(!leader)return;
   using(var stop=new EventWaitHandle(false,EventResetMode.ManualReset,Quit)){
    bool attached=false;
    while(Enabled&&!stop.WaitOne(0)){
     try{
      using(var client=Find()){
       if(client==null){
        if(attached){EndPet(stop);attached=false;}
        if(stop.WaitOne(900))return;
        continue;
       }
       if(!Enabled||stop.WaitOne(0))return;
       ShowPet();attached=true;
       // One start per client lifetime. A manually closed pet stays closed.
       var handles=new WaitHandle[]{stop,client};
       while(true){
        int result=WaitHandle.WaitAny(handles,5000);
        if(result==0||!Enabled)return;
        if(result==1)break;
       }
       // A fast restart or updater can hand over to a new UI process.
       if(stop.WaitOne(1200))return;
      }
     }catch(Exception ex){
      Trace.WriteLine(ex.Message);
      if(stop.WaitOne(1300))return;
     }
    }
   }
  }
 }
 internal static void Configure(bool on){
  if(!on){
   if(Enabled)File.Delete(Link);
   Signal(Quit);
   return;
  }
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  try{
   dynamic lnk=shell.CreateShortcut(Link);
   try{
    lnk.TargetPath=Application.ExecutablePath;lnk.Arguments="--follow";
    lnk.WorkingDirectory=Application.StartupPath;lnk.IconLocation=Application.ExecutablePath+",0";
    lnk.Description=PetName+" 随 "+ClientName+" 启动和退出，最小化和收进托盘时保留桌宠";
    lnk.Save();
   }finally{Marshal.FinalReleaseComObject(lnk);}
  }finally{Marshal.FinalReleaseComObject(shell);}
  Launch("--follow");
 }
 internal static bool HandleCommand(string[] args){
  if(args.Length!=1)return false;
  switch(args[0]){
   case "--follow":Run();break;
   case "--enable-follow":Configure(true);break;
   case "--disable-follow":Configure(false);break;
   default:return false;
  }
  return true;
 }
 internal static void Toggle(){
  try{Configure(!Enabled);}
  catch(Exception e){MessageBox.Show("未能修改联动设置。\n"+e.Message,PetName,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
}