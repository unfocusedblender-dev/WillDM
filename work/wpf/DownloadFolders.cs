using System;
using System.IO;
using System.Linq;

public static class DownloadFolders {
 public static string Category(string filename){
  string ext=Path.GetExtension(filename??"").TrimStart('.').ToLowerInvariant();
  if("mp4 mkv avi mov webm m4v wmv flv mpg mpeg ts m2ts 3gp".Split(' ').Contains(ext))return "Video";
  if("mp3 wav flac m4a ogg aac opus wma aiff".Split(' ').Contains(ext))return "Music";
  if("pdf doc docx xls xlsx ppt pptx txt rtf csv odt ods epub md".Split(' ').Contains(ext))return "Documents";
  if("zip rar 7z tar gz bz2 xz tgz zst cab".Split(' ').Contains(ext))return "Archives";
  if("exe msi msix msixbundle appx appxbundle msp apk dmg iso".Split(' ').Contains(ext))return "Programs";
  if("jpg jpeg png gif webp bmp svg ico heic tif tiff avif raw dng".Split(' ').Contains(ext))return "Images";
  if(ext=="torrent")return "Torrents";
  return "Other";
 }
 public static string Destination(string root,string filename,bool organize){
  return organize?Path.Combine(root,Category(filename)):root;
 }
 public static bool Enabled(string[] preferences){
  bool value;
  return preferences==null||preferences.Length<5||!Boolean.TryParse(preferences[4],out value)||value;
 }
 public static bool SamePath(string left,string right){
  return String.Equals(Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar),
   Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar),StringComparison.OrdinalIgnoreCase);
 }
}

public static class DownloadName {
 public static bool Placeholder(string name){
  if(String.IsNullOrWhiteSpace(name))return true;
  var stem=Path.GetFileNameWithoutExtension(name);
  if(System.Text.RegularExpressions.Regex.IsMatch(stem,@"^(download|file|attachment|export)( \(\d+\))?$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))return true;
  return System.Text.RegularExpressions.Regex.IsMatch(stem,@"^(?:[A-Za-z0-9_=-]{32,}|(?=[a-zA-Z0-9]*[0-9])(?=[a-zA-Z0-9]*[a-zA-Z])[a-zA-Z0-9]{10,})(?: \(\d+\))?$")&&!Path.HasExtension(name);
 }
 public static string Source(Uri uri){
  string host=uri.Host;
  if(host.EndsWith(".googleusercontent.com")&&host.Contains("photos-data-export"))return "Google Photos";
  return host.StartsWith("www.")?host.Substring(4):host;
 }
 public static string Display(Uri uri,string name){
  if(!Placeholder(name))return name;
  if(Source(uri)=="Google Photos")return "Google Photos export";
  if(Path.HasExtension(name)&&!name.EndsWith(".bin",StringComparison.OrdinalIgnoreCase))return name;
  return "File download";
 }
}
