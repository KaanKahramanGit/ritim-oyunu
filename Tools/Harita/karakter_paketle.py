"""Karakter animasyon paketlerini haritanın dokusuna çevirir.

Kullanım: python3 karakter_paketle.py <paketler>
<paketler>/<id>/<id>/oyun-icin/ içinde bilgi.json ve hareket PNG'leri olmalı (448 px kareler; satırlar: yan, ön, arka).
Çıktı: Assets/RitimOyunu/Harita/Resources/Harita içindeki Atlas<Ad>.png dosyaları ve KlasVeri.json.
Savaşçı kaydı korunur: onun kılıcı pakette yalnız yandandı, ön ve arka kareler ayrıca hazırlandı.
Gereken: pip install opencv-python-headless numpy pillow
"""
import cv2,numpy as np,json,os,sys
PAKET=sys.argv[1] if len(sys.argv)>1 else '.'
CIKTI=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/RitimOyunu/Harita/Resources/Harita/')
from multiprocessing import Pool
from PIL import Image
K=[('koruyucu','Koruyucu'),('suikastci','Suikastci'),('avci','Avci'),('buyucu','Buyucu'),('davulcu','Davulcu'),('simyaci','Simyaci'),('usta','Usta')]
# açık renkli karakterler haritada solmasın diye parlaklık eğrisi (büyük = daha koyu)
GAM={'koruyucu':.98,'suikastci':.98,'avci':.90,'buyucu':.88,'davulcu':.84,'simyaci':.92,'usta':.88}
SIRA=['bekleme','yurume','kosma','oto-atak','ziplama','egilme','takla','dash','darbe-alma','olme'];YON=['yan','on','arka']
def isle(a):
    k,ad=a;D=f'{PAKET}/{k}/{k}/oyun-icin/';im=cv2.imread(D+ad+'.png',cv2.IMREAD_UNCHANGED)
    al=im[...,3].astype(np.float32)/255;rgb=im[...,:3].copy();rgb[al<.05]=(20,24,32)
    s=cv2.medianBlur(rgb,3);s=cv2.pyrMeanShiftFiltering(s,5,14)
    lab=cv2.cvtColor(s,cv2.COLOR_BGR2LAB).astype(np.float32);L=lab[...,0]/255
    lab[...,0]=np.clip(L**GAM.get(k,.7)*.97+.015,0,1)*255;lab[...,1]=128+(lab[...,1]-128)*1.28;lab[...,2]=128+(lab[...,2]-128)*1.12
    s=cv2.cvtColor(np.clip(lab,0,255).astype(np.uint8),cv2.COLOR_LAB2BGR).astype(np.float32);H=im.shape[0]//448;W=im.shape[1]//448;o={}
    for y in range(H):
        for x in range(W):
            A=al[y*448:y*448+448,x*448:x*448+448];c=s[y*448:y*448+448,x*448:x*448+448]
            p=cv2.resize(c*A[...,None],(256,256),interpolation=cv2.INTER_AREA);a2=cv2.resize(A,(256,256),interpolation=cv2.INTER_AREA)
            d=cv2.GaussianBlur(cv2.dilate(a2,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(3,3))),(0,0),.5);oa=np.maximum(a2,d*.95)
            p=p+np.array([17,20,26],np.float32)*(oa-a2)[...,None]      # onceden carpilmis renk
            o[y,x]=np.dstack([np.clip(p,0,255)[...,::-1],oa*255]).astype(np.uint8)
    return k,ad,o
if __name__=='__main__':
    R={}
    with Pool() as p:
        for k,ad,o in p.imap_unordered(isle,[(k,a) for k,_ in K for a in SIRA]): R[k,ad]=o
    out=json.load(open(CIKTI+'KlasVeri.json'))['klaslar'][:1]
    for k,Ad in K:
        B=json.load(open(f'{PAKET}/{k}/{k}/oyun-icin/bilgi.json'))['hareketler'];hu=[];yer={}
        for ad in SIRA:
            assert B[ad]['yonler']==YON
            for y in range(3):
                for x in range(B[ad]['kare']): yer[ad,y,x]=len(hu);hu.append(R[k,ad][y,x])
        # 256 hucreye sigsin: neredeyse ayni kareler ortak kullanilir
        kucuk=np.stack([cv2.resize(h,(48,48),interpolation=cv2.INTER_AREA).astype(np.float32).ravel() for h in hu]);n=len(hu);es=list(range(n));cift=[]
        for i in range(n):
            d=np.abs(kucuk[i+1:]-kucuk[i]).mean(1);cift+= [(float(v),i,i+1+j) for j,v in enumerate(d) if v<4]
        cift.sort();kalan=n
        for v,i,j in cift:
            if kalan<=256 and v>.6:break
            while es[i]!=i:i=es[i]
            if es[j]!=j or i==j:continue
            es[j]=i;kalan-=1;son=v
        def kok(i):
            while es[i]!=i:i=es[i]
            return i
        tek=sorted({kok(i) for i in range(n)});no={t:i for i,t in enumerate(tek)};assert len(tek)<=256
        A=np.zeros((4096,4096,4),np.uint8)
        for t,i in no.items(): r,q=divmod(i,16);A[r*256:r*256+256,q*256:q*256+256]=hu[t]
        Image.fromarray(A).save(f'{CIKTI}Atlas{Ad}.png',compress_level=9)
        print(k,n,'->',len(tek),'en buyuk fark %.2f'%(son if kalan<n else 0))
        out.append({'id':k,'atlas':'Atlas'+Ad,'saldiri':'oto-atak','ani':[{'ad':ad,'n':B[ad]['kare'],'ms':{'suikastci':65,'avci':78,'buyucu':85,'davulcu':85,'simyaci':85,'koruyucu':95,'usta':95}[k] if ad=='oto-atak' else B[ad]['kare_suresi_ms'],**{YON[y]:[no[kok(yer[ad,y,x])] for x in range(B[ad]['kare'])] for y in range(3)}} for ad in SIRA]})
    json.dump({'klaslar':out},open(CIKTI+'KlasVeri.json','w'))
