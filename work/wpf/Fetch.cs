using System;
using System.IO;
using System.Net;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
public partial class WillDM{
 static void FetchTools(Action<string> status){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 Fetch(status,"yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp.exe","4ecf269cf8d492df9a1e5c8b52658a2b531bb18cb7739045229707fa3d8c76b6","yt-dlp.exe");
 Fetch(status,"denoland/deno/releases/download/v2.9.9/deno-x86_64-pc-windows-msvc.zip","efdeb5d780faba02b4af2dddaaae6b360c188f97f0e43774df56e0240b7aeade","deno.exe");
 Fetch(status,"GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip","b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd","ffmpeg.exe","ffprobe.exe");
 Fetch(status,"aria2/aria2/releases/download/release-1.37.0/aria2-1.37.0-win-64bit-build1.zip","67d015301eef0b612191212d564c5bb0a14b5b9c4796b76454276a4d28d9b288","aria2c.exe");
 }
 static void Fetch(Action<string> status,string asset,string hash,params string[] names){
 var dir=Directory.CreateDirectory(Path.Combine(root,"tools")).FullName;
 if(names.All(n=>File.Exists(Path.Combine(dir,n))))return;
 var tmp=Path.GetTempFileName();
 try{
 status("Downloading and verifying "+names[0]);
 using(var client=new WebClient()){client.Headers["User-Agent"]="WillDM-Setup/3.0";client.DownloadFile("https://github.com/"+asset,tmp);}
 using(var sha=SHA256.Create())using(var input=File.OpenRead(tmp))if(BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant()!=hash)throw new IOException("Verification failed for "+names[0]);
 foreach(string name in names){
 var dest=Path.Combine(dir,name);if(File.Exists(dest))continue;
 if(asset.EndsWith(".zip")){using(var z=ZipFile.OpenRead(tmp))z.Entries.Single(e=>e.Name==name).ExtractToFile(dest+".new",true);}
 else File.Copy(tmp,dest+".new",true);
 File.Move(dest+".new",dest);
 }
 }finally{File.Delete(tmp);}
 }
}
