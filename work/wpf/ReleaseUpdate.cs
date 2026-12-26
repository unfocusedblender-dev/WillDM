using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

public static class ReleaseUpdate {
 public const string CurrentVersion="3.0.13";
 public const string Repository="unfocusedblender-dev/WillDM";
 public const string ReleasesPage="https://github.com/"+Repository+"/releases";
 const string LatestApi="https://api.github.com/repos/"+Repository+"/releases/latest";
 public sealed class Asset {
  public string name{get;set;}
  public string browser_download_url{get;set;}
  public long size{get;set;}
  public string digest{get;set;}
 }
 public sealed class Release {
  public string tag_name{get;set;}
  public string body{get;set;}
  public bool draft{get;set;}
  public bool prerelease{get;set;}
  public Asset[] assets{get;set;}
  public Version Version {get{return ParseVersion(tag_name);}}
 }
 sealed class Client:WebClient {
  public Client(){Encoding=Encoding.UTF8;Headers["User-Agent"]="WillDM/"+CurrentVersion;}
  protected override WebRequest GetWebRequest(Uri address){
   var request=base.GetWebRequest(address);
   request.Timeout=30000;
   var http=request as HttpWebRequest;
   if(http!=null)http.ReadWriteTimeout=30000;
   return request;
  }
 }
 public static Version ParseVersion(string tag){
  Version version;
  if(!Regex.IsMatch(tag??"",@"^v?\d+\.\d+\.\d+$")||!Version.TryParse(tag.TrimStart('v'),out version))
   throw new InvalidDataException("This release has an unsupported version number.");
  return version;
 }
 public static Release Parse(string json){
  var release=new JavaScriptSerializer().Deserialize<Release>(json);
  if(release==null||release.draft||release.prerelease)throw new InvalidDataException("No stable release is available.");
  ParseVersion(release.tag_name);
  return release;
 }
 public static Release Latest(){
  using(var client=new Client()){
   client.Headers["Accept"]="application/vnd.github+json";
   return Parse(client.DownloadString(LatestApi));
  }
 }
 public static Asset RequiredAsset(Release release,string name){
  var asset=(release.assets??new Asset[0]).SingleOrDefault(a=>a.name==name);
  var expected=ReleasesPage+"/download/"+release.tag_name+"/"+name;
  if(asset==null||asset.browser_download_url!=expected||asset.size<=0)
   throw new InvalidDataException("The release is missing a valid "+name+".");
  return asset;
 }
 public static string ExpectedHash(string sums){
  var matches=Regex.Matches(sums??"", @"(?im)^([0-9a-f]{64})[ \t]+\*?WillDM-Setup\.exe[ \t]*\r?$");
  if(matches.Count!=1)throw new InvalidDataException("The release checksum for WillDM Setup is missing or ambiguous.");
  return matches[0].Groups[1].Value.ToLowerInvariant();
 }
 public static string FileHash(string file){
  using(var sha=SHA256.Create())using(var input=File.OpenRead(file))
   return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
 }
 public static void VerifyFile(string file,long size,string expectedHash){
  if(new FileInfo(file).Length!=size||!String.Equals(FileHash(file),expectedHash,StringComparison.OrdinalIgnoreCase))
   throw new IOException("The update failed verification. Please try downloading it again.");
 }
 public static string Download(Release release,string folder,Action<string> status){
  var installer=RequiredAsset(release,"WillDM-Setup.exe");
  var checksum=RequiredAsset(release,"SHA256SUMS.txt");
  Directory.CreateDirectory(folder);
  var file=Path.Combine(folder,"WillDM-Setup-"+release.Version+"-"+Guid.NewGuid().ToString("N")+".exe");
  try{
   using(var client=new Client()){
    status("Checking package integrity…");
    var hash=ExpectedHash(client.DownloadString(checksum.browser_download_url));
    if(!String.IsNullOrEmpty(installer.digest)&&!String.Equals(installer.digest,"sha256:"+hash,StringComparison.OrdinalIgnoreCase))
     throw new InvalidDataException("The GitHub asset digest and release checksum differ.");
    status("Downloading WillDM "+release.Version+"…");
    client.DownloadFile(installer.browser_download_url,file);
    status("Verifying the downloaded installer…");
    VerifyFile(file,installer.size,hash);
   }
   return file;
  }catch{if(File.Exists(file))File.Delete(file);throw;}
 }
}





