using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using System.Windows.Markup;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using P=System.Windows.Shapes.Path;
public partial class WillDM{
 string[] labels={"All downloads","Downloading","Queued","Paused","Finished","Failed","Video","Music","Documents","Archives","Programs"};
 string[] icons={"M3 3 H10 V10 H3 Z M14 3 H21 V10 H14 Z M3 14 H10 V21 H3 Z M14 14 H21 V21 H14 Z","M12 3 V15 M6 10 L12 16 18 10 M3 16 V20 H21 V16","M12 3 A9 9 0 1 1 11.99 3 M12 7 V12 L16 14","M12 3 A9 9 0 1 1 11.99 3 M9 9 V15 M15 9 V15","M12 3 A9 9 0 1 1 11.99 3 M8 12 L11 15 16 9","M12 3 L22 20 H2 Z M12 9 V13 M12 16 V16.3","M3 5 H16 V19 H3 Z M16 10 L22 7 V17 L16 14","M9 17 A3 3 0 1 1 8.99 17 M9 17 V6 L20 3 V15 A3 3 0 1 1 19.99 15 M9 10 L20 7","M5 2 H14 L20 8 V22 H5 Z M14 2 V8 H20 M9 13 H16 M9 17 H14","M2 4 H22 V9 H2 Z M4 9 V20 H20 V9 M10 13 H14","M3 4 H21 V20 H3 Z M3 9 H21 M7 6.5 H8"};
 int filter,slots=2,cap;bool closing,dirty=true,previews=true,organize=true;
 string prefs=Path.Combine(root,"preferences.txt");
 TextBox search=new TextBox{Width=197};TextBlock status=T("",13,grey),heading=T("",28,dark,true),empty=T("",16,grey),sub=T("",13,grey);
 ListBox list=new ListBox{BorderThickness=new Thickness(0),Background=Brushes.White,SelectionMode=SelectionMode.Extended};
 Button[] nav=new Button[11];TextBlock[] counts=new TextBlock[11];Button resume,pause,order;

