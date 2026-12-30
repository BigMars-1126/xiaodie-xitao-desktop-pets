using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.IO;
using System.Threading;
using System.Globalization;
using static System.Math;

class Layer:Form{
 [DllImport("user32")] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dest,ref Point point,ref Size size,IntPtr src,ref Point from,int key,ref int blend,int flags);
 [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
 [DllImport("gdi32")] static extern bool DeleteDC(IntPtr hdc);
 [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32")] static extern IntPtr CreateDIBSection(IntPtr hdc,int[] info,uint usage,out IntPtr bits,IntPtr section,uint offset);
 [DllImport("user32")] static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
 IntPtr dc,prev,dib,bits;
 protected override CreateParams CreateParams{
  get{var cp=base.CreateParams;cp.ExStyle|=0x80000|0x80|0x08000000;return cp;}
 }
 protected override bool ShowWithoutActivation=>true;
 protected override void OnPaintBackground(PaintEventArgs e){}
 protected override void OnPaint(PaintEventArgs e){}
 protected override void WndProc(ref Message m){
  if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
  base.WndProc(ref m);
 }
 public static void Dpi(){try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}}
 protected void Free(){
  if(dc!=IntPtr.Zero){SelectObject(dc,prev);DeleteObject(dib);DeleteDC(dc);dc=IntPtr.Zero;}
 }
 protected void Surface(int side){
  Free();dc=CreateCompatibleDC(IntPtr.Zero);
  int[] b=new int[12];b[0]=40;b[1]=side;b[2]=-side;b[3]=0x00200001;
  dib=CreateDIBSection(dc,b,0,out bits,IntPtr.Zero,0);
  if(dib==IntPtr.Zero)throw new Exception("未能创建透明桌面图层");
  prev=SelectObject(dc,dib);
 }
 protected unsafe void PaintAt(Point point,int side,IntPtr src){
  int len=side*side*4;Buffer.MemoryCopy((void*)src,(void*)bits,len,len);
  var size=new Size(side,side);var zero=new Point();int blend=0x01FF0000;
  if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref point,ref size,dc,ref zero,0,ref blend,2))throw new Exception("透明窗口更新失败");
 }
}
class Companion:Layer {
 readonly Stage stage=new Stage();
 readonly DuoLink partner=new DuoLink(true);
 readonly Bridge bridge=new Bridge();
 readonly Stopwatch time=Stopwatch.StartNew();
 readonly System.Windows.Forms.Timer clock=new System.Windows.Forms.Timer();
 readonly EventWaitHandle wake;
 readonly EventWaitHandle clientEnded=new EventWaitHandle(false,EventResetMode.AutoReset,Follow.ClosePet);
 readonly NotifyIcon tray=new NotifyIcon();
 readonly ContextMenuStrip menu=new ContextMenuStrip();
 readonly string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"XiaodiePet","settings.txt");
 double T=>time.Elapsed.TotalSeconds;
 int S=>stage.side;
 bool down,dragging,hidden,closed,top=true,pin=false,light=false,eyes=true,linked=true;
 Point at,downAt,origin,previous;
 double moved,pressed,lastPat=-10,saved=-1,nearSince;
 double swipe,activeUntil;
 int clicks;
 string trayLabel="";
 float initial;
 public Companion(EventWaitHandle evt){
  wake=evt;
  Text="小蝶 · 桌面伙伴";Name="Xiaodie";FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
  ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;
  using(var g=Graphics.FromHwnd(IntPtr.Zero))initial=g.DpiX/96;
  Restore();
  GL.Init();
  tray.Icon=Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  tray.Text=Text;tray.Visible=true;
  menu.ShowImageMargin=false;menu.ShowCheckMargin=true;
  menu.Font=new Font("Microsoft YaHei UI",10f);menu.AutoClose=true;
  menu.Renderer=new ToolStripProfessionalRenderer(new Palette()){RoundedEdges=true};
  tray.MouseClick+=(a,b)=>{if(b.Button==MouseButtons.Left){ShowPet(true);}else if(b.Button==MouseButtons.Right)Options();};
  tray.MouseDoubleClick+=(a,b)=>ShowPet(true);
  MouseDown+=Press;MouseMove+=MovePet;MouseUp+=Drop;
  MouseWheel+=(a,b)=>ZoomPet(Sign(b.Delta));
  MouseEnter+=(a,b)=>{stage.hover=true;nearSince=T;stage.lastTouch=T;};
  MouseLeave+=(a,b)=>{stage.hover=false;swipe=0;};
  MouseCaptureChanged+=(a,b)=>{if(down&&!Capture)CancelDrag();};
  TopMost=top;
  clock.Tick+=(a,b)=>Tick();clock.Interval=30;
  Shown+=(a,b)=>{time.Restart();stage.React("wave",0,1.95);stage.Hint("你好呀，我是小蝶",0);Tick();clock.Start();};
 }
 sealed class Palette:ProfessionalColorTable{
  public override Color MenuItemSelected=>Color.FromArgb(255,230,243);
  public override Color MenuItemBorder=>Color.FromArgb(250,198,227);
  public override Color ToolStripDropDownBackground=>Color.White;
  public override Color ImageMarginGradientBegin=>Color.FromArgb(248,250,255);
  public override Color ImageMarginGradientMiddle=>ImageMarginGradientBegin;
  public override Color ImageMarginGradientEnd=>ImageMarginGradientBegin;
  public override Color MenuBorder=>Color.FromArgb(178,195,221);
 }
 static int Clamp(int x,int lo,int hi)=>Max(lo,Min(x,hi));
 void Restore(){
  partner.Automatic=!File.Exists(Path.Combine(Path.GetDirectoryName(prefs),"duet-off"));
  int w=(int)(298*initial);bool valid=false;
  try{
   string[] data=File.ReadAllLines(prefs);
   if(data.Length==10&&(data[0]=="1"||data[0]=="2")){
    int.TryParse(data[1],out w);at=new Point(int.Parse(data[2]),int.Parse(data[3]));
    top=data[4]!="0";pin=data[5]=="1";light=data[6]=="1";eyes=data[7]!="0";stage.showStatus=data[8]!="0";linked=data[0]=="1"||data[9]=="1";
    valid=true;
   }
  }catch{}
  Change(Clamp(w,176,540));if(!valid)Home();else at=Limit(at);
  Bounds=new Rectangle(at,new Size(S,S));
 }
 void Change(int w){w=Clamp(w,176,540);if(w==S)return;stage.Resize(w);Surface(w);}
 void Home(){
  var r=Screen.PrimaryScreen.WorkingArea;
  at=new Point(r.Right-S-263,r.Bottom-S-19);at=Limit(at);
 }
 Point Limit(Point p){
  var r=Screen.FromPoint(new Point(p.X+S/2,p.Y+S/2)).WorkingArea;
  return new Point(Clamp(p.X,r.Left,r.Right-S),Clamp(p.Y,r.Top,r.Bottom-S));
 }
 void Save(){
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(prefs));
   File.WriteAllLines(prefs,new[]{"2",S.ToString(),at.X.ToString(),at.Y.ToString(),top?"1":"0",pin?"1":"0",light?"1":"0",eyes?"1":"0",stage.showStatus?"1":"0",linked?"1":"0"});
  }catch{}
  saved=-1;
 }
 void ZoomPet(int direction){
  if(down)return;
  int old=S;Change(old+24*direction);at=Limit(new Point(at.X+(old-S)/2,at.Y+old-S));activeUntil=T+1;
  saved=T+.5;
 }
 void Press(object sender,MouseEventArgs e){
  if(e.Button==MouseButtons.Right){Options();return;}
  if(e.Button!=MouseButtons.Left)return;
  down=true;pressed=T;moved=T;swipe=0;dragging=false;
  clicks=e.Clicks;origin=at;downAt=previous=Cursor.Position;Capture=true;
 }
 void CancelDrag(){
  down=false;stage.drag=dragging=false;stage.tilt=0;
 }
 void MovePet(object sender,MouseEventArgs e){
  Point q=Cursor.Position;int dx=q.X-previous.X,dy=q.Y-previous.Y;
  if(down&&!pin){
   int x=q.X-downAt.X,y=q.Y-downAt.Y;
   if(!dragging&&x*x+y*y>30){dragging=stage.drag=true;stage.action="";stage.life=0.01;}
   if(dragging){
    at=Limit(new Point(origin.X+x,origin.Y+y));stage.tilt=Clamp(dx,-12,12);
   }
  }else if(!down&&e.Y<S*.341&&e.Y>S*.1&&e.X>S*.22&&e.X<S*.78){
   if(T-moved>.34)swipe=0;
   swipe+=Min(19,Abs(dx));
   if(T-lastPat>1.5&&T-nearSince>.15&&swipe>S*.43){stage.React("pat",T,1.67);lastPat=T;swipe=0;}
  }
  moved=T;previous=q;
  Cursor=dragging?Cursors.SizeAll:Cursors.Hand;
 }
 void Drop(object sender,MouseEventArgs e){
  if(e.Button!=MouseButtons.Left||!down)return;
  bool dragged=dragging;CancelDrag();Capture=false;
  if(dragged){stage.React("land",T,.6);Save();return;}
  if(e.Y>S*.87){if(linked)FocusApp();else Options();return;}
  if(clicks>=2&&!(stage.action=="eat"&&e.Y>S*.467&&e.X>S*.305&&e.X<S*.696)){stage.React("spin",T,1.51);return;}
  if(e.Y<S*.225&&e.X>S*.555&&e.X<S*.672){stage.React("ribbon",T,1.9);return;}
  if((e.X>S*.68||e.X<S*.32)&&e.Y>S*.34){stage.React("locks",T,1.7);return;}
  if(e.Y<S*.266){stage.React("pat",T,1.75);lastPat=T;return;}
  if(e.Y>S*.467&&e.X>S*.305&&e.X<S*.696&&!stage.IsBusy&&T-pressed<.59){stage.React("eat",T,3.25);return;}
  stage.React(T-pressed>.59?"pat":"poke",T,1.6);
 }
 void FocusApp(){
  if(!Bridge.Focus())stage.Hint("未找到 ChatGPT",T);
 }
 void ShowPet(bool greet){
  hidden=false;at=Limit(at);if(!Visible)Show();TopMost=top;
  if(greet)stage.React("wave",T,1.7);Tick();
 }
 ToolStripMenuItem Item(string name,Action run,bool check=false){
  var m=new ToolStripMenuItem(name){Checked=check,ForeColor=Color.FromArgb(35,53,96),Padding=new Padding(2,5,12,5)};
  m.Click+=(a,b)=>{run();saved=T+.3;};
  menu.Items.Add(m);return m;
 }
 void ToggleCompany(){
  try{
   string path=Path.Combine(Path.GetDirectoryName(prefs),"duet-off");
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   if(partner.Automatic)File.WriteAllText(path,"");else File.Delete(path);
   partner.Automatic=!partner.Automatic;
   stage.Hint(partner.Automatic?"靠近时自动互动":"只在邀请时互动",T);
  }catch{stage.Hint("未能保存互动设置",T);}
 }
 void BuildMenu(){
  if(menu.Visible)return;
  while(menu.Items.Count>0)menu.Items[0].Dispose();
  var header=Item("小蝶    ·    "+stage.Label,()=>stage.React("wave",T,1.74));
  header.ForeColor=Color.FromArgb(174,63,123);
  if(linked){var sub=Item(bridge.info,FocusApp);sub.ForeColor=Color.FromArgb(90,114,162);}
  menu.Items.Add(new ToolStripSeparator());
  Item(Follow.MenuLabel,Follow.Toggle,Follow.Enabled);
  Item("显示 ChatGPT 工作状态",()=>{
   linked=!linked;trayLabel="";
   if(!linked){bridge.Disconnect();stage.gptStatus=false;stage.SetState("idle",0,0,T);}
   stage.Hint(linked?"正在连接 ChatGPT":"自由互动",T);Save();
  },linked);
  Item("打开 ChatGPT",FocusApp);
  if(!hidden){
   var pair=Item("和汐桃互动",()=>{});
   var random=pair.DropDownItems.Add("随机来一个",null,(a,b)=>partner.Invite(DuoLink.Surprise));
   random.Enabled=!stage.IsBusy;
   pair.DropDownItems.Add(new ToolStripSeparator());
   pair.DropDownItems.Add("互相打招呼",null,(a,b)=>partner.Invite(1));
   pair.DropDownItems.Add("分享点心",null,(a,b)=>partner.Invite(2));
   pair.DropDownItems.Add("一起蹦蹦",null,(a,b)=>partner.Invite(3));
   void AddScenes(string title,int first,string[] labels){
    var group=new ToolStripMenuItem(title){Enabled=!stage.IsBusy};
    for(int n=0;n<labels.Length;n++){
     int id=first+n;
     group.DropDownItems.Add(labels[n],null,(a,b)=>partner.Invite(id));
    }
    pair.DropDownItems.Add(group);
   }
   AddScenes("更多双人互动",5,new[]{"一起看书","吹泡泡","传星星","轮流转圈","靠在一起打盹","哼首小曲","比比手气"});
   pair.DropDownItems.Add(new ToolStripSeparator());
   var cheer=pair.DropDownItems.Add("给汐桃加油",null,(a,b)=>partner.Invite(4));
   cheer.Enabled=!stage.IsBusy;
   AddScenes("忙时陪伴",12,new[]{"安静陪读","送杯热茶","送束小花","点亮星座"});
   pair.DropDownItems.Add(new ToolStripSeparator());
   var toggle=new ToolStripMenuItem("靠近时自动互动"){Checked=partner.Automatic};
   toggle.Click+=(a,b)=>ToggleCompany();
   pair.DropDownItems.Add(toggle);
   var act=Item("陪我玩",()=>{});
   string[] keys={"wave","pat","spin","ribbon","locks","eat","book","type","idea","cheer","sleep"};
   string[] names={"打个招呼","摸摸头","转一圈","发夹闪闪","摇摇卷发","喂草莓蛋糕","读书","敲键盘","想一想","庆祝","打个盹"};
   for(int j=0;j<keys.Length;j++){
    string key=keys[j];
    var choice=act.DropDownItems.Add(names[j],null,(a,b)=>stage.React(key,T,key=="spin"?1.5:key=="sleep"?7:key=="type"||key=="book"?4:2.5));
    choice.Enabled=!(stage.IsBusy&&j>=5&&j!=9);
   }
   menu.Items.Add(new ToolStripSeparator());
   var sizes=Item("调整大小",()=>{});
   foreach(int width in new[]{192,232,260,320,400,480}){
    int val=width;
    sizes.DropDownItems.Add(val+" px",null,(a,b)=>{int delta=S-val;Change(val);at=Limit(new Point(at.X+delta/2,at.Y+delta));saved=T+.4;});
   }
   Item("总在最前",()=>TopMost=top=!top,top);
   Item("跟随鼠标看",()=>eyes=!eyes,eyes);
   Item("锁定位置",()=>pin=!pin,pin);
   Item("闲时显示状态",()=>stage.showStatus=!stage.showStatus,stage.showStatus);
   Item("省电模式",()=>light=!light,light);
  }
  menu.Items.Add(new ToolStripSeparator());
  Item("回到初始位置",()=>{Home();ShowPet(true);});
  Item(hidden?"叫醒小蝶":"收进托盘",()=>{if(hidden)ShowPet(true);else{hidden=true;Hide();stage.hover=false;}});
  Item("退出桌宠",Close);
 }
 void Options(){
  if(menu.Visible)return;
  BuildMenu();
  menu.Show(Cursor.Position);
 }
 void Tick(){
  if(closed)return;
  if(clientEnded.WaitOne(0)&&Follow.Enabled){Close();return;}
  if(wake.WaitOne(0)){ShowPet(true);return;}
  double t=T;
  if(linked)bridge.Tick(t,stage);
  if(trayLabel!=stage.state){
   trayLabel=stage.state;tray.Text="小蝶  ·  "+(linked?"ChatGPT ":"")+stage.Label;
   if(stage.state=="done"&&hidden)tray.ShowBalloonTip(2800,"小蝶","ChatGPT 已完成任务。",ToolTipIcon.Info);
  }
  if(saved>0&&t>saved)Save();
  if(hidden){
   stage.duo=partner.Update(at.X,at.Y,S,false,false,false);
   clock.Interval=340;return;
  }
  if(t-moved>.082)stage.tilt*=.7;
  if(!down)at=Limit(at);
  var q=Cursor.Position;
  float x=(q.X-at.X)/(float)S-.492f,y=.3f-(q.Y-at.Y)/(float)S;
  float distance=(float)Sqrt(x*x+y*y);
  float influence=eyes?(float)Max(0,Min(1,(1.74-distance)*1.22)):0;
  stage.targetX=Max(-1,Min(1,2.09f*x))*influence;stage.targetY=Max(-1,Min(1,2.32f*y))*influence;
  stage.slow=light;
  bool handsOff=!down&&!menu.Visible;
  stage.duo=partner.Update(at.X,at.Y,S,Visible,handsOff&&stage.Available,stage.pet.Nap>.40,
                           handsOff&&stage.CanReceiveSupport);
  stage.badgeShift=partner.BadgeShift;
  if(partner.Message!=null)stage.Hint(partner.Message,t);
  if(stage.duo.Active&&!stage.duo.IsReply)stage.noticeAt=-10;
  clock.Interval=light?65:stage.duo.Active||dragging||stage.hover||t<activeUntil||stage.action!=""?20:stage.pet.Nap>.91?75:36;
  stage.Render(t);PaintAt(at,S,stage.pixels);
 }
 protected override void OnFormClosed(FormClosedEventArgs e){
  closed=true;clock.Stop();partner.Dispose();clientEnded.Dispose();Save();tray.Visible=false;tray.Dispose();menu.Dispose();bridge.Dispose();stage.Dispose();Free();GL.Release();base.OnFormClosed(e);
 }
 [STAThread] static void Main(string[] args){
  if(Follow.HandleCommand(args))return;
  Dpi();
  using(var single=new Mutex(true,Follow.PetMutex,out bool first))
  using(var evt=new EventWaitHandle(false,EventResetMode.AutoReset,Follow.Wake)){
   if(!first){evt.Set();return;}
   try{Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Companion(evt));}
   catch(Exception e){MessageBox.Show("小蝶启动失败。请检查显卡驱动或 OpenGL 支持。\n"+e.Message,"小蝶",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  }
 }
}