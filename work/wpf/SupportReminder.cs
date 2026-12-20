using System;
using System.Globalization;
using System.IO;

public static class SupportReminder {
 public static bool IsDue(DateTimeOffset? lastShown,DateTimeOffset now){
  return !lastShown.HasValue||now>=lastShown.Value.AddMonths(1);
 }
 // Persist before displaying, so restarts and updates cannot repeat a reminder.
 public static bool TryClaim(string path,DateTimeOffset now){
  try{
   if(File.Exists(path)){
    DateTimeOffset last;
    if(!DateTimeOffset.TryParseExact(File.ReadAllText(path).Trim(),"O",CultureInfo.InvariantCulture,DateTimeStyles.None,out last)||!IsDue(last,now))return false;
   }
   Remember(path,now);
   return true;
  }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 public static void Remember(string path,DateTimeOffset now){
  var temp=path+".new";
  File.WriteAllText(temp,now.ToUniversalTime().ToString("O",CultureInfo.InvariantCulture));
  if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
 }
}

