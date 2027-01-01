// Derin Kâhin ile Araf'ın (insan, şeytan, melek) çizim sayfalarını haritanın dokularına dizer. Gereken: Node ve ffmpeg.
//
// Kullanım: node Tools/Harita/yeni_karakter_paketle.mjs <klasör> <iş>
//   poz      <klasör>/poz içine Büyücü ile Suikastçı'nın duruş sayfalarını çıkarır; yeni çizim istenirken örnek verilir, hizalama da bunlara göre yapılır
//   kahin | araf | seytan | melek    Atlas<Ad>.png, AtlasBeceri<Ad>.png ve KlasVeri.json'daki kaydı
//   simge | portre | efekt           BeceriSimgeEk.png | PortreEk.png | AtlasEfektEk.png ve AtlasKol.png
// <klasör>/cikan içinde saydam arka planlı sayfalar (ham çizimler depoda değildir):
//   <kim>_yurume, _kosma, _atak, _dur, _ol ve yetenek sayfaları: 8 sütun, 3 satır (yan, ön, arka), 2400 x 896
//   simge 5 x 4, portre 2 x 1, yer 4 x 2, efekt 8 x 5, kol 6 x 2
// Dizilişi HaritaYeniKlas.cs okur; biri değişirse öteki de değişmeli. karakter_paketle.py KlasVeri.json'u baştan yazar: ondan sonra bu da çalıştırılmalı.
import {execFileSync as x,execFile as x2} from 'child_process';import fs from 'fs';import path from 'path';import {fileURLToPath} from 'url';
const [klasor,is]=process.argv.slice(2);if(!klasor||!is)throw new Error('Klasörü ve işi yaz');
const K=path.resolve(klasor)+'/',R=path.join(path.dirname(fileURLToPath(import.meta.url)),'../../Assets/RitimOyunu/Harita/Resources/Harita/');
const oku=(f)=>{const [w,h]=x('ffprobe',['-v','error','-select_streams','v','-show_entries','stream=width,height','-of','csv=p=0',f]).toString().trim().split(',').map(Number);
 const d=x('ffmpeg',['-v','error','-i',f,'-f','rawvideo','-pix_fmt','rgba','-'],{maxBuffer:1<<30});return{w,h,d}};
const yaz=(f,{w,h,d})=>x('ffmpeg',['-y','-v','error','-f','rawvideo','-pix_fmt','rgba','-s',w+'x'+h,'-i','-','-frames:v','1',f],{input:d,maxBuffer:1<<30});
// kutu bilgisi: alfa>t olan alan
const kutu=(im,X,Y,W,H,t=60)=>{let a=1e9,b=1e9,c=-1,e=-1,sx=0,n=0;for(let y=Y;y<Y+H;y++)for(let x=X;x<X+W;x++){const al=im.d[(y*im.w+x)*4+3];if(al>t){if(x<a)a=x;if(x>c)c=x;if(y<b)b=y;if(y>e)e=y;sx+=x;n++}}return{x0:a-X,y0:b-Y,x1:c-X,y1:e-Y,mx:n?sx/n-X:0,n}};
// bağlı parçaları ağırlık merkezinin düştüğü hücreye verir: taşan uçlar kesilmez
const ayir=(im,sut,sat)=>{const {w,h,d}=im,et=new Int32Array(w*h).fill(-1),P=[],yig=new Int32Array(w*h);
 for(let i=0;i<w*h;i++){if(et[i]>=0||d[i*4+3]<24)continue;let n=0,t=0,sx=0,sy=0;yig[t++]=i;et[i]=P.length;
  while(t){const k=yig[--t],X=k%w,Y=k/w|0;n++;sx+=X;sy+=Y;for(let a=-1;a<2;a++)for(let b=-1;b<2;b++){const u=X+a,v=Y+b;if(u<0||v<0||u>=w||v>=h)continue;const q=v*w+u;if(et[q]<0&&d[q*4+3]>=24){et[q]=P.length;yig[t++]=q}}}
  P.push({n,x:sx/n,y:sy/n})}
 const cw=w/sut,ch=h/sat;for(const p of P)p.h=p.n<12?-1:Math.min(sat-1,p.y/ch|0)*sut+Math.min(sut-1,p.x/cw|0);
 return{et,P,cw,ch}};
