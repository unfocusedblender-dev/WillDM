using System;
using System.IO;
using System.Windows;
public partial class WillDM {
 static bool ValidTorrentSource(string source) {
  if(string.IsNullOrWhiteSpace(source)||source.Length>16000||source.IndexOfAny(new[]{'"','\r','\n','\0'})>=0)return false;
  if(source.StartsWith("magnet:?",StringComparison.OrdinalIgnoreCase))
   return System.Text.RegularExpressions.Regex.IsMatch(source,@"[?&]xt=urn:btih:([A-F0-9]{40}|[A-Z2-7]{32})(&|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
  return Path.IsPathRooted(source)&&source.EndsWith(".torrent",StringComparison.OrdinalIgnoreCase)&&File.Exists(source);
 }
 static void QueueTorrentOpen(string source) {
  if(!ValidTorrentSource(source))throw new ArgumentException("Select a valid torrent file or BitTorrent v1 magnet link.");
  Directory.CreateDirectory(root);
  var name=Path.Combine(root,Guid.NewGuid().ToString("N"));
  File.WriteAllText(name+".tmp",source);
  File.Move(name+".tmp",name+".torrent-request");
 }
 bool torrentDialogOpen;
 void ProcessTorrentRequests() {
  if(torrentDialogOpen)return;
  foreach(var request in Directory.GetFiles(root,"*.torrent-request")){
   string source;
   try{source=File.ReadAllText(request);File.Delete(request);}
   catch(IOException){continue;}
   if(!ValidTorrentSource(source))continue;
   torrentDialogOpen=true;
   try{if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;Show();Activate();Torrent(source);}
   finally{torrentDialogOpen=false;}
   break;
  }
 }
}
