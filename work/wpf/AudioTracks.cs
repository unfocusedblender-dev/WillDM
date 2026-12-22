using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

public partial class WillDM {
 public sealed class StreamInfo {
  public string format_id{get;set;}
  public int? height{get;set;}
  public int? width{get;set;}
  public double? fps{get;set;}
  public string ext{get;set;}
  public string vcodec{get;set;}
  public string acodec{get;set;}
  public double? filesize{get;set;}
  public double? filesize_approx{get;set;}
  public bool? has_drm{get;set;}
  public string language{get;set;}
  public string format_note{get;set;}
  public double? language_preference{get;set;}
  public double? abr{get;set;}
  public string Selector;
  public string AudioKey,AudioLabel;
  public int AudioRank;
  public StreamInfo Copy(){return (StreamInfo)MemberwiseClone();}
 }

 public sealed class AudioChoice {
  public string Key,Label;
  public int Rank;
  public List<StreamInfo> Formats;
  public override string ToString(){return Label;}
 }

 static bool HasAudio(StreamInfo f){return f.acodec!="none"&&!String.IsNullOrEmpty(f.acodec);}
 static bool HasVideo(StreamInfo f){return f.vcodec!="none"&&f.ext!="mhtml"&&(f.height>0||!String.IsNullOrEmpty(f.vcodec)||f.ext=="mp4"||f.ext=="webm");}

 static string TrackRole(StreamInfo f){
  string note=(f.format_note??"").ToLowerInvariant();
  if(note.Contains("descriptive")||note.Contains("audio description"))return "Audio description";
  if(note.Contains("original")||f.language_preference>=10)return "Original audio";
  if(note.Contains("auto-dub"))return "Auto-dubbed";
  if(note.Contains("dubbed")||note.Contains("dub "))return "Dubbed";
  if(note.Contains("default")||f.language_preference==5)return "Default audio";
  return "";
 }

 static string LanguageName(string language){
  if(String.IsNullOrEmpty(language)||language=="und")return "Language not reported";
  try{var culture=CultureInfo.GetCultureInfo(language);return culture.EnglishName+" ("+language+")";}
  catch(CultureNotFoundException){return language;}
 }

 static int RoleRank(string role){return role=="Original audio"?3:role=="Default audio"?2:0;}

 static string TrackKey(StreamInfo audio){
  return (audio.language??"").ToLowerInvariant()+"|"+TrackRole(audio);
 }

 static string TrackLabel(StreamInfo audio){
  string role=TrackRole(audio);
  return LanguageName(audio.language)+(role!=""?" · "+role:"");
 }

 static string GuardAudio(StreamInfo audio){
  // The download uses the same metadata snapshot as this picker. The exact ID
  // identifies the chosen audio track; language protects against a changed ID.
  string selector=audio.format_id;
  if(!String.IsNullOrWhiteSpace(audio.language)&&Regex.IsMatch(audio.language,@"^[A-Za-z0-9_-]+$"))
   selector+="[language="+audio.language+"]";
  return selector;
 }

 public static List<AudioChoice> MetadataAudioFormats(string json){
  var serializer=new JavaScriptSerializer{MaxJsonLength=32000000,RecursionLimit=256};
  var metadata=serializer.DeserializeObject(json) as Dictionary<string,object>;
  if(metadata==null||!metadata.ContainsKey("formats"))throw new InvalidOperationException("No usable video formats were reported.");
  return AudioFormats(serializer.Serialize(metadata["formats"]));
 }
 public static List<AudioChoice> AudioFormats(string json){
  var streams=(new JavaScriptSerializer{MaxJsonLength=16000000}.Deserialize<StreamInfo[]>(json)??new StreamInfo[0])
    .Where(x=>x!=null&&x.has_drm!=true&&Regex.IsMatch(x.format_id??"","^[a-zA-Z0-9_.-]+$")).ToList();
  var audioOnly=streams.Where(x=>x.vcodec=="none"&&HasAudio(x)).ToList();
  var result=new List<StreamInfo>();
  foreach(var v in streams.Where(HasVideo)){
   if(v.acodec=="none"&&audioOnly.Count>0){
    foreach(var tracks in audioOnly.GroupBy(TrackKey)){
     var a=tracks.OrderByDescending(x=>x.ext==(v.ext=="webm"?"webm":"m4a"))
      .ThenByDescending(x=>x.abr??0).ThenByDescending(x=>x.filesize??x.filesize_approx??0).First();
     var option=v.Copy();
     option.Selector=v.format_id+"+"+GuardAudio(a);
     var videoBytes=v.filesize??v.filesize_approx;
     var audioBytes=a.filesize??a.filesize_approx;
     option.filesize=null;option.filesize_approx=videoBytes.HasValue&&audioBytes.HasValue?videoBytes.Value+audioBytes.Value:(double?)null;
     option.AudioKey=TrackKey(a);option.AudioLabel=TrackLabel(a);option.AudioRank=RoleRank(TrackRole(a));
     result.Add(option);
    }
   }else{
    var option=v.Copy();
    option.Selector=HasAudio(v)?GuardAudio(v):v.format_id;
    option.AudioKey=v.acodec=="none"?"silent":TrackKey(v);
    option.AudioLabel=v.acodec=="none"?"No audio":TrackLabel(v);
    option.AudioRank=v.acodec=="none"?-1:RoleRank(TrackRole(v));
    result.Add(option);
   }
  }
  return result.GroupBy(x=>x.AudioKey).Select(track=>new AudioChoice{
   Key=track.Key,Label=track.First().AudioLabel,Rank=track.Max(x=>x.AudioRank),
   Formats=track.GroupBy(v=>new{v.height,v.width,fps=Math.Round(v.fps??0),v.ext})
    .Select(g=>g.OrderByDescending(v=>v.filesize.HasValue).ThenByDescending(v=>(v.vcodec??"").StartsWith("avc"))
       .ThenByDescending(v=>v.acodec!="none").First())
    .OrderByDescending(v=>v.height).ThenByDescending(v=>v.fps).ThenByDescending(v=>v.ext=="mp4").ToList()
  }).OrderByDescending(x=>x.Rank).ThenBy(x=>x.Label,StringComparer.CurrentCultureIgnoreCase).ToList();
 }

 public static int DefaultAudioIndex(IList<AudioChoice> choices){
  if(choices.Count==1)return 0;
  if(choices.Count>0&&choices[0].Rank>0&&choices.Count(c=>c.Rank==choices[0].Rank)==1)return 0;
  return -1; // No unambiguous original/default track: the user must make a choice.
 }
}


