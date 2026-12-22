using System;
using System.Globalization;
using System.Text.RegularExpressions;

public sealed class VideoProgress {
 public double Percent;
 public string Downloaded,Total,Speed,Eta;
 static string Value(string value){return String.IsNullOrWhiteSpace(value)||value.Trim()=="NA"?"—":value.Trim();}
 static bool PercentValue(string text,out double value){
  var match=Regex.Match(text??"",@"\d+(?:\.\d+)?");
  value=0;return match.Success&&Double.TryParse(match.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out value)&&value>=0&&value<=100;
 }
 public static VideoProgress Parse(string line){
  if(line.StartsWith("WILLDM_PROGRESS|",StringComparison.Ordinal)){
   var fields=line.Split('|');double percent;
   if(fields.Length!=6||!PercentValue(fields[1],out percent))return null;
   return new VideoProgress{Percent=percent,Downloaded=Value(fields[2]),Total=Value(fields[3]),Speed=Value(fields[4]),Eta=Value(fields[5])};
  }
  var m=Regex.Match(line,@"\[#\w+\s+([^/\s]+)/([^\s(]+)\((\d+(?:\.\d+)?)%\)(?:[^\]]*)\]");
  double p;
  if(!m.Success||!PercentValue(m.Groups[3].Value,out p))return null;
  var speed=Regex.Match(line,@"\bDL:([^\s\]]+)");var eta=Regex.Match(line,@"\bETA:([^\s\]]+)");
  return new VideoProgress{Percent=p,Downloaded=Value(m.Groups[1].Value),Total=Value(m.Groups[2].Value),
   Speed=speed.Success?speed.Groups[1].Value+"/s":"—",Eta=eta.Success?eta.Groups[1].Value:"—"};
 }
}