// kaynak hücreyi (float köşe, ölçek) 256'lık hedefe iki doğrusal + küçültme ortalamasıyla basar; çıktı önçarpımlı
const bas=(im,A,hucre,ox,oy,olc,hedef,hw,hx,hy,B=256)=>{const s=4; // üst örnekleme
 for(let y=0;y<B;y++)for(let x=0;x<B;x++){let r=0,g=0,b=0,a=0;for(let j=0;j<s;j++)for(let i=0;i<s;i++){const X=Math.floor(ox+(x+(i+.5)/s)/olc),Y=Math.floor(oy+(y+(j+.5)/s)/olc);if(X<0||Y<0||X>=im.w||Y>=im.h)continue;const q=Y*im.w+X,e=A?A.et[q]:0;if(A&&(e<0||A.P[e].h!==hucre))continue;const al=im.d[q*4+3]/255;r+=im.d[q*4]*al;g+=im.d[q*4+1]*al;b+=im.d[q*4+2]*al;a+=al}
  const k=((hy+y)*hw+hx+x)*4,m=s*s;hedef[k]=Math.round(r/m);hedef[k+1]=Math.round(g/m);hedef[k+2]=Math.round(b/m);hedef[k+3]=Math.round(a/m*255)}};

async function pozCikar(){
const A={buyucu:'AtlasBuyucu',suikastci:'AtlasSuikastci'},B={buyucu:'AtlasBeceriBuyucu',suikastci:'AtlasBeceriSuikastci'};
const Y=['yan','on','arka'],plan={};
for(const k of ['buyucu','suikastci']){const v=V.find(x=>x.id===k),h=(ad,y,i)=>['a',v.ani.find(a=>a.ad===ad)[Y[y]][i]],b=(s,y,i)=>['b',s*18+y*6+i];
 const S=f=>[0,1,2].flatMap(y=>f(y));
 plan[k+'_yurume']=S(y=>[0,1,2,3,4,5,6,7].map(i=>h('yurume',y,i)));
 plan[k+'_kosma']=S(y=>[0,1,2,3,4,5,6,7].map(i=>h('kosma',y,i)));
 plan[k+'_atak']=S(y=>[0,1,2,3,4,5,6,7].map(i=>h('oto-atak',y,i)));
 plan[k+'_dur']=S(y=>[h('bekleme',y,0),h('bekleme',y,2),h('bekleme',y,4),h('egilme',y,2),h('egilme',y,4),h('darbe-alma',y,1),h('darbe-alma',y,3),h('darbe-alma',y,5)]);
 plan[k+'_ol']=S(y=>[h('dash',y,1),h('dash',y,3),h('dash',y,5),h('dash',y,7),h('olme',y,1),h('olme',y,3),h('olme',y,5),h('olme',y,8)]);
 plan[k+'_b12']=S(y=>[b(0,y,0),b(0,y,1),b(0,y,2),b(0,y,3),b(1,y,0),b(1,y,1),b(1,y,2),b(1,y,3)]);
 if(k==='suikastci')plan[k+'_bf']=S(y=>[b(1,y,0),b(1,y,1),b(1,y,2),b(1,y,3),b(0,y,1),b(0,y,2),b(0,y,3),b(3,y,2)]);
 plan[k+'_b34']=S(y=>[b(2,y,0),b(2,y,1),b(2,y,2),b(2,y,3),b(3,y,0),b(3,y,1),b(3,y,2),b(3,y,3)]);}
fs.mkdirSync(K+'poz',{recursive:true});
await Promise.all(Object.entries(plan).map(([ad,s])=>new Promise((ok,no)=>{const k=ad.split('_')[0];
 const f=s.map(([d,n],i)=>{const w=d==='a'?16:9;return `[${d==='a'?0:1}]crop=256:256:${n%w*256}:${(n/w|0)*256}[c${i}]`}).join(';')+';'+s.map((_,i)=>`[c${i}]`).join('')+`xstack=inputs=24:layout=${s.map((_,i)=>`${i%8*256}_${(i/8|0)*256}`).join('|')},scale=2400:896:flags=lanczos,split[a][b];[a]drawbox=c=0xb8b8b8@1:t=fill:replace=1[z];[z][b]overlay=format=auto:alpha=premultiplied,format=rgb24`;
 x2('ffmpeg',['-y','-v','error','-i',R+A[k]+'.png','-i',R+B[k]+'.png','-filter_complex',f,'-frames:v','1',`${K}poz/${ad}.png`],e=>e?no(e):ok())})));
}

