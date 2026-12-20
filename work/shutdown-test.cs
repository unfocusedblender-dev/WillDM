using System;
using System.Linq;
class ShutdownTest {
 static void Expect(bool actual,bool expected,string name){if(actual!=expected)throw new Exception(name);}
 static void Main(){
  var a=new Transfer{State="Downloading",Busy=true};var b=new Transfer{State="Queued"};var watched=new[]{a,b};
  Expect(WillDM.ShutdownQueueReady(watched,watched,0,false),false,"active");
  a.State="Finished";a.Busy=false;
  Expect(WillDM.ShutdownQueueReady(watched,watched,0,false),false,"queued");
  b.State="Paused";Expect(WillDM.ShutdownQueueReady(watched,watched,0,false),false,"paused");
  b.State="Failed";Expect(WillDM.ShutdownQueueReady(watched,watched,0,false),false,"failed");
  b.State="Finished";Expect(WillDM.ShutdownQueueReady(watched,watched,1,false),false,"video active");
  Expect(WillDM.ShutdownQueueReady(watched,watched,0,false),true,"successful");
  var c=new Transfer{State="Queued"};
  Expect(WillDM.ShutdownQueueReady(watched,watched.Concat(new[]{c}),0,false),false,"new work");
  Expect(WillDM.ShutdownQueueReady(new Transfer[0],new Transfer[0],0,false),false,"empty");
  Expect(WillDM.ShutdownQueueReady(new Transfer[0],new Transfer[0],0,true),true,"video done");
  Console.WriteLine("Power-off eligibility checks passed.");
 }
}
