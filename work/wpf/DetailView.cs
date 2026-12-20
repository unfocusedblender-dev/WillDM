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
 string TransferTitle(Transfer job){return job.IsTorrent?job.TorrentName:Path.GetFileName(job.PathName);}
 void ShowTransfer(Transfer job) {
  if(job==null||detailsLayer==null)return;
  HideDetails();currentDetail=job;
  var body=new StackPanel();
  var back=B("Back to downloads",HideDetails,false,"M15 5 L8 12 15 19");
  var top=Pair(T("Download details",23,dark,true),back);body.Children.Add(M(top,0,0,0,22));
  var name=T(TransferTitle(job),22,dark,true);name.TextWrapping=TextWrapping.Wrap;
  body.Children.Add(name);
  var location=Note(job.IsTorrent?job.TorrentFolder:job.PathName);body.Children.Add(location);
  var summary=T("",18,accent,true);body.Children.Add(M(summary,0,8,0,9));
  var overall=new ProgressBar{Height=12,Foreground=C(accent),Maximum=100};body.Children.Add(overall);
  var bars=new UniformGridEx();body.Children.Add(M(bars,0,15,0,9));
  var desc=Note("");body.Children.Add(desc);
  var box=new TextBox{Text=job.Url,IsReadOnly=true};body.Children.Add(M(T("Source",13,dark,true),0,15,0,6));body.Children.Add(box);
  var toggle=B("Pause",()=>{if(job.Busy||job.State=="Queued")Pause(new[]{job});else Resume(new[]{job});Save();RefreshRows();},true);
  var open=B("Open folder",()=>Reveal(job));var prefsButton=B("Download settings",()=>DownloadOptions(job));
  var actions=new WrapPanel();foreach(var button in new[]{toggle,open,prefsButton,B("Back to list",HideDetails)})actions.Children.Add(M(button,0,0,9,8));
  body.Children.Add(M(actions,0,20));
  detailCard=Box(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},white,14,24);
  detailCard.BorderThickness=new Thickness(1);detailCard.BorderBrush=C(line);
  detailsLayer.Children.Add(detailCard);detailsLayer.Visibility=Visibility.Visible;Fade(detailCard);
  Action paint=()=>{
   if(!jobs.Contains(job)){HideDetails();return;}
   bool done=job.State=="Finished";int count=job.IsTorrent?1:Math.Max(1,Math.Min(job.Received.Length,job.Parts));
   summary.Text=job.State+"   ·   "+Format(job.Done)+" / "+Format(job.Size)+"   ·   "+Format(job.Rate)+"/s";
   overall.Value=done?100:job.Size>0?Math.Min(100,100.0*job.Done/job.Size):0;
   bars.Visibility=job.IsTorrent?Visibility.Collapsed:Visibility.Visible;
   if(bars.Children.Count!=count){bars.Children.Clear();for(int i=0;i<count;i++)bars.Children.Add(new ProgressBar{Height=8,Margin=new Thickness(2),Foreground=C(accent)});}
   if(!job.IsTorrent){for(int i=0;i<count;i++){long size=i==count-1?job.Size-job.Size/count*i:job.Size/count;((ProgressBar)bars.Children[i]).Value=done?100:size>0?Math.Min(100,100.0*job.Received[i]/size):0;}}
   desc.Text=job.State=="Failed"&&!String.IsNullOrEmpty(job.Error)?job.Error:job.IsTorrent?job.Active+" peers   ·   "+job.TorrentStatus:count+" parts   ·   "+job.Active+" active connections"+(job.Rate>0&&job.Size>job.Done?"   ·   "+Math.Ceiling((job.Size-job.Done)/(double)job.Rate)+" s left":"");
   toggle.Content=job.State=="Pausing"?"Pausing…":job.Busy||job.State=="Queued"?"Pause":"Resume";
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
