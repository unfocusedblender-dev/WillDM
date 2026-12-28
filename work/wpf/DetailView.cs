using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Diagnostics;
using System.Collections.Generic;

public partial class Transfer {
 // -1 inherits the global limit; zero is explicitly unlimited.
 public int SpeedLimit=-1;
}

public partial class WillDM {
 Grid detailsLayer;
 Border detailCard;
 Transfer currentDetail;
 DispatcherTimer detailTimer;
 void HideDetails() {
  if(detailTimer!=null){detailTimer.Stop();detailTimer=null;}
  currentDetail=null;
  if(detailsLayer!=null){detailsLayer.Visibility=Visibility.Collapsed;detailsLayer.Children.Clear();}
 }
 string TransferTitle(Transfer job){
  if(job.IsTorrent)return job.TorrentName;
  string file=Path.GetFileName(job.PathName);
  if(job.State=="Finished"&&Path.HasExtension(file))return file;
  return DownloadName.Display(new Uri(job.Url),job.SuggestedName??file);
 }
 void ShowTransfer(Transfer job) {
  if(job==null||detailsLayer==null)return;
  HideDetails();currentDetail=job;
  var body=new StackPanel();
  var back=B("Back to downloads",HideDetails,false,"M15 5 L8 12 15 19");
  var top=Pair(T("Download details",23,dark,true),back);body.Children.Add(M(top,0,0,0,22));
  string host=job.IsTorrent?"BitTorrent":DownloadName.Source(new Uri(job.Url));
  var name=T("",19,dark,true);
  var badge=T("",14,accent,true);
  body.Children.Add(Pair(name,M(badge,16)));
  body.Children.Add(M(T(host,13,grey),0,4,0,18));
  var percent=T("",22,dark,true);
  var amount=T("",14,grey);
  var overall=new ProgressBar{Height=7,Maximum=100,Foreground=C(accent)};
  var speed=T("",16,dark,true);
  var eta=T("",16,dark,true);
  var connections=T("",16,dark,true);
  var metrics=new UniformGridEx();
  metrics.Children.Add(Stack(T("Speed",12,grey),M(speed,0,4)));
  metrics.Children.Add(Stack(T("Time remaining",12,grey),M(eta,0,4)));
  metrics.Children.Add(Stack(T(job.IsTorrent?"Peers":"Connections",12,grey),M(connections,0,4)));
  body.Children.Add(Box(Stack(Pair(percent,amount),M(overall,0,10,0,16),metrics),pale,12,18));
  var reason=Note("");reason.Margin=new Thickness(0);reason.Foreground=C("#923D2B");
  var alert=Box(reason,"#FFF1EB",9,13);
  body.Children.Add(M(alert,0,12));
  var location=T("",13,grey);
  body.Children.Add(M(location,0,16));
  var toggle=B("Pause",()=>{if(job.Busy||job.State=="Queued")Pause(new[]{job});else Resume(new[]{job});Save();RefreshRows();},true);
  var open=B("Open folder",()=>Reveal(job));var prefsButton=B("Download settings",()=>DownloadOptions(job));
  var relocate=B("Move transfer…",()=>MoveTransfer(job));
  var actions=new WrapPanel();foreach(var button in new[]{toggle,relocate,open,prefsButton})actions.Children.Add(M(button,0,0,9,8));
  body.Children.Add(M(actions,0,20));
  var source=new TextBox{Text=job.Url,IsReadOnly=true};
  body.Children.Add(new Expander{Header="File name and source link",Content=Stack(Note(Path.GetFileName(job.PathName)),source)});
  detailCard=Box(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},white,14,24);
  detailCard.BorderThickness=new Thickness(1);detailCard.BorderBrush=C(line);
  detailsLayer.Children.Add(detailCard);detailsLayer.Visibility=Visibility.Visible;Fade(detailCard);
  Action paint=()=>{
   if(!jobs.Contains(job)){HideDetails();return;}
   bool done=job.State=="Finished",failed=job.State=="Failed";
   var filename=TransferTitle(job);
   name.Text=filename;
   name.ToolTip=job.PathName;
   string dir=job.IsTorrent?job.TorrentFolder:Path.GetDirectoryName(job.PathName);
   location.Text="Save folder    "+dir;location.ToolTip=dir;
   badge.Text=job.State;badge.Foreground=C(failed?"#AD4129":done||job.Busy?accent:grey);
   overall.Value=done?100:job.Size>0?Math.Min(100,100.0*job.Done/job.Size):0;
   overall.IsIndeterminate=job.Busy&&job.Size<=0;
   overall.Visibility=job.Size>0||job.Busy?Visibility.Visible:Visibility.Collapsed;
   percent.Text=done?"100%":job.Size>0?overall.Value.ToString("0.##")+"%":job.Done>0?"Partial download":"No data received";
   amount.Text=Format(job.Done)+(job.Size>0?" of "+Format(job.Size):" saved");
   metrics.Visibility=job.Busy?Visibility.Visible:Visibility.Collapsed;
   speed.Text=Format(job.Rate)+"/s";
   eta.Text=job.Rate>0&&job.Size>job.Done?TimeSpan.FromSeconds(Math.Ceiling(Math.Min(31536000,(job.Size-job.Done)/(double)job.Rate))).ToString("c"):"Estimating…";
   connections.Text=job.IsTorrent?job.Active.ToString():job.Active+" of "+job.Parts;
   alert.Visibility=failed?Visibility.Visible:Visibility.Collapsed;
   reason.Text=job.Error.Contains("web page")?"The site returned a web page. Try a fresh download link or choose Keep in browser if the site requires sign-in.":job.Error;
   toggle.Content=job.State=="Pausing"?"Pausing…":job.Busy||job.State=="Queued"?"Pause":failed&&job.Done==0?"Retry":"Resume";
   relocate.Visibility=!done&&!job.IsTorrent&&!job.Busy&&job.State!="Queued"?Visibility.Visible:Visibility.Collapsed;
   toggle.Visibility=done?Visibility.Collapsed:Visibility.Visible;toggle.IsEnabled=job.State!="Pausing"&&!(job.Busy&&job.Stop);
  };
  detailTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};detailTimer.Tick+=(s,e)=>paint();paint();detailTimer.Start();
 }
 void DownloadOptions(Transfer job) {
  if(job==null)return;
  StackPanel body;var dialog=Dialog("Download settings",out body);
  body.Children.Add(Note(TransferTitle(job)));
  var priority=new ComboBox{ItemsSource=levels,SelectedIndex=Math.Max(0,Math.Min(2,job.Priority)),Padding=new Thickness(7),MinHeight=36};
  body.Children.Add(M(T("Priority",13,dark,true),0,5,0,6));body.Children.Add(M(priority,0,0,0,12));
  var limit=Input(body,"Speed limit (KiB/s)",job.SpeedLimit.ToString());
  body.Children.Add(Note("Use -1 for global limit, or 0 for unlimited. Torrent speed changes apply the next time the transfer starts."));
  var scheduled=new CheckBox{Content="Schedule a start (queued or paused downloads)",IsChecked=job.Due>DateTime.Now,IsEnabled=!job.Busy&&job.State!="Finished"};
  body.Children.Add(M(scheduled,0,5,0,8));
  var when=new TextBox{Text=(job.Due>DateTime.Now?job.Due:DateTime.Now.AddHours(1)).ToString("yyyy-MM-dd HH:mm"),IsEnabled=scheduled.IsEnabled&&scheduled.IsChecked==true};body.Children.Add(when);
  scheduled.Checked+=(s,e)=>when.IsEnabled=true;scheduled.Unchecked+=(s,e)=>when.IsEnabled=false;
  var shutdown=new CheckBox{Content="Shut down PC after all queued downloads finish (one time)",IsChecked=shutdownArmed};body.Children.Add(M(shutdown,0,17,0,5));body.Children.Add(Note("A 60-second cancelable countdown starts only when the armed queue succeeds. Default: off."));
  Actions(body,B("Cancel",dialog.Close),B("Save changes",()=>{
   int speed;DateTime due=DateTime.MinValue;
   if(!Int32.TryParse(limit.Text,out speed)||speed< -1||speed>1000000)throw new Exception("Enter a speed between -1 and 1000000 KiB/s.");
   if(scheduled.IsEnabled&&scheduled.IsChecked==true&&(!DateTime.TryParse(when.Text,out due)||due<=DateTime.Now))throw new Exception("Choose a future local date and time.");
   job.Priority=priority.SelectedIndex;job.SpeedLimit=speed;
   if(scheduled.IsEnabled){job.Due=due;if(scheduled.IsChecked==true)job.State="Queued";}
   if(shutdown.IsChecked==true&&!shutdownArmed)ArmShutdown();else if(shutdown.IsChecked!=true&&shutdownArmed)CancelShutdown();
   dirty=true;Save();RefreshRows();dialog.Close();
  },true));dialog.ShowDialog();
 }
}

