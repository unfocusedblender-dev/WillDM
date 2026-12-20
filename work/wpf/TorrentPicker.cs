using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;
public partial class WillDM {
 async Task<string> CaptureTorrentProcess(string args,string dir,Action<Process> active) {
  using(var process=Helper("aria2c.exe",args,dir)){
   process.Start();active(process);
   var output=process.StandardOutput.ReadToEndAsync();var errors=process.StandardError.ReadToEndAsync();
   await Task.Run(()=>process.WaitForExit());string text=await output;
   if(process.ExitCode!=0)throw new IOException("Could not read torrent metadata. "+(await errors).Trim());
   active(null);return text;
  }
 }
 void ShowTorrentPicker(string initial) {
  StackPanel p;var d=Dialog("Add torrent",out p);d.Width=720;
  var src=Input(p,"Magnet link or local .torrent file",initial);
  var path=Folder(p,Path.Combine(folder,"Torrents"));
  var hint=Note("Load torrent files, then choose exactly which ones to download.");p.Children.Add(hint);
  var results=new StackPanel();p.Children.Add(results);
  var list=new ListBox{Height=230,BorderBrush=C(line),BorderThickness=new Thickness(1),Visibility=Visibility.Collapsed};
  var selection=new List<Tuple<TorrentEntry,CheckBox>>();
  var summary=T("",13,grey);
  var change=B("Select all",()=>{foreach(var item in selection)item.Item2.IsChecked=true;});
  var none=B("Select none",()=>{foreach(var item in selection)item.Item2.IsChecked=false;});
  results.Children.Add(list);results.Children.Add(M(Pair(summary,Row(change,M(none,7))),0,10));results.Visibility=Visibility.Collapsed;
  Process probe=null;bool loading=false,closed=false;TorrentInfo info=null;string metadata=null,loadedSource=null;
  var start=B("Start torrent",()=>{
   if(info==null||src.Text.Trim()!=loadedSource)throw new Exception("Load the file list first.");
   var selected=selection.Where(x=>x.Item2.IsChecked==true).Select(x=>x.Item1).ToList();
   if(selected.Count==0)throw new Exception("Choose at least one file.");
   string dest=ValidateFolder(path.Text);
   if(jobs.Any(j=>j.IsTorrent&&String.Equals(j.TorrentHash,info.Hash,StringComparison.OrdinalIgnoreCase)&&String.Equals(j.TorrentFolder,dest,StringComparison.OrdinalIgnoreCase)))throw new Exception("This torrent is already in the dashboard for that folder.");
   string display=Transfer.SafeName(info.Name);if(String.IsNullOrWhiteSpace(display))display="Torrent "+info.Hash.Substring(0,8);
   var jnew=new Transfer{Url=loadedSource.StartsWith("magnet:",StringComparison.OrdinalIgnoreCase)?loadedSource:new Uri(metadata).AbsoluteUri,
    PathName=Path.Combine(dest,display),TorrentName=display,TorrentFolder=dest,TorrentFile=metadata,TorrentHash=info.Hash,TorrentSelection=String.Join(",",selected.Select(x=>x.Index)),Size=selected.Sum(x=>x.Size)};
   jobs.Add(jnew);Save();filter=0;search.Clear();dirty=true;RefreshRows();d.Close();
  },true);start.IsEnabled=false;
  Action update=()=>{
   var chosen=selection.Where(x=>x.Item2.IsChecked==true).ToList();
   summary.Text=chosen.Count+" of "+selection.Count+" selected  ·  "+Format(chosen.Sum(x=>x.Item1.Size));
   start.IsEnabled=info!=null&&!loading&&chosen.Count>0&&loadedSource==src.Text.Trim();
  };
  Button inspect=null,browse=null;
  Func<Task> load=async()=>{
   if(loading)return;string source=src.Text.Trim();
   if(!ValidTorrentSource(source)){hint.Text="Enter a valid BitTorrent v1 magnet link or choose a torrent file.";return;}
   loading=true;info=null;selection.Clear();list.Items.Clear();results.Visibility=Visibility.Collapsed;start.IsEnabled=false;inspect.IsEnabled=false;browse.IsEnabled=false;src.IsEnabled=false;
   hint.Text=source.StartsWith("magnet:",StringComparison.OrdinalIgnoreCase)?"Retrieving metadata from peers. This may take a moment…":"Reading torrent file…";
   try{
    string storage=Directory.CreateDirectory(Path.Combine(root,"Torrent metadata",Guid.NewGuid().ToString("N"))).FullName;
    if(source.StartsWith("magnet:",StringComparison.OrdinalIgnoreCase)){
     await CaptureTorrentProcess("--no-conf=true --bt-metadata-only=true --bt-save-metadata=true --bt-stop-timeout=120 --seed-time=0 --dir="+Quote(storage)+" "+Quote(source),storage,x=>probe=x);
     metadata=Directory.GetFiles(storage,"*.torrent").FirstOrDefault();if(metadata==null)throw new IOException("Peers did not supply metadata.");
    }else{metadata=Path.Combine(storage,"source.torrent");File.Copy(source,metadata);}
    if(closed)return;
    var output=await CaptureTorrentProcess("--no-conf=true --show-files=true "+Quote(metadata),storage,x=>probe=x);
    if(closed)return;
    info=TorrentInfo.Parse(output);loadedSource=source;
    foreach(var file in info.Files){
     var check=new CheckBox{IsChecked=true,VerticalAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Stretch,Content=Pair(T(file.Name,14,dark),M(T(Format(file.Size),13,grey),10))};
     check.Checked+=(s,e)=>update();check.Unchecked+=(s,e)=>update();
     selection.Add(Tuple.Create(file,check));list.Items.Add(new ListBoxItem{Content=M(check,8,8,8,8)});
    }
    list.Visibility=Visibility.Visible;results.Visibility=Visibility.Visible;hint.Text=info.Name+" — choose files to download.";
   }catch(Exception ex){if(!closed)hint.Text=ex.Message;}
   finally{loading=false;probe=null;if(!closed){inspect.IsEnabled=browse.IsEnabled=src.IsEnabled=true;update();}}
  };
  browse=B("Choose torrent file",()=>{var picker=new Microsoft.Win32.OpenFileDialog{Filter="Torrent files|*.torrent"};if(picker.ShowDialog(d)==true){src.Text=picker.FileName;var ignored=load();}});
  inspect=B("Load files",()=>{var ignored=load();});p.Children.Insert(3,M(Row(browse,M(inspect,10)),0,0,0,10));
  src.TextChanged+=(s,e)=>{if(loadedSource!=src.Text.Trim()){info=null;results.Visibility=Visibility.Collapsed;start.IsEnabled=false;}};
  p.Children.Add(Note("Peers can see your IP address and receive pieces during transfer. Only download files you have permission to share."));
  Actions(p,B("Cancel",d.Close),start);
  d.Closed+=(s,e)=>{closed=true;if(probe!=null)try{if(!probe.HasExited)probe.Kill();}catch(InvalidOperationException){}};
  d.Loaded+=(s,e)=>{if(ValidTorrentSource(src.Text.Trim())){var ignored=load();}};
  d.ShowDialog();
 }
}
