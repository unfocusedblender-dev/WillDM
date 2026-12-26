using System;
using System.IO;using System.Linq;
using System.Threading;
class Test {
 [STAThread] static void Main(){
 var q=new[]{new Transfer{Priority=0},new Transfer{Priority=1},new Transfer{Priority=2},new Transfer{Priority=2,Due=DateTime.Now.AddDays(1)}};
 if(!WillDM.Ready(q).SequenceEqual(new[]{q[2],q[1],q[0]}))throw new Exception("priority");Console.WriteLine("Priority and schedule passed"); 
 foreach(var mode in new[]{"range","untagged","plain"}){
  var partial=new Transfer{Url="http://127.0.0.1:18974/"+mode,PathName=Path.GetFullPath("work/"+Guid.NewGuid()),Size=4194304,Parts=1,State="Downloading"};
  var prefix=Enumerable.Range(0,200000).Select(i=>(byte)(i%251)).ToArray();
  File.WriteAllBytes(partial.Part(0),prefix);
  partial.Run();
  if(mode=="plain"){
   if(partial.State!="Failed"||partial.Done!=prefix.Length||!File.ReadAllBytes(partial.Part(0)).SequenceEqual(prefix))throw new Exception("Lost partial");
   partial.Clear();
  }else{
   if(partial.State!="Finished"||File.ReadAllBytes(partial.PathName).Where((v,i)=>v!=i%251).Any())throw new Exception("Resume corrupted");
   File.Delete(partial.PathName);
  }
 }
 Console.WriteLine("Partial preservation and untagged resume passed");
 foreach(string type in new[]{"range","plain"}){
 var j=new Transfer{Url="http://127.0.0.1:18974/"+type,PathName=Path.GetFullPath("work/"+Guid.NewGuid()),Limit=512};
 if(type=="range"){var t=new Thread(j.Run);t.Start();Thread.Sleep(550);j.Stop=true;t.Join();Console.WriteLine(j.State+" "+j.Done);j.Stop=false;}
 j.Limit=0;j.Run();Console.WriteLine(j.State+" "+j.Parts+" "+j.Error);
 var b=File.ReadAllBytes(j.PathName);if(b.Length!=4194304)throw new Exception();for(int i=0;i<b.Length;i++)if(b[i]!=i%251)throw new Exception();File.Delete(j.PathName);}
 }}



