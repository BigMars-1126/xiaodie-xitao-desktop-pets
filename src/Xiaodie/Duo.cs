using System;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;
using static System.Math;

// Both pets sample this score on the same system clock. No local time or frame count is shared.
public struct DuoFrame {
 public const int LengthMs=5200;
 public double Weight,LookX,LookY,Lean,Step,Hop,Wave,Smile,Bite,Time,Side,Gap;
 public double Book,Doze,Twirl,OtherScale,EyeDelta;
 public int Die;
 public bool Butterfly;
 public int Scene;
 public string Line;
 // Replies are head gestures and short lines only. The working pose stays
 // selected by the local task, including when the task changes phases.
 public bool IsReply;
 public double Nod,Beam,Wink,Blush,Talk,Balloon;
 public static DuoFrame SampleReply(bool butterfly,int scene,double seconds,double dx,double dy){
  if((scene!=4&&(scene<12||scene>15))||seconds<0||seconds>=LengthMs*.001)return default(DuoFrame);
  double t=seconds,d=Sign(dx),watch=Pulse(t,.67,4.98,.52);
  double eye=Max(-.74,Min(.74,-dy*3.6)),yaw=1.42,tilt=5.3;
  var f=new DuoFrame{IsReply=true,Butterfly=butterfly,Scene=scene,Time=t,
                     Side=d,Gap=Abs(dx),EyeDelta=dy,Weight=watch};
  double start,end;
  string line;
  switch(scene){
   case 4:
    // A wink at the encouragement, a second look down at the saved treat.
    double snack=Pulse(t,2.76,3.73,.32);
    f.Wink=Pulse(t,1.42,2.02,.16);
    f.Beam=Pulse(t,3.82,4.53,.21);
    f.Nod=.85*Pulse(t,1.16,1.77,.28)+.65*Pulse(t,3.52,4.14,.28);
    eye=LerpEye(eye,-.84,snack);
    tilt+=4.8*f.Wink+3.2*snack;
    if(t<2.68){start=1.15;end=2.55;line=butterfly?"收到啦！":"干劲满满！";}
    else{start=3.31;end=4.91;line="等我一起吃～";}
    break;
   case 12:
    // Glance at the book, give a small nod and get back to the page.
    double page=Pulse(t,1.06,2.52,.46);
    f.Weight=Pulse(t,.91,4.62,.62);
    eye=LerpEye(eye,-.72,page);
    yaw=1.27;
    tilt=4.6+3.4*Pulse(t,2.11,3.93,.54);
    f.Nod=.74*Pulse(t,2.22,3.09,.42);
    f.Beam=Pulse(t,2.59,3.56,.31);
    start=2.23;end=4.34;line=butterfly?"有你真好～":"喜欢你陪我";
    break;
   case 13:
    double cup=Pulse(t,.78,2.09,.38);
    eye=LerpEye(eye,-.95,cup);
    f.Nod=.82*Pulse(t,2.20,2.77,.26)+.67*Pulse(t,2.79,3.36,.27);
    tilt+=3.7*cup;
    f.Beam=Pulse(t,2.64,3.64,.27);
    start=2.05;end=4.40;line=butterfly?"谢谢，好暖呀":"茶好香呀～";
    break;
   case 14:
    // Lean in to smell the flowers, then look back up at the giver.
    double sniff=Pulse(t,1.18,2.93,.61);
    eye=LerpEye(eye,-.62,sniff);
    f.Nod=sniff*(1.01+.12*Sin(12*t));
    f.Beam=Pulse(t,1.73,2.72,.24);
    f.Wink=Pulse(t,3.31,4.00,.21);
    tilt+=6.1*sniff;
    start=2.37;end=4.70;line=butterfly?"好香呀！":"好喜欢这束花";
    break;
   default:
    double sky=Pulse(t,.82,3.36,.55);
    eye=LerpEye(eye,1.04,sky);
    yaw=1.40+.22*Sin(3.04*t)*sky;
    f.Nod=-.52*sky+.54*Pulse(t,3.1,4.18,.54);
    f.Beam=Pulse(t,3.13,4.38,.26);
    tilt+=2.8*Sin(3.12*t)*sky;
    start=2.46;end=4.77;line=butterfly?"一起许愿吧":"分你一颗星～";
    break;
  }
  f.LookX=d*yaw;f.LookY=eye;f.Lean=d*tilt*f.Weight;
  f.Blush=Pulse(t,1.39,4.90,.46)*(scene==14?1:.71);
  f.Balloon=Pulse(t,start,end,.17);
  f.Talk=f.Balloon*(.54+.27*Sin(15*(t-start)))*(.93-.52*Ease((t-start-.64)*2));
  if(f.Balloon>.005)f.Line=line;
  return f;
 }
 static double LerpEye(double eye,double target,double amount)=>eye+(target-eye)*amount;
 public bool Active=>Scene!=0;
 static double Ease(double a){a=Max(0,Min(1,a));return a*a*(3-2*a);}
 static double Pulse(double t,double a,double b,double edge=.19)=>Ease((t-a)/edge)*Ease((b-t)/edge);
 static double Bounce(double t,double start,double span,double amount){
  double u=(t-start)/span;
  if(u<0||u>1)return 0;
  // Crouch, take off along a parabola, then settle into the landing.
  if(u<.16)return -.045*Sin(PI*u/.16);
  if(u>.86)return -.026*Sin(PI*(u-.86)/.14);
  u=(u-.16)/.7;
  return amount*4*u*(1-u);
 }
 // dx is the signed centre separation, dy the difference in eye height, in my window units.
 public static DuoFrame Sample(bool butterfly,int scene,double seconds,double dx,double dy,int variation=22,double otherScale=1){
  if(scene<1||scene>15||seconds<0||seconds>=LengthMs*.001)return default(DuoFrame);
  double t=seconds,sign=Sign(dx),k=Pulse(t,0,5.18,.46);
  var p=new DuoFrame{Scene=scene,Time=t,Side=sign,Gap=Abs(dx),Weight=k,Butterfly=butterfly,OtherScale=otherScale,EyeDelta=dy};
  double step=Min(42,Max(0,(p.Gap-.52)*200));
  double look=1.46,lean=4.5,hop=0;
  p.LookY=Max(-.8,Min(.8,-dy*3.6));
  if(scene==1){
   // A call, a delayed answer, then lean in and smile together.
   double a=t-(butterfly?1.32:0);
   p.Wave=Pulse(a,.43,1.82);
   p.Smile=Pulse(t,3.30,4.72,.32);
   hop=Bounce(a,.42,.74,.20)+Bounce(a,1.18,.52,.10)+Bounce(t,3.26,.79,.21);
   lean+=4.5*p.Wave*Sin(8*(a-.45))+5*p.Smile;
   look-=.59*p.Smile;
   step*=.30+1.05*p.Smile;
   if(a>.41&&a<2.12)p.Line=butterfly?"汐桃，嗨！":"小蝶，嗨！";
   if(t>(butterfly?3.46:2.96)&&t<4.81)p.Line=butterfly?"好呀～":"贴贴？";
  }else if(scene==2){
   // One offers cake, the other responds with her rice bowl.
   double a=t-(butterfly?0:1.29);
   p.Bite=Pulse(t,butterfly?.42:1.71,4.66,.25);
   double offer=Pulse(a,.41,1.89,.27),yum=Pulse(t,3.15,4.68,.31);
   hop=Bounce(a,.40,.66,.15)+Bounce(t,3.04,.64,.105)+Bounce(t,3.77,.55,.09);
   step*=.15+.85*offer;
   lean+=5.6*offer+3.5*yum*Sin((t-3.11)*7);
   look*=1-.78*yum;
   p.LookY=p.LookY*(1-yum)-.32*offer;
   if(a>.4&&a<2.00)p.Line=butterfly?"分你一块蛋糕！":"饭也分你一半！";
   if(t>3.35&&t<4.84)p.Line=butterfly?"好吃！":"再来一口～";
  }else if(scene==4){
   // Only the idle pet performs this phrase. Two little pumps, then save a treat.
   p.Wave=Pulse(t,.50,1.44,.20);
   p.Smile=Pulse(t,1.41,2.39,.23);
   p.Bite=Pulse(t,2.77,4.78,.26);
   double nod=Pulse(t,.24,2.49,.25)*Sin(7.35*(t-.21));
   hop=Bounce(t,.53,.62,.16)+Bounce(t,1.39,.74,.225)+Bounce(t,2.74,.57,.09);
   step*=.42+.57*p.Bite;
   lean+=4.2*nod+4.3*p.Bite;
   p.LookY+=.26*nod-.18*p.Bite;
   look-=.53*p.Smile;
   if(t>.42&&t<2.47)p.Line=butterfly?"汐桃，加油！":"小蝶，加油！";
   if(t>2.76&&t<4.82)p.Line=butterfly?"给你留了蛋糕～":"忙完来吃饭呀～";
  }else if(scene==3){
   // Trade two small hops, then three in unison.
   double a=t-(butterfly?.77:0);
   p.Wave=Pulse(a,.32,1.09);
   p.Smile=Pulse(t,1.95,4.65,.30);
   hop=Bounce(a,.30,.76,.19)+Bounce(t,1.91,.83,.235)+Bounce(t,2.75,.80,.255)+Bounce(t,3.55,.96,.30);
   double dance=Pulse(t,1.86,4.65,.29);
   lean=4.2+dance*10*Cos((t-2.35)*3.83);
   step=step*.42+20*dance*Cos((t-2.35)*3.83);
   look*=1-.84*dance;
   if(a>.31&&a<1.58)p.Line=butterfly?"一起跳！":"准备好了吗？";
   if(t>2.36&&t<4.86)p.Line=butterfly?"跟上啦！":"一、二、三！";
  }else if(scene==5||scene==12){
   bool quiet=scene==12;
   double a=t-(!quiet&&butterfly?.62:0);
   p.Book=Pulse(a,.46,quiet?4.77:butterfly?4.04:4.52,.28);
   double study=Pulse(t,1.05,3.76,.44);
   lean+=2.7*Sin(4.2*t)*p.Book;
   look*=1-.97*study;
   p.LookY-=.42*study;
   step*=.34+.32*study;
   if(quiet){
    if(t>.38&&t<2.42)p.Line=butterfly?"你忙，我看书～":"我在旁边看书";
    if(t>2.64&&t<4.79)p.Line="静静陪着你";
   }else{
    if(!butterfly&&t>.4&&t<2.45)p.Line="这页有只鲸鱼！";
    if(butterfly&&t>1.1&&t<3.05)p.Line="让我看看～";
    if(t>3.12&&t<4.69)p.Line=butterfly?"像你耶！":"被发现啦～";
    hop=Bounce(t,butterfly?3.20:3.76,.62,.12);
   }
  }else if(scene==6){
   double blow=Pulse(t,butterfly?2.33:.39,butterfly?3.77:1.82,.25);
   double pop=t-(butterfly?1.58:3.50);
   lean+=5*blow;
   p.LookY+=.64*Pulse(pop,-.56,.60);
   p.Wave=Pulse(pop,.02,.81);
   hop=Bounce(pop,0,.78,.23);
   step*=.44+.48*blow;
   if(t>.32&&t<2.29)p.Line=butterfly?"好大的泡泡！":"呼～";
   if(t>2.53&&t<4.65)p.Line=butterfly?"轮到我吹！":"啵！";
  }else if(scene==7){
   double a=t-(butterfly?2.08:.56);
   p.Wave=Pulse(a,-.16,.52,.12);
   hop=Bounce(a,-.2,.69,.18)+(!butterfly?Bounce(t,3.31,.79,.24):0);
   double arc=Abs(Sin(PI*Max(0,Min(2,(t-.75)/1.48))));
   look*=.62+.38*arc;
   p.LookY+=.87*arc;
   lean+=4.5*p.Wave;
   step*=.46;
   if(t>.36&&t<2.07)p.Line=butterfly?"看我的！":"接住小星星！";
   if(t>2.21&&t<3.80)p.Line=butterfly?"传回去～":"来啦！";
   p.Smile=Pulse(t,3.90,4.86);
   if(t>3.9&&t<4.88)p.Line=butterfly?"好默契！":"接住啦！";
  }else if(scene==8){
   double a=t-(butterfly?.38:1.74);
   double u=Ease(a/1.39);
   p.Twirl=sign*360*u;
   double whirl=Sin(PI*u);
   look*=1-whirl;
   step*=.24;
   lean=2.8+4*Sin(PI*2*u);
   hop=.19*whirl+Bounce(t,3.42,.85,.19);
   p.Wave=Pulse(t,3.34,4.59,.33);
   if(a>.04&&a<1.43)p.Line=butterfly?"跟我转个圈～":"这样吗？";
   if(t>3.31&&t<4.8)p.Line=butterfly?"满分！":"嘻嘻～";
  }else if(scene==9){
   double a=t-(butterfly?.55:0);
   p.Doze=Pulse(t,butterfly?1.17:.54,butterfly?3.90:3.61,.48);
   lean+=p.Doze*(butterfly?17:6);
   look*=1-p.Doze;
   step*=1.22*p.Doze;
   hop=Bounce(t,butterfly?4:3.72,.68,.115);
   if(a>.3&&a<1.60)p.Line=butterfly?"靠一下～":"有点困了…";
   if(t>1.92&&t<3.53)p.Line=butterfly?"呼…":"晚安呀";
   if(t>3.89&&t<4.88)p.Line=butterfly?"再睡五分…":"睡醒啦？";
  }else if(scene==10){
   double a=t-(butterfly?.32:1.38);
   double melody=Pulse(a,0,1.35,.18)+Pulse(t,2.85,4.76,.26);
   p.Smile=.83*melody;
   hop=Abs(Sin(PI*(t-.35)/.565))*.092*melody;
   lean=2.4+sign*9*Sin(PI*t/.565)*k;
   step*=.40;
   look*=1-.78*melody;
   if(a>.05&&a<1.59)p.Line=butterfly?"啦啦啦～":"我也会！";
   if(t>2.83&&t<4.76)p.Line=butterfly?"哼哼～":"啦啦啦～";
  }else if(scene==11){
   int whale=variation%6+1,pink=variation/6%6+1;
   p.Die=butterfly?pink:whale;
   bool tie=whale==pink,win=!tie&&p.Die==Max(pink,whale);
   hop=Bounce(t,.49,.66,.13)+Bounce(t,2.76,.84,win?.27:.09);
   p.LookY+=.55*Pulse(t,.49,3.0);
   p.Smile=Pulse(t,2.81,4.64)*((win||tie)?1:0);
   lean+=!tie&&!win?7*Pulse(t,2.90,4.72):0;
   step=0;
   if(t>.28&&t<2.50)p.Line=butterfly?"比比手气？":"一起来！";
   if(t>2.7&&t<4.83)p.Line=tie?(butterfly?"一样大！":"真巧呀～"):win?"我赢啦！":"再来一局！";
  }else{
   // An idle companion offers a gift without touching the worker's pose.
   double gift=Pulse(t,.63,4.66,.40);
   step*=.21+.69*gift;
   lean+=4.35*gift+2.65*Sin(3.38*t)*gift;
   p.Wave=Pulse(t,.46,1.30);
   p.Smile=Pulse(t,3.30,4.42,.33);
   hop=Bounce(t,.47,.65,.12)+Bounce(t,3.31,.73,.094);
   p.LookY+=gift*(scene==15?.62:-.33);
   if(t>.36&&t<2.40)p.Line=scene==13?"茶泡好啦～":scene==14?"送你一束花":"看，星星！";
   if(t>2.65&&t<4.73)p.Line=scene==13?"记得喝水呀":scene==14?"辛苦啦～":"好运分你一半";
  }
  p.Hop=hop;
  p.Step=sign*step*k;
  p.LookX=look*sign;
  p.Lean=(sign*lean-5.8*p.Wave)*k;
  return p;
 }
}

