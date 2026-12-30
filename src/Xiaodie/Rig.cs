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
 static uint[] tx=new uint[5];
 static uint plane;
 static One selectUnit;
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
  var files=new[]{"girl","locks","poses"};
  for(int i=0;i<3;i++)
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(files[i]))
   using(var b=new Bitmap(stream))Texture(i,b);
  var active=selectUnit=Proc<One>("ActiveTexture");active(0x84C1);
  using(var bits=new Bitmap(1254,1254))using(var g=Graphics.FromImage(bits)){
   g.Clear(Color.Black);g.SmoothingMode=SmoothingMode.AntiAlias;
   void Path(Color color,params int[] pair){
    using(var brush=new SolidBrush(color)){
     var points=new Point[pair.Length/2];
     for(int n=0;n<points.Length;n++)points[n]=new Point(pair[n*2],pair[n*2+1]);
     g.FillPolygon(brush,points);
    }
   }
   // Stencil in original drawing coordinates. The long front curls travel with the head.
   void Head(Color maskColor)=>Path(maskColor,0,0,1254,0,1254,580,862,580,829,536,810,540,774,537,750,543,735,565,739,598,752,630,762,651,763,686,780,723,782,754,772,774,746,789,728,810,722,842,736,863,754,868,769,848,763,875,743,883,719,879,695,867,688,853,687,819,679,805,688,785,727,754,738,727,737,703,729,719,717,725,708,706,718,715,713,688,717,657,701,636,696,611,698,584,706,560,717,539,684,537,659,530,610,521,583,538,552,540,540,534,551,550,560,578,559,604,547,639,537,669,541,694,526,715,543,709,532,726,517,720,513,699,511,732,525,750,558,773,573,802,568,826,565,845,552,866,524,884,493,889,473,882,464,866,478,874,503,874,521,855,504,862,485,853,480,839,493,852,512,851,525,843,532,818,518,798,504,785,476,766,466,740,470,708,478,690,480,661,501,617,515,588,512,553,500,538,479,535,447,539,415,547,401,580,0,580);
   Head(Color.Red);
   Path(Color.Lime,509,565,533,546,566,538,597,533,605,501,656,501,660,533,700,541,730,545,752,568,770,574,788,583,801,594,794,614,813,633,805,647,802,661,782,670,800,704,841,792,875,824,877,839,871,855,857,862,900,884,906,904,900,917,958,942,967,980,938,1003,882,1042,821,1062,754,1088,699,1067,677,1059,673,1029,649,1033,646,1051,621,1062,581,1076,543,1068,523,1063,498,1080,446,1080,433,1056,400,1064,316,1031,285,988,287,938,334,916,329,881,379,858,364,848,362,829,370,818,389,799,381,781,386,757,412,756,459,666,443,668,436,654,431,636,451,620,441,603,455,589,476,580);
   Path(Color.Blue,523,1032,614,1032,618,1180,622,1195,622,1254,501,1254);
   Path(Color.Blue,624,1011,715,1011,720,1254,622,1254,622,1191,628,1153);
   var lid=Color.Magenta;
   Path(lid,446,385,462,383,481,358,474,351,496,354,504,345,501,336,515,341,549,334,573,342,592,370,582,379,584,416,574,427,521,433,494,424,474,407,466,393);
   Path(lid,666,365,677,347,689,340,698,339,697,331,710,337,727,336,735,333,746,338,755,332,751,342,775,354,769,363,785,376,801,382,786,391,776,410,754,429,701,429,681,424,670,406);
   Path(lid,606,448,651,448,652,466,605,467);
   g.Flush();Texture(3,bits);
   // A second mask exposes the full front locks when her arms are raised.
   g.SetClip(new Rectangle(0,518,1254,430)); Head(Color.Red);g.ResetClip();g.Flush();Texture(4,bits);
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
  if(tex==0){selectUnit(0x84C1);glBindTexture(T2D,tx[type==0&&side>0?4:3]);selectUnit(0x84C0);}
  Mat(type);
  Set(from,u,v,width,height);Set(to,x,y,w,h);
  Set(normal,tex==0?1254:tex==1?1254:1448,tex==2?1086:1254,opacity,side);
  glCallList(plane);
 }
}
public enum BodyPose { Idle=0, Fists=1, Cake=2, Laptop=3, Book=4 }
public class Pet:GL{
 BodyPose body;
 double Strength(BodyPose pose){
  switch(pose){
   case BodyPose.Cake:return Eat;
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
 double hairPos,hairSpeed,prev;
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
  Root(0,0);glScaled(5.3/1550,-5.3/1550,5.3/1550);glTranslated(-626,-700,0);
  Root(626+SocialStep,634-lift);Z(Spin+Roll*.3+1.13*Sin(t*1.71)+1.5*Poke*bounce);Y(4.3*LookX*(1-.72*Reply.Weight)+Turn*.23+spin*21);
  glScaled(1-.16*Abs(spin),1-.16*Abs(spin),1);glTranslated(-626,-634,0);
  Root(626,379,-125);Y(turn*.52);Z(hairPos*.55);X(pitch*.53);
  Layer(1,1,0,0,1254,1254,-435,-329,870,854);Pop();
  foreach(int i in new[]{-1,1}){
   Root(i<0?577:666,1041,4);
   Z(i*(2.4+2.4*Sin(2.5*t)+11*Done+16*Drag+8*Poke));
   X(i*8*Sin(3.015*t)+13*Nap+(i>0?28*Wave:0)+i*Max(0,Jump)*39+i*Drag*25*Sin(9*t)+i*Done*20);
   Layer(4,0,i<0?514:622,1010,i<0?108:106,244,i<0?-63:-44,-31,i<0?108:106,244);Pop();
  }
  Layer(5,0,0,0,1,1,594,444,67,134);
  Root(626,1062,23);Z(-.55*sway-1.5*Drag);
  glScaled(1,1+.012*breath+.016*Done-.009*Nap,1);glTranslated(-626,-1062,0);
  if(body==BodyPose.Idle){
   Layer(3,0,276,493,700,598,276,493,700,598);
  }else{
   bool right=body==BodyPose.Cake||body==BodyPose.Book;
   bool lower=body==BodyPose.Laptop||body==BodyPose.Book;
   Layer(3,2,right?761:63,lower?545:2,623,510,281,524,690,565,1,(int)body);
  }
  Pop();
  Root(625,432+21*Reply.Nod+6*Pat+8*Nap-4*breath,143);Z(angle);Y(turn);X(-pitch);
  glTranslated(-625,-432,-119);
  Layer(0,0,246,0,760,905,246,0,760,905,1,(int)body);Pop();
  Pop();Pop();
 }
}