using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
class Logo {
 static void Main(){
 int[] sizes={16,24,32,48,64,128,256};var ms=new MemoryStream();var w=new BinaryWriter(ms);w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);int pos=6+sizes.Length*16;
 foreach(int n in sizes){
 using(var b=new Bitmap(n,n))using(var g=Graphics.FromImage(b)){
 g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(n/256f,n/256f);
 var shape=new GraphicsPath();shape.AddArc(3,3,110,110,180,90);shape.AddArc(143,3,110,110,270,90);shape.AddArc(143,143,110,110,0,90);shape.AddArc(3,143,110,110,90,90);shape.CloseFigure();
 g.FillPath(new LinearGradientBrush(new Rectangle(0,0,256,256),Color.FromArgb(12,183,168),Color.FromArgb(6,76,107),55),shape);
 var p=new Pen(Color.White,24){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
 g.DrawLines(p,new Point[]{new Point(45,75),new Point(83,166),new Point(128,89),new Point(173,166),new Point(211,75)});
 p.Color=Color.FromArgb(119,255,209);p.Width=16;g.DrawLines(p,new Point[]{new Point(99,186),new Point(128,209),new Point(157,186)});
 var png=new MemoryStream();b.Save(png,System.Drawing.Imaging.ImageFormat.Png);if(n==256)File.WriteAllBytes("work/logo.png",png.ToArray());
 w.Write((byte)n);w.Write((byte)n);w.Write((short)0);w.Write((short)1);w.Write((short)32);w.Write((int)png.Length);w.Write(pos);ms.Position=pos;w.Write(png.ToArray());pos=(int)ms.Position;ms.Position=6+(System.Array.IndexOf(sizes,n)+1)*16;
 }}
 File.WriteAllBytes("work/WillDM.ico",ms.ToArray());
 }}
