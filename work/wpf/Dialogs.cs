using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
public partial class WillDM{
 Window Dialog(string name,out StackPanel body){
 var d=new Window{Owner=this,ShowInTaskbar=false,Title="WillDM   /   "+name,Icon=Logo(),Width=590,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,FontFamily=FontFamily,FontSize=14,UseLayoutRounding=true,Background=C(white),MaxHeight=SystemParameters.WorkArea.Height};
 body=Stack(M(T(name,24,dark,true),0,0,0,18));body.Margin=new Thickness(28);
 d.Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};d.Loaded+=(s,e)=>Fade(bodyFor(d));return d;}
 static UIElement bodyFor(Window d){return (UIElement)d.Content;}
 static TextBlock Note(string v){var t=T(v,13,grey);t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;return M(t,0,5,0,12);}
 static TextBox Input(StackPanel p,string label,string text=""){p.Children.Add(M(T(label,13,dark,true),0,6,0,7));var x=new TextBox{Text=text};p.Children.Add(M(x,0,0,0,10));return x;}
 static TextBox Folder(StackPanel p,string v){var x=new TextBox{Text=v,VerticalContentAlignment=VerticalAlignment.Center};var pick=B("Browse",()=>{using(var f=new System.Windows.Forms.FolderBrowserDialog{SelectedPath=x.Text})if(f.ShowDialog()==System.Windows.Forms.DialogResult.OK)x.Text=f.SelectedPath;});p.Children.Add(M(T("Save to",13,dark,true),0,9,0,7));p.Children.Add(M(Pair(x,M(pick,9)),0,0,0,11));return x;}
 static void Actions(StackPanel p,params Button[] b){var row=Row();foreach(var x in b)row.Children.Add(M(x,9));row.HorizontalAlignment=HorizontalAlignment.Right;p.Children.Add(M(row,0,19));}
 void Settings(){
 StackPanel p;var d=Dialog("Settings",out p);var x=Folder(p,folder);var n=Input(p,"Simultaneous direct downloads   ·   1–10",slots.ToString());var speed=Input(p,"Speed limit per file   ·   KiB/s",cap.ToString());p.Children.Add(Note("Use 0 for unlimited speed. Priority applies when a slot opens."));
 var sort=new CheckBox{IsChecked=organize,Content="Organize downloads in folders by file type"};p.Children.Add(M(sort,0,3,0,12));
 var show=new CheckBox{IsChecked=previews,Content="Show download details inside the main window when a file starts"};p.Children.Add(M(show,0,3,0,18));
 var power=new CheckBox{IsChecked=shutdownArmed,Content="Shut down PC after queued downloads finish (one time)"};p.Children.Add(M(power,0,0,0,7));p.Children.Add(Note("Optional. A 60-second cancelable countdown begins when the queue finishes successfully."));
 p.Children.Add(T("Chrome and Brave",15,dark,true));p.Children.Add(Note("Load the extension in Chrome or Brave. WillDM catches explicit file links before the browser starts and handles other downloads when the browser permits it. To avoid the browser save dialog for generated links, turn off Ask where to save each file before downloading in your browser settings."));p.Children.Add(B("Open extension folder",()=>Open(Path.Combine(root,"Chrome"))));p.Children.Add(Note("Closing WillDM keeps it running in the notification area. Right-click its tray icon to exit."));
 Actions(p,B("Cancel",d.Close),B("Save changes",()=>{int a,b;if(!int.TryParse(n.Text,out a)||a<1||a>10||!int.TryParse(speed.Text,out b)||b<0||b>1000000)throw new Exception("Enter 1–10 downloads and a speed from 0 to 1,000,000.");var f=ValidateFolder(x.Text);File.WriteAllLines(prefs,new[]{f,a.ToString(),b.ToString(),show.IsChecked.ToString(),sort.IsChecked.ToString()});folder=f;slots=a;cap=b;previews=show.IsChecked==true;organize=sort.IsChecked==true;if(power.IsChecked==true&&!shutdownArmed)ArmShutdown();else if(power.IsChecked!=true&&shutdownArmed)CancelShutdown();dirty=true;d.Close();},true));d.ShowDialog();}
 static string ValidateFolder(string f){if(!Path.IsPathRooted(f))throw new Exception("Choose a full destination path.");return Directory.CreateDirectory(f).FullName;}
 void Add(bool video){
 StackPanel p;var d=Dialog(video?"Video link":"Add downloads",out p);string clip="";try{clip=Clipboard.GetText().Trim();}catch{}
 var x=Input(p,video?"YouTube or supported video URL":"File URLs   ·   one per line",Regex.IsMatch(clip,"^https?://")?clip:"");if(!video){x.AcceptsReturn=true;x.Height=105;x.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;}
 var path=Folder(p,folder);
 var later=new CheckBox{Content="Schedule start"};var when=new TextBox{Text=DateTime.Now.AddHours(1).ToString("yyyy-MM-dd HH:mm"),Width=225,IsEnabled=false};if(!video){p.Children.Add(Pair(later,when));later.VerticalAlignment=VerticalAlignment.Center;later.Checked+=(s,e)=>when.IsEnabled=true;later.Unchecked+=(s,e)=>when.IsEnabled=false;}
 var go=B(video?"Show qualities":"Add to queue",()=>{
 var links=x.Text.Split('\n').Select(a=>a.Trim()).Where(a=>a!="").ToArray();
 if(links.Length==0||links.Any(a=>{Uri u;return !Uri.TryCreate(a,UriKind.Absolute,out u)||(u.Scheme!="http"&&u.Scheme!="https")||u.UserInfo!="";}))throw new Exception("Enter a valid HTTP or HTTPS link.");
 DateTime due=DateTime.MinValue;if(later.IsChecked==true&&!DateTime.TryParse(when.Text,out due))throw new Exception("Enter a date and time.");
 string target=ValidateFolder(path.Text);bool custom=!DownloadFolders.SamePath(target,folder);if(video){d.Close();Video(links[0],custom?target:null);return;}
 string before=folder;try{folder=target;foreach(var link in links)Enqueue(link,due,"",-1,custom);}finally{folder=before;}
 filter=0;search.Clear();Save();RefreshRows();d.Close();},true);go.IsDefault=video;Actions(p,B("Cancel",d.Close),go);d.Loaded+=(s,e)=>{x.Focus();x.SelectAll();};d.ShowDialog();}
 void Open(string dir){Directory.CreateDirectory(dir);Process.Start("explorer.exe",Quote(dir));}
 void Reveal(Transfer j){if(j!=null&&j.IsTorrent){Open(j.TorrentFolder);return;}if(j!=null&&File.Exists(j.PathName))Process.Start("explorer.exe","/select,"+Quote(j.PathName));else Open(j==null?folder:Path.GetDirectoryName(j.PathName));}
 void Details(){var j=Selected().FirstOrDefault();if(j!=null)ShowTransfer(j);}
 class UniformGridEx:System.Windows.Controls.Primitives.UniformGrid{public UniformGridEx(){Rows=1;}}
 async void Video(string link,string destination=null){
 string target=destination??DownloadFolders.Destination(folder,"video.mp4",organize);StackPanel p;var d=Dialog("Choose video quality",out p);d.Width=710;
 var note=Note("Checking available video and audio streams…");p.Children.Add(note);var bar=new ProgressBar{IsIndeterminate=true,Height=5};p.Children.Add(bar);
 var audioPicker=new ComboBox{MinHeight=40,Padding=new Thickness(8),IsEnabled=false};
 p.Children.Add(M(T("Audio language",14,dark,true),0,15,0,7));p.Children.Add(audioPicker);
 var languageNote=Note("Select the soundtrack before choosing a resolution.");p.Children.Add(languageNote);
 var list=new ListBox{Height=300,Visibility=Visibility.Collapsed,BorderThickness=new Thickness(0)};p.Children.Add(list);
 string metadata=null;var go=B("Download",()=>{var item=list.SelectedItem as ListBoxItem;if(item!=null&&metadata!=null){RunMedia(link,target,(string)item.Tag,metadata);d.Close();}},true);go.IsEnabled=false;Actions(p,B("Cancel",d.Close),go);
 list.SelectionChanged+=(s,e)=>go.IsEnabled=list.SelectedItem!=null&&audioPicker.SelectedItem!=null;
 audioPicker.SelectionChanged+=(s,e)=>{
  list.Items.Clear();go.IsEnabled=false;var track=audioPicker.SelectedItem as AudioChoice;if(track==null)return;
  foreach(var v in track.Formats){
   var bytes=v.filesize??v.filesize_approx;
   string resolution=v.height.HasValue?(v.height+"p"+(v.width.HasValue?"    "+v.width+" × "+v.height:"")):"Source quality";
   var label=Row(T(resolution,14,dark,true),M(T((v.ext??"").ToUpperInvariant()+(v.fps.HasValue?"    "+Math.Round(v.fps.Value)+" fps":""),13,grey),16),M(T(v.Selector.Contains("+")?"Merge audio":v.acodec=="none"?"Silent":"Audio included",12,accent),14));
   list.Items.Add(new ListBoxItem{Tag=v.Selector,Content=M(Pair(label,T(bytes.HasValue?Format((long)bytes.Value):"—",13,grey)),10,11,12,11)});
  }
  list.Visibility=Visibility.Visible;list.SelectedIndex=Math.Max(0,track.Formats.FindIndex(v=>v.height<=1080&&v.ext=="mp4"));
  if(list.SelectedItem!=null)list.ScrollIntoView(list.SelectedItem);
 };
 RestoreWindow();d.Show();d.Activate();
 try{using(var proc=Helper("yt-dlp.exe",Probe(link),tools)){proc.Start();d.Closed+=(s,e)=>{try{if(!proc.HasExited)proc.Kill();}catch{}};
 var output=proc.StandardOutput.ReadToEndAsync();var errors=proc.StandardError.ReadToEndAsync();bool finished=await Task.Run(()=>{if(proc.WaitForExit(45000))return true;try{proc.Kill();}catch{}return false;});if(!d.IsVisible)return;if(!finished)throw new TimeoutException("Video lookup timed out. Close and try again.");
 if(proc.ExitCode!=0)throw new Exception(await errors);metadata=await output;var choices=MetadataAudioFormats(metadata);if(choices.Count==0)throw new Exception("No unprotected video formats found.");
 note.Text="Choose an audio language and video format. Sizes are estimates.";audioPicker.ItemsSource=choices;audioPicker.IsEnabled=true;audioPicker.SelectedIndex=DefaultAudioIndex(choices);
 languageNote.Text=audioPicker.SelectedIndex>=0&&choices[audioPicker.SelectedIndex].Rank==3?"Original soundtrack selected by default.":"Choose another language if your preferred track is available.";
 if(audioPicker.SelectedIndex<0)languageNote.Text="Several tracks are available. Select the language you want to continue.";
 }}
 catch(Exception ex){note.Text=ex.Message;}finally{bar.Visibility=Visibility.Collapsed;}}
 void Torrent(string initial){ShowTorrentPicker(initial);}
 void RunMedia(string link,string target,string selector,string metadata=null){
 Directory.CreateDirectory(target);bool torrent=selector==null;StackPanel p;var d=Dialog(torrent?"Torrent transfer":"Video download",out p);
 var title=T("Connecting…",16,accent,true);p.Children.Add(title);
 var bar=new ProgressBar{IsIndeterminate=true,Height=8,Foreground=C(accent)};p.Children.Add(M(bar,0,15,0,15));
 var log=new TextBox{Height=146,TextWrapping=TextWrapping.Wrap,IsReadOnly=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};p.Children.Add(log);
 Process current=null;IntPtr group=IntPtr.Zero;bool stopped=false;bool tracked=false;
 Action stop=()=>{if(current==null||current.HasExited)return;stopped=true;if(group==IntPtr.Zero||!TerminateJobObject(group,1))current.Kill();};
 Button toggle=null;Action start=null;
 start=async()=>{string infoPath=null;try{
 if(!torrent){if(String.IsNullOrWhiteSpace(metadata))throw new InvalidOperationException("Refresh the video qualities first.");infoPath=Path.Combine(root,"video-"+Guid.NewGuid().ToString("N")+".info.json");File.WriteAllText(infoPath,metadata,new System.Text.UTF8Encoding(false));}
 var proc=torrent?Helper("aria2c.exe",TorrentArgs(link,target),tools):Movie(infoPath,selector,target);
 string saved=null;stopped=false;title.Text="Connecting…";bar.IsIndeterminate=true;toggle.Content=torrent?"Pause":"Stop";
 DataReceivedEventHandler lineHandler=(s,e)=>{if(String.IsNullOrWhiteSpace(e.Data))return;Dispatcher.BeginInvoke(new Action(()=>{
 if(!d.IsVisible||current!=proc)return;var text=e.Data;var percent=Regex.Match(text,@"(\d+)(?:\.\d+)?%");
 if(percent.Success){bar.IsIndeterminate=false;bar.Value=Math.Min(100,int.Parse(percent.Groups[1].Value));title.Text=text.Trim();}
 else if(text.Length<2048){if(Path.IsPathRooted(text)&&File.Exists(text))saved=text;if(log.Text.Length>14000)log.Clear();log.AppendText(text+"\r\n");log.ScrollToEnd();}
 }));};
 proc.OutputDataReceived+=lineHandler;proc.ErrorDataReceived+=lineHandler;proc.Start();current=proc;activeMedia++;tracked=true;group=CreateJobObject(IntPtr.Zero,null);if(group!=IntPtr.Zero&&!AssignProcessToJobObject(group,proc.Handle)){CloseHandle(group);group=IntPtr.Zero;}
 proc.BeginOutputReadLine();proc.BeginErrorReadLine();await Task.Run(()=>proc.WaitForExit());await Dispatcher.Yield(DispatcherPriority.Background);
 bool ok=proc.ExitCode==0&&!stopped;if(ok)completedMedia++;else failedMedia++;bar.IsIndeterminate=false;if(ok)bar.Value=100;title.Text=ok?"Download complete":stopped?"Transfer stopped":"Transfer failed";toggle.Content=torrent?"Resume":stopped?"Resume":"Refresh qualities";toggle.IsEnabled=!ok;
 if(ok&&!torrent&&saved!=null&&!jobs.Any(j=>j.PathName==saved)){long bytes=new FileInfo(saved).Length;jobs.Add(new Transfer{Url=link,PathName=saved,Done=bytes,Size=bytes,State="Finished"});Save();RefreshRows();}
 }catch(Exception ex){log.Text=ex.Message;title.Text="Transfer failed";toggle.Content="Retry";}finally{if(infoPath!=null)try{File.Delete(infoPath);}catch(IOException){}if(tracked){activeMedia--;tracked=false;}if(group!=IntPtr.Zero)CloseHandle(group);group=IntPtr.Zero;if(current!=null)current.Dispose();current=null;}};
 toggle=B("Stop",()=>{if(current!=null)stop();else if(!torrent&&!stopped){d.Close();Video(link,target);}else start();},true);Actions(p,B("Open folder",()=>Open(target)),toggle);d.Closing+=(s,e)=>stop();d.Show();start();}
}



