using System;
class VideoProgressTest{
 static void Assert(bool condition,string message){if(!condition)throw new Exception(message);}
 static void Main(){
  var a=VideoProgress.Parse("[#588661 128KiB/254KiB(50%) CN:1 DL:30KiB ETA:4s]");
  Assert(a!=null&&a.Percent==50&&a.Downloaded=="128KiB"&&a.Total=="254KiB"&&a.Speed=="30KiB/s"&&a.Eta=="4s","aria2 progress");
  var b=VideoProgress.Parse("WILLDM_PROGRESS| 25.5%|1.0MiB|4.0MiB|2.0MiB/s|00:02");
  Assert(b!=null&&b.Percent==25.5&&b.Speed=="2.0MiB/s"&&b.Eta=="00:02","native progress");
  Assert(VideoProgress.Parse("WILLDM_PROGRESS|NA|NA|NA|NA|NA")==null,"unknown progress");
  Assert(VideoProgress.Parse("ERROR: file 100% unavailable")==null,"errors are not progress");
  Assert(VideoProgress.Parse("FILE: C:/Downloads/video.part")==null,"file path is not progress");
  Console.WriteLine("Video progress parser checks passed.");
 }
}
