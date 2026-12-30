using System;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;
using static System.Math;

public sealed class Stage:IDisposable{
 public readonly Pet pet=new Pet();
 public int side;
 public IntPtr pixels;
 Bitmap frame;
 Graphics canvas;
 IntPtr hi;
 readonly Font replyFont=new Font("Microsoft YaHei UI",14.3f,FontStyle.Bold,GraphicsUnit.Pixel);
 readonly Font tag=new Font("Microsoft YaHei UI",13.25f,FontStyle.Bold,GraphicsUnit.Pixel),zfont=new Font("Segoe UI",20,FontStyle.Bold,GraphicsUnit.Pixel);
 public string state="idle",action="",notice="";
 public double started,actionAt=-9,life=1,stateAt,lastTouch,noticeAt=-10,lastT;
 double fxAt=-9;
 public int count;
 public bool gptStatus,showStatus=true,drag,slow,hover;
 public float targetX,targetY;
 public double tilt;
 public static readonly Dictionary<string,string> labels=new Dictionary<string,string>{
 {"idle","待命"},{"processing","处理中"},{"paint","绘图中"},{"think","思考中"},{"read","查资料"},{"work","执行中"},{"write","回答中"},{"retry","重试中"},{"done","完成啦"},{"error","出错了"},{"stop","已停止"},{"ask","等你确认"},{"waiting","等待响应"},{"fault","状态未同步"},{"absent","在线"},{"off","未启动"},{"link","连接中"}
 };
 // Only real task updates can change this. Never snapshot a social pose or
 // restore a stale job when an interaction finishes.
 BodyPose taskTool=BodyPose.Laptop;
 public void SetState(string key,int tasks,double duration,double now){
  if(!labels.ContainsKey(key))key="fault";
  if(tasks<=0||count<=0||key=="work"||key=="paint"||key=="write")taskTool=BodyPose.Laptop;
  if(tasks>0&&key=="read")taskTool=BodyPose.Book;
  if(state!=key){
   if(tasks>0&&(action=="book"||action=="idea"||action=="type"||action=="sleep"||action=="eat"))action="";
   if(key=="done")React("cheer",now,2.5);
   if(key=="error"||key=="ask")React("alert",now,2.5);
   if(key!="idle"&&key!="off"&&key!="absent")lastTouch=now;
   stateAt=now;state=key;
  }
  count=tasks;started=now-duration;
 }
 public void React(string key,double now,double length=2){
  lastTouch=fxAt=now;
  if(key=="eat"&&action=="eat"&&now<actionAt+life){
   // A new bite extends the hold and restarts hearts only.
   life=Max(life,now-actionAt+length);
   return;
  }
  action=key;actionAt=now;life=length;
 }
 public void Hint(string text,double t){notice=text;noticeAt=t;}
 public DuoFrame duo;
 public float badgeShift;
 public bool Available=>!IsBusy&&!drag&&(state=="idle"||state=="off"||state=="absent")&&(action==""||action=="sway");
 public bool CanReceiveSupport=>InWorkPhase&&!drag&&(action==""||action=="sway");
 bool InWorkPhase=>IsBusy&&
   (state=="processing"||state=="think"||state=="read"||state=="work"||state=="write"||
    state=="paint"||state=="retry"||state=="waiting");
 public bool IsBusy=>count>0;
 public string Label=>labels[state];
 public void Resize(int w){
  if(w==side)return;
  Discard();side=w;
  hi=Marshal.AllocHGlobal(16*w*w);
  pixels=Marshal.AllocHGlobal(4*w*w);
  frame=new Bitmap(w*2,w*2,-8*w,PixelFormat.Format32bppPArgb,IntPtr.Add(hi,(w*2-1)*8*w));
  canvas=Graphics.FromImage(frame);canvas.SmoothingMode=SmoothingMode.AntiAlias;
  canvas.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;canvas.ScaleTransform(w/150f,w/150f);
 }
 void Discard(){
  if(frame==null)return;
  canvas.Dispose();frame.Dispose();frame=null;Marshal.FreeHGlobal(hi);Marshal.FreeHGlobal(pixels);
 }
 public void Dispose(){Discard();replyFont.Dispose();tag.Dispose();zfont.Dispose();}
 static double Sat(double x)=>Min(1,Max(0,x));
 static double Smooth(double x){x=Sat(x);return x*x*(3-2*x);}
 static double Lerp(double x,double y,double k)=>x+(y-x)*k;
 public void Render(double t){
  double dt=Min(.15,Max(.001,t-lastT)),k=1-Exp(-10*dt);lastT=t;
  if(drag||hover)lastTouch=t;
  double age=t-actionAt,u=Sat(age/life),v=Smooth(age*6)*Smooth((life-age)*4);
  if(age>life)action="";
  if(duo.IsReply?!CanReceiveSupport:!Available)duo=default(DuoFrame);
  if(duo.Active&&action=="sway")action="";
  var p=pet;
  p.Reply=duo.IsReply?duo:default(DuoFrame);
  double idleTime=t-lastTouch;
  bool free=!duo.Active&&action==""&&(state=="off"||state=="idle"||state=="absent")&&!drag&&!hover;
  if(free&&idleTime>20&&idleTime<85){
   double phase=idleTime%36;
   if(phase>22&&phase<25)action="sway";
  }
  bool rest=free&&idleTime>85&&(idleTime-85)%70<37;
  bool working=InWorkPhase;
  // Thinking, processing, retrying or waiting do not mean the task has ended.
  // The rig and the atlas must use the same prop, also on the last reply frame.
  BodyPose job=working?taskTool:BodyPose.Idle;
  if(state=="read")job=BodyPose.Book;
  if(state=="work"||state=="paint"||state=="write")job=BodyPose.Laptop;
  bool laptop=job==BodyPose.Laptop||(job==BodyPose.Idle&&action=="type");
  bool reading=job==BodyPose.Book||(job==BodyPose.Idle&&action=="book");
  double pace=state=="waiting"?.42:state=="retry"?.58:state=="think"?.72:1;
  bool thinking=state=="think"||state=="processing";
  p.LookX=Lerp(p.LookX,drag?0:Lerp(targetX,duo.LookX,duo.Weight),1-Exp(-6*dt));p.LookY=Lerp(p.LookY,drag?0:Lerp(targetY,duo.LookY,duo.Weight),1-Exp(-6*dt));
  p.Roll=Lerp(p.Roll,drag?tilt:duo.IsReply?0:duo.Lean,1-Exp(-9*dt));
  p.Drag=Lerp(p.Drag,drag?1:0,k);
  p.Wave=Lerp(p.Wave,action=="wave"?v:action=="sway"?.7:duo.Wave,k);
  p.Pat=Lerp(p.Pat,action=="pat"?v:duo.Smile,k);
  p.Poke=Lerp(p.Poke,action=="poke"||action=="locks"?v:0,k);
  p.Bop=Lerp(p.Bop,action=="ribbon"||action=="pat"?v:0,k);
  p.Nap=Lerp(p.Nap,rest?1:action=="sleep"?v:duo.Doze,k*.56);
  p.Eat=Lerp(p.Eat,action=="eat"&&!working?v:duo.Bite,k);
  p.Done=Lerp(p.Done,action=="cheer"?v:0,k);
  p.Think=Lerp(p.Think,thinking||state=="retry"||action=="idea"?1:0,k*.64);
  p.Type=Lerp(p.Type,laptop&&state!="write"?pace:0,k);
  p.Writing=Lerp(p.Writing,state=="write"?1:0,k);
  p.ReadBook=Lerp(p.ReadBook,reading?1:duo.Book,k);
  p.Concern=Lerp(p.Concern,state=="error"||state=="ask"||state=="waiting"||action=="alert"?1:0,k);
  p.Jump=action=="cheer"?.125*Abs(Sin(u*PI*4))*v:action=="spin"?.117*Sin(PI*u):action=="land"?.079*Sin(u*4*PI)*(1-u):0;
  p.Spin=action=="spin"?360*Smooth(u):0;
  p.Turn=action=="locks"?-24*v:0;
  BodyPose target=BodyPose.Idle;
  if(laptop)target=BodyPose.Laptop;
  else if(reading)target=BodyPose.Book;
  else if(action=="eat"&&!working)target=BodyPose.Cake;
  else if(action=="pat"||action=="cheer"||action=="wave"||action=="sway")target=BodyPose.Fists;
  if(duo.Active&&!duo.IsReply){
   p.Jump=duo.Hop;p.Spin=duo.Twirl;
   if(duo.Book>.02)target=BodyPose.Book;
   else if(duo.Bite>.02)target=BodyPose.Cake;
   else if(duo.Wave+duo.Smile>.02)target=BodyPose.Fists;
  }
  p.SocialStep=Lerp(p.SocialStep,duo.Step,k);
  p.SelectBody(target,working);
  GL.Begin(side*2);p.Draw(t);GL.Read(hi);
  Effects(t,t-fxAt);DuetEffects();
  if(showStatus||hover||IsBusy||state=="done"||state=="error"||t-noticeAt<2.7)Badge(t);
  canvas.Flush();Resolve();
 }
 unsafe void Resolve(){
  uint* dst=(uint*)pixels;
  const uint M=0xff00ff;
  for(int y=side-1;y>=0;y--){
   uint* row=(uint*)hi+4*y*side;
   for(int x=0;x<side;x++,row+=2){
    uint a=row[0],b=row[1],c=row[2*side],d=row[2*side+1];
    uint ac=(a&M)+(b&M)+(c&M)+(d&M)+0x20002;
    uint bd=((a>>8)&M)+((b>>8)&M)+((c>>8)&M)+((d>>8)&M)+0x20002;
    *dst++=((ac>>2)&M)|(((bd>>2)&M)<<8);
   }
  }
 }
 public Bitmap View()=>new Bitmap(side,side,side*4,PixelFormat.Format32bppPArgb,pixels);
 static Color RGB(int c,int a=255)=>Color.FromArgb(a,c>>16&255,c>>8&255,c&255);
 void Dot(int c,int alpha,float x,float y,float r){
  if(r<.19f||alpha<=0)return;
  using(var b=new SolidBrush(RGB(c,alpha)))canvas.FillEllipse(b,x-r,y-r,r*2,r*2);
 }
 void Bubble(float x,float y,float r,int alpha){
  // Subpixel ellipses can collapse in the GDI+ stroker during the first frame.
  if(r<.82f||alpha<=0)return;
  Dot(0xffd3f3,alpha/4,x,y,r);
  using(var pen=new Pen(RGB(0xeb97d1,alpha),1.3f))canvas.DrawEllipse(pen,x-r,y-r,r*2,r*2);
  Dot(0xffffff,alpha,x-r*.34f,y-r*.4f,r*.225f);
 }
 void Spark(float x,float y,float r,int c,int a,bool heart){
  if(r<.28f||a<=0)return;
  var g=canvas;var st=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(r,r);
  using(var path=new GraphicsPath()){
   if(heart){
    path.AddBezier(0,-.394f,.66f,-1.36f,1.85f,-.29f,0,.93f);
    path.AddBezier(0,.93f,-1.85f,-.29f,-.66f,-1.36f,0,-.394f);
   }else{
    for(int j=0;j<4;j++){
     double th=j*PI/2;
     PointF A(float u,float v)=>new PointF((float)(u*Cos(th)-v*Sin(th)),(float)(u*Sin(th)+v*Cos(th)));
     path.AddBezier(A(0,-1),A(.14f,-.27f),A(.23f,-.13f),A(.86f,0));
    }
   }
   path.CloseFigure();
   using(var pen=new Pen(RGB(0xffffff,a),.23f){LineJoin=LineJoin.Round})g.DrawPath(pen,path);
   using(var br=new SolidBrush(RGB(c,a)))g.FillPath(br,path);
  }
  g.Restore(st);
 }
 void CompanionGift(int scene,double t,double dir,bool butterfly){
  double rise=Smooth((t-.52)/.54),hold=rise*Smooth((4.92-t)/.46);
  if(hold<.005)return;
  var g=canvas;
  int A(double value)=>(int)(hold*value);
  int accent=butterfly?0xf478a4:0x6d9cf4;
  var save=g.Save();
  try{
   // Draw in local coordinates. Mirroring the presentation also mirrors the handle.
   float x=(float)(150+dir*(60+25*hold+6*Sin(PI*rise)+3*Sin(t*3)));
   float y=(float)((scene==15?51:157)+16*(1-hold)-6*Sin(PI*rise)+2*Sin(t*4));
   g.TranslateTransform(x,y);
   float scale=(float)(.62+.38*hold+.09*Sin(PI*rise));
   g.ScaleTransform((float)dir*scale,scale);
   g.RotateTransform((float)(scene==14?14+4*Sin(t*3.3):2*Sin(t*3)));
   if(scene==15){
    // A trail of starlight connects the two lobes of a heart.
    var stars=new[]{new PointF(0,27),new PointF(-18,11),new PointF(-31,-6),new PointF(-22,-23),
     new PointF(-7,-21),new PointF(0,-11),new PointF(10,-23),new PointF(26,-21),
     new PointF(32,-4),new PointF(20,10),new PointF(0,27)};
    double head=(t-.66)*4.8;
    using(var glow=new Pen(RGB(accent,A(105)),3.6f))
    using(var line=new Pen(RGB(0xfff3bf,A(244)),1.35f)){
     for(int i=0;i<10&&i<head;i++){
      var p=stars[i];var q=stars[i+1];float v=(float)Min(1,head-i);
      var end=new PointF(p.X+v*(q.X-p.X),p.Y+v*(q.Y-p.Y));
      g.DrawLine(glow,p,end);g.DrawLine(line,p,end);
     }
    }
    for(int i=0;i<10&&i<head;i++){
     var p=stars[i];
     float r=(float)((i%3==0?6.7:4.4)*Smooth((head-i)*3)*(.9+.2*Cos(6*t-i)));
     if(r<.1f)continue;
     Dot(accent,A(65),p.X,p.Y,r*1.48f);
     Spark(p.X,p.Y,r,i%2==0?0xffca51:accent,A(255),false);
    }
    double pulse=Smooth((t-2.72)*2.55);
    if(pulse>.02)Spark(0,3,(float)(pulse*(9.2+1.2*Sin(8*t))),0xff769d,A(255),true);
    return;
   }
   using(var ivory=new SolidBrush(RGB(0xfff9e9,A(255))))
   using(var rim=new Pen(RGB(0xbc7358,A(250)),1.1f){LineJoin=LineJoin.Round})
   using(var edge=new Pen(RGB(0xffffff,A(254)),3.5f){LineJoin=LineJoin.Round})
   using(var shade=new LinearGradientBrush(new PointF(-20,-8),new PointF(17,12),RGB(0xfffff6,A(255)),RGB(butterfly?0xffb1d2:0xabc9ff,A(255)))){
    shade.WrapMode=WrapMode.TileFlipXY;
    if(scene==13){
     using(var steam=new Pen(RGB(0xffffff,A(208)),2.1f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
      for(int j=-1;j<=1;j++){
       float sx=8*j,b=(float)(4*Sin(t*4+j)),sy=(float)(-28-5*Cos(3*t+j));
       g.DrawBezier(steam,sx,-13,sx+b,-20,sx-b,sy+4,sx+1,sy);
      }
     }
     g.DrawEllipse(edge,-25,9,50,10);g.FillEllipse(shade,-25,9,50,10);g.DrawEllipse(rim,-25,9,50,10);
     using(var handle=new Pen(RGB(0xffce84,A(255)),3.7f)){
      g.DrawEllipse(edge,10,-8,15,14);g.DrawEllipse(handle,10,-8,15,14);g.DrawEllipse(rim,11,-9,15,16);
     }
     using(var bowl=new GraphicsPath()){
      bowl.AddBezier(-18,-10,-18,22,18,22,18,-10);bowl.CloseFigure();
      g.DrawPath(edge,bowl);g.FillPath(shade,bowl);g.DrawPath(rim,bowl);
     }
     g.FillEllipse(ivory,-18,-15,36,10);g.DrawEllipse(rim,-18,-15,36,10);
     using(var tea=new SolidBrush(RGB(0xbc5937,A(255))))g.FillEllipse(tea,-15,-12,30,6);
     using(var gleam=new SolidBrush(RGB(0xffb740,A(241))))g.FillEllipse(gleam,-10,-10,19,3);
     Spark(0,3,6,0xffab27,A(255),false);Dot(0xffffff,A(238),-11,0,2.2f);
    }else{
     var wrap=new[]{new PointF(-21,-4),new PointF(0,-17),new PointF(21,-4),new PointF(4,25),new PointF(-4,25)};
     g.DrawPolygon(edge,wrap);g.FillPolygon(shade,wrap);g.DrawPolygon(rim,wrap);
     g.DrawLine(rim,-13,5,11,-3);g.DrawLine(rim,-6,16,15,5);
     using(var leaf=new SolidBrush(RGB(0x49b795,A(255)))){
      g.FillEllipse(leaf,-22,-25,10,17);g.FillEllipse(leaf,12,-23,10,18);
     }
     void Bloom(int i,int px,int py,int color,float r){
      float s=(float)(Smooth((t-.62-i*.14)*2.6)*(1+.055*Sin(t*5+i)));
      if(s<.01f)return;
      var state=g.Save();g.TranslateTransform(px,py);g.ScaleTransform(s,s);
      g.RotateTransform(18*i+12*(1-s));
      using(var petals=new LinearGradientBrush(new PointF(0,-r),new PointF(0,r),RGB(color,A(255)),RGB(0xffe3cf,A(255)))){
       for(int k=0;k<5;k++){g.FillEllipse(ivory,-r*.55f,-r,r*1.1f,r*1.22f);g.RotateTransform(72);}
       for(int k=0;k<5;k++){g.FillEllipse(petals,-r*.44f,-r*.90f,r*.88f,r);g.RotateTransform(72);}
      }
      Dot(0xffac28,A(255),0,0,r*.34f);Dot(0xfffcab,A(252),-1,-1,r*.18f);g.Restore(state);
     }
     Bloom(0,-1,-20,0xff8ab1,11);Bloom(1,-12,-9,0xffb93d,10);Bloom(2,12,-10,0xad83f1,10);Bloom(3,0,-4,0xf23f7f,11);
     using(var bow=new SolidBrush(RGB(accent,A(255)))){
      g.FillEllipse(bow,-12,8,12,9);g.FillEllipse(bow,0,8,12,9);
      Dot(0xf46999,A(255),0,13,4);Dot(0xfffbda,A(255),-1,12,1.5f);
     }
    }
   }
   Spark(27,-18,(float)(5.1+1.3*Sin(6*t)),0xffcf40,A(255),false);
   Spark(-24,-12,(float)(3.7+1.4*Cos(6*t)),0xff94af,A(255),false);
  }finally{g.Restore(save);}
 }
 // Transient props use the same 300-unit canvas as the character's other effects.
 void LuckyDie(double t,double side,int value,int accent){
  double a=Smooth((t-.23)/.38)*Smooth((4.76-t)/.40);
  if(a<.06)return;
  double roll=1-Smooth((t-1.76)/.72);
  int face=roll>.1?1+(int)((t*11+value)%6):value;
  var g=canvas;var st=g.Save();
  try{
   g.TranslateTransform((float)(150+side*(76+8*Sin(5*t)*roll)),(float)(59-25*roll*Abs(Sin(6*t))));
   g.RotateTransform((float)(side*(-9+360*2*Smooth((t-.22)/2.21))));
   float scale=(float)(a*(1+.08*roll*Sin(12*t)));
   g.ScaleTransform(scale,scale);
   using(var path=new GraphicsPath()){
    path.AddArc(-19,-19,12,12,180,90);path.AddArc(7,-19,12,12,270,90);
    path.AddArc(7,7,12,12,0,90);path.AddArc(-19,7,12,12,90,90);path.CloseFigure();
    using(var edge=new Pen(Color.White,3))
    using(var fill=new SolidBrush(RGB(accent)))
    using(var facePaint=new LinearGradientBrush(new Point(-16,-17),new Point(19,42),Color.White,RGB(accent))){
     g.TranslateTransform(0,4);g.DrawPath(edge,path);g.FillPath(fill,path);
     g.TranslateTransform(0,-4);g.DrawPath(edge,path);g.FillPath(facePaint,path);
    }
   }
   if(face%2==1)Dot(0xff5b85,255,0,0,face==1?5.4f:3.6f);
   foreach(int i in new[]{-1,1}){
    if(face>1)Dot(accent,255,i*10,i*10,3.45f);
    if(face>=4)Dot(accent,255,i*10,-i*10,3.45f);
    if(face==6)Dot(accent,255,i*10,0,3.45f);
   }
  }finally{g.Restore(st);}
 }
 // Both windows use the same arc in screen space. The star changes hands at
 // the proportional midpoint even for different scales and different eye heights.
 void StarPass(double t){
  for(int j=4;j>=0;j--){
   double u=(t-.75-j*.045)/1.48;
   if(u<0||u>2)continue;
   double q=u<=1?u:2-u;
   if(duo.Butterfly)q=1-q;
   double ratio=duo.OtherScale;
   double inset=Min(.16,.64*duo.Gap/(1+ratio));
   double x=Lerp(inset,duo.Gap-inset*ratio,q);
   if(x>duo.Gap/(1+ratio)||(duo.Butterfly&&x==duo.Gap/(1+ratio)))continue;
   double arc=4*q*(1-q),scale=Min(1,ratio);
   double y=(duo.Butterfly?.30:.39)+duo.EyeDelta*q+.024*scale-.216*scale*arc;
   double fade=Smooth((.495-x)/.06)*Smooth((y-.012)/.047)*Min(1,Min(u,2-u)*12);
   if(fade<.01)continue;
   float size=(float)((j==0?14:7-j)*scale*fade);
   float px=(float)(150+duo.Side*300*x),py=(float)(y*300);
   if(j==0)Dot(0xffde72,(int)(75*fade),px,py,size*1.37f);
   Spark(px,py,size,j==0?0xffb724:j%2==0?0xff82bd:0xffd556,(int)((255-22*j)*fade),false);
  }
 }
 void Melody(double age,double side,int color){
  if(age<=0||age>=1.38)return;
  double q=age/1.38;
  var g=canvas;var save=g.Save();
  try{
   g.TranslateTransform((float)(150+side*(60+q*40+7*Sin(9*q))),(float)(109-q*87));
   g.RotateTransform((float)(13*Sin(age*5)));
   float scale=(float)(.96*Min(1,Sin(q*PI)*2));if(scale<.1f)return;g.ScaleTransform(scale,scale);
   foreach(bool edge in new[]{true,false}){
    var ink=edge?Color.White:RGB(color);
    using(var pen=new Pen(ink,edge?6.1f:3.45f){StartCap=LineCap.Round,EndCap=LineCap.Round})
    using(var brush=new SolidBrush(ink)){
     g.DrawLine(pen,3,5,3,-12);
     g.DrawBezier(pen,3,-12,4,-8,12,-8,10,-2);
     g.FillEllipse(brush,edge?-9:-7,edge?1:3,edge?14:10,edge?12:8);
    }
   }
  }finally{g.Restore(save);}
 }
 void RandomEffects(double t,double dir){
  bool pink=duo.Butterfly;
  int color=pink?0xf26b9d:0x4f81e4;
  switch(duo.Scene){
   case 5:case 12:
    for(int j=0;j<5;j++){
     double q=(t-.96-j*.59)/1.21;
     if(q<=0||q>=1)continue;
     Spark((float)(150+(j%2==0?1:-1)*(32+15*q)),(float)((pink?151:187)-34*q),
           (float)(6*Sin(q*PI)),j%2==0?0xffc33b:color,232,false);
    }
    break;
   case 6:
    for(int j=0;j<5;j++){
     double q=(t-(pink?2.34:.43)-j*.161)/1.35;
     if(q<=0||q>1.23)continue;
     float x=(float)(150+dir*(46+Min(73,duo.Gap*111)*Smooth(q)+6*Sin(7*q+j)));
     float y=(float)((pink?118:146)-84*Min(q,1)+10*Sin(j*4+q*3));
     if(q<1){
      float radius=(float)(Smooth(q*4)*(j==0?15:6+j));
      if(radius<.82f)continue;
      Bubble(x,y,radius,229);
      Dot(0xffffff,135,x+radius*.31f,y+radius*.43f,Max(.1f,radius*.12f));
     }else{
      double f=(q-1)/.23;
      for(int l=0;l<5;l++)Spark(x+(float)((11+10*f)*Cos(1.257*l)),y+(float)((11+10*f)*Sin(1.257*l)),(float)(3.6*(1-f)),color,(int)(248*(1-f)),false);
     }
    }
    break;
   case 7:StarPass(t);break;
   case 8:
    double u=(t-(pink?.38:1.74))/1.39;
    for(int i=0;i<10;i++){
     double a=u-i*.051;
     if(a<=0||a>=1)continue;
     double phase=dir*(a*6.28-1.56);
     Spark((float)(150+105*Cos(phase)),(float)(133+103*Sin(phase)),(float)((10-.53*i)*Sin(a*PI)),i%3==0?0xffc033:color,243,i%4==0);
    }
    break;
   case 9:
    if(duo.Doze>.02)Spark((float)(150-dir*77),(float)(42+5*Sin(t*3)),(float)(8*duo.Doze),0xff9dae,216,true);
    break;
   case 10:
    for(int i=0;i<3;i++){
     Melody(t-(pink?.33:1.36)-i*.31,dir,i==1?0xa37fea:color);
     Melody(t-2.86-i*.36,dir,i==1?0xffb834:color);
    }
    break;
   case 11:LuckyDie(t,-dir,duo.Die,color);break;
   case 13:case 14:case 15:CompanionGift(duo.Scene,t,dir,pink);break;
  }
 }
 // Keep the task badge clear. The balloon grows on the side facing away
 // from the other pet, while the small return gesture flies toward her.
 void ReplyEffects(){
  double t=duo.Time,dir=duo.Side;
  int accent=duo.Butterfly?0xea6797:0x5989e8;
  double cue=duo.Scene==4?1.48:duo.Scene==12?2.83:duo.Scene==13?2.38:duo.Scene==14?2.57:3.48;
  for(int j=0;j<3;j++){
   double q=(t-cue-j*.19)/(duo.Scene==12?1.21:1.12);
   if(q<=0||q>=1)continue;
   float k=(float)Sin(PI*q);
   float x=(float)(150+dir*(60+q*40+7*Sin(q*5+j)));
   float y=(float)((duo.Butterfly?79:93)-q*62+5*Sin(2*j+q*4));
   int a=(int)(242*Min(1,2*k));
   if(duo.Scene==14&&j==1){
    for(int n=0;n<5;n++){
     double ang=n*2*PI/5+t*1.8;
     Dot(0xff8aba,a,x+(float)Cos(ang)*5*k,y+(float)Sin(ang)*5*k,k*3.8f);
    }
    Dot(0xffeb9b,a,x,y,k*3.2f);
   }else{
    bool heart=j==0&&duo.Scene!=15;
    float r=(j==0?duo.Scene==12?6.8f:10.4f:5.0f)*k;
    Spark(x,y,r,heart?0xff6e9d:j==2?accent:0xffbd32,a,heart);
   }
  }
  if(duo.Line==null||duo.Balloon<.025)return;
  float b=(float)duo.Balloon;
  var g=canvas;var save=g.Save();
  try{
   using(var fmt=new StringFormat(StringFormat.GenericTypographic){
     Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
    float half=Min(62,Max(34,(g.MeasureString(duo.Line,replyFont,300,fmt).Width+23)*.5f));
    float cx=(float)(150-dir*(142-half)),cy=(float)((duo.Butterfly?33:42)+5*(1-b)+1.5*Sin(4*t));
    g.TranslateTransform(cx,cy);
    float s=.92f+.08f*b;g.ScaleTransform(s,s);
    // Rounded balloon and its little tail form one continuous outline.
    using(var path=new GraphicsPath()){
     path.AddArc(-half,-15,25,25,180,90);path.AddArc(half-25,-15,25,25,270,90);
     path.AddArc(half-25,-10,25,25,0,90);
     float tip=(float)(dir*(half-22));
     path.AddLine(tip+6,15,tip+(float)dir*5,22);
     path.AddLine(tip+(float)dir*5,22,tip-6,15);
     path.AddArc(-half,-10,25,25,90,90);path.CloseFigure();
     using(var shadow=new SolidBrush(RGB(0x23305b,(int)(34*b))))
     using(var fill=new SolidBrush(RGB(0xffffff,(int)(251*b))))
     using(var white=new Pen(RGB(0xffffff,(int)(232*b)),3.4f){LineJoin=LineJoin.Round})
     using(var stroke=new Pen(RGB(accent,(int)(174*b)),1.28f){LineJoin=LineJoin.Round}){
      g.TranslateTransform(0,2.6f);g.FillPath(shadow,path);g.TranslateTransform(0,-2.6f);
      g.DrawPath(white,path);g.FillPath(fill,path);g.DrawPath(stroke,path);
     }
    }
    using(var ink=new SolidBrush(RGB(duo.Butterfly?0x803557:0x244481,(int)(255*b))))
     g.DrawString(duo.Line,replyFont,ink,new RectangleF(-half,-16,half*2,31),fmt);
    Spark((float)(dir*(half-6)),-13,5.3f,accent,(int)(255*b),duo.Scene!=15);
   }
  }finally{g.Restore(save);}
 }
 void DuetEffects(){
  if(!duo.Active)return;
  if(duo.IsReply){ReplyEffects();return;}
  double t=duo.Time,dir=duo.Side;
  if(duo.Scene>=5){RandomEffects(t,dir);return;}
  if(duo.Scene==4){
   // Keep all particles inside the free pet's layer, moving toward the companion.
   double reach=Min(135,Max(80,duo.Gap*184));
   for(int i=0;i<3;i++){
    double q=(t-(i==0?.59:i==1?1.42:2.97))/(i==2?1.68:1.21);
    if(q<=0||q>=1)continue;
    double bloom=Min(1,Sin(PI*q)*2.8);
    float x=(float)(150+dir*Lerp(55,reach,Smooth(q)));
    float y=(float)((duo.Butterfly?97:109)-48*q-35*Sin(PI*q));
    float r=(float)((i==0?7.8:i==1?10.4:12.7)*bloom*(1+.085*Sin(5*PI*q)));
    int a=(int)(250*bloom);
    Spark(x,y,r,i==1?0xff528c:0xff83a4,a,true);
    Spark(x-(float)dir*r*1.55f,y+r*.88f,r*.40f,0xffc44b,a,false);
    Spark(x-(float)dir*r*1.28f,y-r*1.06f,r*.31f,duo.Butterfly?0xcc83ed:0x59cde4,a,false);
   }
   return;
  }
  // Alternating short arcs follow the speaker. The two pets make just one large heart.
  double when=duo.Scene==2?(duo.Butterfly?.6:1.89):duo.Scene==1?(duo.Butterfly?1.49:.17):(duo.Butterfly?.97:.20);
  double end=Min(136,Max(73,duo.Gap*150)),from=Min(end-11,67);
  for(int i=0;i<4;i++){
   double q=(t-when-i*.135)/1.13;
   if(q<=0||q>=1)continue;
   double s=Sin(PI*q);
   float x=(float)(150+dir*Lerp(from,end,q));
   float y=(float)((duo.Butterfly?97:118)-65*q-29*s+7*Sin(i*2.45));
   int color=i==0?0xff709d:i==1?0xffc343:duo.Butterfly?0xca8dff:0x67cfff;
   Spark(x,y,(float)((i==0?10:5.8)*Sqrt(s)),color,(int)(247*Min(1,s*2)),i==0);
  }
  for(int i=0;i<3;i++){
   double q=(t-(duo.Scene==3?2.21:3.22)-i*.23)/(duo.Scene==3?1.50:1.16);
   if(q<=0||q>=1)continue;
   float x=(float)(150+dir*(end-16-i*14+6*Sin(q*4)));
   float y=(float)(83+9*i-65*q);
   Spark(x,y,(float)((i==1?7.1:5)*Sin(q*PI)),i==1?0xff8bb1:0xffc951,(int)(235*Sin(q*PI)),i==1);
  }
  double u=(t-3.35)/1.55;
  if(!duo.Butterfly&&u>0&&u<1){
   float r=(float)((12.8+1.2*Sin(5*PI*u))*Min(1,Sin(u*PI)*2.6));
   Spark((float)(150+dir*end),(float)(62-33*u),r,0xff638d,(int)(252*Min(1,Sin(u*PI)*2.8)),true);
  }
 }
 void Effects(double t,double age){
  for(int i=0;i<3;i++){
   double q=(t*.195+i*.344)%1;
   if(q<0)continue;
   float x=(float)(i%2==1?258+18*Sin(q*4):42-18*Sin(q*5+i));
   Spark(x+(x>150?-26:26),(float)(230-q*195),i==1?5.8f:4.2f,i==1?0xef89bf:0xb691ea,(int)(188*Sin(q*PI)),false);
  }
  if(pet.Nap>.43){
   for(int i=0;i<3;i++){
    float q=(float)((t*.45+i*.33)%1);var a=canvas.Save();canvas.TranslateTransform(231+q*29,91-75*q);canvas.RotateTransform(11-24*q);
    canvas.ScaleTransform(.6f+q*.72f,.6f+q*.72f);using(var b=new SolidBrush(RGB(0xb48bd6,(int)(240*Sin(PI*q)))))canvas.DrawString("z",zfont,b,0,0);canvas.Restore(a);
   }
  }
  if(pet.Think>.43){
   for(int j=0;j<3;j++){
    float y=57-j*6-(float)(3*Sin(t*5-j*.89));
    Dot(0xffffff,236,236+j*13,y,5.23f);
    Dot(0xc073dc,255,236+j*13,y,3.61f);
   }
  }
  if(pet.Concern>.6){
   float h=(float)(5*Sin(t*4.4));Dot(0xfaffff,238,70,115+h,6);Dot(0xf279a3,255,70,115+h,4.61f);
  }
  if(action==""||action=="sway"||action=="sleep")return;
  bool heart=action=="pat"||action=="eat";
  for(int j=0;j<9;j++){
   float q=(float)((age-j*.091)/Min(life*.65,1.2));
   if(q<=0||q>=1)continue;
   float x=(float)(150+(j%2==0?-1:1)*(61+q*37+10*Sin(j*8+q*5)));
   float y=(float)((j%3)*37+115-q*105);
   float r=(float)((7+j%4)*Sin(q*PI));
   int a=(int)(Min(1,Sin(q*PI)*2)*255);
   if(action=="ribbon"){
    float angle=(float)(.69813*j+age*.74),d=39*q+7;
    Spark((float)(182+Cos(angle)*d),(float)(54+Sin(angle)*d),r*.87f,j%2==0?0xff7185:0xffbd54,a,false);
   }else if(action=="locks")Bubble(x,y,r,a);
   else Spark(x,y,r,heart?0xff689c:j%3==1?0xb498fd:j%3==0?0xff8fb7:0xffcf4c,a,heart);
  }
 }
 void Capsule(int c,int alpha,float x,float y,float w,float h){
  using(var path=new GraphicsPath())using(var b=new SolidBrush(RGB(c,alpha))){
   path.AddArc(x,y,h,h,90,180);path.AddArc(x+w-h,y,h,h,-90,180);path.CloseFigure();canvas.FillPath(b,path);
  }
 }
 void Badge(double t){
  bool hint=t-noticeAt<2.7&&!IsBusy&&state!="done"&&state!="error";
  int status=state=="error"||state=="fault"?0xff638b:state=="off"||state=="absent"?0x9ba6c2:state=="ask"||state=="retry"||state=="waiting"?0xffab42:IsBusy?0xad6cdc:0x14c9a3;
  string title=hint?notice:gptStatus?"ChatGPT · "+Label:state=="idle"?"小蝶  ·  待命":state=="off"?"小蝶  ·  休息中":Label;
  if(!hint&&!duo.IsReply&&duo.Line!=null){title=duo.Line;status=0xf27fb4;}
  if(!hint&&IsBusy){
   var span=TimeSpan.FromSeconds(Max(0,t-started));
   title+=(count>1?" ×"+count:"")+"   "+((int)span.TotalMinutes).ToString("00")+":"+span.Seconds.ToString("00");
  }
  float w=canvas.MeasureString(title,tag,500,StringFormat.GenericTypographic).Width;
  float measure=Min(267,Max(w+50,92));float limit=146-measure*.5f;
  float center=150+Min(limit,Max(-limit,badgeShift));
  float x=center-measure*.5f,y=263;
  Capsule(0x0c1f51,28,x-1,y+2,measure+2,30);
  Capsule(0x1c284b,66,x-.7f,y-.8f,measure+1.4f,30.5f);
  Capsule(0xfffeff,249,x,y,measure,29);
  float a=center-w*.5f-9;
  Dot(status,65,a,y+14.5f,(float)(6.3+(IsBusy?.55*Sin(t*5):0)));
  Dot(status,255,a,y+14.5f,4.05f);
  using(var b=new SolidBrush(RGB(0x6f406d)))
  using(var fmt=new StringFormat(StringFormat.GenericTypographic){LineAlignment=StringAlignment.Center,Alignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
   canvas.DrawString(title,tag,b,new RectangleF(x+17,y-1,measure-17,30),fmt);
  }
 }
}