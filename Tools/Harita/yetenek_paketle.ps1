# Yetenek çizimlerini haritanın dokularına çevirir (Python gerekmez, Windows PowerShell yeter).
#
# Kullanım: powershell -ExecutionPolicy Bypass -File Tools/Harita/yetenek_paketle.ps1 -kaynak <klasör>
# <klasör> içinde saydam arka planlı PNG'ler:
#   <karakter>_<0-3>.png  6 sütun, 3 satır (yan, ön, arka); 0-1 hazırlık, 2-3 darbe, 4-5 toparlanma; 5. sütun ayakta duruş
#   fx_*.png              yerdeki izler (tek resim) ve 3 x 3 kareli efektler; sırası aşağıda
#   simge_<karakter>.png  yan yana 5 simge (pasif, 1, 2, 3, ulti); simge_usta1/2.png: 8'er ustalık simgesi (4 x 2)
#   fx2_*.png             ikinci takım izler ve kareli efektler
#   a_ks1-4.png           büyük pasiflerin madalyonları (4 x 2); a_ic1/2.png: özellik simgeleri (4 x 4, SkillStat sırasıyla)
#   a_cer.png             ağacın çerçeveleri (4 x 2: büyük, orta, küçük, geçit; üstte sönük, altta alınmış)
#   por_<karakter>.png    ağacın ortasındaki portre; a_zemin, a_menu, a_yukle.png: ağacın, menünün ve yüklemenin arka planı
# Çıktı: AtlasBeceri<Ad>.png, AtlasEfekt.png, BeceriSimge.png (dizilişi HaritaBeceriCizim.cs okur); AgacGorsel.png, Portreler.jpg,
# AgacZemin.jpg, MenuResim.jpg, YukleResim.jpg (HaritaYetenekCizim.cs ve HaritaMenu.cs okur). Biri değişirse öteki de değişmeli.
# -yalniz govde | efekt | agac: yalnız o bölüm
param([Parameter(Mandatory)][string]$kaynak, [string]$cikti = "", [string]$yalniz = '')
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using System.IO;using System.Runtime.InteropServices;
public static class Paket{
 const int B=256; const float Genis=1.25f; // yetenek karesi, normal kareden bu kadar geniş alanı gösterir (kılıç sığsın)
 static byte[] Oku(Bitmap b,PixelFormat f){var d=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,f);var p=new byte[b.Width*b.Height*4];Marshal.Copy(d.Scan0,p,0,p.Length);b.UnlockBits(d);return p;}
 // renk önceden saydamlıkla çarpılmış yazılır: haritanın gölgelendiricileri böyle bekler
 static void Yaz(Bitmap b,string yol){var p=Oku(b,PixelFormat.Format32bppPArgb);using(var c=new Bitmap(b.Width,b.Height,PixelFormat.Format32bppArgb)){var d=c.LockBits(new Rectangle(0,0,c.Width,c.Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);Marshal.Copy(p,0,d.Scan0,p.Length);c.UnlockBits(d);c.Save(yol,ImageFormat.Png);}}
 static Bitmap Bos(int w,int h){return new Bitmap(w,h,PixelFormat.Format32bppPArgb);}
 static Graphics Firca(Bitmap b){var g=Graphics.FromImage(b);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.CompositingMode=CompositingMode.SourceOver;return g;}
 static void Ciz(Graphics g,Bitmap k,RectangleF nereye,RectangleF neresi){using(var a=new ImageAttributes()){g.DrawImage(k,nereye,neresi,GraphicsUnit.Pixel);}}
 // her hücredeki çizimin kutusu: kümeler ortalarının düştüğü hücreye yazılır, komşuya taşan kılıç bölünmez
 public sealed class Hucre{public int X0=int.MaxValue,Y0=int.MaxValue,X1=-1,Y1=-1;public List<int> Px=new List<int>();}
 static Hucre[] Bul(byte[] p,int w,int h,int sat,int sut){var H=new Hucre[sat*sut];for(int i=0;i<H.Length;i++)H[i]=new Hucre();var et=new bool[w*h];var q=new Stack<int>();
  for(int s=0;s<w*h;s++){if(et[s]||p[s*4+3]<=24)continue;var L=new List<int>();int x0=w,x1=0,y0=h,y1=0;q.Push(s);et[s]=true;
   while(q.Count>0){int c=q.Pop(),x=c%w,y=c/w;L.Add(c);if(x<x0)x0=x;if(x>x1)x1=x;if(y<y0)y0=y;if(y>y1)y1=y;
    for(int k=0;k<4;k++){int X=x+(k==0?1:k==1?-1:0),Y=y+(k==2?1:k==3?-1:0);if(X<0||Y<0||X>=w||Y>=h)continue;int t=Y*w+X;if(!et[t]&&p[t*4+3]>24){et[t]=true;q.Push(t);}}}
   if(L.Count<60)continue;var u=H[Math.Min(sat-1,(y0+y1)/2*sat/h)*sut+Math.Min(sut-1,(x0+x1)/2*sut/w)];u.Px.AddRange(L);u.X0=Math.Min(u.X0,x0);u.X1=Math.Max(u.X1,x1);u.Y0=Math.Min(u.Y0,y0);u.Y1=Math.Max(u.Y1,y1);}
  return H;}
 static int Ortanca(List<int> l){l.Sort();return l.Count==0?0:l[l.Count/2];}
 // ayakta durduğu karedeki boy, oyundaki atlasta
 static int[] Boylar(string atlas,int[] ilk){using(var a=new Bitmap(atlas)){var s=new int[3];for(int y=0;y<3;y++)using(var c=a.Clone(new Rectangle(ilk[y]%16*256,ilk[y]/16*256,256,256),PixelFormat.Format32bppArgb)){var H=Bul(Oku(c,PixelFormat.Format32bppArgb),256,256,1,1)[0];s[y]=H.Y1-H.Y0;}return s;}}
 public static string Govde(string kaynak,string ad,string atlas,int[] ilk,string cikti){
  var not="";int[] boy=Boylar(atlas,ilk);
  // ölçek: son karede ayakta duran boydan. Bir sayfada karakter dik durmuyorsa ötekilerin ortancasına çekilir
  var P=new byte[4][];var HH=new Hucre[4][];var W4=new int[4];var H4=new int[4];var olc=new List<int>();var kendi=new int[4];
  System.Threading.Tasks.Parallel.For(0,4,s=>{using(var k=new Bitmap(Path.Combine(kaynak,ad+"_"+s+".png"))){W4[s]=k.Width;H4[s]=k.Height;P[s]=Oku(k,PixelFormat.Format32bppArgb);HH[s]=Bul(P[s],k.Width,k.Height,3,6);}
   var ol=new List<int>();for(int y=0;y<3;y++){var u=HH[s][y*6+5];if(u.X1>0)ol.Add((int)(boy[y]*100000f/(u.Y1-u.Y0)));}kendi[s]=Ortanca(ol);});
  olc.AddRange(kendi);olc.Sort();float orta=(olc[1]+olc[2])/2f;
  using(var A=Bos(9*B,9*B))using(var g=Firca(A)){
   for(int s=0;s<4;s++){
    int w=W4[s],h=H4[s];byte[] p=P[s];var H=HH[s];
    float o=Math.Max(orta*.95f,Math.Min(orta*1.05f,kendi[s]))/100000f/Genis;
    for(int y=0;y<3;y++){var yl=new List<int>();for(int x=0;x<6;x++)if(H[y*6+x].X1>0)yl.Add(H[y*6+x].Y1);int zemin=Ortanca(yl);
     for(int x=0;x<6;x++){var u=H[y*6+x];if(u.X1<0){not+=" "+ad+"_"+s+" satır "+y+" kare "+x+" BOŞ;";continue;}
      int bh=u.Y1-u.Y0;var alt=new List<int>();foreach(int c in u.Px)if(c/w>u.Y1-bh/4)alt.Add(c%w);float ox=(Ortanca(alt)+(u.X0+u.X1)/2f)/2; // ayaklar ile gövdenin ortası: hamlede ikisi ayrılır
      using(var t=new Bitmap(u.X1-u.X0+3,bh+3,PixelFormat.Format32bppArgb)){ // yalnız bu hücrenin pikselleri
       var q=new byte[t.Width*t.Height*4];foreach(int c in u.Px){int X=c%w-u.X0+1,Y=c/w-u.Y0+1;Buffer.BlockCopy(p,c*4,q,(Y*t.Width+X)*4,4);}
       var d=t.LockBits(new Rectangle(0,0,t.Width,t.Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);Marshal.Copy(q,0,d.Scan0,q.Length);t.UnlockBits(d);
       int no=s*18+y*6+x;float cx=no%9*B,cy=no/9*B,X0=(u.X0-ox)*o+B/2f,Y0=B-9+(u.Y0-zemin)*o,W=t.Width*o,Q=t.Height*o;
       float kay=0;if(X0<2)kay=2-X0;else if(X0+W>B-2)kay=B-2-X0-W;X0+=kay;if(Math.Abs(kay)>14)not+=string.Format(" {0}_{1}[{2},{3}] {4:0} px kaydı;",ad,s,y,x,kay);
       if(Y0<1){not+=string.Format(" {0}_{1}[{2},{3}] tepe {4:0} px indi;",ad,s,y,x,1-Y0);Y0=1;}
       if(W>B)not+=" "+ad+"_"+s+" çok geniş;";
       g.SetClip(new RectangleF(cx,cy,B,B));Ciz(g,t,new RectangleF(cx+X0,cy+Y0,W,Q),new RectangleF(0,0,t.Width,t.Height));g.ResetClip();}
     }}
    not+=string.Format(" [{0}_{1} ölçek {2:0.000}]",ad,s,o);
   }
   Yaz(A,cikti);}
  return not;}
 // yerdeki izler 512'lik, kareli efektler 256'lık hücreler
 public static string Efekt(string kaynak,string[] iz,string[] kare,string cikti){var not="";
  using(var A=Bos(3072,4096))using(var g=Firca(A)){
   for(int i=0;i<iz.Length;i++)using(var k=new Bitmap(Path.Combine(kaynak,iz[i]+".png")))Ciz(g,k,new RectangleF((i<8?i:i-8)%6*512+3,(i<8?i/6:4+(i-8)/6)*512+3,506,506),new RectangleF(0,0,k.Width,k.Height));
   for(int n=0;n<kare.Length;n++)using(var k=new Bitmap(Path.Combine(kaynak,kare[n]+".png"))){var H=Bul(Oku(k,PixelFormat.Format32bppArgb),k.Width,k.Height,3,3);bool nesne=kare[n]=="fx_mermi";
    for(int f=0;f<9;f++){int c=n<7?n*9+f:(n-7)*9+f,r=n>=7?12+c/12:c<16?2+c/8:4+(c-16)/12,q=n>=7?c%12:c<16?4+c%8:(c-16)%12;var u=H[f];if(u.X1<0){not+=" "+kare[n]+" kare "+f+" boş;";continue;}
     float w=k.Width/3f,h=k.Height/3f;RectangleF R=nesne?new RectangleF(u.X0-4,u.Y0-4,u.X1-u.X0+8,u.Y1-u.Y0+8):new RectangleF(f%3*w,f/3*h,w,h);float o=(B-8)/Math.Max(R.Width,R.Height);
     g.SetClip(new Rectangle(q*B+2,r*B+2,B-4,B-4));Ciz(g,k,new RectangleF(q*B+B/2f-R.Width*o/2,r*B+B/2f-R.Height*o/2,R.Width*o,R.Height*o),R);g.ResetClip();}}
   Yaz(A,cikti);}
  return not;}
 public static string Simge(string kaynak,string[] karakter,string[] usta,string cikti){var not="";const int S=128;
  using(var A=Bos(8*S,8*S))using(var g=Firca(A)){
   Action<string,int,int,Func<int,int>> koy=(ad,sat,sut,yer)=>{using(var k=new Bitmap(Path.Combine(kaynak,ad+".png"))){var H=Bul(Oku(k,PixelFormat.Format32bppArgb),k.Width,k.Height,sat,sut);
     for(int i=0;i<H.Length;i++){var u=H[i];if(u.X1<0){not+=" "+ad+" simge "+i+" boş;";continue;}float w=u.X1-u.X0+1,h=u.Y1-u.Y0+1,o=S/Math.Min(w,h);if(Math.Abs(w/h-1)>.12f)not+=string.Format(" {0}[{1}] oran {2:0.00};",ad,i,w/h);
      int n=yer(i);g.SetClip(new Rectangle(n%8*S,n/8*S,S,S));Ciz(g,k,new RectangleF(n%8*S+S/2f-w*o/2,n/8*S+S/2f-h*o/2,w*o,h*o),new RectangleF(u.X0,u.Y0,w,h));g.ResetClip();}}};
   for(int c=0;c<karakter.Length;c++){int K=c;koy("simge_"+karakter[c],1,5,i=>i*8+K);}
   for(int c=0;c<usta.Length;c++){int K=c;koy(usta[c],2,4,i=>(5+i%2)*8+K*4+i/2);}
   A.Save(cikti,ImageFormat.Png);}
  return not;}
 // ağacın dokusu 2048 x 2048: 32 madalyon (256, 8 x 4), 32 simge (128, 16 x 2), 8 çerçeve (256), büyük çerçevenin iki hali (512)
 public const float Delik=.48f; // çerçevenin deliğinin yarıçapı, hücrenin yarısına göre
 public static string Agac(string kaynak,string cikti){var not="";
  using(var A=Bos(2048,2048))using(var g=Firca(A)){
   Action<string,int,int,int,Func<int,Point>> koy=(ad,sat,sut,S,yer)=>{using(var k=new Bitmap(Path.Combine(kaynak,ad+".png"))){var H=Bul(Oku(k,PixelFormat.Format32bppArgb),k.Width,k.Height,sat,sut);
     for(int i=0;i<H.Length;i++){var u=H[i];if(u.X1<0){not+=" "+ad+" "+i+" boş;";continue;}float w=u.X1-u.X0+1,h=u.Y1-u.Y0+1,o=(S-4)/Math.Max(w,h);var n=yer(i);
      Ciz(g,k,new RectangleF(n.X+S/2f-w*o/2,n.Y+S/2f-h*o/2,w*o,h*o),new RectangleF(u.X0,u.Y0,w,h));}}};
   for(int c=0;c<4;c++){int K=c;koy("a_ks"+(c+1),2,4,256,i=>new Point((K*8+i)%8*256,(K*8+i)/8*256));}
   for(int c=0;c<2;c++){int K=c;koy("a_ic"+(c+1),4,4,128,i=>new Point(i*128,1024+K*128));}
   using(var k=new Bitmap(Path.Combine(kaynak,"a_cer.png"))){int w=k.Width,h=k.Height;var p=Oku(k,PixelFormat.Format32bppArgb);
    for(int i=0;i<8;i++){ // ortadaki delik: hücrenin ortasından yayılan boşluk
     int s0=(int)((i%4+.5f)*w/4)+(int)((i/4+.5f)*h/2)*w;long tx=0,ty=0;int n=0;var et=new HashSet<int>{s0};var q=new Stack<int>();q.Push(s0);
     while(q.Count>0){int c=q.Pop(),x=c%w,y=c/w;tx+=x;ty+=y;n++;if(n>w*h/12)break;foreach(int t in new[]{c+1,c-1,c+w,c-w})if(t>=0&&t<w*h&&p[t*4+3]<100&&et.Add(t))q.Push(t);}
     float ox=tx/(float)n,oy=ty/(float)n,r=(float)Math.Sqrt(n/Math.PI);not+=string.Format(" [çerçeve {0} delik {1:0}]",i,r);
     Action<float,float,float> ciz=(X,Y,S)=>{float o=S/2*Delik/r,yr=S/2/o;var hc=new RectangleF(X+S/2+(i%4*w/4f-ox)*o,Y+S/2+(i/4*h/2f-oy)*o,w/4f*o,h/2f*o);g.SetClip(RectangleF.Intersect(hc,new RectangleF(X+1,Y+1,S-2,S-2))); // komşu çerçevenin ucu girmesin
      Ciz(g,k,new RectangleF(X,Y,S,S),new RectangleF(ox-yr,oy-yr,yr*2,yr*2));g.ResetClip();};
     ciz(i*256,1280,256);if(i%4==0)ciz(i/4*512,1536,512);}}
   Yaz(A,cikti);}
  return not;}
 static void Jpg(Bitmap b,string yol,long kalite){foreach(var c in ImageCodecInfo.GetImageEncoders())if(c.MimeType=="image/jpeg")using(var e=new EncoderParameters(1)){e.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,kalite);b.Save(yol,c,e);}}
 public static void Portre(string kaynak,string[] karakter,string cikti){using(var A=new Bitmap(2048,1024,PixelFormat.Format24bppRgb)){using(var g=Firca(A))
   for(int i=0;i<karakter.Length;i++)using(var k=new Bitmap(Path.Combine(kaynak,"por_"+karakter[i]+".png")))Ciz(g,k,new RectangleF(i%4*512,i/4*512,512,512),new RectangleF(2,2,k.Width-4,k.Height-4));Jpg(A,cikti,92);}}
 public static void Zemin(string kaynak,string cikti){using(var k=new Bitmap(kaynak))using(var A=new Bitmap(1920,1080,PixelFormat.Format24bppRgb)){float h=k.Width*9/16f,w=k.Width;if(h>k.Height){h=k.Height;w=h*16/9;}
   using(var g=Firca(A))Ciz(g,k,new RectangleF(-1,-1,1922,1082),new RectangleF((k.Width-w)/2,(k.Height-h)/2,w,h));Jpg(A,cikti,90);}}
}
'@
if (-not $cikti) { $cikti = Join-Path $PSScriptRoot "..\..\Assets\RitimOyunu\Harita\Resources\Harita" }
$v = Get-Content "$cikti\KlasVeri.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$cikti = (Resolve-Path $cikti).Path; $kaynak = (Resolve-Path $kaynak).Path
if (-not $yalniz -or $yalniz -eq 'govde') {
    foreach ($k in $v.klaslar) {
        $a = $k.ani | Where-Object { $_.ad -eq $k.saldiri }; $ad = $k.atlas.Substring(5)
        "$ad :" + [Paket]::Govde($kaynak, $k.id, "$cikti\$($k.atlas).png", [int[]]@($a.yan[0], $a.on[0], $a.arka[0]), "$cikti\AtlasBeceri$ad.png")
    }
}
if (-not $yalniz -or $yalniz -eq 'efekt') {
    "Efekt :" + [Paket]::Efekt($kaynak, @('fx_halka', 'fx_yay', 'fx_catlak', 'fx_buz', 'fx_ses', 'fx_asit', 'fx_bal', 'fx_aura',
        'fx2_golge', 'fx2_ors', 'fx2_kalkan', 'fx2_cekic', 'fx2_kale', 'fx2_siper', 'fx2_duman', 'fx2_nota', 'fx2_cark', 'fx2_krater', 'fx2_yanik', 'fx2_diken'),
        @('fx_patlama', 'fx_kare_asit', 'fx_kare_duman', 'fx_kare_sifa', 'fx_kare_buz', 'fx_kare_veba', 'fx_mermi',
        'fx2_kare_golge', 'fx2_kare_kivilcim', 'fx2_kare_tas', 'fx2_kare_meteor', 'fx2_kare_nota'), "$cikti\AtlasEfekt.png")
    "Simge :" + [Paket]::Simge($kaynak, [string[]]$v.klaslar.id, @('simge_usta1', 'simge_usta2'), "$cikti\BeceriSimge.png")
}
if (-not $yalniz -or $yalniz -eq 'agac') {
    "Ağaç :" + [Paket]::Agac($kaynak, "$cikti\AgacGorsel.png")
    [Paket]::Portre($kaynak, [string[]]$v.klaslar.id, "$cikti\Portreler.jpg")
    [Paket]::Zemin("$kaynak\a_zemin.png", "$cikti\AgacZemin.jpg"); [Paket]::Zemin("$kaynak\a_menu.png", "$cikti\MenuResim.jpg"); [Paket]::Zemin("$kaynak\a_yukle.png", "$cikti\YukleResim.jpg")
}
