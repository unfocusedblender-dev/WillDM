using System;
using System.IO;
using System.Net;
class UpdateTest {
 static void Assert(bool condition,string message){if(!condition)throw new Exception(message);}
 static void Reject(Action action){try{action();}catch(InvalidDataException){return;}catch(IOException){return;}throw new Exception("Invalid update was accepted.");}
 static void Main(string[] args){
  Assert(ReleaseUpdate.ParseVersion("v3.0.10")>ReleaseUpdate.ParseVersion("3.0.9"),"Numeric version comparison");
  Reject(()=>ReleaseUpdate.ParseVersion("v3.0.6-beta"));
  Reject(()=>ReleaseUpdate.ExpectedHash("unrelated"));
  string hash=new String('a',64);
  Assert(ReleaseUpdate.ExpectedHash(hash+"  WillDM-Setup.exe\r\n")==hash,"Checksum parse");
  Reject(()=>ReleaseUpdate.ExpectedHash(hash+"  WillDM-Setup.exe\n"+hash+"  WillDM-Setup.exe"));
  var release=ReleaseUpdate.Parse("{\"tag_name\":\"v3.0.7\",\"body\":\"New feature\",\"assets\":[{\"name\":\"WillDM-Setup.exe\",\"browser_download_url\":\"https://github.com/unfocusedblender-dev/WillDM/releases/download/v3.0.7/WillDM-Setup.exe\",\"size\":10}]}");
  Assert(release.body=="New feature","Release notes");
  var asset=ReleaseUpdate.RequiredAsset(release,"WillDM-Setup.exe");
  asset.browser_download_url="https://example.org/WillDM-Setup.exe";
  Reject(()=>ReleaseUpdate.RequiredAsset(release,"WillDM-Setup.exe"));
  var temp=Path.GetTempFileName();
  try{
   File.WriteAllText(temp,"test");
   ReleaseUpdate.VerifyFile(temp,4,ReleaseUpdate.FileHash(temp));
   Reject(()=>ReleaseUpdate.VerifyFile(temp,4,hash));
   Reject(()=>ReleaseUpdate.VerifyFile(temp,5,ReleaseUpdate.FileHash(temp)));
  }finally{File.Delete(temp);}
  Console.WriteLine("Release update tests passed.");
  if(args.Length==0)return;
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var latest=ReleaseUpdate.Latest();
  Console.WriteLine("GitHub release: "+latest.Version);
  Assert(!String.IsNullOrWhiteSpace(latest.body),"Real release notes");
  var file=ReleaseUpdate.Download(latest,args[0],Console.WriteLine);
  try{Console.WriteLine("Verified live release package ("+new FileInfo(file).Length+" bytes).");}finally{File.Delete(file);}
 }
}
