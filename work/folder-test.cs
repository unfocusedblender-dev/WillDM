using System;
using System.IO;
class FolderTest{
 static void Assert(bool condition,string message){if(!condition)throw new Exception(message);}
 static void Main(){
  var root=Path.Combine(Path.GetTempPath(),"WillDM");
  Assert(DownloadFolders.Category("package.ZIP")=="Archives","Archive");
  Assert(DownloadFolders.Category("installer.exe")=="Programs","Program");
  Assert(DownloadFolders.Category("report.pdf")=="Documents","Document");
  Assert(DownloadFolders.Category("movie.mp4")=="Video","Video");
  Assert(DownloadFolders.Category("track.flac")=="Music","Music");
  Assert(DownloadFolders.Category("photo.JPG")=="Images","Image");
  Assert(DownloadFolders.Category("file.torrent")=="Torrents","Torrent");
  Assert(DownloadFolders.Category("download")=="Other","Unknown");
  Assert(DownloadFolders.Destination(root,"a.zip",true)==Path.Combine(root,"Archives"),"Organized");
  Assert(DownloadFolders.Destination(root,"a.zip",false)==root,"Custom folder");
  Assert(DownloadFolders.Enabled(new[]{"folder","2","0","True"}),"Older preferences default to organize");
  Assert(!DownloadFolders.Enabled(new[]{"folder","2","0","True","False"}),"Opt out");
  Console.WriteLine("Download organization checks passed.");
 }
}
