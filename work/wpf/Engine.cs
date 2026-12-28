using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Xml.Serialization;
using System.Diagnostics;
using System.Text.RegularExpressions;

public partial class Transfer {
 [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr template);
 static void Mark(string path){
  using(var h=CreateFile(path+":Zone.Identifier",0x40000000,0,IntPtr.Zero,2,0,IntPtr.Zero)){
   if(h.IsInvalid)return;
   using(var stream=new FileStream(h,FileAccess.Write))using(var writer=new StreamWriter(stream))writer.Write("[ZoneTransfer]\r\nZoneId=3\r\n");
  }
 }
 public string Url,PathName,Validator,Error="",State="Queued";
 public DateTime Due;
 public long Size=-1,Done;
 public int Parts=1;
 [XmlIgnore] public long[] Received=new long[8];
 [XmlIgnore] public int Active;
 [XmlIgnore] public bool PopupShown;
 public string Id=Guid.NewGuid().ToString("N");
 [XmlIgnore] public volatile bool Stop,Busy;
 [XmlIgnore] public long Last,Rate;
 [XmlIgnore] public volatile int Limit;
 public string Part(int i){return PathName+"."+Id+"."+i+".part";}
 HttpWebResponse Open(long start,long end){
  var r=(HttpWebRequest)WebRequest.Create(Url);
  r.UserAgent="WillDM/3.0";r.ServicePoint.ConnectionLimit=32; r.Timeout=15000;r.ReadWriteTimeout=15000;
  r.Headers["Accept-Encoding"]="identity";
  if(start>=0){r.AddRange(start,end);if(end>0 && Validator!=null)r.Headers["If-Range"]=Validator;}
  return (HttpWebResponse)r.GetResponse();
 }
 string Tag(HttpWebResponse r){
  var t=r.Headers["ETag"];return t!=null && t.StartsWith("\"")?t:r.Headers["Last-Modified"];
 }
 void Copy(HttpWebResponse r,int i,long expected,bool append){
  if(i==0)Inspect(r);
  using(var f=new FileStream(Part(i),append?FileMode.Append:FileMode.Create,FileAccess.Write,FileShare.Read))
  using(var s=r.GetResponseStream()){
   byte[] b=new byte[32768];long n=0;var watch=Stopwatch.StartNew();
   while(!Stop){
    int k=s.Read(b,0,b.Length);if(k==0)break;
    n+=k;if(expected>=0 && n>expected)throw new IOException("Unexpected response length");
    f.Write(b,0,k);Interlocked.Add(ref Done,k);Interlocked.Add(ref Received[i],k);
    while(!Stop && Limit>0 && watch.ElapsedMilliseconds<n*1000*Parts/(1024L*Math.Max(1,Limit)))Thread.Sleep(30);
   }
   if(!Stop && expected>=0 && n!=expected)throw new IOException("Connection interrupted");
  }
 }
 void Segment(int i){
  long a=Size/Parts*i,z=i==Parts-1?Size-1:Size/Parts*(i+1)-1;
  long have=File.Exists(Part(i))?new FileInfo(Part(i)).Length:0;
  if(have>z-a+1)throw new IOException("Invalid partial file");
  a+=have;
  if(a>z||Stop)return;
  // For untagged sources, compare the join before appending to a saved part.
  int overlap=Validator==null?(int)Math.Min(have,65536):0;
  long start=a-overlap;
  Interlocked.Increment(ref Active);
  try{
   using(var r=Open(start,z)){
    if(r.StatusCode!=HttpStatusCode.PartialContent || r.Headers["Content-Range"]!="bytes "+start+"-"+z+"/"+Size || (Validator!=null&&Tag(r)!=Validator))
     throw new NotFile("The source changed or refused resume. Saved data kept.");
    if(overlap>0){
     using(var previous=File.OpenRead(Part(i))){
      previous.Seek(-overlap,SeekOrigin.End);
      var incoming=r.GetResponseStream();
      byte[] buf=new byte[overlap];
      int read=0;
      while(read<overlap){
       int n=incoming.Read(buf,read,overlap-read);
       if(n==0)throw new IOException("Resume check interrupted");
       read+=n;
      }
      if(!new BinaryReader(previous).ReadBytes(overlap).SequenceEqual(buf))
       throw new NotFile("The remote file differs from the saved data. Resume stopped.");
     }
    }
    Copy(r,i,z-a+1,true);
   }
  }finally{Interlocked.Decrement(ref Active);}
 }
 public void Clear(){for(int i=0;i<=8;i++)File.Delete(Part(i));}
 public void Download(){
  Directory.CreateDirectory(Path.GetDirectoryName(PathName));
  if(File.Exists(PathName))throw new IOException("Destination already exists");
  if(Parts!=1&&Parts!=4&&Parts!=8)throw new NotFile("Invalid segment layout.");
  Array.Clear(Received,0,8);
  bool complete=Size>0;
  for(int i=0;i<Parts;i++){
   if(File.Exists(Part(i)))Received[i]=new FileInfo(Part(i)).Length;
   long expected=Size/Parts+(i==Parts-1?Size%Parts:0);
   if(Received[i]!=expected)complete=false;
  }
  Done=Last=Received.Sum();
  if(!complete){
   HttpWebResponse probe;
   try{probe=Open(0,0);}catch(WebException e){
    if(e.Response==null)throw;
    e.Response.Close();
    if(Done>0)throw;
    probe=Open(-1,0);
   }
   using(var r=probe){
    Inspect(r);
    var range=Regex.Match(r.Headers["Content-Range"]??"",@"^bytes 0-0/(\d+)$");
    var tag=Tag(r);
    if(r.StatusCode==HttpStatusCode.PartialContent&&range.Success){
     long length=long.Parse(range.Groups[1].Value);
     if(Done>0){
      if(Size!=length||(Validator!=null&&Validator!=tag))
       throw new NotFile("The file size or version changed. Saved data kept.");
     }else{
      Validator=tag;Size=length;
      Parts=tag==null?1:length>=4194304?8:length>=1048576?4:1;
     }
     r.Close();
     try{Parallel.For(0,Parts,Segment);}
     catch(AggregateException error){if(Stop)return;throw error.Flatten().InnerExceptions[0];}
    }else{
     if(Done>0)throw new NotFile("This server did not accept resume. Saved data kept. Retry later or use a fresh link.");
     if(r.StatusCode!=HttpStatusCode.OK)throw new IOException("Expected a complete file");
     Validator=tag;Parts=1;Size=r.ContentLength;Copy(r,0,Size,false);
    }
   }
  }
  if(Stop)return;
  if(Size<0)Size=Done;
  if(Done!=Size)throw new IOException("Incomplete download");
  string tmp=Part(0);
  if(Parts>1){
   tmp=Part(8);
   if(File.Exists(tmp))File.Delete(tmp);
   if(!PathName.StartsWith(@"\\")&&new DriveInfo(Path.GetPathRoot(PathName)).AvailableFreeSpace<Size)throw new NotFile("Not enough space to combine the parts. Choose Move transfer to finish on another drive.");
   using(var output=File.Create(tmp))for(int i=0;i<Parts;i++)using(var input=File.OpenRead(Part(i)))input.CopyTo(output);
  }
  if(Stop)return;
  FinishFile(tmp);
 }
 public void Run(){
  try{for(int i=0;i<3&&!Stop;i++){
   try{Download();break;}catch(Exception e){Error=e.GetBaseException().Message;if(i==2||e is NotFile)throw;Thread.Sleep(1200);}
  }}catch{State="Failed";}
  finally{if(State=="Downloading"&&!Stop)State="Failed";if(State!="Finished"&&Stop)State="Paused";if(State!="Failed")Error="";Busy=false;}
 }
}
public partial class Transfer{public int Priority=1;}
public partial class WillDM:Window {
 public static IEnumerable<Transfer> Ready(IEnumerable<Transfer> list){return list.Where(t=>!t.Busy&&t.State=="Queued"&&t.Due<=DateTime.Now).OrderByDescending(t=>t.Priority);}
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WillDM");
 string db=Path.Combine(root,"queue.xml"),folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","WillDM");
 List<Transfer> jobs=new List<Transfer>();
 XmlSerializer xml=new XmlSerializer(typeof(List<Transfer>));
 void SaveQueue(){
   using(var f=File.Create(db+".new"))xml.Serialize(f,jobs);
   if(File.Exists(db))File.Replace(db+".new",db,null);else File.Move(db+".new",db);
 }
 void Save(){
  try{SaveQueue();}catch(Exception e){status.Text="Queue save failed - "+e.Message;}
 }
 void Pause(IEnumerable<Transfer> items){foreach(var j in items)if(j.Busy){j.Stop=true;if(j.IsTorrent)j.State="Pausing";}else if(j.State=="Queued")j.State="Paused";}
 void Resume(IEnumerable<Transfer> items){foreach(var j in items)if(!j.Busy&&j.State!="Finished"){j.Due=DateTime.MinValue;j.State="Queued";j.Error="";}}
 void Remove(){
  var items=Selected();if(items.Any(j=>j.Busy)){MessageBox.Show("Pause active downloads first.");return;}
  if(items.Length>0&&MessageBox.Show("Remove selected entries and their partial files? Finished files and torrent data will be kept.","WillDM",MessageBoxButton.OKCancel)==MessageBoxResult.OK)
  foreach(var j in items){if(j.Pending!=null&&File.Exists(j.Pending))File.Move(j.Pending,Path.ChangeExtension(j.Pending,"cancel"));if(!j.IsTorrent)j.Clear();jobs.Remove(j);}
 }
 void Enqueue(string link,DateTime due,string browserName="",long expected=-1,bool explicitFolder=false){
     string name=browserName!=""?browserName:Uri.UnescapeDataString(Path.GetFileName(new Uri(link).AbsolutePath));
     foreach(char c in Path.GetInvalidFileNameChars())name=name.Replace(c,'_');
     name=name.Trim(' ','.');if(name=="")name="download.bin";
     if(Regex.IsMatch(name,@"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)",RegexOptions.IgnoreCase))name="_"+name;
     if(name.Length>135)name=name.Substring(0,115)+name.Substring(name.Length-20);
     string target=DownloadFolders.Destination(folder,name,organize&&!explicitFolder);string path=Path.Combine(target,name);int n=1;
     while(File.Exists(path)||Directory.Exists(path)||jobs.Any(j=>String.Equals(j.PathName,path,StringComparison.OrdinalIgnoreCase)))path=Path.Combine(target,Path.GetFileNameWithoutExtension(name)+" ("+(n++)+")"+Path.GetExtension(name));
     jobs.Add(new Transfer{Url=link,PathName=path,Due=due,BrowserName=browserName,Expected=expected,OrganizationRoot=organize&&!explicitFolder?folder:null});
 }
 void ReportBrowser(){
  foreach(var j in jobs.Where(x=>x.Pending!=null))try{
   if(j.State=="Finished"||j.State=="Failed"||closing){File.Move(j.Pending,Path.ChangeExtension(j.Pending,j.State=="Finished"?"ok":"failed"));j.Pending=null;}
   else File.SetLastWriteTimeUtc(j.Pending,DateTime.UtcNow);
  }catch(IOException){j.Pending=null;}
 }
 void Inbox(){
  foreach(string p in Directory.GetFiles(root,"*.incoming")){
   try{
    var data=File.ReadAllLines(p);string link=data[1];Uri uri=new Uri(link);
    if(uri.Scheme!="http"&&uri.Scheme!="https"||link.Contains("\""))throw new Exception("Unsupported URL");
    if(data[0]=="video")Video(link);
    else{
     long expected=-1;if(data.Length>3)long.TryParse(data[3],out expected);
     string previousFolder=folder;
     try{bool custom=data.Length>4&&!String.IsNullOrWhiteSpace(data[4]);if(custom)folder=ValidateFolder(data[4]);Enqueue(link,DateTime.MinValue,data.Length>2?Transfer.SafeName(data[2]):"",expected,custom);}
     finally{folder=previousFolder;}
     Save();filter=0;search.Clear();RefreshRows();
    }
    if(data[0]=="auto"){string wait=Path.ChangeExtension(p,"waiting");File.Move(p,wait);jobs.Last().Pending=wait;}else File.Move(p,Path.ChangeExtension(p,"ok"));
    if(data[0]!="video")RestoreWindow();
   }catch(Exception ex){File.Delete(p);status.Text=ex.Message;}
  }
 }
 string Format(long n){
  if(n<0)return "—";double v=n;int k=0;while(v>=1024&&k<4){v/=1024;k++;}return v.ToString("0.#")+" "+new[]{"B","KB","MB","GB","TB"}[k];
 }
 void TickQueue(){
  if(closing)return;CheckShowRequest();ReportBrowser();if(movingTransfer)return;ProcessVideoPrefetch();Inbox();ProcessTorrentRequests();CheckShutdown();CheckSupportReminder();if(!dirty&&!jobs.Any(t=>t.Busy||t.State=="Queued"))return;dirty=false;
  foreach(var j in jobs){j.Limit=j.SpeedLimit>=0?j.SpeedLimit:(int)cap;if(!j.IsTorrent)j.Rate=j.Busy?Math.Max(0,j.Done-j.Last):0;j.Last=j.Done;}
  foreach(var j in Ready(jobs).Take(Math.Max(0,(int)slots-jobs.Count(t=>t.Busy))).ToArray()){
   j.Stop=false;j.Busy=true;j.State="Downloading";if(previews&&!j.PopupShown&&currentDetail==null){j.PopupShown=true;ShowTransfer(j);}Task.Run(()=>{if(j.IsTorrent)j.RunTorrent(Path.Combine(tools,"aria2c.exe"));else j.Run();try{if(!closing)Dispatcher.BeginInvoke(new Action(()=>{dirty=true;Save();if(!j.IsTorrent&&j.State=="Finished"&&j.PathName.EndsWith(".torrent",StringComparison.OrdinalIgnoreCase))QueueTorrentOpen(j.PathName);}));}catch(InvalidOperationException){}});
  }
  RefreshRows();if(jobs.Any(j=>j.Busy))Save();
 }
 static string tools=Path.Combine(root,"tools");
 static string Quote(string value){
  if(value.IndexOfAny(new[]{'"','\r','\n','\0'})>=0)throw new ArgumentException("Invalid path or URL");
  return "\""+value+new string('\\',value.Length-value.TrimEnd('\\').Length)+"\"";
 }
 static Process Helper(string name,string args,string cwd){
  return new Process{StartInfo=new ProcessStartInfo(Path.Combine(tools,name),args){WorkingDirectory=cwd,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=System.Text.Encoding.UTF8,StandardErrorEncoding=System.Text.Encoding.UTF8}};
 }
 public static string TorrentArgs(string source,string dest){
  string input;
  if(source.StartsWith("magnet:?",StringComparison.OrdinalIgnoreCase)){
   if(!Regex.IsMatch(source,@"[?&]xt=urn:btih:([A-F0-9]{40}|[A-Z2-7]{32})(&|$)",RegexOptions.IgnoreCase)||source.Length>16000||source.EndsWith("\\"))throw new Exception("Enter a BitTorrent v1 magnet with a valid info hash.");
   input=Quote(source);
  }else{
   if(!source.EndsWith(".torrent",StringComparison.OrdinalIgnoreCase)||!File.Exists(source))throw new Exception("Select a .torrent file or paste a magnet link.");
   input="--torrent-file="+Quote(Path.GetFullPath(source));
  }
  return "--no-conf=true --enable-color=false --seed-time=0 --bt-save-metadata=true --check-integrity=true --allow-overwrite=false --file-allocation=none --auto-save-interval=1 --summary-interval=1 --show-console-readout=true --dir="+Quote(dest)+" "+input;
 }