// A tiny volatile rendezvous for this Windows session. Only geometry and animation
// availability are advertised. No client names, tasks, messages or handles cross over.
public sealed class DuoLink:IDisposable {
 [StructLayout(LayoutKind.Sequential)]
 internal struct Spot {
  public long Beat;
  public int X,Y,Size,Flags;
  public bool Fresh(long now)=>Size>=176&&Size<=540&&Beat>0&&now>=Beat&&now-Beat<=880;
  public double Center=>X+Size*.5;
  public double Feet=>Y+.861*Size;
 }
 [StructLayout(LayoutKind.Sequential)]
 internal struct Board {
  public Spot Whale,Butterfly;
  public long ReadyAt,NextAt,Start;
  public int Scene,Last,Near,Manual;
  // Solo encouragement has its own cooldown for each direction.
  public int Helper;
  public long WhaleNext,ButterflyNext;
  public Bag TogetherBag,SupportBag;
  public int Variation;
 }
 // Draw once, under the session mutex. Only the selected scene and its shared
 // variation are sampled by the renderers. A new bag can't repeat its last card.
 [StructLayout(LayoutKind.Sequential)]
 internal struct Bag {
  int left,previous;
  public int Pick(int[] choices,int request){
   if(left==0)foreach(int scene in choices)left|=1<<scene;
   int card=request;
   if(request==0&&previous==0)card=choices[0];
   if(card==0||card==Surprise){
    int n=0;
    foreach(int scene in choices)
     if(scene!=previous&&(left&(1<<scene))!=0&&Wheel.Next(++n)==0)card=scene;
   }
   left&=~(1<<card);
   return previous=card;
  }
 }
 public const int Surprise=99;
 static readonly Random Wheel=new Random();
 static readonly int[] TogetherCards={1,2,3,5,6,7,8,9,10,11},SupportCards={4,12,13,14,15};
 static bool SupportCard(int scene)=>scene==4||(scene>=12&&scene<=15);
 const int Ready=1,Auto=2,Asleep=4,Busy=8;
 const string Channel=@"Local\Xitao_Xiaodie_Duet_v4";
 readonly bool butterfly;
 Mutex gate;
 MemoryMappedFile page;
 MemoryMappedViewAccessor view;
 int request;
 long last;
 DuoFrame cached;
 public bool Automatic=true;
 public float BadgeShift{get;private set;}
 // Let the two labels keep a small gap even when the characters stand shoulder to shoulder.
 internal static float BadgeOffset(ref Board b,bool butterfly){
  if(b.Near==0)return 0;
  double span=(b.Whale.Size+b.Butterfly.Size)*.5;
  double dy=b.Whale.Y+.925*b.Whale.Size-(b.Butterfly.Y+.925*b.Butterfly.Size);
  if(span<=0||Abs(dy)>.12*span)return 0;
  double dx=b.Butterfly.Center-b.Whale.Center;
  return (float)((butterfly?1:-1)*Sign(dx)*150*Max(0,.68-Abs(dx)/span));
 }
 public string Message{get;private set;}
 public DuoLink(bool butterfly):this(butterfly,Channel){}
 internal DuoLink(bool butterfly,string name){
  this.butterfly=butterfly;
  try{
   gate=new Mutex(false,name+"_gate");
   page=MemoryMappedFile.CreateOrOpen(name,256);
   view=page.CreateViewAccessor(0,256);
  }catch{Release();}
 }
 public void Invite(int scene){if((scene>=1&&scene<=15)||scene==Surprise)request=scene;}
 static long Clock()=>(long)(Stopwatch.GetTimestamp()*(1000.0/Stopwatch.Frequency));
 static void Break(ref Board b,bool apart){
  b.Start=b.ReadyAt=0;b.Scene=b.Manual=0;
  if(apart){b.Near=0;b.NextAt=0;b.Last=b.Helper=0;b.WhaleNext=b.ButterflyNext=0;}
 }
 static bool Together(ref Board b){
  double span=(b.Whale.Size+b.Butterfly.Size)*.5;
  double apart=Abs(b.Whale.Center-b.Butterfly.Center)/span;
  double height=Abs(b.Whale.Feet-b.Butterfly.Feet)/span;
  // Latch across small changes in zoom or the placement of the window.
  return b.Near!=0 ? apart>=.27&&apart<=1.16&&height<=.40
                   : apart>=.32&&apart<=1.05&&height<=.31;
 }
 internal static DuoFrame Advance(ref Board b,bool butterfly,long now,int x,int y,int size,
    bool visible,bool ready,bool automatic,bool asleep,int invite,out string message,bool busy=false){
  message=null;
  var me=new Spot{X=x,Y=y,Size=visible?size:0,Beat=now,
                  Flags=(busy?Busy:ready?Ready:0)|(automatic?Auto:0)|(asleep?Asleep:0)};
  var peer=butterfly?b.Whale:b.Butterfly;
  Spot old=butterfly?b.Butterfly:b.Whale;
  if(!old.Fresh(now))Break(ref b,true);
  if(butterfly)b.Butterfly=me;else b.Whale=me;
  if(!me.Fresh(now)||!peer.Fresh(now)){
   Break(ref b,true);
   if(invite!=0)message=butterfly?"先叫汐桃出来吧":"先叫小蝶出来吧";
   return default(DuoFrame);
  }
  if(!Together(ref b)){
   Break(ref b,true);
   if(invite!=0)message="让我们并排站吧";
   return default(DuoFrame);
  }
  b.Near=1;
  int both=me.Flags&peer.Flags;
  // Keep a genuine task distinct from a mouse press, a menu, an alert or a nap.
  // Helper=1 is the whale, 2 is the butterfly. Only the helper can select a full-body social pose.
  bool cheering=(me.Flags&Ready)!=0&&(peer.Flags&Busy)!=0;
  bool receiving=(me.Flags&Busy)!=0&&(peer.Flags&Ready)!=0;
  int helper=cheering?(butterfly?2:1):receiving?(butterfly?1:2):0;
  if(b.Helper!=helper){
   if(b.Scene!=0&&now<b.Start){b.NextAt=0;b.Last=0;}
   Break(ref b,false);
   b.Helper=helper;
  }
  if(helper!=0){
   bool manual=(SupportCard(invite)||invite==Surprise)&&cheering;
   if(invite!=0&&!manual)message=cheering?"她在忙，给她加油吧":"等我忙完再来吧";
   bool auto=(both&Auto)!=0&&((me.Flags|peer.Flags)&Asleep)==0;
   if(b.Scene!=0&&(manual||now-b.Start>=DuoFrame.LengthMs||(!auto&&b.Manual==0)))
    Break(ref b,false);
   if(b.Scene==0){
    if(!auto)b.ReadyAt=0;
    else if(b.ReadyAt==0)b.ReadyAt=now+1200;
    long next=helper==1?b.WhaleNext:b.ButterflyNext;
    if(manual||(auto&&now>=b.ReadyAt&&now>=next)){
     b.Scene=b.SupportBag.Pick(SupportCards,manual?invite:0);
     b.Variation=Wheel.Next(36);
     b.Start=now;b.Manual=manual?1:0;
     next=now+65000+now%20000;
     if(helper==1)b.WhaleNext=next;else b.ButterflyNext=next;
    }
   }
   if(!SupportCard(b.Scene))return default(DuoFrame);
   return Pose(butterfly,b.Scene,now-b.Start,me,peer,b.Variation,receiving);
  }
  if(SupportCard(invite)){
   message=(both&Ready)!=0?"她现在也空着呀":"等她工作时再试吧";
   invite=0;
  }
  if((both&Ready)==0 || (b.Scene!=0 && b.Manual==0 && (both&Auto)==0 && invite==0)){
   // A click during the lead-in should not spend the whole visit's greeting.
   if(b.Scene!=0&&now<b.Start){b.NextAt=0;b.Last=0;}
   Break(ref b,false);
   if(invite!=0)message="等我们都空下来吧";
   return default(DuoFrame);
  }
  if(b.Scene!=0&&(invite!=0||now-b.Start>=DuoFrame.LengthMs))Break(ref b,false);
  if(b.Scene==0){
   bool allow=(both&Auto)!=0 && (b.Last==0||((me.Flags|peer.Flags)&Asleep)==0);
   if(!allow)b.ReadyAt=0;
   else if(b.ReadyAt==0)b.ReadyAt=now+760;
   if(invite!=0||(allow&&now>=b.ReadyAt&&now>=b.NextAt)){
    b.Scene=b.TogetherBag.Pick(TogetherCards,invite);
    b.Variation=Wheel.Next(36);
    b.Manual=invite!=0?1:0;
    b.Last=b.Scene;
    b.Start=now+135;
    b.NextAt=b.Start+57000+now%23500;
   }
  }
  if(b.Scene==0)return default(DuoFrame);
  return Pose(butterfly,b.Scene,now-b.Start,me,peer,b.Variation);
 }
 static DuoFrame Pose(bool butterfly,int scene,long elapsed,Spot me,Spot peer,int variation,bool replying=false){
  double dy=peer.Y+peer.Size*(butterfly?.39:.30)-(me.Y+me.Size*(butterfly?.30:.39));
  if(replying)return DuoFrame.SampleReply(butterfly,scene,elapsed*.001,(peer.Center-me.Center)/me.Size,dy/me.Size);
  return DuoFrame.Sample(butterfly,scene,elapsed*.001,(peer.Center-me.Center)/me.Size,dy/me.Size,variation,(double)peer.Size/me.Size);
 }
 public DuoFrame Update(int x,int y,int size,bool visible,bool ready,bool asleep,bool busy=false){
  Message=null;
  long now=Clock();
  if(view!=null){
   bool entered=false;
   try{
    try{entered=gate.WaitOne(0);}catch(AbandonedMutexException){entered=true;}
    if(!entered){
     if(visible&&now-last<130&&(cached.IsReply?busy:ready&&!busy))return cached;
     return default(DuoFrame);
    }
    Board b;view.Read(0,out b);
    string message;
    var frame=Advance(ref b,butterfly,now,x,y,size,visible,ready,Automatic,asleep,request,out message,busy);
    BadgeShift=BadgeOffset(ref b,butterfly);
    view.Write(0,ref b);
    Message=message;request=0;last=now;cached=frame;
    return frame;
   }catch{ /* Keep the standalone pet alive if the local rendezvous is unavailable. */ }
   finally{if(entered)gate.ReleaseMutex();}
  }
  if(request!=0){Message="暂时连不上伙伴";request=0;}
  return default(DuoFrame);
 }
 void Release(){
  if(view!=null){view.Dispose();view=null;}
  if(page!=null){page.Dispose();page=null;}
  if(gate!=null){gate.Dispose();gate=null;}
 }
 public void Dispose(){Update(0,0,0,false,false,false);Release();}
}
