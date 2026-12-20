using System;
using System.IO;using System.Linq;
using System.Threading;
class Test {
 [STAThread] static void Main(){
 var q=new[]{new Transfer{Priority=0},new Transfer{Priority=1},new Transfer{Priority=2},new Transfer{Priority=2,Due=DateTime.Now.AddDays(1)}};
 if(!WillDM.Ready(q).SequenceEqual(new[]{q[2],q[1],q[0]}))throw new Exception("priority");Console.WriteLine("Priority and schedule passed"); 
 foreach(string type in new[]{"range","plain"}){
 var j=new Transfer{Url="http://127.0.0.1:18974/"+type,PathName=Path.GetFullPath("work/"+Guid.NewGuid()),Limit=512};
 if(type=="range"){var t=new Thread(j.Run);t.Start();Thread.Sleep(550);j.Stop=true;t.Join();Console.WriteLine(j.State+" "+j.Done);j.Stop=false;}
 j.Limit=0;j.Run();Console.WriteLine(j.State+" "+j.Parts+" "+j.Error);
 var b=File.ReadAllBytes(j.PathName);if(b.Length!=4194304)throw new Exception();for(int i=0;i<b.Length;i++)if(b[i]!=i%251)throw new Exception();File.Delete(j.PathName);}
 }}


