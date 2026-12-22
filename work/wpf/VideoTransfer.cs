using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

public partial class WillDM {
 readonly List<Window> videoWindows=new List<Window>();
 void RestoreVideoTransfers(){
  RestoreWindow();
  foreach(var window in videoWindows.ToArray()){window.WindowState=WindowState.Normal;window.Show();window.Activate();}
 }
 static string VideoTitle(string metadata){
  try{
   var info=new JavaScriptSerializer{MaxJsonLength=32000000,RecursionLimit=256}.DeserializeObject(metadata) as Dictionary<string,object>;
   object title;if(info!=null&&info.TryGetValue("title",out title)&&title!=null)return title.ToString();
  }catch(ArgumentException){}
  return "Video file";
 }
 void RunMedia(string link,string target,string selector,string metadata){
  Directory.CreateDirectory(target);
  StackPanel body;var d=Dialog("Video download",out body);
  d.Width=620;d.ResizeMode=ResizeMode.CanMinimize;d.ShowInTaskbar=true;
  string filename=VideoTitle(metadata);
  var name=T(filename,18,dark,true);name.TextWrapping=TextWrapping.Wrap;name.TextTrimming=TextTrimming.None;body.Children.Add(name);
  var state=T("Connecting…",14,accent,true);
  var percent=T("—",22,accent,true);
  var bar=new ProgressBar{IsIndeterminate=true,Height=9,Maximum=100,Foreground=C(accent)};
  var amount=T("—",14,dark,true);var speed=T("—",14,dark,true);var eta=T("—",14,dark,true);
  var metrics=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=3};
  metrics.Children.Add(Stack(T("Current stream",12,grey),M(amount,0,5)));
  metrics.Children.Add(Stack(T("Speed",12,grey),M(speed,0,5)));
  metrics.Children.Add(Stack(T("Time remaining",12,grey),M(eta,0,5)));
  var stats=Stack(Pair(state,percent),M(bar,0,13,0,18),metrics);
  body.Children.Add(M(Box(stats,pale,12,17),0,17,0,12));
  var destination=Note("Save to  "+target);body.Children.Add(destination);
  var note=Note("Video and audio may download in separate stages. WillDM combines them automatically.");body.Children.Add(note);
  var log=new TextBox{Height=132,TextWrapping=TextWrapping.Wrap,IsReadOnly=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  var diagnostics=new Expander{Header="Technical details",Content=M(log,0,8),IsExpanded=false};body.Children.Add(diagnostics);
  Process current=null;IntPtr group=IntPtr.Zero;bool stopped=false,running=false,success=false;
  string saved=null;
  Button toggle=null;
  Action stop=()=>{
   if(current==null||current.HasExited)return;
   stopped=true;state.Text="Stopping…";toggle.IsEnabled=false;
   if(group==IntPtr.Zero||!TerminateJobObject(group,1))current.Kill();
  };
  EventHandler onAppClosed=(s,e)=>{try{stop();}catch{}};
  Closed+=onAppClosed;
  Action start=null;
  start=async()=>{
   if(running)return;
   running=true;stopped=false;success=false;saved=null;
   state.Text="Connecting…";percent.Text="—";amount.Text=speed.Text=eta.Text="—";
   note.Text="Video and audio may download in separate stages. WillDM combines them automatically.";
   bar.IsIndeterminate=true;bar.Value=0;log.Clear();diagnostics.IsExpanded=false;
   toggle.Content="Stop";toggle.IsEnabled=true;
   string infoPath=null;bool tracked=false;
   try{
    if(String.IsNullOrWhiteSpace(metadata))throw new InvalidOperationException("Refresh the video qualities first.");
    infoPath=Path.Combine(root,"video-"+Guid.NewGuid().ToString("N")+".info.json");
    File.WriteAllText(infoPath,metadata,new UTF8Encoding(false));
    var proc=Movie(infoPath,selector,target);
    DataReceivedEventHandler receive=(s,e)=>{
     if(String.IsNullOrWhiteSpace(e.Data))return;
     string text=e.Data;
     Dispatcher.BeginInvoke(new Action(()=>{
      if(current!=proc)return;
      if(text.StartsWith("WILLDM_FILE|",StringComparison.Ordinal)){var path=text.Substring("WILLDM_FILE|".Length);if(File.Exists(path))saved=path;return;}
      var progress=VideoProgress.Parse(text);
      if(progress!=null){
       if(stopped)return;
       state.Text="Downloading";bar.IsIndeterminate=false;bar.Value=progress.Percent;percent.Text=progress.Percent.ToString("0.#")+"%";
       amount.Text=progress.Downloaded+" / "+progress.Total;speed.Text=progress.Speed;eta.Text=progress.Eta;return;
      }
      if(text.IndexOf("[Merger]",StringComparison.OrdinalIgnoreCase)>=0||text.IndexOf("[Fixup",StringComparison.OrdinalIgnoreCase)>=0){
       state.Text="Combining streams…";bar.IsIndeterminate=true;percent.Text="—";speed.Text=eta.Text="—";
      }
      if(text.Length<2048){if(log.Text.Length>10000)log.Clear();log.AppendText(text+"\r\n");}
     }));
    };
    proc.OutputDataReceived+=receive;proc.ErrorDataReceived+=receive;
    proc.Start();current=proc;activeMedia++;tracked=true;
    group=CreateJobObject(IntPtr.Zero,null);
    if(group!=IntPtr.Zero&&!AssignProcessToJobObject(group,proc.Handle)){CloseHandle(group);group=IntPtr.Zero;}
    proc.BeginOutputReadLine();proc.BeginErrorReadLine();await Task.Run(()=>proc.WaitForExit());await Dispatcher.Yield(DispatcherPriority.Background);
    success=proc.ExitCode==0&&!stopped&&saved!=null&&File.Exists(saved);
    if(success){
     completedMedia++;bar.Value=100;percent.Text="100%";state.Text="Download complete";speed.Text=eta.Text="—";
     long bytes=new FileInfo(saved).Length;amount.Text=Format(bytes);
     note.Text="Your video is ready. Open the folder to find it.";
     if(!jobs.Any(j=>j.PathName==saved)){jobs.Add(new Transfer{Url=link,PathName=saved,Done=bytes,Size=bytes,State="Finished"});Save();RefreshRows();}
    }else{
     failedMedia++;state.Text=stopped?"Transfer stopped":"Transfer failed";
     note.Text=stopped?"You can resume using the same video and audio selection.":"The download could not finish. Refresh qualities to check the available streams again.";
     if(!stopped)diagnostics.IsExpanded=true;
    }
   }catch(Exception ex){if(tracked)failedMedia++;state.Text="Transfer failed";note.Text="Refresh qualities and try again.";log.AppendText(ex.Message);diagnostics.IsExpanded=true;}
   finally{
    if(infoPath!=null)try{File.Delete(infoPath);}catch(IOException){}
    if(tracked)activeMedia--;
    if(group!=IntPtr.Zero)CloseHandle(group);group=IntPtr.Zero;
    if(current!=null)current.Dispose();current=null;
    running=false;bar.IsIndeterminate=false;toggle.Content=success?"Close":stopped?"Resume":"Refresh qualities";toggle.IsEnabled=true;
   }
  };
  toggle=B("Stop",()=>{
   if(running){stop();return;}
   if(success){d.Close();return;}
   if(stopped){start();return;}
   d.Close();Video(link,target,true);
  },true);
  Actions(body,B("Open folder",()=>Open(target)),B("Minimize",()=>d.WindowState=WindowState.Minimized),toggle);
  d.Closing+=(s,e)=>{if(running&&!closing){e.Cancel=true;d.WindowState=WindowState.Minimized;}else if(running)stop();};
  d.Closed+=(s,e)=>{videoWindows.Remove(d);Closed-=onAppClosed;try{stop();}catch{}};
  videoWindows.Add(d);d.Show();start();
 }
}