 static string Probe(string link){return "--ignore-config --no-playlist --simulate --encoding utf-8 --socket-timeout 10 --retries 1 --extractor-retries 1 --js-runtimes "+Quote("deno:"+Path.Combine(tools,"deno.exe"))+" --dump-single-json "+(YoutubeLookupKey(link)!=null?"--no-check-formats --extractor-args "+Quote("youtube:skip=translated_subs")+" ":"")+"-- "+Quote(link);}
 static Process Movie(string metadataPath,string selector,string target){var dir=tools;var exe=Path.Combine(dir,"yt-dlp.exe");  var proc=Helper("yt-dlp.exe","--ignore-config --no-playlist --no-overwrites --windows-filenames --newline --no-colors --encoding utf-8 --print "+Quote("after_move:WILLDM_FILE|%(filepath)s")+" --no-simulate --progress --progress-template "+Quote("download:WILLDM_PROGRESS|%(progress._percent_str)s|%(progress._downloaded_bytes_str)s|%(progress._total_bytes_str,progress._total_bytes_estimate_str)s|%(progress._speed_str)s|%(progress._eta_str)s")+" -N 8 --downloader http:aria2c --downloader-args \"aria2c:-x8 -s8 -k1M --summary-interval=1 --console-log-level=warn --show-console-readout=true\" --ffmpeg-location "+Quote(dir)+" --js-runtimes "+Quote("deno:"+Path.Combine(dir,"deno.exe"))+" -f "+Quote(selector)+" -o "+Quote("%(title).110B [%(id)s] %(height)sp-"+Regex.Replace(selector,@"[^A-Za-z0-9._+-]+","_")+".%(ext)s")+" --load-info-json "+Quote(metadataPath),target);
  proc.StartInfo.EnvironmentVariables["PATH"]=dir+";"+Environment.GetEnvironmentVariable("PATH");
return proc;}
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr CreateJobObject(IntPtr attrs,string name);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool TerminateJobObject(IntPtr job,uint code);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
}









