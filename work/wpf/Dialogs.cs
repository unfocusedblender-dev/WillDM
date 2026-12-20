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
 var d=new Window{Owner=this,Title="WillDM   /   "+name,Icon=Logo(),Width=590,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,FontFamily=FontFamily,FontSize=14,UseLayoutRounding=true,Background=C(white),MaxHeight=SystemParameters.WorkArea.Height};
 body=Stack(M(T(name,24,dark,true),0,0,0,18));body.Margin=new Thickness(28);
 d.Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};d.Loaded+=(s,e)=>Fade(bodyFor(d));return d;}
 static UIElement bodyFor(Window d){return (UIElement)d.Content;}
 static TextBlock Note(string v){var t=T(v,13,grey);t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;return M(t,0,5,0,12);}
 static TextBox Input(StackPanel p,string label,string text=""){p.Children.Add(M(T(label,13,dark,true),0,6,0,7));var x=new TextBox{Text=text};p.Children.Add(M(x,0,0,0,10));return x;}
 static TextBox Folder(StackPanel p,string v){var x=new TextBox{Text=v,VerticalContentAlignment=VerticalAlignment.Center};var pick=B("Browse",()=>{using(var f=new System.Windows.Forms.FolderBrowserDialog{SelectedPath=x.Text})if(f.ShowDialog()==System.Windows.Forms.DialogResult.OK)x.Text=f.SelectedPath;});p.Children.Add(M(T("Save to",13,dark,true),0,9,0,7));p.Children.Add(M(Pair(x,M(pick,9)),0,0,0,11));return x;}
 static void Actions(StackPanel p,params Button[] b){var row=Row();foreach(var x in b)row.Children.Add(M(x,9));row.HorizontalAlignment=HorizontalAlignment.Right;p.Children.Add(M(row,0,19));}
 void Settings(){
 StackPanel p;var d=Dialog("Settings",out p);var x=Folder(p,folder);var n=Input(p,"Simultaneous direct downloads   ·   1–10",slots.ToString());var speed=Input(p,"Speed limit per file   ·   KiB/s",cap.ToString());p.Children.Add(Note("Use 0 for unlimited speed. Priority applies when a slot opens."));
 var show=new CheckBox{IsChecked=previews,Content="Show progress when a file starts"};p.Children.Add(M(show,0,3,0,18));
 p.Children.Add(T("Chrome and Brave",15,dark,true));p.Children.Add(Note("In Extensions, enable Developer mode and choose Load unpacked. Select the folder below."));p.Children.Add(B("Open extension folder",()=>Open(Path.Combine(root,"Chrome"))));
 Actions(p,B("Cancel",d.Close),B("Save changes",()=>{int a,b;if(!int.TryParse(n.Text,out a)||a<1||a>10||!int.TryParse(speed.Text,out b)||b<0||b>1000000)throw new Exception("Enter 1–10 downloads and a speed from 0 to 1,000,000.");var f=ValidateFolder(x.Text);File.WriteAllLines(prefs,new[]{f,a.ToString(),b.ToString(),show.IsChecked.ToString()});folder=f;slots=a;cap=b;previews=show.IsChecked==true;dirty=true;d.Close();},true));d.ShowDialog();}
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
 string target=ValidateFolder(path.Text);if(video){d.Close();Video(links[0],target);return;}
 string before=folder;try{folder=target;foreach(var link in links)Enqueue(link,due);}finally{folder=before;}
 filter=0;search.Clear();Save();RefreshRows();d.Close();},true);go.IsDefault=video;Actions(p,B("Cancel",d.Close),go);d.Loaded+=(s,e)=>{x.Focus();x.SelectAll();};d.ShowDialog();}
 void Open(string dir){Directory.CreateDirectory(dir);Process.Start("explorer.exe",Quote(dir));}
 void Reveal(Transfer j){if(j!=null&&File.Exists(j.PathName))Process.Start("explorer.exe","/select,"+Quote(j.PathName));else Open(j==null?folder:Path.GetDirectoryName(j.PathName));}
 void Details(){var j=Selected().FirstOrDefault();if(j!=null)ShowTransfer(j);}
 void ShowTransfer(Transfer j){
 if(panels.ContainsKey(j)){panels[j].Activate();return;}
 StackPanel p;var d=Dialog("Download details",out p);panels[j]=d;
 p.Children.Add(Note(j.PathName));var src=Input(p,"Source",j.Url);src.IsReadOnly=true;
 var summary=T("",15,dark,true);p.Children.Add(M(summary,0,10,0,12));
 var bars=new UniformGridEx();p.Children.Add(bars);var desc=Note("");p.Children.Add(desc);
 var toggle=B("Pause",()=>{if(j.Busy||j.State=="Queued")Pause(new[]{j});else Resume(new[]{j});Save();RefreshRows();},true);
 var open=B("Folder",()=>{if(j.State=="Failed"){var u=new Uri(j.Url);if(u.Scheme=="http"||u.Scheme=="https")Process.Start(u.AbsoluteUri);}else Reveal(j);});
 var hide=B("Background",d.Close);Actions(p,hide,open,toggle);
 var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
 Action paint=()=>{if(!jobs.Contains(j)){d.Close();return;}int n=Math.Max(1,j.Parts);var done=j.State=="Finished";summary.Text=j.State+"    "+Format(j.Done)+" / "+Format(j.Size)+"     "+Format(j.Rate)+"/s";
 if(bars.Children.Count!=n){bars.Children.Clear();for(int i=0;i<n;i++)bars.Children.Add(new ProgressBar{Margin=new Thickness(2),Height=10,Foreground=C(accent)});}
 for(int i=0;i<n;i++){long size=i==n-1?j.Size-j.Size/n*i:j.Size/n;((ProgressBar)bars.Children[i]).Value=done?100:size>0?100.0*j.Received[i]/size:0;}
 desc.Text=j.Error!=""?j.Error:n+" parts    ·    "+j.Active+" active connections"+(j.Rate>0&&j.Size>j.Done?"    ·    "+Math.Ceiling((j.Size-j.Done)/(double)j.Rate)+" s left":"");toggle.Content=j.Busy||j.State=="Queued"?"Pause":"Resume";toggle.Visibility=done?Visibility.Collapsed:Visibility.Visible;open.Content=j.State=="Failed"?"Open source":"Show folder";hide.Content=done?"Close":"Background";};
 timer.Tick+=(s,e)=>paint();d.Closed+=(s,e)=>{timer.Stop();panels.Remove(j);};paint();d.Show();timer.Start();}
 class UniformGridEx:System.Windows.Controls.Primitives.UniformGrid{public UniformGridEx(){Rows=1;}}
 async void Video(string link,string destination=null){
 string target=destination??folder;StackPanel p;var d=Dialog("Choose video quality",out p);var note=Note("Checking available video and audio streams…");p.Children.Add(note);var bar=new ProgressBar{IsIndeterminate=true,Height=5};p.Children.Add(bar);
 var list=new ListBox{Height=300,Visibility=Visibility.Collapsed,BorderThickness=new Thickness(0)};p.Children.Add(list);
 var go=B("Download",()=>{var item=list.SelectedItem as ListBoxItem;if(item!=null){RunMedia(link,target,(string)item.Tag);d.Close();}},true);go.IsEnabled=false;Actions(p,B("Cancel",d.Close),go);
 if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;d.Show();d.Activate();
 try{using(var proc=Helper("yt-dlp.exe",Probe(link),tools)){proc.Start();d.Closed+=(s,e)=>{try{if(!proc.HasExited)proc.Kill();}catch{}};
 var output=proc.StandardOutput.ReadToEndAsync();var errors=proc.StandardError.ReadToEndAsync();await Task.Run(()=>proc.WaitForExit());if(!d.IsVisible)return;
 if(proc.ExitCode!=0)throw new Exception(await errors);var streams=Formats(await output);if(streams.Count==0)throw new Exception("No video formats found.");
 foreach(var v in streams){var bytes=v.filesize??v.filesize_approx;var label=Row(T(v.height+"p    "+v.width+" × "+v.height,14,dark,true),M(T(v.ext.ToUpperInvariant()+"    "+Math.Round(v.fps??0)+" fps",13,grey),16),M(T(v.Selector.Contains("+")?"Merge audio":v.acodec=="none"?"Silent":"Original",12,accent),14));
 list.Items.Add(new ListBoxItem{Tag=v.Selector,Content=M(Pair(label,T(bytes.HasValue?Format((long)bytes.Value):"—",13,grey)),10,11,12,11)});}
 note.Text="Choose a format. Sizes are estimates.";list.Visibility=Visibility.Visible;list.SelectedIndex=Math.Max(0,streams.FindIndex(v=>v.height<=1080&&v.ext=="mp4"));list.ScrollIntoView(list.SelectedItem);go.IsEnabled=true;}}
 catch(Exception ex){note.Text=ex.Message;}finally{bar.Visibility=Visibility.Collapsed;}}
 void Torrent(string initial){
 StackPanel p;var d=Dialog("Add torrent",out p);var src=Input(p,"Magnet link or local .torrent file",initial);p.Children.Add(B("Choose torrent file",()=>{var picker=new Microsoft.Win32.OpenFileDialog{Filter="Torrent files|*.torrent"};if(picker.ShowDialog(d)==true)src.Text=picker.FileName;}));var path=Folder(p,Path.Combine(folder,"Torrents"));p.Children.Add(Note("Peers can see your IP address and receive pieces during transfer. Seeding stops at completion. Only share files you are authorized to distribute."));Actions(p,B("Cancel",d.Close),B("Start torrent",()=>{string dest=ValidateFolder(path.Text);TorrentArgs(src.Text.Trim(),dest);RunMedia(src.Text.Trim(),dest,null);d.Close();},true));d.ShowDialog();}
 void RunMedia(string link,string target,string selector){
 Directory.CreateDirectory(target);bool torrent=selector==null;StackPanel p;var d=Dialog(torrent?"Torrent transfer":"Video download",out p);
 var title=T("Connecting…",16,accent,true);p.Children.Add(title);
 var bar=new ProgressBar{IsIndeterminate=true,Height=8,Foreground=C(accent)};p.Children.Add(M(bar,0,15,0,15));
 var log=new TextBox{Height=146,TextWrapping=TextWrapping.Wrap,IsReadOnly=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};p.Children.Add(log);
 Process current=null;IntPtr group=IntPtr.Zero;bool stopped=false;
 Action stop=()=>{if(current==null||current.HasExited)return;stopped=true;if(group==IntPtr.Zero||!TerminateJobObject(group,1))current.Kill();};
 Button toggle=null;Action start=null;
 start=async()=>{try{
 var proc=torrent?Helper("aria2c.exe",TorrentArgs(link,target),tools):Movie(link,selector,target);
 string saved=null;stopped=false;title.Text="Connecting…";bar.IsIndeterminate=true;toggle.Content=torrent?"Pause":"Stop";
 DataReceivedEventHandler lineHandler=(s,e)=>{if(String.IsNullOrWhiteSpace(e.Data))return;Dispatcher.BeginInvoke(new Action(()=>{
 if(!d.IsVisible||current!=proc)return;var text=e.Data;var percent=Regex.Match(text,@"(\d+)(?:\.\d+)?%");
 if(percent.Success){bar.IsIndeterminate=false;bar.Value=Math.Min(100,int.Parse(percent.Groups[1].Value));title.Text=text.Trim();}
 else if(text.Length<2048){if(Path.IsPathRooted(text)&&File.Exists(text))saved=text;if(log.Text.Length>14000)log.Clear();log.AppendText(text+"\r\n");log.ScrollToEnd();}
 }));};
 proc.OutputDataReceived+=lineHandler;proc.ErrorDataReceived+=lineHandler;proc.Start();current=proc;group=CreateJobObject(IntPtr.Zero,null);if(group!=IntPtr.Zero&&!AssignProcessToJobObject(group,proc.Handle)){CloseHandle(group);group=IntPtr.Zero;}
 proc.BeginOutputReadLine();proc.BeginErrorReadLine();await Task.Run(()=>proc.WaitForExit());await Dispatcher.Yield(DispatcherPriority.Background);
 bool ok=proc.ExitCode==0&&!stopped;bar.IsIndeterminate=false;if(ok)bar.Value=100;title.Text=ok?"Download complete":stopped?"Transfer stopped":"Transfer failed";toggle.Content="Resume";toggle.IsEnabled=!ok;
 if(ok&&!torrent&&saved!=null&&!jobs.Any(j=>j.PathName==saved)){long bytes=new FileInfo(saved).Length;jobs.Add(new Transfer{Url=link,PathName=saved,Done=bytes,Size=bytes,State="Finished"});Save();RefreshRows();}
 }catch(Exception ex){log.Text=ex.Message;title.Text="Transfer failed";toggle.Content="Retry";}finally{if(group!=IntPtr.Zero)CloseHandle(group);group=IntPtr.Zero;if(current!=null)current.Dispose();current=null;}};
 toggle=B("Stop",()=>{if(current!=null)stop();else start();},true);Actions(p,B("Open folder",()=>Open(target)),toggle);d.Closing+=(s,e)=>stop();d.Show();start();}
}
