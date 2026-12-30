using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Text;
using System.Collections.Generic;
using static System.Math;

public partial class GL{
 const string Lib="opengl32.dll";
 [DllImport("user32")] static extern IntPtr GetDC(IntPtr hwnd);
 [DllImport("user32")] static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
 [DllImport("gdi32")] static extern int ChoosePixelFormat(IntPtr dc,byte[] pfd);
 [DllImport("gdi32")] static extern bool SetPixelFormat(IntPtr dc,int format,byte[] pfd);
 [DllImport(Lib)] static extern IntPtr wglCreateContext(IntPtr dc);
 [DllImport(Lib)] static extern bool wglMakeCurrent(IntPtr dc,IntPtr rc);
 [DllImport(Lib)] static extern bool wglDeleteContext(IntPtr rc);
 [DllImport(Lib)] static extern IntPtr wglGetProcAddress(string name);
 [DllImport(Lib)] static extern void glViewport(int x,int y,int w,int h);
 [DllImport(Lib)] static extern void glMatrixMode(uint m);
 [DllImport(Lib)] static extern void glLoadIdentity();
 [DllImport(Lib)] static extern void glOrtho(double l,double r,double b,double t,double n,double f);
 [DllImport(Lib)] static extern void glClear(uint bits);
 [DllImport(Lib)] static extern void glEnable(uint flag);
 [DllImport(Lib)] static extern void glDepthFunc(uint flag);
 [DllImport(Lib)] static extern void glClearColor(float r,float g,float b,float a);
 [DllImport(Lib)] static extern void glReadPixels(int x,int y,int w,int h,uint fmt,uint type,IntPtr ptr);
 [DllImport(Lib)] protected static extern void glPushMatrix();
 [DllImport(Lib)] protected static extern void glPopMatrix();
 [DllImport(Lib)] protected static extern void glTranslated(double x,double y,double z);
 [DllImport(Lib)] protected static extern void glRotated(double angle,double x,double y,double z);
 [DllImport(Lib)] protected static extern void glScaled(double x,double y,double z);
 [DllImport(Lib)] protected static extern void glColor3d(double r,double g,double b);
 [DllImport(Lib)] protected static extern uint glGenLists(int count);
 [DllImport(Lib)] protected static extern void glNewList(uint id,uint mode);
 [DllImport(Lib)] protected static extern void glEndList();
 [DllImport(Lib)] protected static extern void glCallList(uint id);
 [DllImport(Lib)] protected static extern void glBegin(uint mode);
 [DllImport(Lib)] protected static extern void glEnd();
 [DllImport(Lib)] protected static extern void glVertex3d(double x,double y,double z);
 [DllImport(Lib)] protected static extern void glNormal3d(double x,double y,double z);
 delegate uint CreateShader(uint type);
 delegate void ShaderSource(uint id,int n,string[] src,IntPtr len);
 delegate void One(uint id);
 delegate uint CreateProgram();
 delegate void Two(uint id,uint shader);
 delegate void Getiv(uint id,uint kind,out int value);
 delegate void Info(uint id,int max,out int len,StringBuilder buf);
 delegate int Loc(uint id,string name);
 delegate void U1(int loc,float v);
 delegate void U4(int loc,float a,float b,float c,float d);
 delegate void Gen(int n,out uint id);
 delegate void Store(uint kind,uint format,int w,int h);
 delegate void Attach(uint kind,uint attachment,uint rbkind,uint rb);
 delegate uint Check(uint kind);
 static T Proc<T>(string name) where T:class{
  var ptr=wglGetProcAddress("gl"+name);
  if(ptr==IntPtr.Zero)throw new Exception("OpenGL 缺少 "+name);
  return Marshal.GetDelegateForFunctionPointer(ptr,typeof(T)) as T;
 }
 public static string Resource(string name){
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
  using(var sr=new StreamReader(stream,Encoding.UTF8))return sr.ReadToEnd();
 }
 static void Verify(uint id,bool prog){
  string type=prog?"Program":"Shader";int ok,n;
  Proc<Getiv>("Get"+type+"iv")(id,prog?0x8B82u:0x8B81u,out ok);
  if(ok==0){var b=new StringBuilder(4096);Proc<Info>("Get"+type+"InfoLog")(id,b.Capacity,out n,b);throw new Exception(b.ToString());}
 }
 static uint Shader(uint type,string src){
  uint id=Proc<CreateShader>("CreateShader")(type);
  Proc<ShaderSource>("ShaderSource")(id,1,new[]{src},IntPtr.Zero);
  Proc<One>("CompileShader")(id);Verify(id,false);return id;
 }
 static U1 one;static U4 four;
 static int material,expression,gaze;
 protected static void Mat(int m){one(material,m);}
 protected static void Face(double open,double mood,double mouth,double blush,double x,double y,double wink,double brow){
  four(expression,(float)open,(float)mood,(float)mouth,(float)blush);
  four(gaze,(float)x,(float)y,(float)wink,(float)brow);
 }
 static Form ctx;static IntPtr dc,rc;static uint fbo,rgb,depth;
 static int size;
 const uint FB=0x8D40,RB=0x8D41;
 public static void Init(){
  ctx=new Form();ctx.ShowInTaskbar=false;
  dc=GetDC(ctx.Handle);
  byte[] pf=new byte[40];pf[0]=40;pf[2]=1;pf[4]=37;pf[9]=32;pf[16]=8;pf[23]=24;
  if(!SetPixelFormat(dc,ChoosePixelFormat(dc,pf),pf))throw new Exception("像素格式设置失败");
  rc=wglCreateContext(dc);if(!wglMakeCurrent(dc,rc))throw new Exception("无法创建 OpenGL 上下文");
  uint program=Proc<CreateProgram>("CreateProgram")();
  var attach=Proc<Two>("AttachShader");
  attach(program,Shader(0x8B31,Resource("vert")));
  attach(program,Shader(0x8B30,Resource("frag")));
  Proc<One>("LinkProgram")(program);Verify(program,true);Proc<One>("UseProgram")(program);
  one=Proc<U1>("Uniform1f");four=Proc<U4>("Uniform4f");
  var loc=Proc<Loc>("GetUniformLocation");
  material=loc(program,"mat");expression=loc(program,"expression");gaze=loc(program,"gaze");
  Proc<Gen>("GenFramebuffers")(1,out fbo);Proc<Two>("BindFramebuffer")(FB,fbo);
  var gen=Proc<Gen>("GenRenderbuffers");gen(1,out rgb);gen(1,out depth);
  glClearColor(0,0,0,0);Prepare(program);
 }
 public static void Release(){wglMakeCurrent(IntPtr.Zero,IntPtr.Zero);wglDeleteContext(rc);ReleaseDC(ctx.Handle,dc);ctx.Dispose();}
 static void Target(uint id,uint fmt,uint at){
  Proc<Two>("BindRenderbuffer")(RB,id);Proc<Store>("RenderbufferStorage")(RB,fmt,size,size);
  Proc<Attach>("FramebufferRenderbuffer")(FB,at,RB,id);
 }
 public static void Begin(int pixels){
  if(pixels!=size){
   size=pixels;
   Target(rgb,0x8058,0x8CE0);Target(depth,0x81A6,0x8D00);
   if(Proc<Check>("CheckFramebufferStatus")(FB)!=0x8CD5)throw new Exception("帧缓冲区不可用");
   glViewport(0,0,size,size);
  }
  glMatrixMode(0x1701);glLoadIdentity();glOrtho(-2.65,2.65,-2.65,2.65,-8,8);
  glMatrixMode(0x1700);glLoadIdentity();glClear(0x4100);Mat(0);
 }
 public static void Read(IntPtr data){glReadPixels(0,0,size,size,0x80E1,0x1401,data);}
}