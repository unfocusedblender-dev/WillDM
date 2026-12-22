using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

public partial class WillDM {
 sealed class LookupEntry{
  public Task<string> Work;
  public DateTime Expires;
 }
 readonly Dictionary<string,LookupEntry> videoLookups=new Dictionary<string,LookupEntry>(StringComparer.Ordinal);
 const int VideoLookupSeconds=25;
 public static string YoutubeLookupKey(string link){
  Uri uri;if(!Uri.TryCreate(link,UriKind.Absolute,out uri)||(uri.Scheme!="https"&&uri.Scheme!="http"))return null;
  string host=uri.Host.ToLowerInvariant(),id=null;
  if(host=="youtu.be")id=uri.AbsolutePath.Trim('/');
  else if(host=="youtube.com"||host=="www.youtube.com"||host=="m.youtube.com"){
   if(uri.AbsolutePath=="/watch"){
    var match=Regex.Match(uri.Query,@"(?:^\?|&)v=([A-Za-z0-9_-]{11})(?:&|$)");if(match.Success)id=match.Groups[1].Value;
   }else if(uri.AbsolutePath.StartsWith("/shorts/"))id=uri.AbsolutePath.Substring(8).Trim('/');
  }
  return id!=null&&Regex.IsMatch(id,@"^[A-Za-z0-9_-]{11}$")?"https://www.youtube.com/watch?v="+id:null;
 }
 async Task<string> FetchVideoMetadata(string link){
  using(var proc=Helper("yt-dlp.exe",Probe(link),tools)){
   proc.Start();
   var output=proc.StandardOutput.ReadToEndAsync();var errors=proc.StandardError.ReadToEndAsync();
   bool finished=await Task.Run(()=>{if(proc.WaitForExit(VideoLookupSeconds*1000))return true;try{proc.Kill();}catch{}return false;});
   if(!finished)throw new TimeoutException("Video lookup timed out. Try refreshing the video.");
   if(proc.ExitCode!=0)throw new InvalidOperationException(await errors);
   var json=await output;
   if(MetadataAudioFormats(json).Count==0)throw new InvalidOperationException("No unprotected video formats found.");
   return json;
  }
 }
 Task<string> GetVideoMetadata(string link,bool refresh=false){
  string key=YoutubeLookupKey(link);if(key==null)return FetchVideoMetadata(link);
  var now=DateTime.UtcNow;
  foreach(var old in videoLookups.Where(x=>x.Value.Work.IsCompleted&&(x.Value.Expires<=now||x.Value.Work.IsFaulted||x.Value.Work.IsCanceled)).Select(x=>x.Key).ToArray())videoLookups.Remove(old);
  LookupEntry entry;
  if(!refresh&&videoLookups.TryGetValue(key,out entry))return entry.Work;
  if(videoLookups.Count>=6){var oldest=videoLookups.Where(x=>x.Value.Work.IsCompleted).OrderBy(x=>x.Value.Expires).FirstOrDefault();if(oldest.Key!=null)videoLookups.Remove(oldest.Key);}
  entry=new LookupEntry{Work=FetchVideoMetadata(key),Expires=now.AddMinutes(5)};
  videoLookups[key]=entry;
  return entry.Work;
 }
 async void PrefetchVideo(string link){
  var key=YoutubeLookupKey(link);
  if(key==null||videoLookups.Values.Any(x=>!x.Work.IsCompleted))return;
  try{await GetVideoMetadata(key);}catch{/* A foreground request can retry a failed prefetch. */}
 }
 void ProcessVideoPrefetch(){
  foreach(var request in Directory.GetFiles(root,"*.prefetch")){
   try{
    var link=File.ReadAllText(request);File.Delete(request);
    PrefetchVideo(link);
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
}


