using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;

using System.Windows;using System.Windows.Controls;
using System.Diagnostics;
using Microsoft.Win32;
using System.Web.Script.Serialization;
public partial class WillDM{
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WillDM");
 static string exe=Path.Combine(root,"WillDM.exe");
 static void Link(Environment.SpecialFolder where){
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic shortcut=shell.CreateShortcut(Path.Combine(Environment.GetFolderPath(where),"WillDM.lnk"));shortcut.TargetPath=exe;shortcut.WorkingDirectory=root;shortcut.IconLocation=exe+",0";shortcut.Save();}
 static void Install(bool desktop,Action<string> status){
 foreach(var p in Process.GetProcessesByName("WillDM"))if(p.MainModule.FileName.Equals(exe,StringComparison.OrdinalIgnoreCase))throw new Exception("Close WillDM and try again. Your queue will be kept.");
 Directory.CreateDirectory(root);
 FetchTools(status);foreach(string key in new[]{"app"}){
 using(var zip=new ZipArchive(typeof(WillDM).Assembly.GetManifestResourceStream(key))){
 foreach(var file in zip.Entries){
 if(file.Name=="")continue;
 var path=Path.GetFullPath(Path.Combine(root,file.FullName));
 if(!path.StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception("Invalid package");
 
 status("Installing "+file.Name);
 Directory.CreateDirectory(Path.GetDirectoryName(path));
 using(var input=file.Open())using(var output=File.Create(path+".new"))input.CopyTo(output);
 if(File.Exists(path))File.Replace(path+".new",path,null);else File.Move(path+".new",path);
 }}}
 var manifest=Path.Combine(root,"com.willdm.bridge.json");
 File.WriteAllText(manifest,new JavaScriptSerializer().Serialize(new{name="com.willdm.bridge",description="WillDM",path=Path.Combine(root,"Bridge.exe"),type="stdio",allowed_origins=new[]{"chrome-extension://bchinmcabcndglghfpbcfppkegpkgipc/"}}));
 foreach(string browser in new[]{@"Google\Chrome",@"BraveSoftware\Brave-Browser"})using(var k=Registry.CurrentUser.CreateSubKey(@"Software\"+browser+@"\NativeMessagingHosts\com.willdm.bridge"))k.SetValue("",manifest);
 RegisterTorrentHandlers(exe);Link(Environment.SpecialFolder.Programs);if(desktop)Link(Environment.SpecialFolder.DesktopDirectory);
 }
 static void WaitForAppExit(int pid){
  Process parent;try{parent=Process.GetProcessById(pid);}catch(ArgumentException){return;}
  using(parent){if(!parent.WaitForExit(30000))throw new IOException("WillDM is still open. Close it and select Try again.");}
 }
 [STAThread]static void Main(string[] args){
 if(args.Length==1&&args[0]=="--update"){try{Install(false,x=>{});}catch(Exception ex){Console.Error.WriteLine(ex.Message);Environment.ExitCode=1;}return;}
 int parentId=0;bool fromApp=args.Length==2&&args[0]=="--from-app"&&int.TryParse(args[1],out parentId)&&parentId>0;
 var app=App();var d=new Window{Title="WillDM Setup",Icon=Logo(),Width=610,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.NoResize,FontSize=14};
 var banner=Box(Pair(Row(new Image{Source=Logo(),Width=51,Height=51},M(T("WillDM",26,white,true),14)),T("WINDOWS   /   "+ReleaseUpdate.CurrentVersion,13,"#83F3D5",true)),dark,0,28);
 var title=T(File.Exists(exe)?"Update WillDM":"Welcome to WillDM",25,dark,true);
 var info=T("Installs WillDM and its browser connector. Setup downloads missing video and torrent tools from GitHub and verifies them. Your queue stays in place.",15,grey);info.TextWrapping=TextWrapping.Wrap;
 var path=T(root,13,grey);path.TextWrapping=TextWrapping.Wrap;var check=new CheckBox{Content="Create a desktop shortcut"};
 var cancel=B("Cancel",d.Close);var go=B(File.Exists(exe)?"Update":"Install",()=>{},true);go.MinWidth=132;
 var buttons=Row(cancel,M(go,10));buttons.HorizontalAlignment=HorizontalAlignment.Right;
 var busy=new ProgressBar{Height=5,IsIndeterminate=true,Visibility=Visibility.Collapsed};
 d.Content=Stack(banner,M(Stack(title,M(info,0,10,0,20),Box(path,pale,9,14),M(check,0,18),busy,M(buttons,0,24)),30,25,30,27));
 bool ready=false;d.Closing+=(s,e)=>e.Cancel=!go.IsEnabled;go.Click+=async(s,e)=>{
 if(ready){Process.Start(exe);d.Close();return;}bool desktop=check.IsChecked==true;go.IsEnabled=cancel.IsEnabled=false;busy.Visibility=Visibility.Visible;check.Visibility=Visibility.Collapsed;
 try{await Task.Run(()=>{if(fromApp)WaitForAppExit(parentId);Install(desktop,msg=>d.Dispatcher.BeginInvoke(new Action(()=>path.Text=msg)));});ready=true;title.Text="WillDM is ready";info.Text="Paste a file link with Ctrl+V or choose Video link to select a quality. Open Settings to connect your browser.";path.Text="Find WillDM in the Start menu.";go.Content="Open WillDM";cancel.Content="Finish";if(fromApp){Process.Start(exe);go.IsEnabled=cancel.IsEnabled=true;d.Close();}}
 catch(Exception ex){path.Text=ex.Message;check.Visibility=Visibility.Visible;go.Content="Try again";}finally{go.IsEnabled=cancel.IsEnabled=true;busy.Visibility=Visibility.Collapsed;}};
 if(fromApp)d.Loaded+=(s,e)=>go.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 app.Run(d);}
}



