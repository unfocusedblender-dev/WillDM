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
  Received[i]=have;Interlocked.Add(ref Done,have);a+=have;if(a>z||Stop)return;
  Interlocked.Increment(ref Active);try{using(var r=Open(a,z)){
   if(r.StatusCode!=HttpStatusCode.PartialContent || r.Headers["Content-Range"]!="bytes "+a+"-"+z+"/"+Size || Tag(r)!=Validator)throw new IOException("Server changed the file or range");
   Copy(r,i,z-a+1,true);}}finally{Interlocked.Decrement(ref Active);
  }
 }
 public void Clear(){for(int i=0;i<=8;i++)File.Delete(Part(i));}
 public void Download(){
  Directory.CreateDirectory(Path.GetDirectoryName(PathName));
  if(File.Exists(PathName))throw new IOException("Destination already exists");
  Done=0;Last=0;Array.Clear(Received,0,8);
  HttpWebResponse probe=null;
  try{probe=Open(0,0);}catch(WebException e){var response=e.Response as HttpWebResponse;if(response==null)throw;response.Close();probe=Open(-1,0);}
  using(var r=probe){
   Inspect(r);
   var m=Regex.Match(r.Headers["Content-Range"]??"",@"^bytes 0-0/(\d+)$");
   var tag=Tag(r);
   if(r.StatusCode==HttpStatusCode.PartialContent && m.Success && tag!=null){
    long len=long.Parse(m.Groups[1].Value);
    int count=len>=4194304?8:len>=1048576?4:1;bool same=Validator==tag&&Size==len;if(!same)Clear();else if(Parts==4||Parts==8)count=Parts;
    Validator=tag;Size=len;Parts=count;r.Close();
    try{Parallel.For(0,Parts,Segment);}catch(AggregateException){if(Stop)return;Clear();Validator=null;Parts=1;Done=0;Array.Clear(Received,0,8);using(var full=Open(-1,0)){if(full.StatusCode!=HttpStatusCode.OK)throw new IOException("Range fallback failed");Size=full.ContentLength;Copy(full,0,Size,false);}}
   }else{
    Clear();Validator=null;Parts=1;
    if(r.StatusCode==HttpStatusCode.OK){Size=r.ContentLength;Copy(r,0,Size,false);}
    else{r.Close();using(var full=Open(-1,0)){if(full.StatusCode!=HttpStatusCode.OK)throw new IOException("Expected a complete file");Size=full.ContentLength;Copy(full,0,Size,false);}}
   }
  }
  if(Stop)return;
  if(Size<0)Size=Done;
  if(Done!=Size)throw new IOException("Incomplete download");
  string tmp=Part(0);
  if(Parts>1){
   tmp=Part(8);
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
 void Save(){
  try{
   using(var f=File.Create(db+".new"))xml.Serialize(f,jobs);
   if(File.Exists(db))File.Replace(db+".new",db,null);else File.Move(db+".new",db);
  }catch(Exception e){status.Text="Queue save failed - "+e.Message;}
 }
 void Pause(IEnumerable<Transfer> items){foreach(var j in items)if(j.Busy){j.Stop=true;if(j.IsTorrent)j.State="Pausing";}else if(j.State=="Queued")j.State="Paused";}
 void Resume(IEnumerable<Transfer> items){foreach(var j in items)if(!j.Busy&&j.State!="Finished"){j.Due=DateTime.MinValue;j.State="Queued";j.Error="";}}
 void Remove(){
  var items=Selected();if(items.Any(j=>j.Busy)){MessageBox.Show("Pause active downloads first.");return;}
  if(items.Length>0&&MessageBox.Show("Remove selected entries and their partial files? Finished files and torrent data will be kept.","WillDM",MessageBoxButton.OKCancel)==MessageBoxResult.OK)
  foreach(var j in items){if(j.Pending!=null&&File.Exists(j.Pending))File.Move(j.Pending,Path.ChangeExtension(j.Pending,"cancel"));if(!j.IsTorrent)j.Clear();jobs.Remove(j);}
 }
 void Enqueue(string link,DateTime due,string browserName="",long expected=-1){
     string name=browserName!=""?browserName:Uri.UnescapeDataString(Path.GetFileName(new Uri(link).AbsolutePath));
     foreach(char c in Path.GetInvalidFileNameChars())name=name.Replace(c,'_');
     name=name.Trim(' ','.');if(name=="")name="download.bin";
     if(Regex.IsMatch(name,@"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)",RegexOptions.IgnoreCase))name="_"+name;
     if(name.Length>135)name=name.Substring(0,115)+name.Substring(name.Length-20);
     string path=Path.Combine(folder,name);int n=1;
     while(File.Exists(path)||Directory.Exists(path)||jobs.Any(j=>String.Equals(j.PathName,path,StringComparison.OrdinalIgnoreCase)))path=Path.Combine(folder,Path.GetFileNameWithoutExtension(name)+" ("+(n++)+")"+Path.GetExtension(name));
     jobs.Add(new Transfer{Url=link,PathName=path,Due=due,BrowserName=browserName,Expected=expected});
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
     try{if(data.Length>4&&!String.IsNullOrWhiteSpace(data[4]))folder=ValidateFolder(data[4]);Enqueue(link,DateTime.MinValue,data.Length>2?Transfer.SafeName(data[2]):"",expected);}
     finally{folder=previousFolder;}
     Save();filter=0;search.Clear();RefreshRows();
    }
    if(data[0]=="auto"){string wait=Path.ChangeExtension(p,"waiting");File.Move(p,wait);jobs.Last().Pending=wait;}else File.Move(p,Path.ChangeExtension(p,"ok"));
    if(data[0]!="video"){if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;Activate();}
   }catch(Exception ex){File.Delete(p);status.Text=ex.Message;}
  }
 }
 string Format(long n){
  if(n<0)return "—";double v=n;int k=0;while(v>=1024&&k<4){v/=1024;k++;}return v.ToString("0.#")+" "+new[]{"B","KB","MB","GB","TB"}[k];
 }
 void TickQueue(){
  if(closing)return;ReportBrowser();Inbox();ProcessTorrentRequests();CheckShutdown();if(!dirty&&!jobs.Any(t=>t.Busy||t.State=="Queued"))return;dirty=false;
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
 public class StreamInfo{
  public string format_id{get;set;} public int? height{get;set;} public int? width{get;set;}
  public double? fps{get;set;} public string ext{get;set;} public string vcodec{get;set;}
  public string acodec{get;set;} public bool? has_drm{get;set;}
  public double? filesize{get;set;} public double? filesize_approx{get;set;}
  public string Selector;
 }
 public static List<StreamInfo> Formats(string json){
  var streams=new JavaScriptSerializer{MaxJsonLength=16000000}.Deserialize<StreamInfo[]>(json)
    .Where(x=>x.has_drm!=true&&Regex.IsMatch(x.format_id??"","^[a-zA-Z0-9_.-]+$")).ToList();
  var audio=streams.Where(x=>x.vcodec=="none"&&x.acodec!="none"&&x.acodec!=null).ToList();
  var options=new List<StreamInfo>();
  foreach(var v in streams.Where(x=>x.vcodec!="none"&&x.ext!="mhtml"&&(x.height>0||x.vcodec!=null||x.ext=="mp4"||x.ext=="webm"))){
   v.Selector=v.format_id;
   if(v.acodec=="none"&&audio.Any()){
    var a=audio.Where(x=>x.ext==(v.ext=="webm"?"webm":"m4a")).OrderByDescending(x=>x.format_id=="140"||x.format_id=="251").ThenByDescending(x=>x.filesize).FirstOrDefault()??audio.Last();
    v.Selector+="+"+a.format_id;
    v.filesize=(v.filesize??v.filesize_approx)+(a.filesize??a.filesize_approx);
    v.filesize_approx=null;
   }
   options.Add(v);
  }
  return options.GroupBy(v=>new{v.height,v.width,fps=Math.Round(v.fps??0),v.ext})
   .Select(g=>g.OrderByDescending(v=>v.filesize.HasValue).ThenByDescending(v=>(v.vcodec??"").StartsWith("avc")).ThenByDescending(v=>v.acodec!="none").First())
   .OrderByDescending(v=>v.height).ThenByDescending(v=>v.fps).ThenByDescending(v=>v.ext=="mp4").ToList();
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

 static string Probe(string link){string args="--ignore-config --no-playlist --simulate --encoding utf-8 --js-runtimes "+Quote("deno:"+Path.Combine(tools,"deno.exe"))+" --print "+Quote("%(formats.:.{format_id,height,width,fps,ext,vcodec,acodec,filesize,filesize_approx,has_drm})j")+" -- "+Quote(link);return args;}
 static Process Movie(string link,string selector,string target){var dir=tools;var exe=Path.Combine(dir,"yt-dlp.exe");  var proc=Helper("yt-dlp.exe","--ignore-config --no-playlist --no-overwrites --windows-filenames --newline --no-colors --encoding utf-8 --print after_move:filepath --no-simulate --progress -N 8 --downloader http:aria2c --downloader-args \"aria2c:-x8 -s8 -k1M --summary-interval=1 --console-log-level=warn --show-console-readout=true\" --ffmpeg-location "+Quote(dir)+" --js-runtimes "+Quote("deno:"+Path.Combine(dir,"deno.exe"))+" -f "+Quote(selector)+" -o "+Quote("%(title).110B [%(id)s] %(height)sp-"+selector+".%(ext)s")+" -- "+Quote(link),target);
  proc.StartInfo.EnvironmentVariables["PATH"]=dir+";"+Environment.GetEnvironmentVariable("PATH");
return proc;}
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr CreateJobObject(IntPtr attrs,string name);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool TerminateJobObject(IntPtr job,uint code);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
}