function karakter(g){
const kay=g==='kahin'?'buyucu':'suikastci',Ad={kahin:'Kahin',araf:'Araf',seytan:'ArafSeytan',melek:'ArafMelek'}[g],H=896/3;
const S={};const sayfa=ad=>{if(S[ad])return S[ad];const im=oku(`${K}cikan/${g}_${ad}.png`),A=ayir(im,8,3),p=oku(`${K}poz/${kay}_${ad}.png`);
 for(let i=0;i<p.w*p.h;i++)p.d[i*4+3]=Math.abs(p.d[i*4]-184)+Math.abs(p.d[i*4+1]-184)+Math.abs(p.d[i*4+2]-184)>40?255:0;
 // hücreye ait parçaların alt çizgisi
 const alt=new Array(24).fill(-1),sol=new Array(24).fill(1e9),sag=new Array(24).fill(-1e9);for(let i=0;i<im.w*im.h;i++){const e=A.et[i];if(e<0||im.d[i*4+3]<100)continue;const h=A.P[e].h;if(h>=0){alt[h]=Math.max(alt[h],i/im.w|0);const X=i%im.w-h%8*300;sol[h]=Math.min(sol[h],X);sag[h]=Math.max(sag[h],X)}}
 const yan=sol.map((s,h)=>s<2?2-s:sag[h]>297?297-sag[h]:0);if(yan.some(v=>v))console.log(g,ad,'yana',yan.join(','));
 const kay_=[];for(let h=0;h<24;h++){const r=h/8|0,c=h%8,k=kutu(p,c*300,Math.round(r*H),300,298),d=(g==='kahin'?288:k.y1)+Math.round(r*H)-alt[h];kay_.push(Math.abs(d)<=(g==='kahin'?40:14)?d:0)}
 if(ad==='bf')for(let r=0;r<3;r++){const d=c=>288+Math.round(r*H)-alt[r*8+c];for(const c of [0,1,2,3,6,7])kay_[r*8+c]=d(c);const m=[d(0),d(1),d(2),d(3),d(7)].sort((a,b)=>a-b)[2];kay_[r*8+4]=kay_[r*8+5]=m}
 if(g==='kahin'&&ad==='kosma')for(let r=0;r<3;r++){const m=Math.max(0,Math.min(...kay_.slice(r*8,r*8+8).filter(d=>d>0)));for(let c=0;c<8;c++)kay_[r*8+c]=m}
 return S[ad]={im,A,kay:kay_,yan}};
const ana=Buffer.alloc(4096*4096*4),yet=Buffer.alloc(2304*2304*4),o=256/300;let n=0;
// kare: sayfa adı + sütun -> hedef
const koy=(hedef,hw,sut,i,ad,c,y,kucult=1)=>{const s=sayfa(ad),h=y*8+c,ol=o*kucult,zem=250; // küçültülen kare ayak çizgisine göre oturur
 const ox=c*300+150-128/ol-s.yan[h],oy=kucult===1?y*H-s.kay[h]:y*H-s.kay[h]+zem/o-zem/ol;bas(s.im,s.A,h,ox,oy,ol,hedef,hw,i%sut*256,(i/sut|0)*256)};
const ani=[],kare={};const ekle=ad=>{if(kare[ad])return kare[ad];const t=[];for(let y=0;y<3;y++){t.push([]);for(let c=0;c<8;c++){koy(ana,4096,16,n,ad,c,y);t[y].push(n++)}}return kare[ad]=t};
const V=JSON.parse(fs.readFileSync(R+'KlasVeri.json','utf8').replace(/^\uFEFF/,'')),KL=V.klaslar.find(k=>k.id===kay),ms=ad=>KL.ani.find(a=>a.ad===ad).ms;
const har=(ad,sf,dizi,m)=>{const t=sf.map(ekle);const f=y=>dizi.map(([s,c])=>t[s][y][c]);ani.push({ad,n:dizi.length,ms:m??ms(ad),yan:f(0),on:f(1),arka:f(2)})};
const T=(s,...c)=>c.map(x=>[s,x]),yur=[0,1,2,3,4,5,6,7];
har('bekleme',['dur'],T(0,0,0,1,1,2,2,1,1));har('yurume',['yurume'],T(0,...yur));har('kosma',['kosma'],T(0,0,1,2,3,4,5,6,7));har('oto-atak',['atak'],T(0,0,1,2,3,4,5,6,7));
har('egilme',['dur'],T(0,0,3,3,4,4,4,3,3,0));har('dash',['ol'],T(0,0,0,1,1,2,2,3,3));har('ziplama',['ol'],T(0,0,0,1,1,2,2,3,3));har('takla',['ol'],T(0,0,0,1,1,2,2,3,3));
har('darbe-alma',['dur'],T(0,5,5,6,6,7,7,7,0,0));har('olme',['ol'],T(0,4,4,5,5,5,6,6,7,7));
const B={kahin:[['b12',0,1,2,3,2,0],['b12',4,5,6,7,6,4],['b34',0,1,2,3,1,0],['b34',4,5,6,7,5,4]],
 araf:[['b12',4,5,6,7,5,4],['b34',4,5,6,7,7,4],['b12',0,1,2,3,0,1],['b34',0,1,2,3,1,0]],
 seytan:[['atak',1,2,3,4,5,6],['bf',0,1,2,3,2,0],['bf','k3',4,5,6,6,'k3'],['bf',7,7,7,7,7,'k0']],
 melek:[['bf',0,1,2,3,3,0],['bf','k3','k4',7,7,7,'k0'],['bf','k3',4,5,6,6,'k3'],['bf',7,7,7,7,7,'k0']]}[g];
B.forEach(([sf,...f],b)=>{for(let y=0;y<3;y++)f.forEach((c,i)=>{const no=b*18+y*6+i;if(typeof c==='string')koy(yet,2304,9,no,'dur',+c[1],y,.8);else koy(yet,2304,9,no,sf,c,y,sf==='atak'?.8:{kahin:.92,araf:.88,seytan:.89,melek:.88}[g])})});
yaz(R+`Atlas${Ad}.png`,{w:4096,h:4096,d:ana});yaz(R+`AtlasBeceri${Ad}.png`,{w:2304,h:2304,d:yet});
const kim={kahin:'kahin',araf:'araf',seytan:'araf-seytan',melek:'araf-melek'}[g],s=V.klaslar.findIndex(k=>k.id===kim),yeni={id:kim,atlas:'Atlas'+Ad,saldiri:'oto-atak',ani};if(s<0)V.klaslar.push(yeni);else V.klaslar[s]=yeni;
const py=o=>Array.isArray(o)?'['+o.map(py).join(', ')+']':o&&typeof o==='object'?'{'+Object.entries(o).map(([a,b])=>JSON.stringify(a)+': '+py(b)).join(', ')+'}':JSON.stringify(o);fs.writeFileSync(R+'KlasVeri.json',py(V));
console.log(g,n,'kare');
}

