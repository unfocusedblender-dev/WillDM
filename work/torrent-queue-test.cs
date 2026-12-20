using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;
class TorrentQueueTest {
 static void Main(string[] args) {
  string tool=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WillDM","tools","aria2c.exe");
  string source=Path.GetFullPath("work/multi-fixture.torrent");
  var probe=Process.Start(new ProcessStartInfo(tool,"--no-conf=true --show-files=true \""+source+"\""){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true});
  var info=TorrentInfo.Parse(probe.StandardOutput.ReadToEnd());probe.WaitForExit();
  if(info.Files.Count!=2||info.Files[0].Size!=1048576)throw new Exception("Metadata file list incorrect");
  var job=new Transfer{TorrentFile=source,TorrentFolder=Path.GetFullPath(args[0]),TorrentSelection="1",TorrentName=info.Name,TorrentHash=info.Hash,Size=info.Files[0].Size,State="Downloading",Busy=true};
  var run=Task.Run(()=>job.RunTorrent(tool));Thread.Sleep(500);
  job.State="Pausing";job.Stop=true;var start=Stopwatch.StartNew();
  if(!run.Wait(3000)||job.State!="Paused")throw new Exception("Pause failed");
  Console.WriteLine("Paused after "+start.ElapsedMilliseconds+" ms");
  var xml=new XmlSerializer(typeof(Transfer));
  using(var stream=new MemoryStream()){xml.Serialize(stream,job);stream.Position=0;job=(Transfer)xml.Deserialize(stream);}
  if(!job.IsTorrent||job.TorrentSelection!="1"||job.State!="Paused")throw new Exception("Queue persistence failed");
  job.Stop=false;job.State="Downloading";job.Busy=true;
  run=Task.Run(()=>job.RunTorrent(tool));
  if(!run.Wait(15000)||job.State!="Finished")throw new Exception("Resume failed: "+job.Error);
  Console.WriteLine("Resumed and completed selected file");
 }
}
