using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

public partial class WillDM {
 bool CanInstallUpdate(Window dialog){
  return !closing&&!shutdownArmed&&!jobs.Any(j=>j.Busy||j.State=="Downloading"||j.State=="Pausing")
   &&activeMedia==0&&!torrentDialogOpen
   &&!OwnedWindows.Cast<Window>().Any(w=>w!=dialog&&w.IsVisible)
   &&!Directory.GetFiles(root,"*.incoming").Any();
 }
 void CheckForUpdates(){
  StackPanel p;
  var dialog=Dialog("Software update",out p);dialog.Width=620;
  var current=T("Installed version  "+ReleaseUpdate.CurrentVersion,14,grey,true);
  p.Children.Add(current);
  var state=M(Note("Checking GitHub for the latest release…"),0,12,0,8);p.Children.Add(state);
  var bar=new ProgressBar{Height=5,IsIndeterminate=true};p.Children.Add(bar);
  var changesTitle=M(T("What's new",16,dark,true),0,18,0,8);
  var changes=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Height=220,
   VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  changesTitle.Visibility=changes.Visibility=Visibility.Collapsed;
  p.Children.Add(changesTitle);p.Children.Add(changes);
  var note=Note("");p.Children.Add(note);
  var view=B("View on GitHub",()=>Process.Start(ReleaseUpdate.ReleasesPage));
  var close=B("Close",dialog.Close);
  var install=B("Download & install",()=>{},true);install.IsEnabled=false;
  Actions(p,view,close,install);
  ReleaseUpdate.Release release=null;
  string package=null;
  bool working=false,checking=true,installing=false;
  dialog.Closing+=(s,e)=>{if(working&&!installing)e.Cancel=true;};
  dialog.Closed+=(s,e)=>{if(!installing&&package!=null)try{File.Delete(package);}catch{}};
  Func<Task> check=async()=>{
   checking=true;install.IsEnabled=false;bar.Visibility=Visibility.Visible;state.Text="Checking GitHub for the latest release…";note.Text="";
   try{
    release=await Task.Run(()=>ReleaseUpdate.Latest());
    if(!dialog.IsVisible)return;
    if(release.Version<=ReleaseUpdate.ParseVersion(ReleaseUpdate.CurrentVersion)){
     state.Text="You're up to date";note.Text="WillDM "+ReleaseUpdate.CurrentVersion+" is the latest available version.";
     install.Content="Check again";install.IsEnabled=true;release=null;
    }else{
     ReleaseUpdate.RequiredAsset(release,"WillDM-Setup.exe");ReleaseUpdate.RequiredAsset(release,"SHA256SUMS.txt");
     state.Text="WillDM "+release.Version+" is available";
     changes.Text=String.IsNullOrWhiteSpace(release.body)?"No release notes were provided.":release.body.Trim();
     changesTitle.Visibility=changes.Visibility=Visibility.Visible;
     note.Text="Review the release notes, then download and install. WillDM will restart when transfers are idle.";
     install.Content="Download & install";install.IsEnabled=true;
    }
   }catch(Exception ex){
    if(!dialog.IsVisible)return;
    release=null;state.Text="Couldn't check for updates";note.Text=ex.Message;
    install.Content="Try again";install.IsEnabled=true;
   }finally{checking=false;bar.Visibility=Visibility.Collapsed;}
  };
  install.Click+=async(s,e)=>{
   if(checking||working)return;
   if(release==null){await check();return;}
   if(!CanInstallUpdate(dialog)){
    note.Text="Finish or pause active downloads, close other dialogs and cancel automatic shutdown before installing.";
    return;
   }
   working=true;install.IsEnabled=close.IsEnabled=false;bar.Visibility=Visibility.Visible;
   try{
    if(package==null){
     package=await Task.Run(()=>ReleaseUpdate.Download(release,Path.Combine(root,"Updates"),
      message=>dialog.Dispatcher.BeginInvoke(new Action(()=>state.Text=message))));
    }
    if(!CanInstallUpdate(dialog)){
     state.Text="Update downloaded and verified";note.Text="A transfer or another dialog is active. When it is idle, select Install & restart.";
     install.Content="Install & restart";return;
    }
    Save();
    Process.Start(new ProcessStartInfo(package,"--from-app "+Process.GetCurrentProcess().Id){UseShellExecute=true});
    installing=true;dialog.Close();ExitForUpdate();
   }catch(Exception ex){
    state.Text="Update could not be installed";note.Text=ex.Message;
    install.Content=package==null?"Try again":"Install & restart";
   }finally{working=false;install.IsEnabled=close.IsEnabled=true;bar.Visibility=Visibility.Collapsed;}
  };
  dialog.Loaded+=async(s,e)=>{await check();};
  dialog.ShowDialog();
 }
}

