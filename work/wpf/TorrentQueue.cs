using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml.Serialization;

public sealed class TorrentEntry {
 public int Index;
 public string Name;
 public long Size;
}

public sealed class TorrentInfo {
 public string Name, Hash;
 public List<TorrentEntry> Files=new List<TorrentEntry>();
 public static TorrentInfo Parse(string text) {
  var result=new TorrentInfo();
  result.Name=Regex.Match(text,@"(?m)^Name: (.+)\r?$").Groups[1].Value.Trim();
  result.Hash=Regex.Match(text,@"(?mi)^Info Hash: ([0-9a-f]{40})\s*$").Groups[1].Value;
  foreach(Match file in Regex.Matches(text,@"(?m)^\s*(\d+)\|([^\r\n]+)\r?\n\s*\|[^\r\n]*\(([\d,]+)\)")){
   long length;
   if(!long.TryParse(file.Groups[3].Value.Replace(",",""),out length))throw new IOException("Invalid torrent file size.");
   string name=file.Groups[2].Value.Trim();
   if(name.StartsWith("./"))name=name.Substring(2);
   if(Path.IsPathRooted(name)||name.Split('/','\\').Any(x=>x==".."||x==""||x.IndexOfAny(Path.GetInvalidFileNameChars())>=0))
    throw new IOException("Torrent contains an unsafe file path.");
   result.Files.Add(new TorrentEntry{Index=int.Parse(file.Groups[1].Value),Name=name,Size=length});
  }
  if(result.Files.Count==0||result.Hash=="")throw new IOException("No valid BitTorrent v1 file list was found.");
  return result;
 }
}
public partial class Transfer {
 public string TorrentFile, TorrentSelection, TorrentFolder, TorrentName, TorrentHash;
 [XmlIgnore] public bool IsTorrent {get{return !String.IsNullOrEmpty(TorrentFile);}}
 [XmlIgnore] public string TorrentStatus="";
 public void RunTorrent(string tool) {
  try{
   Directory.CreateDirectory(TorrentFolder);
   if(!File.Exists(TorrentFile)||!Regex.IsMatch(TorrentSelection??"",@"^\d+(,\d+)*$"))throw new IOException("Torrent metadata or selected files are unavailable.");
   var args=WillDM.TorrentArgs(TorrentFile,TorrentFolder)+" --select-file="+TorrentSelection+" --continue=true --auto-file-renaming=false --console-log-level=warn --max-overall-download-limit="+(Limit>0?Limit+"K":"0");
   using(var process=new Process{StartInfo=new ProcessStartInfo(tool,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=System.Text.Encoding.UTF8,StandardErrorEncoding=System.Text.Encoding.UTF8}}){
    Action<string> read=text=>{
     if(String.IsNullOrWhiteSpace(text))return;
     var match=Regex.Match(text,@"\[#\w+\s+([^/\s]+)/([^\s(]+)(?:\(([\d.]+)%\))?\s+CN:(\d+)([^\]]*)\]");
     if(match.Success){
      var bytes=ParseBytes(match.Groups[1].Value);if(bytes>=0)Interlocked.Exchange(ref Done,Math.Min(Size,bytes));
      int peers;if(int.TryParse(match.Groups[4].Value,out peers))Active=peers;
      var speed=Regex.Match(match.Groups[5].Value,@"DL:([^\s]+)");long rate=ParseBytes(speed.Groups[1].Value);if(rate>=0)Interlocked.Exchange(ref Rate,rate);
      TorrentStatus=match.Groups[5].Value.Trim();return;
     }
     if(text.IndexOf("[ERROR]",StringComparison.OrdinalIgnoreCase)>=0)Error=text.Trim();
    };
    process.OutputDataReceived+=(s,e)=>read(e.Data);process.ErrorDataReceived+=(s,e)=>read(e.Data);
    if(Stop)return;process.Start();process.BeginOutputReadLine();process.BeginErrorReadLine();
    while(!process.WaitForExit(100)){
     if(Stop){try{process.Kill();}catch(InvalidOperationException){}process.WaitForExit();break;}
    }
    process.WaitForExit();
    if(!Stop&&process.ExitCode==0){Done=Size;State="Finished";Error="";}
    else if(!Stop){State="Failed";if(String.IsNullOrEmpty(Error))Error="Torrent transfer failed (aria2 exit "+process.ExitCode+").";}
   }
  }catch(Exception ex){if(!Stop){State="Failed";Error=ex.Message;}}
  finally{if(Stop&&State!="Finished"){State="Paused";Error="";}Busy=false;Rate=0;Active=0;}
 }
 static long ParseBytes(string s) {
  var m=Regex.Match(s??"",@"^([\d.]+)(B|KiB|MiB|GiB|TiB)?$");
  double value;
  if(!m.Success||!double.TryParse(m.Groups[1].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value))return -1;
  string[] units={"B","KiB","MiB","GiB","TiB"};return (long)(value*Math.Pow(1024,Math.Max(0,Array.IndexOf(units,m.Groups[2].Value))));
 }
}
