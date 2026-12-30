using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using static System.Math;
class PoseTest {
 static int draws,framePose,total,broken,wrong,scene;
 static bool opaque;
 static string label;
 public static void Track(int pose,double alpha){
  ++draws;framePose=pose;opaque&=alpha==1;
 }
 static void Frame(Stage s,double t){
  draws=0;framePose=-1;opaque=true;
  s.Render(t);
  if(draws!=1||!opaque)broken++;
  total++;
 }
 static void Require(bool valid,string message){
  if(!valid){if(wrong<6)Console.WriteLine("FAIL "+label+" "+message);++wrong;}
 }
 static void Scenario(int fps,string next){
  label=next+" "+fps;
  using(var s=new Stage()){
   s.Resize(284);s.React("eat",0,3.25);
   for(int j=0;j<fps*4;j++){
    double t=(double)j/fps;
    if(j==fps){
     if(next=="read"||next=="work")s.SetState(next,1,0,t);
     else if(next!="expire"&&next!="spam")s.React(next,t,next=="eat"?3.25:1.6);
    }
    if(next=="spam"&&j>=fps&&j%Max(1,fps/10)==0)s.React("eat",t,3.25);
    if(next=="work"&&j==fps*2)s.React("pat",t,1.2);
    Frame(s,t);
    if(t>.6&&t<1)Require(framePose==2,"missing cake at "+t);
    if((next=="eat"||next=="spam")&&t>=1&&t<3.87)Require(framePose==2,"lost cake at "+t);
    if(t>1.37&&t<2.26){
     if(next=="pat")Require(framePose==1,"hands");
     if(next=="work")Require(framePose==3,"work");
     if(next=="read")Require(framePose==4,"read");
     if(next=="poke"||next=="spin")Require(framePose==0,"idle");
    }
    if(t>3.7&&next=="expire")Require(framePose==0,"natural end");
   }
   scene++;
  }
 }
 static void Sheet(string path){
  using(var sheet=new Bitmap(5*214,3*147))using(var g=Graphics.FromImage(sheet)){
   g.Clear(Color.FromArgb(237,241,251));
   int row=0;
   foreach(string next in new[]{"eat","poke","pat"}){
    using(var s=new Stage()){
     s.Resize(465);s.React("eat",0,3.25);
     int n=0;
     for(int j=0;j<=67;j++){
      double t=j*.02;
      if(j==50)s.React(next,t,next=="eat"?3.25:1.7);
      Frame(s,t);
      if(j==49||j==52||j==53||j==55||j==66){
       using(var b=s.View())g.DrawImage(b,new Rectangle(n++*214,row*147,212,145),new Rectangle(122,208,212,145),GraphicsUnit.Pixel);
      }
     }
    }
    row++;
   }
   sheet.Save(path,ImageFormat.Png);
  }
 }
 [STAThread] static int Main(string[] args){
  GL.Init();try{
   if(args.Length>0)Sheet(args[0]);
   foreach(int hz in new[]{15,30,50})
    foreach(string action in new[]{"expire","pat","poke","locks","spin","eat","spam","work","read"})Scenario(hz,action);
   Console.WriteLine("Cases={0} Frames={1} LayersInvalid={2} PoseErrors={3}",scene,total,broken,wrong);
   return broken+wrong==0?0:1;
  }finally{GL.Release();}
 }
}