# Silahi ayri cizilen karakterin kareleri (sira: elde_kes, elde_doku, elde_veri). Ham GIF'ler depoda degildir; cubuk (#FF00FF) elin yerini ve acisini verir.
import numpy as np,cv2,math,json,pickle
from PIL import Image,ImageDraw
import elde_doku as Q
A,ani,E,ilk=pickle.load(open('elde/atlas.pkl','rb'));S=256/448
# --- Savasci'nin kendi kilici
im=np.array(Image.open('yon/savasci.png').convert('RGBA'));p0,p1=np.array([612.,438.]),np.array([441.,918.]);u=(p1-p0);L=np.hypot(*u);u/=L;n=np.array([-u[1],u[0]])
BOY=540;k=BOY/540;M=np.float32([[n[0],n[1],0],[-u[0],-u[1],0]]);c=(p0+p1)/2;M[:,2]=[270-M[0,:2]@c,270-M[1,:2]@c]
st=cv2.warpAffine(im,M,(540,540),flags=cv2.INTER_CUBIC);mx=st[...,:3].max(2).astype(int);alt=270+L/2;yy,xx=np.mgrid[:540,:540]
duvar=((mx<34)&(st[...,3]>200)).astype(np.uint8);bolge=(abs(xx-270)<62)&(yy<alt-113)&(yy>270-L/2-6);g=((duvar==0)|~bolge).astype(np.uint8)
g=cv2.erode(g,np.ones((2,2)));_,l=cv2.connectedComponents(np.pad(g,1,constant_values=1),connectivity=4);ic=(l!=l[0,0])[1:-1,1:-1]&bolge;ic=cv2.morphologyEx(ic.astype(np.uint8),cv2.MORPH_OPEN,np.ones((3,3)))
nn,l,s,_=cv2.connectedComponentsWithStats(ic);ic=l==(1+np.argmax(s[1:,4]));K=np.zeros((540,540,4),np.uint8);K[ic]=st[ic];K[ic,3]=255
pi=Image.fromarray(K);sap=Image.new('RGBA',pi.size);d=ImageDraw.Draw(sap);y0,y1=int(alt-122),int(alt-14);d.rectangle((257,y0,283,y1),fill=(74,50,42,255),outline=(17,14,12,255),width=4)
for y in range(y0+14,y1-4,16): d.line((258,y,282,y-9),fill=(30,22,20,255),width=4)
d.polygon([(252,y1-4),(288,y1-4),(292,y1+8),(282,y1+20),(258,y1+20),(248,y1+8)],fill=(120,112,110,255),outline=(17,14,12,255));d.line([(252,y1-4),(288,y1-4),(292,y1+8),(282,y1+20),(258,y1+20),(248,y1+8),(252,y1-4)],fill=(17,14,12,255),width=5);sap.alpha_composite(pi);d=ImageDraw.Draw(sap);yg=y0-4;G=[(228,yg-15),(318,yg-15),(324,yg-6),(318,yg+10),(228,yg+10),(222,yg-6)];d.polygon(G,fill=(112,104,102,255));d.line(G+G[:2],fill=(17,14,12,255),width=6);d.line([(234,yg-8),(312,yg-8)],fill=(150,141,138,255),width=5)
k=np.array(sap).astype(np.float32);k[...,:3]*=k[...,3:]/255;ks=cv2.resize(k,(448,448),interpolation=cv2.INTER_AREA);s_,a_=Q.boya(ks);kend=Q.kucult(s_,a_);h=ilk+math.ceil((E[:,5].max()+1)/16);A[h//16*256:h//16*256+256,h%16*256:h%16*256+256]=kend
kendi=dict(hucre=int(h),boy=round(540/870,3),tutx=.5,tuty=round((alt-62)/540,3));print(kendi)
Image.fromarray(A).save('elde/AtlasSavasci.png',compress_level=9)
# --- veri
U=Q.U;KV=json.load(open(U+'KlasVeri.json'));sv=KV['klaslar'][0];sv['satir']=32;sv['ani']=ani
sv['el']=dict(yama=int(ilk*16),kendi=kendi,x=[round(float(v),1) for v in E[:,0]],y=[round(float(v),1) for v in E[:,1]],aci=[round(float(v)) for v in E[:,2]],kat=[int(v) for v in E[:,3]],oran=[round(float(v),2) for v in E[:,4]],no=[int(v) for v in E[:,5]],px=[int(v) for v in E[:,6]],py=[int(v) for v in E[:,7]])
json.dump(KV,open('elde/KlasVeri.json','w'),separators=(',',':'))
EV=json.load(open(U+'EsyaVeri.json'));cift='kor-cekici gemi-capasi miknatis-gurz koz ters-akinti kutup devirici cellat-baltasi kursun-tokmak ekin-tirpani sancak-mizragi uc-mizragi kapi-bekcisi'.split();sur='yalanci-kilic mezar-tasi'.split()
ek={**{a:-26 for a in 'olu-cagiran emanet-asa susturan-asa'.split()},**{a:-28 for a in 'seken-yay igneli-yay cingirakli-yay olta'.split()},**{a:48 for a in 'kurmali-arbalet kazik-arbaleti siperli-arbalet agizdan-dolma tekrarli-tufek geri-tepen uyku-dikeni felc-dikeni'.split()}}
dik='fener yag-tulumu uc-sayfa savas-borusu tas-davul suriken cember-bicak kusatma-havani'.split()
for e in EV['esyalar']:
    if e['id'] in('sancak-mizragi','uc-mizragi') and e['boy']>1: e['boy']=round(e['boy']*.7,3)
    e['tutus']=2 if e['id'] in sur else 1 if e['id'] in cift else 0;e['ek']=ek.get(e['id'],0);e['dik']=e['id'] in dik
json.dump(EV,open('elde/EsyaVeri.json','w'),indent=0)
pickle.dump((A,ani,E,EV,kendi,ilk),open('elde/son.pkl','wb'))