 string[] levels={"Low","Normal","High"};
 [STAThread]public static void Main(string[] args){
 if(args.Length>0&&args[0]!="--receive"){try{QueueTorrentOpen(args.Length==2&&args[0]=="--open-torrent"?args[1]:args[0]);}catch(Exception ex){MessageBox.Show(ex.Message,"WillDM");return;}}
 using(var mutex=new Mutex(false,"Local\\WillDM_Desktop_v1")){
 if(!mutex.WaitOne(0)){if(args.Length==0)try{using(var signal=EventWaitHandle.OpenExisting(ShowEventName))signal.Set();}catch(WaitHandleCannotBeOpenedException){}return;}
 showRequest=new EventWaitHandle(false,EventResetMode.AutoReset,ShowEventName);
 ServicePointManager.DefaultConnectionLimit=32;ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 var app=App();
 app.Run(new WillDM());}}
 public WillDM(){
 Title="WillDM  |  Download Manager";Icon=Logo();FontFamily=new FontFamily("Segoe UI Variable Text, Segoe UI");FontSize=14;UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
 Width=Math.Min(1290,SystemParameters.WorkArea.Width);Height=Math.Min(814,SystemParameters.WorkArea.Height);MinWidth=870;MinHeight=545;WindowStartupLocation=WindowStartupLocation.CenterScreen;
 Directory.CreateDirectory(root);if(File.Exists(db))using(var f=File.OpenRead(db))jobs=(List<Transfer>)xml.Deserialize(f);
 foreach(var j in jobs)if(j.State=="Downloading"||j.State=="Pausing")j.State=j.IsTorrent?"Paused":File.Exists(j.PathName)?"Finished":"Paused";
 if(File.Exists(prefs))try{var p=File.ReadAllLines(prefs);slots=int.Parse(p[1]);cap=int.Parse(p[2]);previews=bool.Parse(p[3]);folder=p[0];organize=DownloadFolders.Enabled(p);}catch{}
 Shell();RefreshRows();InitializeTray();
 var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};timer.Tick+=(s,e)=>TickQueue();timer.Start();
 Closing+=(s,e)=>{if(movingTransfer){e.Cancel=true;exitRequested=false;return;}if(!exitRequested&&!closing){e.Cancel=true;MinimizeToTray();return;}if(!closing&&(jobs.Any(j=>j.Busy)||activeMedia>0)){var choice=MessageBox.Show("Downloads are running. Keep WillDM running in the background? Choose No to exit and pause the current queue.","WillDM",MessageBoxButton.YesNoCancel,MessageBoxImage.Question);if(choice!=MessageBoxResult.No){e.Cancel=true;exitRequested=false;if(choice==MessageBoxResult.Yes)MinimizeToTray();return;}}CancelShutdown();closing=true;timer.Stop();ReportBrowser();Pause(jobs.Where(x=>x.Busy));var stopLimit=DateTime.UtcNow.AddSeconds(3);while(jobs.Any(j=>j.IsTorrent&&j.Busy)&&DateTime.UtcNow<stopLimit)Thread.Sleep(30);if(jobs.Any(j=>j.IsTorrent&&j.Busy)){closing=false;exitRequested=false;timer.Start();e.Cancel=true;MessageBox.Show("Pausing torrent transfers. Close WillDM again in a moment.");}Save();};
 KeyDown+=(s,e)=>{if(e.Key==Key.Escape&&currentDetail!=null){HideDetails();e.Handled=true;return;}if(Keyboard.Modifiers!=ModifierKeys.Control)return;if(e.Key==Key.F){search.Focus();e.Handled=true;}if(e.Key==Key.N)Add(false);if(e.Key==Key.V&&!search.IsKeyboardFocused){var v=Clipboard.GetText().Trim();if(v.StartsWith("magnet:?"))Torrent(v);else Add(false);e.Handled=true;}};}
 StackPanel welcome;
 void Shell(){
 var rail=new DockPanel{Width=217,Background=C(dark)};
 var brand=M(Row(new Image{Source=Logo(),Width=42,Height=42},M(T("WillDM",24,white,true),12)),23,25,0,23);
 DockPanel.SetDock(brand,Dock.Top);rail.Children.Add(brand);
 var settings=B("Settings",Settings);settings.Content=Row(Vector("M3 6 H8 M12 6 H21 M3 18 H12 M16 18 H21 M10 4 A2 2 0 1 1 9.99 4 M14 16 A2 2 0 1 1 13.99 16",white),M(T("Settings",15,white,true),12));settings.Background=C("#1D3548");settings.BorderThickness=new Thickness(0);settings.HorizontalContentAlignment=HorizontalAlignment.Left;M(settings,14,10,14,18);DockPanel.SetDock(settings,Dock.Bottom);rail.Children.Add(settings);
 var updates=B("Check for updates",CheckForUpdates);updates.Content=Row(Vector("M12 3 V15 M7 10 L12 15 17 10 M4 16 V20 H20 V16",white),M(T("Check for updates",14,white),12));updates.Background=Brushes.Transparent;updates.BorderThickness=new Thickness(0);updates.HorizontalContentAlignment=HorizontalAlignment.Left;M(updates,14,0,14,0);DockPanel.SetDock(updates,Dock.Bottom);rail.Children.Add(updates);
 var links=Stack();for(int i=0;i<labels.Length;i++){int k=i;if(i==0||i==6)links.Children.Add(M(T(i==0?"LIBRARY":"FILE TYPES",11,"#98B4CA",true),26,i==0?4:20,0,10));
 var b=nav[i]=B(labels[i],()=>{HideDetails();filter=k;search.Clear();RefreshRows();Fade(list);});b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.BorderThickness=new Thickness(0);b.Padding=new Thickness(12,10,11,10);links.Children.Add(M(b,12,1,12,1));}
 rail.Children.Add(new ScrollViewer{Content=links,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
 var main=new DockPanel{Margin=new Thickness(26,25,26,17)};
 var buttons=Row(B("Torrent",()=>Torrent(""),false,"M5 15 L11 6 L19 16 Z M12 2 A3 3 0 1 1 11.99 2 M5 15 A3 3 0 1 1 4.99 15 M19 15 A3 3 0 1 1 18.99 15"),M(B("Video link",()=>Add(true),false,icons[6]),9,0,9),B("Add download",()=>Add(false),true,"M12 4 V20 M4 12 H20"));
 var top=Pair(Stack(heading,M(sub,0,4)),buttons);DockPanel.SetDock(top,Dock.Top);main.Children.Add(top);
 var men=new ContextMenu();
 list.PreviewMouseRightButtonDown+=(s,e)=>{
  var row=ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject) as ListBoxItem;
  if(row==null)list.SelectedItems.Clear();
  else if(!row.IsSelected){list.SelectedItems.Clear();row.IsSelected=true;}
 };
 list.ContextMenuOpening+=(s,e)=>{
  BuildCommands(men,false);
  e.Handled=men.Items.Count==0;
 };
 var queueMenu=new ContextMenu();
 var more=B("More  ▾",()=>{BuildCommands(queueMenu,true);queueMenu.IsOpen=true;});
 queueMenu.PlacementTarget=more;
 queueMenu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
 var priority=new ContextMenu();for(int i=2;i>=0;i--){int k=i;var mi=new MenuItem{Header=levels[k]+" priority"};mi.Click+=(s,e)=>{foreach(var j in Selected().Where(x=>x.State!="Finished"))j.Priority=k;Save();RefreshRows();};priority.Items.Add(mi);}
 order=B("Priority  ▾",()=>priority.IsOpen=true);priority.PlacementTarget=order;priority.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
 resume=B("Resume",()=>{Resume(Selected().Where(CanResume));Save();RefreshRows();});pause=B("Pause",()=>{Pause(Selected().Where(CanPause));Save();RefreshRows();});
 var toolsRow=Row(resume,M(pause,7,0,7),order,M(B("Folder",()=>Reveal(Selected().FirstOrDefault()),false,folderIcon),7,0,7),more);
 var hint=M(T("Search files     Ctrl+F",13,grey),13);hint.IsHitTestVisible=false;var field=new Grid();field.Children.Add(search);field.Children.Add(hint);search.TextChanged+=(s,e)=>{hint.Visibility=search.Text==""?Visibility.Visible:Visibility.Collapsed;RefreshRows();};
 var toolsBar=M(Pair(toolsRow,field),0,25,0,17);DockPanel.SetDock(toolsBar,Dock.Top);main.Children.Add(toolsBar);
 SizeChanged+=(s,e)=>{search.Width=ActualWidth<980?135:197;hint.Text=ActualWidth<980?"Search":"Search files    Ctrl+F";rail.Width=ActualWidth<1020?186:217;heading.FontSize=ActualWidth<1020?21:28;};
 var foot=M(Pair(status,Row(CoffeeFooter(),M(T("WillDM   /   "+ReleaseUpdate.CurrentVersion,12,grey,true),12))),1,15);DockPanel.SetDock(foot,Dock.Bottom);main.Children.Add(foot);var powerBanner=(FrameworkElement)ShutdownBanner();DockPanel.SetDock(powerBanner,Dock.Bottom);M(powerBanner,0,8,0,0);main.Children.Add(powerBanner);var support=CreateSupportBanner();DockPanel.SetDock(support,Dock.Bottom);M(support,0,8,0,0);main.Children.Add(support);
 var content=new DockPanel();var header=Columns(new UIElement[]{T("File name",13,grey,true),T("Size",13,grey,true),T("Status",13,grey,true),T("Progress",13,grey,true),T("Priority",13,grey,true)});header.Height=43;var h=Box(header,"#F1F5F8",0);DockPanel.SetDock(h,Dock.Top);content.Children.Add(h);
 ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);list.SelectionChanged+=(s,e)=>Enable();list.MouseDoubleClick+=(s,e)=>Details();list.ContextMenu=men;
 var center=new Grid();center.Children.Add(list);empty.HorizontalAlignment=HorizontalAlignment.Center;empty.TextAlignment=TextAlignment.Center;center.Children.Add(empty);var art=Box(Vector("M12 2 V15 M6 9 L12 15 L18 9 M3 14 V19 Q3 21 5 21 H19 Q21 21 21 19 V14",accent,35),"#DDF6F0",24,20);art.HorizontalAlignment=HorizontalAlignment.Center;welcome=Stack(art,M(T("Ready for your first download",22,dark,true),0,20,0,7),T("Paste a link with Ctrl+V or add one below.",14,grey),M(B("Add download",()=>Add(false),true,"M12 4 V20 M4 12 H20"),0,22));foreach(FrameworkElement c in welcome.Children)c.HorizontalAlignment=HorizontalAlignment.Center;welcome.VerticalAlignment=VerticalAlignment.Center;center.Children.Add(welcome);content.Children.Add(center);
 var card=Box(content,white,14,5);card.BorderThickness=new Thickness(1);card.BorderBrush=C(line);var surface=new Grid();surface.Children.Add(card);detailsLayer=new Grid{Visibility=Visibility.Collapsed,Background=C(pale)};surface.Children.Add(detailsLayer);main.Children.Add(surface);
 var layout=new DockPanel{Background=C("#F9FBFC")};layout.Children.Add(rail);layout.Children.Add(main);Content=layout;}
 static void Fade(UIElement e){e.BeginAnimation(OpacityProperty,new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(165)));}
 static Grid Columns(UIElement[] elements){
 var r=new Grid{Margin=new Thickness(15,0,10,0)};int i=0;foreach(var el in elements){var w=new[]{3.6,1,1.45,1.6,1}[i];r.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w,GridUnitType.Star)});Grid.SetColumn(el,i++);r.Children.Add(el);}return r;}
 Transfer[] Selected(){return list.SelectedItems.Cast<ListBoxItem>().Select(i=>(Transfer)i.Tag).ToArray();}
 static bool CanPause(Transfer job){
  return !job.Stop&&job.Busy&&job.State!="Pausing"||job.State=="Queued";
 }
 static bool CanResume(Transfer job){
  return !job.Busy&&(job.State=="Paused"||job.State=="Failed");
 }
 void AddCommand(ContextMenu menu,string label,string icon,Action action,string color=dark){
  var item=new MenuItem{Header=Row(Vector(icon,color,16),M(T(label,14,color),11))};
  System.Windows.Automation.AutomationProperties.SetName(item,label);
  item.Click+=(sender,args)=>{
   try{action();Save();RefreshRows();}
   catch(Exception error){MessageBox.Show(error.Message,"WillDM");}
  };
  menu.Items.Add(item);
 }
 void BuildCommands(ContextMenu menu,bool includeQueue){
  menu.Items.Clear();
  var selection=includeQueue?new Transfer[0]:Selected();
  var single=selection.Length==1?selection[0]:null;
  const string play="M6 4 L19 12 6 20 Z";
  const string move="M3 5 H10 L13 8 H21 V19 H3 Z M7 14 H17 M14 11 L17 14 14 17";
  const string info="M12 2 A10 10 0 1 1 11.99 2 M12 11 V17 M12 7 V7.5";
  const string gear="M3 7 H8 M12 7 H21 M3 17 H13 M17 17 H21 M10 5 A2 2 0 1 1 9.99 5 M15 15 A2 2 0 1 1 14.99 15";
  if(selection.Any(CanPause))AddCommand(menu,single==null?"Pause selected":"Pause",icons[3],()=>Pause(selection.Where(CanPause)),accent);
  if(selection.Any(CanResume)){
   string label=single==null?"Resume selected":single.State=="Failed"&&single.Done==0?"Retry":"Resume";
   AddCommand(menu,label,play,()=>Resume(selection.Where(CanResume)),accent);
  }
  if(single!=null){
   if(single.State=="Queued"&&single.Due>DateTime.Now)
    AddCommand(menu,"Start now",play,()=>{if(single.State=="Queued")single.Due=DateTime.MinValue;});
   if(single.State=="Finished"&&!single.IsTorrent&&File.Exists(single.PathName))
    AddCommand(menu,"Open file",play,()=>Process.Start(single.PathName),accent);
   if(!single.IsTorrent&&CanResume(single))
    AddCommand(menu,"Move transfer…",move,()=>MoveTransfer(single));
   AddCommand(menu,"Open folder",folderIcon,()=>Reveal(single));
   AddCommand(menu,"Download details",info,()=>ShowTransfer(single));
   if(single.State!="Finished")AddCommand(menu,"Download settings…",gear,()=>DownloadOptions(single));
   Uri link;
   if(Uri.TryCreate(single.Url,UriKind.Absolute,out link)&&(link.Scheme=="http"||link.Scheme=="https"||link.Scheme=="magnet"))
    AddCommand(menu,link.Scheme=="magnet"?"Copy magnet link":"Copy download link","M9 8 H20 V21 H9 Z M5 16 H3 V3 H14 V5",()=>Clipboard.SetText(single.Url));
  }
  if(selection.Length>0&&!selection.Any(j=>j.Busy)){
   if(menu.Items.Count>0)menu.Items.Add(new Separator());
   AddCommand(menu,"Remove from list…","M4 6 H20 M9 6 V3 H15 V6 M6 6 L7 21 H17 L18 6 M10 10 V17 M14 10 V17",()=>{
    if(Selected().SequenceEqual(selection))Remove();
   },"#B23F35");
  }
  if(!includeQueue)return;
  if(videoWindows.Count>0)AddCommand(menu,"Video transfers",icons[6],RestoreVideoTransfers);
  if(jobs.Any(CanPause))AddCommand(menu,"Pause all",icons[3],()=>Pause(jobs.Where(CanPause)));
  if(jobs.Any(j=>j.State=="Paused"))AddCommand(menu,"Resume paused",play,()=>Resume(jobs.Where(j=>j.State=="Paused")));
  if(shutdownArmed||activeMedia>0||jobs.Any(Outstanding))
   AddCommand(menu,shutdownArmed?"Cancel automatic shutdown":"Shut down after queue finishes","M12 2 V12 M7 5 A9 9 0 1 0 17 5",()=>{if(shutdownArmed)CancelShutdown();else ArmShutdown();});
  if(menu.Items.Count==0)AddCommand(menu,"Open downloads folder",folderIcon,()=>Open(folder));
 }

 void Enable(){var a=Selected();resume.IsEnabled=a.Any(CanResume);pause.IsEnabled=a.Any(CanPause);order.IsEnabled=a.Any(j=>j.State!="Finished");}
 bool Match(Transfer j,int i){return i==0||i<6&&(j.State==labels[i]||i==1&&j.State=="Pausing")||i>=6&&new[]{"mp4 mkv avi mov webm","mp3 wav flac m4a ogg","pdf doc docx xlsx txt pptx","zip rar 7z tar gz","exe msi msix"}[i-6].Split(' ').Contains(Path.GetExtension(j.PathName).TrimStart('.').ToLowerInvariant());}
 void RefreshRows(){
 for(int i=0;i<nav.Length;i++){bool on=i==filter;string fg=on?"#77F3CE":"#D1DFEC";nav[i].Background=on?C("#194C50"):Brushes.Transparent;
 nav[i].Content=Pair(Row(Vector(icons[i],fg),M(T(labels[i],14,fg,on),11)),T(jobs.Count(j=>Match(j,i)).ToString(),12,fg));}
 heading.Text=labels[filter];sub.Text=jobs.Count+" files    ·    "+jobs.Count(j=>j.State=="Queued")+" queued    ·    "+jobs.Count(j=>j.State=="Finished")+" finished";
 var visible=jobs.Where(j=>Match(j,filter)&&(TransferTitle(j)).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0).ToList();
 foreach(var item in list.Items.Cast<ListBoxItem>().Where(it=>!visible.Contains((Transfer)it.Tag)).ToArray())list.Items.Remove(item);
 int pos=0;foreach(var j in visible){
 if(pos>=list.Items.Count||((ListBoxItem)list.Items[pos]).Tag!=j)list.Items.Insert(pos,new ListBoxItem{Tag=j});
 var row=(ListBoxItem)list.Items[pos++];string key=j.SuggestedName+j.PathName+j.State+j.Done+" "+j.Rate+" "+j.Priority+j.Error+j.Size+j.Due;
 if(row.Uid==key)continue;row.Uid=key;
 string name=TransferTitle(j),ext=Path.GetExtension(name).TrimStart('.').ToUpperInvariant();bool done=j.State=="Finished",fail=j.State=="Failed";
 var tile=Box(Vector(icons[Enumerable.Range(6,5).FirstOrDefault(i=>Match(j,i))],Match(j,6)?"#7353C5":accent,21),Match(j,6)?"#F0EBFE":"#E1F6F0",10,10);tile.VerticalAlignment=VerticalAlignment.Center;
 var file=new DockPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,13,0)};file.Children.Add(M(tile,0,0,11));file.Children.Add(Stack(T(name,14,dark,true),M(T(j.IsTorrent?"TORRENT  ·  "+j.TorrentSelection.Split(',').Length+" selected":DownloadName.Source(new Uri(j.Url))+(ext.Length>0?"   ·   "+ext:""),12,grey),0,4)));
 string tone=done?accent:fail?"#B23F35":j.Busy?"#2563C7":grey;
 var pill=Box(T(j.State=="Queued"&&j.Due>DateTime.Now?j.Due.ToString("dd MMM HH:mm"):j.State,12,tone,true),done?"#E2F7EF":fail?"#FDEDEA":"#EAF1FB",12);pill.Padding=new Thickness(10,5,10,5);pill.HorizontalAlignment=HorizontalAlignment.Left;pill.VerticalAlignment=VerticalAlignment.Center;
 double fraction=done?1:j.Size>0?Math.Min(1,(double)j.Done/j.Size):0;
 var bar=new Grid{Height=5,Margin=new Thickness(0,6,22,0)};bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(fraction,GridUnitType.Star)});bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1-fraction,GridUnitType.Star)});var track=Box(null,line,3);Grid.SetColumnSpan(track,2);bar.Children.Add(track);if(fraction>0)bar.Children.Add(Box(null,tone,3));
 var progress=Stack(T(fail&&fraction==1?"Rejected":fraction.ToString("0%")+(j.Rate>0?"   "+Format(j.Rate)+"/s":""),12,tone,true),bar);progress.VerticalAlignment=VerticalAlignment.Center;
 var cells=Columns(new UIElement[]{file,T(Format(j.Size),13,grey),pill,progress,T(done?"—":levels[j.Priority],13,j.Priority==2?"#AC5B12":grey)});cells.Height=74;row.Content=cells;row.ToolTip=j.Error==""||j.IsTorrent&&j.State!="Failed"?j.PathName:j.Error;}
 welcome.Visibility=jobs.Count==0&&filter==0&&search.Text==""?Visibility.Visible:Visibility.Collapsed;empty.Visibility=pos==0&&welcome.Visibility!=Visibility.Visible?Visibility.Visible:Visibility.Collapsed;empty.Text="No matching downloads";
 status.Text=pos+" shown     •     "+jobs.Count(j=>j.Busy)+" active     •     "+Format(jobs.Sum(j=>j.Rate))+"/s";Enable();}
}




