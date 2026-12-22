using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows;
using Forms=System.Windows.Forms;

public partial class WillDM {
 const string ShowEventName="Local\\WillDM_ShowWindow_v1";
 static EventWaitHandle showRequest;
 Forms.NotifyIcon trayIcon;
 bool exitRequested;
 void InitializeTray(){
  if(trayIcon!=null)return;
  trayIcon=new Forms.NotifyIcon{Icon=IconForTray(),Text="WillDM · Download Manager",Visible=true};
  var menu=new Forms.ContextMenuStrip();
  menu.Items.Add("Open WillDM",null,(s,e)=>Dispatcher.BeginInvoke(new Action(RestoreWindow)));
  menu.Items.Add("Video transfers",null,(s,e)=>Dispatcher.BeginInvoke(new Action(RestoreVideoTransfers)));
  menu.Items.Add("Open downloads folder",null,(s,e)=>Dispatcher.BeginInvoke(new Action(()=>Open(folder))));
  menu.Items.Add(new Forms.ToolStripSeparator());
  menu.Items.Add("Exit WillDM",null,(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{exitRequested=true;Close();})));
  trayIcon.ContextMenuStrip=menu;
  trayIcon.DoubleClick+=(s,e)=>Dispatcher.BeginInvoke(new Action(RestoreWindow));
  Closed+=(s,e)=>{trayIcon.Visible=false;trayIcon.Dispose();trayIcon=null;};
 }
 static Icon IconForTray(){
  return System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location)??SystemIcons.Application;
 }
 void MinimizeToTray(){InitializeTray();Hide();}
 void RestoreWindow(){
  if(closing)return;
  Show();if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;Activate();
 }
 void CheckShowRequest(){if(showRequest!=null&&showRequest.WaitOne(0))RestoreWindow();}
 void ExitForUpdate(){exitRequested=true;Close();}
}


