using System;
using System.IO;
using Microsoft.Win32;

public partial class WillDM {
 static void RegisterTorrentHandlers(string executable) {
  string command="\""+executable+"\" --open-torrent \"%1\"";
  using(var classes=Registry.CurrentUser.CreateSubKey(@"Software\Classes")) {
   using(var prog=classes.CreateSubKey("WillDM.Torrent")) {
    prog.SetValue("", "WillDM torrent file");
    using(var icon=prog.CreateSubKey("DefaultIcon"))icon.SetValue("",executable+",0");
    using(var open=prog.CreateSubKey(@"shell\open\command"))open.SetValue("",command);
   }
   using(var app=classes.CreateSubKey(@"Applications\WillDM.exe")) {
    app.SetValue("FriendlyAppName","WillDM");
    using(var types=app.CreateSubKey("SupportedTypes"))types.SetValue(".torrent","");
    using(var open=app.CreateSubKey(@"shell\open\command"))open.SetValue("",command);
   }
   using(var extension=classes.CreateSubKey(".torrent")) {
    if(String.IsNullOrEmpty(extension.GetValue("") as string))extension.SetValue("","WillDM.Torrent");
    using(var candidates=extension.CreateSubKey("OpenWithProgids"))candidates.SetValue("WillDM.Torrent",new byte[0],RegistryValueKind.None);
   }
   using(var protocol=classes.CreateSubKey("magnet")) {
    using(var current=protocol.OpenSubKey(@"shell\open\command"))if(current!=null&&!String.IsNullOrEmpty(current.GetValue("") as string))return;
    protocol.SetValue("","URL:Magnet Link");protocol.SetValue("URL Protocol","");
    using(var icon=protocol.CreateSubKey("DefaultIcon"))icon.SetValue("",executable+",0");
    using(var open=protocol.CreateSubKey(@"shell\open\command"))open.SetValue("",command);
   }
  }
 }
}
