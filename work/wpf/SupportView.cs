using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

public partial class WillDM {
 const string coffeeIcon="M4 5 H16 V13 Q16 18 10 18 Q4 18 4 13 Z M16 7 H18 A3 3 0 0 1 18 13 H16 M3 21 H19";
 Border supportBanner;
 UIElement supportRequest;
 DispatcherTimer supportThanksTimer;
 DateTimeOffset nextSupportCheck;
 string SupportReminderPath{get{return Path.Combine(root,"support-reminder.txt");}}
 Button CoffeeFooter(){
  var button=B("Buy me a coffee",OpenSupport,false,coffeeIcon);
  button.Content=Row(Vector(coffeeIcon,accent,15),M(T("Buy me a coffee",12,accent,true),7));
  button.Background=System.Windows.Media.Brushes.Transparent;
  button.BorderThickness=new Thickness(0);
  button.Padding=new Thickness(7,4,7,4);
  button.MinHeight=26;
  button.ToolTip="Send a free virtual coffee as a sign of appreciation";
  return button;
 }
 Border CreateSupportBanner(){
  var title=T("Enjoying WillDM?",15,dark,true);
  var message=Note("WillDM is completely free and will remain free. If you enjoy my work and want to support future development, you can send a free virtual coffee as a little feedback.");
  message.Margin=new Thickness(0,3,0,0);
  var text=Stack(title,message);
  var buttons=Row(B("No, thanks",DismissSupport),M(B("Buy me a coffee",OpenSupport,true,coffeeIcon),8));
  supportRequest=Pair(text,buttons);
  supportBanner=Box(supportRequest,"#EAF7F3",10,12);
  supportBanner.BorderThickness=new Thickness(1);
  supportBanner.BorderBrush=C("#CFE9E1");
  supportBanner.Visibility=Visibility.Collapsed;
  nextSupportCheck=DateTimeOffset.UtcNow.AddSeconds(15);
  return supportBanner;
 }
 void CheckSupportReminder(){
  if(supportBanner==null||supportBanner.Visibility==Visibility.Visible||DateTimeOffset.UtcNow<nextSupportCheck)return;
  nextSupportCheck=DateTimeOffset.UtcNow.AddMinutes(1);
  if(!IsVisible||WindowState==WindowState.Minimized||currentDetail!=null||shutdownArmed||activeMedia>0||jobs.Any(j=>j.Busy)||OwnedWindows.Cast<Window>().Any(w=>w.IsVisible))return;
  if(!SupportReminder.TryClaim(SupportReminderPath,DateTimeOffset.UtcNow))return;
  supportBanner.Visibility=Visibility.Visible;
  Fade(supportBanner);
 }
 void DismissSupport(){
  ShowSupportThanks("No worries. I completely understand. Thank you for using WillDM!",5);
 }
 void ShowSupportThanks(string message,int seconds){
  if(supportBanner==null)return;
  var thanks=T(message,14,accent,true);thanks.TextWrapping=TextWrapping.Wrap;thanks.TextTrimming=TextTrimming.None;
  supportBanner.Child=thanks;supportBanner.Visibility=Visibility.Visible;
  if(supportThanksTimer!=null)supportThanksTimer.Stop();
  supportThanksTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(seconds)};
  supportThanksTimer.Tick+=(s,e)=>{supportThanksTimer.Stop();supportBanner.Visibility=Visibility.Collapsed;supportBanner.Child=supportRequest;};
  supportThanksTimer.Start();
 }
 void OpenSupport(){
  try{SupportReminder.Remember(SupportReminderPath,DateTimeOffset.UtcNow);}catch(IOException){}catch(UnauthorizedAccessException){}
  ShowSupportThanks("Thank you! Your support tells me that you enjoy the project, and I'll take it as feedback. I'll keep working on WillDM and future projects.",12);
 }
}

