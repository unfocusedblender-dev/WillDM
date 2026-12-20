using System;
using System.IO;
class CheckGuard {
 static void Main(){
 foreach(var test in new[]{"html","fake","shortcut","wrongsize","redirect","filename"}){
  var j=new Transfer{Url="http://127.0.0.1:18987/"+test,PathName=Path.GetFullPath("work/"+Guid.NewGuid()),Expected=test=="wrongsize"?900:-1};
  j.Run();Console.WriteLine(test+" "+j.State+" "+Path.GetFileName(j.PathName));
  if(test=="redirect"||test=="filename"){
   if(!j.PathName.EndsWith(test=="redirect"?"final.zip":"real file.zip")||File.ReadAllText(j.PathName)!="PK-sample")throw new Exception(test);
   File.Delete(j.PathName);
  }else if(j.State!="Failed"||File.Exists(j.PathName))throw new Exception(test);
 }
 }
}
