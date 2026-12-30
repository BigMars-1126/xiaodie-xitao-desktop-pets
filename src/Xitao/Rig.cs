using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using static System.Math;

public partial class GL {
 [DllImport(Lib)] static extern void glGenTextures(int n,out uint tex);
 [DllImport(Lib)] static extern void glBindTexture(uint kind,uint t);
 [DllImport(Lib)] static extern void glTexParameteri(uint kind,uint field,int v);
 [DllImport(Lib)] static extern void glTexImage2D(uint kind,int level,int fmt,int w,int h,int border,uint format,uint type,IntPtr pixels);
 [DllImport(Lib)] static extern void glBlendFunc(uint s,uint d);
 delegate void UI(int loc,int value);
 const uint T2D=0x0DE1;
 static int from,to,params4,normal,maskdata;
 static uint[] tx=new uint[4];
 static uint plane;
 static void Texture(int i,Bitmap b){
  glGenTextures(1,out tx[i]);glBindTexture(T2D,tx[i]);
  glTexParameteri(T2D,0x2801,0x2703);glTexParameteri(T2D,0x2800,0x2601);glTexParameteri(T2D,0x2802,0x812F);glTexParameteri(T2D,0x2803,0x812F);
  var data=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  glTexImage2D(T2D,0,0x8058,b.Width,b.Height,0,0x80E1,0x1401,data.Scan0);
  b.UnlockBits(data);
  Proc<One>("GenerateMipmap")(T2D);
 }
 static void Prepare(uint program){
  var id=Proc<Loc>("GetUniformLocation");var ui=Proc<UI>("Uniform1i");
  from=id(program,"source");to=id(program,"dest");params4=id(program,"motion");normal=id(program,"layer");maskdata=id(program,"character");
  ui(id(program,"art"),0);ui(id(program,"stencil"),1);
  var files=new[]{"whale","locks","poses"};
  for(int i=0;i<3;i++)
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(files[i]))
   using(var b=new Bitmap(stream))Texture(i,b);
  var active=Proc<One>("ActiveTexture");active(0x84C1);
  using(var bits=new Bitmap(1254,1254))using(var g=Graphics.FromImage(bits)){
   g.Clear(Color.Black);g.SmoothingMode=SmoothingMode.AntiAlias;
   void Path(Color color,params int[] pair){
    using(var brush=new SolidBrush(color)){
     var points=new Point[pair.Length/2];
     for(int n=0;n<points.Length;n++)points[n]=new Point(pair[n*2],pair[n*2+1]);
     g.FillPolygon(brush,points);
    }
   }
   // UV islands: the crown, sides of the face and the two curls in front of her shoulders.
   Path(Color.Red,0,0,1200,0,1200,565,1019,574,962,571,900,539,896,579,885,619,859,649,823,674,800,702,786,728,794,749,817,756,854,761,880,777,889,802,875,785,853,782,874,805,871,831,855,850,838,855,850,842,852,820,840,805,814,797,788,783,764,765,750,742,748,715,763,688,794,657,777,654,743,663,699,676,642,685,602,688,543,684,499,677,452,666,427,653,407,655,413,677,441,707,449,728,444,750,434,762,432,738,421,719,401,706,425,741,432,768,418,796,376,826,363,850,370,869,391,867,373,881,348,878,327,858,324,834,312,854,309,831,321,809,356,788,384,763,387,744,343,741,316,721,302,697,295,661,299,622,301,597,282,569,257,580,99,614,0,625);
   // Dress and feet. Their anchors overlap under the lace hem.
   Path(Color.Lime,548,697,649,697,657,701,688,701,711,687,730,687,745,716,743,743,794,790,794,815,826,845,828,889,850,899,842,914,858,930,855,947,839,959,874,983,887,1015,911,1033,887,1087,844,1111,784,1144,712,1156,620,1169,539,1163,477,1158,435,1149,367,1125,326,1102,292,1051,321,1026,324,992,377,950,358,940,359,921,371,910,367,894,389,889,388,855,424,815,417,779,466,742,471,723,476,698,491,687,520,694,546,700);
   Path(Color.Blue,464,1141,554,1147,585,1162,583,1254,446,1254);
   Path(Color.Blue,612,1152,721,1141,729,1254,599,1254);
   // Eyelid mattes follow the original lashes, leaving the fine edges of the bangs outside.
   var lid=Color.Magenta;
   Path(lid,388,548,404,543,402,535,395,519,408,524,414,522,420,511,426,504,426,489,440,492,456,489,458,477,470,489,487,489,509,495,523,504,540,513,551,533,562,541,558,552,547,561,547,588,531,601,458,607,433,604,413,580,400,555);
   Path(lid,643,531,653,518,659,505,685,486,707,482,729,481,741,472,744,483,762,486,775,480,775,494,786,506,803,507,798,523,811,534,798,542,789,564,778,584,753,598,665,592,654,576,638,548);
   Path(lid,563,607,653,599,652,637,567,640);
   g.Flush();Texture(3,bits);
  }
  active(0x84C0);glEnable(0x0BE2);glBlendFunc(1,0x303);
  plane=glGenLists(1);glNewList(plane,0x1300);
  const int ngrid=58;
  for(int y=0;y<ngrid;y++){
   glBegin(5);
   for(int x=0;x<=ngrid;x++){
    glVertex3d(x/(double)ngrid,y/(double)ngrid,0);
    glVertex3d(x/(double)ngrid,(y+1)/(double)ngrid,0);
   }
   glEnd();
  }
  glEndList();
 }
 protected static void Set(int field,double a,double b,double c,double d)=>four(field,(float)a,(float)b,(float)c,(float)d);
 protected static void Move(double t,double windy,double typing,double tickle){Set(params4,t,windy,typing,tickle);}
 protected static void Expression(double sleep,double smile,double alert,double eat){Set(maskdata,sleep,smile,alert,eat);}
 protected static void Layer(int type,int tex,double u,double v,double width,double height,double x,double y,double w,double h,double opacity=1,double side=0){
  if(opacity<.003)return;
#if POSE_TEST
  if(type==3)PoseTest.Track((int)side,opacity);
#endif
  glBindTexture(T2D,tx[tex]);
  Mat(type);
  Set(from,u,v,width,height);Set(to,x,y,w,h);
  Set(normal,tex==0?1254:tex==1?1536:1448,tex==0?1254:tex==1?1024:1086,opacity,side);
  glCallList(plane);
 }
}
public enum BodyPose { Idle=0, Fists=1, Rice=2, Laptop=3, Book=4 }
public class Pet:GL{
 BodyPose body;
 double Strength(BodyPose pose){
  switch(pose){
   case BodyPose.Rice:return Eat;
   case BodyPose.Fists:return Max(Wave,Pat+Done);
   case BodyPose.Book:return ReadBook;
   case BodyPose.Laptop:return Type+Writing;
   default:return 0;
  }
 }
 public void SelectBody(BodyPose target,bool taskActive=false){
  // Each atlas cell already contains both hands, the entire dress and its prop.
  // Animate the rig continuously but commit a single full pose, never a crossfade.
  if(target==body)return;
  // A task's prop is authoritative even while the new pose's motion ramps up.
  if(taskActive&&(target==BodyPose.Laptop||target==BodyPose.Book)){body=target;return;}
  if(target==BodyPose.Idle){
   if(Strength(body)<.26)body=BodyPose.Idle;
  }else if(Strength(target)>=.36){
   body=target;
  }else if(Strength(body)<.02){
   body=BodyPose.Idle;
  }
 }
 public DuoFrame Reply;
 public double SocialStep,Turn,LookX,LookY,Roll;
 public double Think,ReadBook,Type,Done,Pat,Poke,Wave,Drag,Nap,Eat,Concern,Spin,Jump,Bop,Writing;
 double hairPos,hairSpeed,tailPos,tailSpeed,prev;
 static double S(double x)=>Min(1,Max(0,x));
 static double Smooth(double x){x=S(x);return x*x*(3-2*x);}
 static void Spring(ref double angle,ref double rate,double target,double dt,double k,double damp){
  int n=1+(int)(dt/.015);dt/=n;
  for(int j=0;j<n;j++){rate+=((target-angle)*k-rate*damp)*dt;angle+=rate*dt;}
 }
 static void Root(double x,double y,double z=0){glPushMatrix();glTranslated(x,y,z);}
 static void Pop()=>glPopMatrix();
 static void X(double a)=>glRotated(a,1,0,0);
 static void Y(double a)=>glRotated(a,0,1,0);
 static void Z(double a)=>glRotated(a,0,0,1);
 public void Draw(double t){
  double dt=Max(0,Min(.12,t-prev));prev=t;
  double play=S(Pat+Poke+Done+Wave),busy=S(ReadBook+Type+Writing),type=S(Type+Writing);
  double breath=Sin(t*2.29),bounce=Sin(t*8.7),sway=Sin(1.56*t);
  // A short glance can lift the head, but typing, reading and task timing never stop.
  double focus=1-Reply.Weight;
  double pitch=Reply.Nod*7.7+Nap*9+focus*busy*(6.6+Sin(t*5.2))+Pat*(4+1.4*bounce)+Eat*(3+2*Sin(t*6.3))-LookY*6;
  double angle=Reply.Lean+focus*(Think*(-9+1.45*sway)+Concern*7)+Pat*5.1*Sin(5.4*t)+Poke*5.8+Wave*6.3+Nap*10+Roll*.57+1.53*sway;
  double turn=LookX*10+focus*Think*6+3.25*Sin(t*1.42)+Turn*.34;
  Spring(ref hairPos,ref hairSpeed,angle+Roll*.28+3.1*Sin(t*2.08),dt,55,9);
  Spring(ref tailPos,ref tailSpeed,5*Sin(t*2.9)+16*Sin(8.55*t)*play+Turn*.48+Roll*.69,dt,106,10);
  double blink=0;
  foreach(double mark in new[]{2.7,6.6,6.96,10.82})blink=Max(blink,Smooth(1-Abs(t%12.7-mark)/.145));
  double glad=S(Pat+Done+.22*Poke),eat=S(Eat*Smooth((.48+Sin(t*5))*1.66));
  double close=S(glad+Nap+blink+eat+Reply.Beam);
  double mouth=S(.94*Pat+.79*Poke+.48*Drag+Done+.52*Wave+.38*Concern+.36*Think+.24*Nap+Writing*(.6+.3*bounce));
  double happy=S(glad+Wave+Poke+eat+Reply.Beam+Reply.Wink+.6*Reply.Balloon);
  mouth=S(mouth*focus+Reply.Talk+.34*Reply.Beam+.16*Reply.Wink);
  Face(close,happy,mouth,S(glad+Drag+Eat+.44*Poke+Reply.Blush),
       LookX-focus*Think*.64+.116*Sin(t*1.6),LookY+focus*(Think*.54-busy*.83),
       S(Poke+Wave+Reply.Wink),Concern*focus);
  Expression(Nap,play,Concern*focus,Eat);
  Move(t,hairPos,type,S(Bop+Poke+Done+Pat+Drag));
  double lift=7*breath+Jump*187-10*Pat+13*Poke*bounce-12*Nap+3*type*Sin(t*10);
  double spin=Sin(Spin*PI/360);
  Root(0,0);glScaled(5.3/1540,-5.3/1540,5.3/1540);glTranslated(-621,-715,0);
  Root(608+SocialStep,645-lift);Z(Spin+Roll*.3+1.13*Sin(t*1.71)+1.5*Poke*bounce);Y(5.7*LookX*(1-.72*Reply.Weight)+Turn*.23+spin*21);
  glScaled(1-.16*Abs(spin),1-.16*Abs(spin),1);glTranslated(-608,-645,0);
  // Back hair lags behind the head with an independent damped rotation.
  Root(607,404,-152);Y(turn*.88);Z(hairPos*.51);X(pitch*.53);
  Layer(1,1,0,0,984,1024,-501,-256,1005,936);Pop();
  Root(781,1081,-35);Z(tailPos-4);Y(-6+12*Sin(t*2.66));X(6*Sin(t*2.61));
  Layer(2,1,980,242,556,662,-72,-405,509,471);Pop();
  foreach(int i in new[]{-1,1}){
   Root(i<0?523:665,1144,4);
   Z(i*(3.5*Sin(2.5*t)+13*Done+16*Drag+8*Poke));
   X(i*8*Sin(3.015*t)+13*Nap+(i>0?28*Wave:0)+i*Max(0,Jump)*39+i*Drag*25*Sin(9*t)+i*Done*20);
   Layer(4,0,i<0?440:590,1130,147,124,i<0?-83:-75,-14,147,124);Pop();
  }
  Layer(5,0,0,0,1,1,570,633,74,94);
  Root(607,1086,23);Z(-.66*sway-1.6*Drag);
  glScaled(1,1+.017*breath+.019*Done-.012*Nap,1);glTranslated(-607,-1086,0);
  if(body==BodyPose.Idle){
   Layer(3,0,285,657,645,517,285,657,645,517);
  }else{
   bool right=body==BodyPose.Rice||body==BodyPose.Book;
   bool lower=body==BodyPose.Laptop||body==BodyPose.Book;
   Layer(3,2,right?733:37,lower?540:0,674,512,269,669,674,507,1,(int)body);
  }
  Pop();
  Root(606,518+22*Reply.Nod+8*Pat+10*Nap-4*breath,152);Z(angle);Y(turn);X(-pitch);
  glTranslated(-606,-518,-121);
  Layer(0,0,40,0,1124,909,40,0,1124,909);Pop();
  Pop();Pop();
 }
}