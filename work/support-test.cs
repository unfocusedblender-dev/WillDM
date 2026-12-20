using System;
using System.IO;
class SupportTest {
 static void Assert(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Main(){
  var folder=Path.Combine(Path.GetTempPath(),"WillDM-support-test-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(folder);
  var path=Path.Combine(folder,"support-reminder.txt");
  var now=new DateTimeOffset(2026,1,31,12,0,0,TimeSpan.Zero);
  try{
   Assert(SupportReminder.TryClaim(path,now),"First monthly reminder");
   Assert(!SupportReminder.TryClaim(path,now.AddSeconds(15)),"No repeat at startup");
   Assert(!SupportReminder.TryClaim(path,now.AddMonths(1).AddSeconds(-1)),"No repeat before one month");
   Assert(SupportReminder.TryClaim(path,now.AddMonths(1)),"Show after one calendar month");
   SupportReminder.Remember(path,now.AddMonths(1).AddDays(5));
   Assert(!SupportReminder.TryClaim(path,now.AddMonths(2)),"Manual support defers next reminder");
   File.WriteAllText(path,"invalid");
   Assert(!SupportReminder.TryClaim(path,now),"Unreadable timestamp does not repeat prompt");
  }finally{Directory.Delete(folder,true);}
  Console.WriteLine("Monthly support reminder checks passed.");
 }
}
