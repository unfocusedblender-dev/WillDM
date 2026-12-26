using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Serialization;
public partial class Transfer {
 public string BrowserName;
 public string OrganizationRoot;
 public long Expected=-1;
 [XmlIgnore] public string Pending;
 public string SuggestedName;
 public class NotFile:IOException{public NotFile(string text):base(text){}}
 public static string SafeName(string value){
  var name=Path.GetFileName((value??"").Replace('/','\\').Replace(':','_'));
  foreach(char c in Path.GetInvalidFileNameChars())name=name.Replace(c,'_');
  name=Regex.Replace(name,@"[\u202a-\u202e\u2066-\u2069]","").Trim(' ','.');
  if(name=="")return "";
  if(Regex.IsMatch(name,@"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)",RegexOptions.IgnoreCase))name="_"+name;
  if(name.Length>135)name=name.Substring(0,115)+name.Substring(name.Length-20);
  return name;
 }
 static string ServerName(HttpWebResponse r){
  string header=r.Headers["Content-Disposition"]??"";
  var m=Regex.Match(header,@"(?i)(?:^|;)\s*filename\*\s*=\s*UTF-8'[^']*'([^;]+)");
  if(m.Success)return SafeName(Uri.UnescapeDataString(m.Groups[1].Value.Trim().Trim('"')));
  m=Regex.Match(header,"(?i)(?:^|;)\\s*filename\\s*=\\s*(?:\"([^\"]+)\"|([^;]+))");
  return m.Success?SafeName(m.Groups[1].Value+m.Groups[2].Value):"";
 }
 const string page="This link returned a web page or shortcut. Open the source in your browser and click the actual file link.";
 void Inspect(HttpWebResponse r){
  var mime=(r.ContentType??"").Split(';')[0].Trim().ToLowerInvariant();
  if(mime=="text/html"||mime=="application/xhtml+xml"||mime=="text/uri-list"||mime=="application/internet-shortcut")throw new NotFile(page);
  if(!String.IsNullOrEmpty(r.ContentEncoding)&&r.ContentEncoding!="identity")throw new NotFile("Encoded response. Use your browser to download this file.");
  if(r.StatusCode==HttpStatusCode.OK&&Expected>0&&r.ContentLength>=0&&Expected!=r.ContentLength)throw new NotFile("Size differs from the browser download. Use your browser.");
  string name=SafeName(BrowserName);
  if(DownloadName.Placeholder(name)){
   var server=ServerName(r);
   if(server!=""&&(name==""||!DownloadName.Placeholder(server)))name=server;
  }
  if(DownloadName.Placeholder(name)&&r.ResponseUri.AbsolutePath!=new Uri(Url).AbsolutePath){
   var redirected=SafeName(Uri.UnescapeDataString(Path.GetFileName(r.ResponseUri.AbsolutePath)));
   if(!DownloadName.Placeholder(redirected))name=redirected;
  }
  if(DownloadName.Placeholder(name)&&!DownloadName.Placeholder(Path.GetFileName(PathName)))name="";
  if(name!="")SuggestedName=name;
  if(Regex.IsMatch(SuggestedName??PathName,@"(?i)\.(url|website|webloc|lnk|scf)$"))throw new NotFile(page);
 }
 public static bool PageBody(string path){
  byte[] bytes=new byte[8192];int count;
  using(var f=File.OpenRead(path))count=f.Read(bytes,0,bytes.Length);
  var str=(count>1&&bytes[0]==255&&bytes[1]==254?Encoding.Unicode:Encoding.UTF8).GetString(bytes,0,count).TrimStart('\ufeff',' ','\r','\n','\t');
  if(Regex.IsMatch(str,@"(?is)^(?:<!--.*?-->\s*|<\?xml.*?\?>\s*)*(?:<!doctype\s+html\b|<(?:html|head|meta|script|body|title|form|error)\b|\[InternetShortcut\])"))return true;
  return count<bytes.Length&&Regex.IsMatch(str,@"(?i)^https?://[^\s\x00]+\s*$");
 }
 void FinishFile(string tmp){
  if(PageBody(tmp)){Clear();throw new NotFile(page);}
  if(Expected>0&&Done!=Expected){throw new NotFile("File size differs from the browser download.");}
  string path=PathName;
  if(!String.IsNullOrEmpty(SuggestedName)&&DownloadName.Placeholder(BrowserName)&&!String.Equals(Path.GetFileName(path),SuggestedName,StringComparison.OrdinalIgnoreCase)){
   var dir=String.IsNullOrEmpty(OrganizationRoot)?Path.GetDirectoryName(path):DownloadFolders.Destination(OrganizationRoot,SuggestedName,true);Directory.CreateDirectory(dir);path=Path.Combine(dir,SuggestedName);
   int n=1;
   while(File.Exists(path)||Directory.Exists(path))path=Path.Combine(dir,Path.GetFileNameWithoutExtension(SuggestedName)+" ("+(n++)+")"+Path.GetExtension(SuggestedName));
  }
  try{Mark(tmp);}catch{}
  File.Move(tmp,path);try{Clear();}catch{}PathName=path;State="Finished";
 }
}