function ekler(is){
if(is==='simge'){const im=oku(K+'cikan/simge.png'),d=Buffer.alloc(512*1024*4),yer=[[0,0],[0,1],[0,2],[0,3],[0,4],[0,5],[0,6],[1,0],[1,1],[1,2],[1,3],[1,4],[1,5],[1,6],[2,1],[2,2],[2,3],[3,1],[3,2],[3,3]];
 yer.forEach(([s,r],i)=>bas(im,null,0,i%5*320+4,(i/5|0)*320+4,128/312,d,512,s*128,r*128,128));yaz(R+'BeceriSimgeEk.png',{w:512,h:1024,d})}
if(is==='portre'){const im=oku(K+'cikan/portre.png'),d=Buffer.alloc(1024*512*4);for(let s=0;s<2;s++)bas(im,null,0,s*768+(s?4:2),4,512/762,d,1024,s*512,0,512);yaz(R+'PortreEk.png',{w:1024,h:512,d})}
if(is==='efekt'){ // üstte yer izleri 4 x 2 (512), altta küçük kareler 8 x 5 (256)
 const d=Buffer.alloc(2048*2560*4),H=2560;
 const yer=oku(K+'cikan/yer.png'),Y=ayir(yer,4,2);for(let i=0;i<8;i++)bas(yer,Y,i,i%4*512,(i/4|0)*512,1,d,2048,i%4*512,(i/4|0)*512,512);
 const e=oku(K+'cikan/efekt.png'),E=ayir(e,8,5);for(let i=0;i<40;i++)bas(e,E,i,i%8*256,(i/8|0)*256,1,d,2048,i%8*256,1024+(i/8|0)*256,256);
 yaz(R+'AtlasEfektEk.png',{w:2048,h:H,d});
 const k=oku(K+'cikan/kol.png'),KA=ayir(k,6,2),q=Buffer.alloc(1536*1024*4);for(let i=0;i<12;i++){const c=i%6,r=i/6|0;for(let y=0;y<512;y++)for(let x=0;x<256;x++){const X=c*256+x,Yy=r*512+y,p=Yy*1536+X,en=KA.et[p];if(en<0||KA.P[en].h!==i)continue;const al=k.d[p*4+3];for(let z=0;z<3;z++)q[p*4+z]=Math.round(k.d[p*4+z]*al/255);q[p*4+3]=al}}
 yaz(R+'AtlasKol.png',{w:1536,h:1024,d:q});}
}

if(is==='poz')await pozCikar();else if(['simge','portre','efekt'].includes(is))ekler(is);else if(['kahin','araf','seytan','melek'].includes(is))karakter(is);else throw new Error('Bilinmeyen iş: '+is);
