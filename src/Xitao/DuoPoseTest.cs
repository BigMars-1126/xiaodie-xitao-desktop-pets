// Compile using /define:POSE_TEST in place of PoseTest.cs.
using System;
class PoseTest {
 static int pose,draws,frames;
 static bool solid;
 public static void Track(int code,double alpha){
  pose=code;draws++;solid&=alpha==1;
 }
 static void Check(bool ok,string detail){if(!ok)throw new Exception(detail);}
 static void Frame(Stage s,double t){
  pose=-1;draws=0;solid=true;
  s.Render(t);frames++;
  Check(draws==1&&solid,"duplicate or translucent body");
 }
 [STAThread] static void Main(){
  GL.Init();
  try{
   bool butterfly=(int)BodyPose.Idle==0 && Enum.GetName(typeof(BodyPose),2)=="Cake";
   foreach(int fps in new[]{15,40}){
    for(int scene=1;scene<=15;scene++)foreach(int d in new[]{1,-1})
     using(var s=new Stage()){
      s.Resize(260);s.hover=d==1;
      for(int n=0;n<6*fps;n++){
       double t=n/(double)fps;
       s.duo=DuoFrame.Sample(butterfly,scene,t,.56*d,butterfly?.09:-.09);
       Frame(s,t+26);
       if(scene<=4&&t>.70&&t<.92)Check(Math.Sign(s.pet.LookX)==d,"looking away");
       if(scene<=4&&t>3.9&&t<4.3)Check(pose==(scene==2||scene==4?2:1),"wrong pair pose");
       if(t>2.1&&t<2.4){
        if(scene==5||scene==12)Check(pose==4,"book not selected");
        if(scene==8)Check(Math.Abs(s.pet.Spin)>10,"missing twirl");
        if(scene==9)Check(s.pet.Nap>.80,"not asleep");
        if(scene==11)Check(s.duo.Die>=1&&s.duo.Die<=6,"invalid die face");
        if(scene>=13)Check(pose==0&&s.duo.Active,"wrong gift base");
       }
       if(t>5.65)Check(pose==0&&!s.duo.Active,"pose did not reset");
      }
     }
    // A reply changes only the face and gaze. Watch both prop types and both sides.
    foreach(int scene in new[]{4,12,13,14,15})foreach(string mode in new[]{"work","read"})
     using(var s=new Stage()){
      int d=(mode=="work"?1:-1)*(fps==15?1:-1);
      s.Resize(fps==15?176:260);
      s.SetState(mode,2,75,0);
      bool seen=false;
      for(int n=0;n<6*fps;n+=2){
       double t=n/(double)fps;
       s.duo=DuoFrame.SampleReply(butterfly,scene,t,d*.64,d*.11);
       Frame(s,t);
       Check(s.state==mode&&s.started==-75&&s.count==2,"timer or task changed");
       Check(s.pet.Eat==0&&s.pet.Pat==0&&s.pet.Spin==0&&s.pet.Jump==0&&s.pet.Wave==0,"full body gesture");
       if(t>.5)Check(pose==(mode=="work"?3:4),"lost prop on reply");
       if(t>1.85&&t<2.45)Check(d*s.pet.LookX>.45,"wrong reply gaze");
       if(s.pet.Reply.Line!=null&&s.pet.Reply.Balloon>.9)seen=true;
       if(t>5.65)Check(!s.pet.Reply.Active&&Math.Abs(s.pet.LookX)<.1,"did not refocus");
      }
      Check(seen,"reply not visible");
     }
    foreach(string mode in Stage.labels.Keys){
     using(var s=new Stage()){
      s.Resize(192);
      bool job=mode=="think"||mode=="work"||mode=="paint"||mode=="read"||mode=="write"||
               mode=="processing"||mode=="retry"||mode=="waiting";
      s.SetState(mode,job||mode=="ask"?1:0,0,0);
      s.duo=DuoFrame.SampleReply(butterfly,14,2.8,.64,.09);
      Frame(s,1);
      if(job)Check(pose==(mode=="read"?4:3),"missing prop on "+mode);
      Check(s.pet.Reply.Active==job,"unexpected reply on "+mode);
      s.React("pat",1.1,1.5);Frame(s,1.14);
      Check(!s.duo.Active&&!s.pet.Reply.Active,"manual action did not cancel reply");
     }
    }
    // Feed a stale support frame into a newly busy pet. It must always be ignored.
    foreach(string mode in new[]{"think","work","read","write","ask","error","waiting","done","retry"}){
     using(var s=new Stage()){
      s.Resize(260);
      s.SetState(mode,mode=="done"||mode=="error"?0:1,0,0);
      for(int n=0;n<fps;n++){
       double t=n/(double)fps;
       s.duo=DuoFrame.Sample(butterfly,n%15+1,t+3.1,.6,.1);
       Frame(s,t);
       Check(!s.duo.Active&&s.pet.Eat==0,"working pet accepted support pose: "+mode);
       Check(s.state==mode&&s.started==0,"work status or timer changed");
       if(mode=="ask"||mode=="error"||mode=="done")Check(!s.CanReceiveSupport,"alert");
       else Check(s.CanReceiveSupport,"working flag: "+mode);
       if(mode=="read"||mode=="work"||mode=="write"||mode=="think"||mode=="waiting"||mode=="retry")
        Check(pose==(mode=="read"?4:3),"wrong work prop");
      }
     }
    }
    foreach(string key in new[]{"eat","pat","spin","drag","work","read","write","ask","error","done","think"})
     using(var s=new Stage()){
      s.Resize(220);
      for(int n=0;n<2*fps;n++){
       double t=n/(double)fps;
       s.duo=DuoFrame.Sample(butterfly,4,3.1+t,.6,0);
       if(n==fps){
        if(key=="drag")s.drag=true;
        else if(key=="pat"||key=="spin"||key=="eat")s.React(key,t,1.8);
        else s.SetState(key,key=="done"||key=="error"?0:1,0,t);
       }
       if(key=="eat"&&n>fps&&n%3==0)s.React(key,t,1.8);
       Frame(s,t);
       if(t>.6&&t<1)Check(pose==2,"no prop before interrupt");
       if(t>=1)Check(!s.duo.Active,"pair must yield to "+key);
       if(t>1.45){
        int want=key=="eat"?2:key=="pat"||key=="done"?1:key=="work"||key=="write"||key=="think"?3:key=="read"?4:0;
        Check(pose==want,"wrong pose on "+key);
       }
      }
     }
   }
   Console.WriteLine("PASS choreography, interruptions, rapid clicks, single body. Frames="+frames);
  }finally{GL.Release();}
 }
}
