using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

public partial class WillDM {
 bool shutdownArmed;
 DateTime shutdownDeadline=DateTime.MinValue;
 readonly HashSet<Transfer> shutdownJobs=new HashSet<Transfer>();
 int activeMedia;
 int completedMedia;
 int failedMedia;
 int mediaCompletedAtArm,mediaFailedAtArm;
 TextBlock shutdownText;
 Border shutdownBanner;
 static bool Outstanding(Transfer job){return job.Busy||job.State=="Queued"||job.State=="Downloading"||job.State=="Pausing";}
 public static bool ShutdownQueueReady(IEnumerable<Transfer> watched,IEnumerable<Transfer> all,int activeMedia,bool mediaSucceeded){
  var entries=watched.ToArray();
  return activeMedia==0&&(entries.Length>0||mediaSucceeded)&&entries.All(j=>j.State=="Finished"&&!j.Busy)&&!all.Any(Outstanding);
 }
 void ArmShutdown(){
  if(!jobs.Any(Outstanding)&&activeMedia==0){MessageBox.Show("Start or queue a download before enabling automatic shutdown.","WillDM");return;}
  shutdownJobs.Clear();foreach(var job in jobs.Where(Outstanding))shutdownJobs.Add(job);
  mediaCompletedAtArm=completedMedia;mediaFailedAtArm=failedMedia;
  shutdownArmed=true;shutdownDeadline=DateTime.MinValue;UpdateShutdownBanner();
 }
 void CancelShutdown(){shutdownArmed=false;shutdownDeadline=DateTime.MinValue;shutdownJobs.Clear();UpdateShutdownBanner();}
 void UpdateShutdownBanner(){
  if(shutdownBanner==null)return;
  shutdownBanner.Visibility=shutdownArmed?Visibility.Visible:Visibility.Collapsed;
  if(shutdownArmed)shutdownText.Text=shutdownDeadline==DateTime.MinValue?"Automatic shutdown armed · Waiting for all downloads to finish":"PC shuts down in "+Math.Max(0,(int)Math.Ceiling((shutdownDeadline-DateTime.UtcNow).TotalSeconds))+" seconds";
 }
 void CheckShutdown(){
  if(!shutdownArmed||closing)return;
  foreach(var j in jobs.Where(Outstanding))shutdownJobs.Add(j);
  if(shutdownJobs.Any(j=>!jobs.Contains(j)||j.State=="Failed")||failedMedia>mediaFailedAtArm){CancelShutdown();MessageBox.Show("Automatic shutdown canceled because a download failed or was removed.","WillDM");return;}
  bool ready=ShutdownQueueReady(shutdownJobs,jobs,activeMedia,completedMedia>mediaCompletedAtArm);
  if(!ready||torrentDialogOpen||Directory.GetFiles(root,"*.incoming").Length>0){shutdownDeadline=DateTime.MinValue;UpdateShutdownBanner();return;}
  if(shutdownDeadline==DateTime.MinValue){shutdownDeadline=DateTime.UtcNow.AddSeconds(60);if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;Activate();}
  if(DateTime.UtcNow<shutdownDeadline){UpdateShutdownBanner();return;}
  CancelShutdown();Save();
  try{Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),"/s /t 0"){UseShellExecute=false,CreateNoWindow=true});}
  catch(Exception ex){MessageBox.Show("Could not shut down: "+ex.Message,"WillDM");}
 }
 UIElement ShutdownBanner(){
  shutdownText=T("",14,dark,true);shutdownBanner=Box(Pair(shutdownText,B("Cancel shutdown",CancelShutdown)),"#FFF3D6",10,9);shutdownBanner.Visibility=Visibility.Collapsed;return shutdownBanner;
 }
}
