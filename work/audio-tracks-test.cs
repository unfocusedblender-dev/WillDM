using System;
using System.Linq;
class AudioTracksTest {
 static void Assert(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static void Main(){
  string json=@"[{""format_id"":""137"",""height"":1080,""ext"":""mp4"",""vcodec"":""avc1"",""acodec"":""none""},{""format_id"":""140-0"",""ext"":""m4a"",""vcodec"":""none"",""acodec"":""mp4a"",""language"":""hi"",""language_preference"":10,""abr"":64},{""format_id"":""140-1"",""ext"":""m4a"",""vcodec"":""none"",""acodec"":""mp4a"",""language"":""en"",""language_preference"":-1,""format_note"":""auto-dubbed"",""abr"":160},{""format_id"":""140-2"",""ext"":""m4a"",""vcodec"":""none"",""acodec"":""mp4a"",""language"":""en"",""format_note"":""audio description""},{""format_id"":""18"",""height"":360,""ext"":""mp4"",""vcodec"":""avc1"",""acodec"":""mp4a"",""language"":""hi"",""language_preference"":10}]";
  var choices=WillDM.AudioFormats(json);
  Assert(choices.Count==3,"Track grouping");
  Assert(WillDM.DefaultAudioIndex(choices)==0 && choices[0].Key.StartsWith("hi|"),"Original default");
  Assert(choices[0].Formats.Any(x=>x.Selector=="137+140-0[language=hi][language_preference=10]"),"Original exact selector");
  Assert(choices[0].Formats.Any(x=>x.Selector=="18[language=hi][language_preference=10]"),"Muxed original");
  Assert(choices.Where(x=>x.Key.StartsWith("en|")).All(x=>x.Formats.All(f=>f.Selector.Contains("[language=en]"))),"No mixed audio");
  Assert(WillDM.DefaultAudioIndex(choices.Skip(1).ToList())==-1,"Ambiguous tracks require selection");
  Assert(WillDM.DefaultAudioIndex(choices.Take(1).ToList())==0,"Single track");
  Console.WriteLine("Audio language tests passed");
 }
}
