using System;
using System.IO;
using System.Text;
using System.Windows;using System.Windows.Controls;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Threading;
public partial class WillDM{
 public class Request{public string url;public string torrentFile;public bool video;public bool prefetch;public bool automatic;public string name;public long bytes;}
 static JavaScriptSerializer json=new JavaScriptSerializer();
 static Stream Output=Console.OpenStandardOutput();
 static void Answer(object o){
  var bytes=Encoding.UTF8.GetBytes(json.Serialize(o));
  var w=new BinaryWriter(Output);w.Write(bytes.Length);w.Write(bytes);w.Flush();
 }
 static Mutex NativeMutex(){try{return Mutex.OpenExisting("Local\\WillDM_Desktop_v1");}catch(WaitHandleCannotBeOpenedException){return null;}}
 [STAThread] static void Main(string[] args){
  try{
   if(args.Length==0||args[0]!="chrome-extension://bchinmcabcndglghfpbcfppkegpkgipc/")throw new Exception("Unknown extension");
   var reader=new BinaryReader(Console.OpenStandardInput());
   int size=reader.ReadInt32();if(size<=0||size>65536)throw new Exception("Invalid length");
   var req=json.Deserialize<Request>(Encoding.UTF8.GetString(reader.ReadBytes(size)));
   if(!String.IsNullOrEmpty(req.torrentFile)){
    if(req.torrentFile.IndexOfAny(new[]{'"','\r','\n','\0'})>=0||!Path.IsPathRooted(req.torrentFile)||!req.torrentFile.EndsWith(".torrent",StringComparison.OrdinalIgnoreCase)||!File.Exists(req.torrentFile))throw new ArgumentException("Invalid torrent file");
    Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WillDM.exe"),"--open-torrent \""+req.torrentFile+"\"");Answer(new{ok=true});return;
   }
   Uri uri;if(!Uri.TryCreate(req.url,UriKind.Absolute,out uri)||!String.IsNullOrEmpty(uri.UserInfo)||(uri.Scheme!="http"&&uri.Scheme!="https")||req.url.Length>12000||req.url.IndexOfAny(new[]{'\r','\n','"','\0'})>=0)throw new Exception("Invalid link");
   if(req.prefetch){
    // Prefetch only while the desktop app is already running; never open a window.
    using(var mutex=NativeMutex()){
     if(mutex==null){Answer(new{ok=false});return;}
     if(uri.Host!="www.youtube.com"||uri.AbsolutePath!="/watch"){Answer(new{ok=false});return;}
     var cacheRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WillDM");
     Directory.CreateDirectory(cacheRoot);
     var request=Path.Combine(cacheRoot,Guid.NewGuid().ToString("N"));
     File.WriteAllText(request+".tmp",uri.AbsoluteUri);
     File.Move(request+".tmp",request+".prefetch");Answer(new{ok=true});return;
    }
   }
   string destination="";
   if(!req.video){
    var app=App();var d=new Window{Title="WillDM   /   Confirm download",Icon=Logo(),Width=505,SizeToContent=SizeToContent.Height,Topmost=true,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.NoResize,FontSize=14};
    string name=Path.GetFileName(req.name??"");if(string.IsNullOrEmpty(name))name=Path.GetFileName(Uri.UnescapeDataString(uri.AbsolutePath));
    var defaultFolder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","WillDM");
    bool organize=true;try{var prefs=File.ReadAllLines(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WillDM","preferences.txt"));if(prefs.Length>0&&Path.IsPathRooted(prefs[0]))defaultFolder=prefs[0];organize=DownloadFolders.Enabled(prefs);}catch{}
    string organizedFolder=DownloadFolders.Destination(defaultFolder,name,organize);
    var target=new TextBox{Text=organizedFolder,VerticalContentAlignment=VerticalAlignment.Center};
    var browse=B("Browse",()=>{using(var picker=new System.Windows.Forms.FolderBrowserDialog{SelectedPath=target.Text})if(picker.ShowDialog()==System.Windows.Forms.DialogResult.OK)target.Text=picker.SelectedPath;});
    var yes=B("Use WillDM",()=>{if(!Path.IsPathRooted(target.Text)||target.Text.IndexOfAny(new[]{'\r','\n','\0'})>=0)throw new ArgumentException("Choose an absolute download folder.");destination=DownloadFolders.SamePath(target.Text,organizedFolder)?"":Directory.CreateDirectory(target.Text).FullName;d.DialogResult=true;},true);var no=B(req.automatic?"Keep in browser":"Cancel",()=>d.DialogResult=false);no.IsCancel=true;yes.IsDefault=true;
    var actions=Row(no,M(yes,10));actions.HorizontalAlignment=HorizontalAlignment.Right;
    d.Content=M(Stack(T("Download this file?",23,dark,true),M(T(DownloadName.Source(uri),14,grey),0,5,0,19),Box(Stack(T(DownloadName.Display(uri,name),15,dark,true),M(T(req.bytes>0?(req.bytes/1024.0).ToString("N1")+" KiB":"Size unknown",13,grey),0,6)),pale,12,16),M(T("Save to",13,dark,true),0,15,0,7),Pair(target,M(browse,8)),M(actions,0,23)),26,25,26,25);
    if(d.ShowDialog()!=true){Answer(new{ok=false});return;}
   }
   string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WillDM");
   Directory.CreateDirectory(root);
   string p=Path.Combine(root,Guid.NewGuid().ToString("N"));
   File.WriteAllLines(p+".tmp",new[]{req.video?"video":req.automatic?"auto":"file",uri.AbsoluteUri,Path.GetFileName((req.name??"").Replace("\r","").Replace("\n","")),req.bytes.ToString(),destination});
   Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WillDM.exe"),"--receive");
   File.Move(p+".tmp",p+".incoming");
   for(int i=0;;i++){Thread.Sleep(i<50?100:500);
    if(File.Exists(p+".failed")||File.Exists(p+".cancel")){bool cancel=File.Exists(p+".cancel");File.Delete(p+(cancel?".cancel":".failed"));Answer(new{ok=cancel});return;}
    if(i>=70){if(!req.automatic||!File.Exists(p+".waiting")||(DateTime.UtcNow-File.GetLastWriteTimeUtc(p+".waiting")).TotalSeconds>30)break;if(i%20==0)Answer(new{pending=true});}
    if(File.Exists(p+".ok")){File.Delete(p+".ok");Answer(new{ok=true});return;}}
   File.Delete(p+".incoming");throw new Exception("WillDM did not confirm receipt");
  }catch(Exception e){Answer(new{ok=false,error=e.Message});}
 }
}


