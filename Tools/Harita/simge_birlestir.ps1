# İki yeteneğin simgesini eldeki efekt resimlerinden birleştirir ve BeceriSimge.png içindeki yerine yazar:
#   Uyku Gazı (Simyacı 2): zehir bulutu ve şişe      Çark Tuzağı (Usta 2): dişli halka ve kıvılcım
# yetenek_paketle.ps1 simgeleri baştan yazarsa ardından bu da çalıştırılır.
# Kullanım: powershell -ExecutionPolicy Bypass -File Tools/Harita/simge_birlestir.ps1
param([string]$klasor = "")
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using System.IO;using System.Runtime.InteropServices;
public static class Birlestir{
 const int S=128;
 // atlastaki renk saydamlıkla çarpılmıştır; öyle okunur
 static Bitmap Kes(Bitmap a,int x,int y,int b){var r=new Rectangle(x,y,b,b);var d=a.LockBits(r,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);var c=new Bitmap(b,b,PixelFormat.Format32bppPArgb);var e=c.LockBits(new Rectangle(0,0,b,b),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
  var s=new byte[b*4];for(int i=0;i<b;i++){Marshal.Copy(IntPtr.Add(d.Scan0,i*d.Stride),s,0,s.Length);Marshal.Copy(s,0,IntPtr.Add(e.Scan0,i*e.Stride),s.Length);}a.UnlockBits(d);c.UnlockBits(e);return c;}
 static Graphics Firca(Image b){var g=Graphics.FromImage(b);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.SmoothingMode=SmoothingMode.AntiAlias;return g;}
 static void Zemin(Graphics g,Color orta){using(var f=new SolidBrush(Color.FromArgb(38,24,18)))g.FillRectangle(f,0,0,S,S);using(var y=new GraphicsPath()){y.AddEllipse(-20,-20,S+40,S+40);using(var f=new PathGradientBrush(y)){f.CenterColor=orta;f.SurroundColors=new[]{Color.FromArgb(0,orta)};g.FillPath(f,y);}}}
 static void Koy(Graphics g,Bitmap k,float ox,float oy,float boy,float don){var t=g.Transform;g.TranslateTransform(ox,oy);g.RotateTransform(don);g.DrawImage(k,-boy/2,-boy/2,boy,boy);g.Transform=t;}
 public static void Yap(string klasor){string yol=Path.Combine(klasor,"BeceriSimge.png");Bitmap A;using(var o=new Bitmap(yol)){A=new Bitmap(o.Width,o.Height,PixelFormat.Format32bppArgb);using(var g=Graphics.FromImage(A)){g.CompositingMode=CompositingMode.SourceCopy;g.DrawImage(o,new Rectangle(0,0,o.Width,o.Height));}}
  using(var e=new Bitmap(Path.Combine(klasor,"AtlasEfekt.png")))using(var veba=Kes(e,5*256,6*256,256))using(var sise=Kes(e,6*256,7*256,256))using(var cark=Kes(e,2*512,5*512,512))using(var kiv=Kes(e,1*256,13*256,256))using(var H=new Bitmap(S,S,PixelFormat.Format32bppPArgb))using(var g=Firca(H))using(var G=Graphics.FromImage(A)){
   G.CompositingMode=CompositingMode.SourceCopy;
   Zemin(g,Color.FromArgb(150,120,150,40));Koy(g,veba,40,44,104,-14);Koy(g,veba,92,54,96,20);Koy(g,sise,66,72,84,24);Koy(g,veba,34,104,78,8);Koy(g,veba,98,108,74,-10);G.DrawImage(H,6*S,2*S);
   g.Clear(Color.Transparent);Zemin(g,Color.FromArgb(190,190,84,24));Koy(g,cark,64,62,122,11);Koy(g,kiv,64,58,92,0);G.DrawImage(H,7*S,2*S);}
  A.Save(yol,ImageFormat.Png);A.Dispose();}
}
'@
if (-not $klasor) { $klasor = Join-Path $PSScriptRoot "..\..\Assets\RitimOyunu\Harita\Resources\Harita" }
[Birlestir]::Yap((Resolve-Path $klasor).Path)
