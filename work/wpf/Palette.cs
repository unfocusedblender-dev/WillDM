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
public partial class WillDM:Window{
 const string dark="#112435",grey="#66778B",accent="#007866",pale="#F4F7FA",white="#FFFFFF",line="#E0E7EE";
 static Brush C(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 static TextBlock T(string text,int size=14,string color=dark,bool bold=false){return new TextBlock{Text=text,FontSize=size,Foreground=C(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};}
 static StackPanel Stack(params UIElement[] nodes){var p=new StackPanel();foreach(var el in nodes)p.Children.Add(el);return p;}
 static StackPanel Row(params UIElement[] nodes){var p=Stack(nodes);p.Orientation=Orientation.Horizontal;p.VerticalAlignment=VerticalAlignment.Center;return p;}
 static TEl M<TEl>(TEl el,double l=0,double t=0,double r=0,double b=0) where TEl:FrameworkElement{el.Margin=new Thickness(l,t,r,b);return el;}
 static Border Box(UIElement el,string color,int radius=12,int pad=0){return new Border{Child=el,Background=C(color),CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad)};}
 static DockPanel Pair(UIElement left,UIElement right){var p=new DockPanel();DockPanel.SetDock(right,Dock.Right);p.Children.Add(right);p.Children.Add(left);return p;}
 static Button B(string title,Action fn,bool primary=false,string icon=null){
 var b=new Button{Content=icon==null?(object)title:Row(Vector(icon,primary?white:dark,17),M(T(title,14,primary?white:dark,true),9)),Foreground=C(primary?white:dark),Background=C(primary?accent:white),BorderThickness=new Thickness(primary?0:1),BorderBrush=C(line),MinHeight=38};
 System.Windows.Automation.AutomationProperties.SetName(b,title);b.Click+=(s,e)=>{try{fn();}catch(Exception ex){MessageBox.Show(ex.Message,"WillDM");}};return b;}
 static FrameworkElement Vector(string data,string color,int size=19){
 var canvas=new Canvas{Width=24,Height=24};canvas.Children.Add(new P{Data=Geometry.Parse(data),Stroke=C(color),StrokeThickness=1.85,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});return new Viewbox{Width=size,Height=size,Child=canvas};}
 static DrawingImage Logo(){
 var g=new DrawingGroup();using(var dc=g.Open()){dc.DrawRoundedRectangle(new LinearGradientBrush(Color.FromRgb(10,190,163),Color.FromRgb(0,87,113),55),null,new Rect(0,0,48,48),11,11);
 foreach(var path in new[]{"M8,14 L16,31 24,16 32,31 40,14","M19,35 L24,39 29,35"})dc.DrawGeometry(null,new Pen(path.StartsWith("M8")?Brushes.White:C("#91FFE0"),path.StartsWith("M8")?4.5:3){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round},Geometry.Parse(path));}g.Freeze();return new DrawingImage(g);}
 const string folderIcon="M2 6 Q2 4 4 4 H10 L12 7 H20 Q22 7 22 9 V18 Q22 20 20 20 H4 Q2 20 2 18 Z M3 10 H21";
 static Application App(){var a=new Application();a.Resources=(ResourceDictionary)XamlReader.Load(Assembly.GetExecutingAssembly().GetManifestResourceStream("theme"));return a;}
}