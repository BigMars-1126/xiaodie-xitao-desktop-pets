using System;
using System.Threading;
using System.IO;
class LinkTest{
 static int Main(string[] args){
  if(args.Length==5){
   var result=ChatStatus.Read(args[0],long.Parse(args[1]),long.Parse(args[2]));
   Console.WriteLine(result.Key+" "+result.Active);
   return result.Key==args[3]&&result.Active==int.Parse(args[4])?0:2;
  }
  using(var b=new Bridge())using(var stage=new Stage()){
   double t=0;
   while(t<4){
    b.Tick(t,stage);
    if(stage.state!="link")break;
    Thread.Sleep(80);t+=.08;
   }
   Console.WriteLine(stage.state+" "+stage.count+" "+b.info);
   return stage.state=="fault"||stage.state=="link"||!stage.gptStatus?1:0;
  }
 }
}