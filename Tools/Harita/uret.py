"""Harita ureticisi (2400 x 2400). Bes element bolgesi, dort karisim, iki ozel yer.
Eski sayfadaki kurallarin (Tools/Harita/onizleme) aynisi; plan asagidadir. Cikti: ./cikti"""
import numpy as np,json,math,cv2,os,sys
from numba import njit
N=2400;EN=N//8;np.random.seed(11);R=np.random.default_rng(1207);rnd=R.random
os.makedirs('cikti',exist_ok=True);F=np.float32
YESIL,BUZ,YILD,ATES,KARA,BY,YA,AK,KB,YANAR,CUKUR=range(11)
C=1200
# ad, element, zemin, x, y, agirlik(yaricap), tepelik, agac yogunlugu, agac turleri
BOLGE=[
 ('Orta ova',0,1,1200,1190,175,3.4,.05,['mese','hus']),('Güney çayırları',0,1,1215,1500,170,4,.12,['mese','hus']),('Batı çayırları',0,1,850,1230,150,4,.14,['mese','hus']),
 ('Ulu orman',0,2,930,930,170,5,.6,['cam','cam','mese']),('Göller yöresi',0,4,900,1530,160,2.4,.16,['hus','olu']),('Doğu bayırları',0,5,1560,1250,150,9,.09,['mese','hus']),
 ('Altın bayırlar',0,5,1450,900,160,11,.07,['mese']),('Kızıl koru',0,8,1530,1530,160,6,.44,['kizil','kizil','hus']),
 ('Buzul kıyısı',1,7,1190,170,190,4,.16,['karli']),('Karlı orman',1,7,960,400,175,5,.55,['karli']),('Donmuş göller',1,7,1230,420,165,2,.12,['karli']),('Köknar etekleri',1,7,1440,570,150,8,.42,['karli','karli','cam']),('Buz yarıkları',1,7,1060,650,140,9,.12,['karli','olu']),
 ('Fırtına yaylası',2,11,1990,1190,185,8,.05,['olu']),('Bakır tepeler',2,11,2240,1010,165,12,.06,['olu']),('Rasathane sırtı',2,11,1790,980,150,9,.07,['olu','cam']),('Cam çölü',2,11,2220,1380,165,4,.02,['olu']),('Yanık direkler',2,11,1780,1420,145,6,.10,['olu']),
 ('Yanık topraklar',3,9,1190,1960,185,5,.22,['olu']),('Dökümhane ovası',3,9,1440,2110,170,4,.08,['olu']),('Lav gölleri',3,9,1200,2230,165,5,.06,['olu']),('Kül ormanı',3,9,950,2060,170,5,.5,['olu']),('Kızgın etekler',3,9,1370,1800,140,9,.2,['olu','kizil']),
 ('Sisli bataklık',4,12,400,1340,180,2,.26,['olu','kadim']),('Kadim orman',4,12,520,1060,175,4,.5,['kadim','cam','kadim']),('Mezarlık',4,12,190,1210,165,3,.1,['olu']),('Kök geçitleri',4,12,630,1290,135,6,.34,['kadim','olu']),('Gece korusu',4,12,220,1470,150,4,.42,['kadim','olu']),
 ('Fırtınalı buzul',5,13,1950,450,250,6,.08,['karli','olu']),('Şimşek kıyısı',5,13,2190,210,190,4,.05,['olu']),('Çatlak buzlar',5,13,1730,700,160,9,.14,['karli']),
 ('Kül fırtınası',6,14,1960,1960,250,7,.08,['olu']),('Cam kraterleri',6,14,2200,2190,190,8,.04,['olu']),('Kor tepeleri',6,14,1740,1730,160,11,.1,['olu']),
 ('Kül altı şehir',7,16,440,1960,250,3,.07,['olu']),('Sönmüş liman',7,16,200,2190,190,3,.08,['olu']),('Is vadisi',7,16,670,1740,160,8,.2,['olu']),
 ('Ölü kış',8,15,440,440,250,5,.3,['olu','karli']),('Donmuş mezarlar',8,15,200,210,190,4,.12,['olu']),('Sessiz orman',8,15,680,700,165,5,.5,['kadim','karli','olu']),
]
# ozel: ad, element, zemin, x, y, yaricap
OZEL=[('Donmuş yanardağ',YANAR,17,1590,215,92),('Fırtına çukuru',CUKUR,12,185,890,92)]
YOL=[
 [(1200,1190),(1240,1090),(1115,960),(1110,840),(1190,700),(1240,560),(1210,430),(1230,290),(1230,150)],
 [(1200,1190),(1370,1170),(1530,1200),(1660,1190),(1800,1150),(1980,1190),(2130,1170),(2270,1180)],
 [(1200,1190),(1290,1300),(1300,1450),(1290,1600),(1250,1740),(1210,1950),(1300,2110),(1250,2265)],
 [(1200,1190),(1030,1215),(870,1200),(740,1180),(590,1180),(420,1190),(270,1230),(132,1200)],
 [(1530,1200),(1480,1350),(1365,1486),(1300,1500),(1160,1590),(1035,1486),(930,1370),(870,1200),(930,1040),(1035,914),(1115,900),(1240,860),(1365,914),(1470,1050),(1530,1200)],
 [(1210,430),(1400,520),(1560,600),(1740,690),(1850,830),(1800,980),(1900,1090),(1980,1190),(1940,1330),(1800,1420),(1760,1580),(1740,1740),(1590,1790),(1400,1800),(1210,1950),(1010,1980),(860,1880),(670,1740),(620,1590),(560,1420),(420,1340),(420,1190),(520,1040),(560,870),(680,700),(850,560),(960,420),(1100,470),(1210,430)],
 [(1740,690),(1850,560),(1960,450),(2060,340),(2170,215)],[(1740,1740),(1850,1850),(1960,1970),(2070,2080),(2175,2185)],
 [(670,1740),(560,1850),(440,1960),(330,2080),(225,2190)],[(680,700),(570,580),(440,450),(330,330),(215,215)],
 [(1230,290),(1400,330),(1520,350),(1590,300),(1590,215)],[(420,1190),(300,1080),(250,980),(185,890)],
 [(1365,914),(1450,800),(1440,660),(1400,520)],[(1365,1486),(1500,1540),(1640,1650),(1740,1740)],[(1035,1486),(900,1560),(780,1650),(670,1740)],[(1035,914),(920,860),(800,770),(680,700)],
 [(1530,1200),(1620,1300),(1700,1380),(1800,1420)],[(1980,1190),(2110,1070),(2240,1010)],[(1980,1190),(2100,1300),(2220,1380)],[(1210,1950),(1330,2030),(1440,2110)],[(1010,1980),(960,2070),(1060,2210),(1200,2230)],
 [(420,1340),(310,1420),(220,1470)],[(1960,450),(2080,560),(2200,640)],[(1960,1970),(2080,1840),(2200,1760)],[(440,1960),(310,1850),(190,1780)],[(440,450),(300,560),(170,640)],
]
NEHIR=[ # buz bolgesinde donar, ates bolgesinde lav olur
 [(1340,330),(1300,480),(1330,640),(1270,770),(1285,960),(1330,1090),(1415,1260),(1440,1420),(1570,1610),(1600,1665)],
 [(1010,1330),(890,1340),(780,1390),(640,1385),(500,1400),(420,1420)],[(740,900),(760,1040),(800,1130),(790,1250),(780,1390)],
 [(1080,560),(930,520),(840,440)],[(2080,820),(2060,960),(2120,1130),(2060,1290),(2110,1480),(2050,1600)],
 [(1330,1880),(1290,2030),(1130,2090),(1090,2200),(1150,2310)],[(1580,2010),(1480,2030),(1290,2030)],[(1880,1800),(2010,1880),(2050,2020),(1950,2170),(2010,2290)],
 [(560,1960),(450,2090),(370,2150),(350,2260)],[(2050,520),(1950,560),(1870,640)],[(330,440),(420,560),(400,660),(490,740)],
]
GOL=[(970,1555,46),(860,1480,28),(1020,1640,24),(1600,1665,34),(1420,1270,16),(760,1080,18),(1180,1050,12),(1480,1000,14),
 (1250,450,62),(1120,330,30),(1340,330,26),(840,430,36),(1080,560,20),(2060,1300,22),(2180,1240,20),
 (1200,2210,58),(1120,2110,34),(1290,2030,24),(1480,2020,26),(1010,2180,24),(1330,1880,16),(400,1430,58),(480,1330,30),(300,1330,26),(640,1390,22),(560,1130,18),(230,1330,16),
 (1870,640,30),(2050,520,26),(2230,420,24),(2050,2020,34),(1880,1800,22),(2130,2200,26),(350,2260,34),(560,1950,24),(330,440,30),(490,740,24),(520,300,22),(1555,190,20),(1625,235,14)]
BAZ=[('Turuncu base',1365,1486),('Mavi base',870,1200),('Sarı base',1035,914),('Yeşil base',1365,914),('Kızıl base',1530,1200),('Mor base',1035,1486)]
SABIT=[('cikis',1262,1130,'Eski kuyu kapısı'),('cikis',1230,140,'Kuzey kapısı'),('cikis',2280,1180,'Doğu kapısı'),('cikis',1250,2272,'Köz kapısı'),('cikis',122,1200,'Batı iskelesi'),
 ('cikis',2180,205,'Fırtına geçidi'),('cikis',2185,2195,'Kül geçidi'),('cikis',215,2200,'Is kapısı'),('cikis',205,205,'Donuk kapı'),('cikis',820,1640,'Göl iskelesi'),
 ('boss',1455,1370,'Boynuzlu Kral’ın halkası'),('boss',1050,2250,'Kül Devi’nin arenası'),('boss',1590,205,'Donmuş yanardağın kalbi'),('boss',185,880,'Fırtına çukurunun dibi'),('boss',1010,240,'Buzun altındaki'),('boss',2110,960,'Bakır taç'),('boss',2010,340,'Şimşek yutan'),('boss',300,1980,'Külün bekçisi'),
 ('agac',900,985,'Ulu ağaç'),('agac',540,1000,'Kadim kök'),('agac',250,1520,'Gece ağacı')]
CEMBER={0:['Yankı taşları','Davul taşları'],1:['Buz çanları'],2:['Uğultu halkası','Bakır halka'],3:['Köz halkası'],4:['Kök halkası','Fısıltı taşları'],5:['Donuk şimşek'],6:['Cam halka'],7:['Is taşları'],8:['Ölü çanlar']}
HARABE={0:['Yosunlu su evi','Eski değirmen köyü','Dere kenarı evi','Terk edilmiş su evi'],1:['Donmuş gemi','Buzda kalan liman','Beyaz güverte'],2:['Kırık rasathane','Suskun kubbe','Yıldız kuyusu'],3:['Kor kapısı','Yanık kapı','Eski ocak kapısı'],4:['Unutulmuş mezarlık','Kök basmış mezar','Sessiz türbe'],5:['Şimşekli liman','Donuk rasathane'],6:['Cam rasathanesi','Kızgın kapı'],7:['Kül kapısı','Küllü mezarlık'],8:['Donmuş mezarlık','Hayalet gemi']}
MAG=['Fısıltı mağarası','Kırık diş ini','Kör yarasa oyuğu','Damlataş','Unutulan maden','Soğuk nefes','Yılan boğazı','Derin yankı','Kemik kuyusu','Paslı kazma ocağı','Gölge ağzı','Taş rahmi','Çatlak kubbe','Islak merdiven','Kurt boğazı','Sönmüş ocak','Mantar dehlizi','Kristal yarığı','Sessiz mahzen','Köstebek yolu','Kara damar','Dipsiz çatlak','Eski sığınak','Titreyen oda']
SERGI=[(1140,1325,1232,1555),(1150,975,1218,1033)]  # binalar, yaratiklar: duz kalir
KARMA={0:(0,),1:(1,),2:(2,),3:(3,),4:(4,),5:(1,2),6:(2,3),7:(3,4),8:(4,1),9:(1,3),10:(4,2)}
# ---------------------------------------------------------------- gurultu
G=R.random((256,256)).astype(F)
@njit(cache=True)
def vn1(x,y,G):
    i=math.floor(x);j=math.floor(y);f=x-i;g=y-j;f=f*f*(3-2*f);g=g*g*(3-2*g);a=int(i)&255;b=(a+1)&255;c=int(j)&255;d=(c+1)&255
    return (G[c,a]*(1-f)+G[c,b]*f)*(1-g)+(G[d,a]*(1-f)+G[d,b]*f)*g
vn=lambda x,y:vn1(x,y,G)
@njit(cache=True)
def uz2(x,y,S):
    m=1e18
    for s in range(S.shape[0]):
        a=S[s,0];b=S[s,1];vx=S[s,2]-a;vy=S[s,3]-b;t=((x-a)*vx+(y-b)*vy)/(vx*vx+vy*vy+1e-9);t=0. if t<0 else 1. if t>1 else t;p=x-a-vx*t;q=y-b-vy*t;d=p*p+q*q
        if d<m:m=d
    return math.sqrt(m)
def par(L): return np.array([[*a,*b] for l in L for a,b in zip(l,l[1:])],np.float64)
def egri(l,n=4):  # koseleri yumusat
    p=np.array(l,float);
    for _ in range(2):
        q=[p[0]]
        for a,b in zip(p,p[1:]): q+= [a*.75+b*.25,a*.25+b*.75]
        q.append(p[-1]);p=np.array(q)
    return [tuple(v) for v in p]
yS=par([egri(l) for l in YOL]);nS=par([egri(l) for l in NEHIR])
# daglar: bolgeleri ayiran kirik halkalar ve ic sirtlar
DAG=[]
def yay(cx,cy,r,a0,a1,w,h):
    n=max(2,int(abs(a1-a0)*r/45));DAG.append(([(cx+math.cos(a0+(a1-a0)*i/n)*r*(1+.05*math.sin(i*1.7)),cy+math.sin(a0+(a1-a0)*i/n)*r*(1+.05*math.cos(i*2.3))) for i in range(n+1)],w,h))
for k in range(18):
    a=k/18*6.2832;yay(C,C,590+rnd()*50,a+.03,a+.03+.2+rnd()*.07,26+rnd()*14,14+rnd()*7)
for k in range(4):            # element ile karisim arasindaki sinirlar
    for s in(-1,1):
        a=-math.pi/2+k*math.pi/2+s*.42
        for r0 in(690,860,1030):
            if rnd()<.8: DAG.append(([(C+math.cos(a+rnd()*.05)*r,C+math.sin(a+rnd()*.05)*r) for r in(r0,r0+60,r0+110+rnd()*20)],22+rnd()*12,12+rnd()*7))
for i in range(46):
    x,y=150+rnd()*2100,150+rnd()*2100
    if math.hypot(x-C,y-C)<470: continue
    a=rnd()*6.28;p=[(x,y)]
    for _ in range(3+int(rnd()*4)): a+=rnd()*1.2-.6;x+=math.cos(a)*42;y+=math.sin(a)*42;p.append((x,y))
    DAG.append((p,16+rnd()*18,9+rnd()*9))
DAG+=[([(1010,1060),(1040,1090)],17,9),([(1420,1060),(1450,1130)],18,10),([(1620,980),(1600,1080)],22,12),([(830,1360),(800,1400)],15,8)]
DS=[];DW=[]
for p,w,h in DAG:
    s=par([p]);DS.append(s);DW+= [(w,h)]*len(s)
DS=np.vstack(DS);DW=np.array(DW)
B=np.array([[b[3],b[4],b[5],b[6]] for b in BOLGE],float);BE=np.array([b[1] for b in BOLGE]);BZ=np.array([b[2] for b in BOLGE]);OZ=np.array([[o[3],o[4],o[5]] for o in OZEL],float);SG=np.array(SERGI,float);GL=np.array(GOL,float)
DZ=np.array([3,7,11,9,3,13,14,16,15,17,3])
@njit(cache=True)
def yer(N,G,B,BE,BZ,OZ,SG,GL,yS,nS,DS,DW,DZ):
    zem=np.zeros((N,N),np.uint8);Hh=np.zeros((N,N),np.float32);Mt=np.zeros((N,N),np.float32);bo=np.zeros((N,N),np.uint8);kir=np.zeros((N,N),np.float32);yol=np.zeros((N,N),np.float32);el=np.zeros((N,N),np.uint8);nb=len(B)
    yum=lambda v:(0. if v<=0 else 1. if v>=1 else v*v*(3-2*v))
    sk=np.zeros(nb)
    for y in range(N):
        for x in range(N):
            a=vn1(x/34,y/34,G)-.5;b=vn1(x/34+90,y/34+40,G)-.5;a2=vn1(x/8,y/8+50,G)-.5;b2=vn1(x/8+70,y/8,G)-.5;a3=vn1(x/95+30,y/95,G)-.5;b3=vn1(x/95,y/95+60,G)-.5
            bx=x+a*56+a2*9+a3*210;by=y+b*56+b2*9+b3*210;wx=x+a*15+a2*3;wy=y+b*15+b2*3;e=0;m=1e9
            for i in range(nb):
                sk[i]=math.hypot(bx-B[i,0],by-B[i,1])/B[i,2]
                if sk[i]<m:m=sk[i];e=i
            ta=0.;tw=0.
            for i in range(nb):
                w=math.exp(-7*(sk[i]-m));ta+=w*B[i,3];tw+=w
            ta/=tw;E=BE[e];z=BZ[e];oz=-1;halka=0.
            for i in range(len(OZ)):
                d=math.hypot(x+a*14+a2*4-OZ[i,0],y+b*14+b2*4-OZ[i,1]);v=(1-abs(d-OZ[i,2]-8)/17)*17
                if v>halka:halka=v
                if d<OZ[i,2]+8:oz=i
            if oz==0:E=9;z=17
            if oz==1:E=10;z=12
            Rd=uz2(x+a2*4,y+b2*4,yS);Rv=uz2(wx,wy,nS)-3.6-vn1(x/15,y/15,G)*3.4;ky=min(x,y,N-1-x,N-1-y)-30+a*44+a2*8+a3*46;g0=1e9
            for i in range(len(GL)):
                d=math.hypot(x+a*22+a2*6-GL[i,0],y+b*22+b2*6-GL[i,1])-GL[i,2]
                if d<g0:g0=d
            ic=min(Rv,g0)
            duz=1.
            for i in range(len(SG)):
                d=max(SG[i,0]-x,x-SG[i,2],SG[i,1]-y,y-SG[i,3]);duz=min(duz,yum((d-3)/22))
                if d<14: ic=max(ic,16.-d)
            su=min(ic,ky);donuk=(E==1 or E==5 or E==8) and ic<ky
            mt=halka;dn=.72+.56*vn1(x/17+9,y/17,G);kn=.6+.75*vn1(x/10,y/10+33,G)
            px=x+a*9+a3*26;py=y+b*9+b3*26
            for s in range(len(DS)):
                if abs(px-DS[s,0])>150 or abs(py-DS[s,1])>150: continue
                v=(1-uz2(px,py,DS[s:s+1])*dn/DW[s,0])*DW[s,1]
                if v>mt:mt=v
            mt*=kn*yum((Rd-4)/9)*(yum((su-2)/9))*duz
            q=mt/4.2;f=q-math.floor(q);mt=(math.floor(q)+yum((f-.3)/.7))*4.2
            h=.25+ta*(vn1(x/36+5,y/36,G)*.65+vn1(x/15,y/15+80,G)*.35)*yum(su/13)*(.18+.82*duz)+mt
            if mt>2.2: z=DZ[E]
            if su<0:
                if donuk: z=18;h=.12
                elif Rd<2.1 and ic<0: z=10;h=.35
                else: z=0;h=-1.
            zem[y,x]=z;Hh[y,x]=h;Mt[y,x]=mt if z else 0;bo[y,x]=e if oz<0 else nb+oz;kir[y,x]=max(su,3.) if z==18 else su;el[y,x]=E;t=1-(Rd-.8)/2.4;yol[y,x]=(0. if t<0 else 1. if t>1 else t)*255 if z else 0
    return zem,Hh,Mt,bo,kir,yol,el
print('zemin...',flush=True);zem,Hh,Mt,bo,kir,yolM,el=yer(N,G,B,BE,BZ,OZ,SG,GL,yS,nS,DS,DW,DZ)
yolM[zem==18]=0
# ---------------------------------------------------------------- yerler
kis=lambda v,a=0.,b=1.:a if v<a else b if v>b else v
def yum(v): v=kis(v);return v*v*(3-2*v)
H=lambda x,y:(int(kis(math.floor(y),0,N-1)),int(kis(math.floor(x),0,N-1)))
YR=dict(cikis=8,boss=15,cember=9,harabe=13,kule=4,agac=9,baz=14)
poi=[dict(t='baz',x=x,y=y,ad=a,r=14,no=i,sev=1+i%2,zor=0) for i,(a,x,y) in enumerate(BAZ)];baz=list(poi)
def yeni(t,x,y,ad,r=None,**k): p=dict(t=t,x=x,y=y,ad=ad,r=r or YR[t],no=-1,sev=0,zor=0);p.update(k);poi.append(p);return p
cn=0
for t,x,y,ad in SABIT:
    p=yeni(t,x,y,ad)
    if t=='cikis': p['no']=cn;cn+=1
def ac(p):
    r=p['r'];x0,y0=int(p['x']),int(p['y'])
    for y in range(-r-3,r+4):
        for x in range(-r-3,r+4):
            j,i=y0+y,x0+x
            if not(2<=i<N-2 and 2<=j<N-2): continue
            d=math.hypot(x,y)
            if d<r+2+vn(x+50,y+50)*2 and zem[j,i] in(0,18): zem[j,i]=BZ[bo[j,i]] if bo[j,i]<len(BZ) else 17;Hh[j,i]=.3;kir[j,i]=max(3,kir[j,i])
            if d<r+2: Mt[j,i]=0
for p in poi: ac(p)
@njit(cache=True)
def dolas(zem,Mt,y0,x0):
    N=len(zem);g=np.zeros((N,N),np.uint8);q=np.empty(N*N,np.int64);q[0]=y0*N+x0;g[y0,x0]=1;h=0;t=1
    while h<t:
        k=q[h];h+=1;y=k//N;x=k%N
        for a,b in((0,1),(0,-1),(1,0),(-1,0)):
            i=x+b;j=y+a
            if 0<=i<N and 0<=j<N and not g[j,i] and zem[j,i] and Mt[j,i]<2.5:g[j,i]=1;q[t]=j*N+i;t+=1
    return g
gor=dolas(zem,Mt,1190,1200);print('yurunen alan %',gor.mean()*100)
for p in poi: assert gor[H(p['x'],p['y'])],p
bUz=lambda x,y:min(math.hypot(b['x']-x,b['y']-y) for b in baz)
def bos(x,y,m): return all((p['x']-x)**2+(p['y']-y)**2>=(m+p['r'])**2 for p in poi)
def sergide(x,y,m): return any(a-m<x<c+m and b-m<y<d+m for a,b,c,d in SERGI)
ZOR={0:0,1:1,2:1,3:2,4:1,5:3,6:3,7:3,8:3,9:4,10:4}
def zor(x,y): e=el[H(x,y)];return int(kis(1+math.floor(bUz(x,y)/160)+(ZOR[e]+1)//2,1,5))
rs=lambda:(28+int(rnd()*(N-56)),28+int(rnd()*(N-56)))
def ara(kos,n,dene=400000):
    k=0
    for _ in range(dene):
        if k>=n: return
        x,y=rs()
        if gor[y,x] and not sergide(x,y,12) and kos(x,y): k+=1;yield x,y
    print('eksik kaldi',n,k)
duz=lambda x,y:Mt[y,x]<.5 and kir[y,x]>10 and yolM[y,x]<1 and zem[y,x]!=18
say=lambda e:{0:1}.get(e,1)
for sozluk,t in((CEMBER,'cember'),(HARABE,'harabe')):
    for e,L in sozluk.items():
        for ad in L:
            for x,y in ara(lambda x,y:el[y,x]==e and duz(x,y) and bos(x,y,55) and bUz(x,y)>70,1): ac(yeni(t,x,y,ad))
KULE=['Ova','Orman','Bayır','Göl','Koru','Sınır','Buz','Kar','Rüzgâr','Bakır','Köz','Kül','Bataklık','Kök','Fırtına','Cam','Is','Ölüm','Şafak','Kervan','Yankı','Taç']
nk=0
for e,n in((0,5),(1,3),(2,3),(3,3),(4,3),(5,1),(6,1),(7,1),(8,1)):
    for x,y in ara(lambda x,y:el[y,x]==e and duz(x,y) and bos(x,y,95),n): yeni('kule',x,y,KULE[nk]+' kulesi');nk+=1
nm=0
def mag(x,y,yr):
    global nm;yeni('magara',x,y,MAG[nm%24]+['',' II',' III',' IV',' V'][nm//24],4,zor=zor(x,y),yer=yr);nm+=1
for x,y in ara(lambda x,y:Mt[y,x]<1.2 and Mt[y-5,x]>3.5 and Mt[y+4,x]<1 and zem[y+4,x] and bos(x,y,48),62): mag(x,y,'dag')
for x,y in ara(lambda x,y:duz(x,y) and bos(x,y,60),34): mag(x,y,'orman')
AILE={0:[0,0,0,2],1:[0,2,2],2:[1,2,2],3:[2],4:[1],5:[2,1,0],6:[2],7:[1,2],8:[1,1,0],9:[2],10:[1]}
KAD=[('Boynuzlu gözcüleri','Boynuzlu kampı','Büyük Boynuzlu kampı'),('Kayıp izleri','Kayıp kampı','Büyük Kayıp kampı'),('Taşkan izleri','Taşkan yuvası','Büyük Taşkan yuvası')]
kamplar=[]
def kampKos(e): return lambda x,y:(el[y,x]==e) and duz(x,y) and bUz(x,y)>75 and bos(x,y,34)
alan=np.bincount(el[gor>0],minlength=11);print('alan',alan)
for e in range(9):
    for x,y in ara(kampKos(e),max(3,round(alan[e]/alan.sum()*132))):
        z=zor(x,y);a=AILE[e][int(rnd()*len(AILE[e]))];kamplar.append((yeni('kamp',x,y,KAD[a][2 if z>3 else 1 if z>1 else 0],9 if z>3 else 7,zor=z),a))
print('yer',len(poi),'magara',nm,'kamp',len(kamplar))
# ---------------------------------------------------------------- kaynaklar
SOL=lambda *a:lambda z,m,s:z in a
KAY=dict(odun=(200,SOL(2,8,7,12,15)),tas=(190,SOL(1,5,3,7,11,13)),lif=(130,SOL(1,4,12)),kil=(110,lambda z,m,s:2.5<s<9 and z not in(7,18,13,15)),sifali=(140,SOL(2,4,12,15)),
 komur=(130,SOL(9,14,16)),demir=(130,lambda z,m,s:m>4),altin=(80,lambda z,m,s:m>4 and z!=1),kristal=(110,SOL(7,13,11,17,15,16)))
dug=[];DI={}
def dBos(x,y,m):
    a,b=int(x)//24,int(y)//24
    return all((p['x']-x)**2+(p['y']-y)**2>=m*m for j in range(b-1,b+2) for i in range(a-1,a+2) for p in DI.get((i,j),()))
def dKoy(t,x,y):
    u=bUz(x,y);mx=3 if u<90 else 4 if u<350 else 6;f=rnd;p=dict(t=t,x=x,y=y,r=3,mik=0 if f()<.12 else mx,max=mx,yer=[])
    for i in range(mx): p['yer'].append(dict(a=round(math.cos(i/mx*6.283+f())*(1+f()*1.9),3),b=round(math.sin(i/mx*6.283+f())*(.8+f()*1.3),3),s=round(.85+f()*.35,3),f=bool(f()<.5)))
    dug.append(p);DI.setdefault((int(x)//24,int(y)//24),[]).append(p)
dz=lambda x,y:gor[y,x] and Mt[y,x]<1 and zem[y,x] not in(0,10,18) and kir[y,x]>2 and yolM[y,x]<1
for b in baz:
    for i,t in enumerate(('odun','tas','lif')):
        for d in range(300):
            a=i*2.1+rnd()*1.6;u=21+rnd()*16+d*.05;x,y=int(b['x']+math.cos(a)*u),int(b['y']+math.sin(a)*u)
            if dz(x,y) and bos(x,y,3) and dBos(x,y,10): dKoy(t,x,y);break
for t,(n,kos) in KAY.items():
    def k2(x,y):
        if not dz(x,y): return False
        m=max(Mt[max(0,y-6),x],Mt[min(N-1,y+6),x],Mt[y,x+6],Mt[y,x-6])
        return kos(zem[y,x],m,kir[y,x]) and not(t in('altin','kristal') and bUz(x,y)<140) and bos(x,y,5) and dBos(x,y,22)
    for x,y in ara(k2,n): dKoy(t,x,y)
# ---------------------------------------------------------------- yapilar
OL={v['ad']:v for v in json.load(open('yapi_olcu.json'))}
SET={0:(['degirmen'],['su_ev'],['kuyu']),1:(['fener'],['gemi'],['kazan']),2:(['kule_f'],['rasat'],['pilon']),3:(['dokum'],['kapi_l'],['pota']),4:(['tapinak'],['mezar'],['kafes'])}
YB=dict(fener=29,kule_f=29,dokum=27,tapinak=24,degirmen=25,gemi=19,rasat=18,kapi_l=18,mezar=16,su_ev=17,kazan=11,pilon=15,pota=11,kafes=15,kuyu=9)
ISIK=dict(dokum=17,kapi_l=11,pota=13,degirmen=8,su_ev=9)
yapi=[];yYer=[];harYer=[p for p in poi if p['t']=='harabe']
def yBos(x,y,r): return all((a-x)**2+(b-y)**2>=(r+q)**2 for a,b,q in yYer)
def yKoy(ad,x,y,ter=None):
    b=YB[ad]*(.93+rnd()*.14);en=b*OL[ad]['en'];yapi.append((ad,x,y,b,rnd()<.5 if ter is None else ter,int(el[H(x,y)])));yYer.append((x,y,en*.5+3));return en
for p in harYer:
    ee=int(el[H(p['x'],p['y'])]);e=KARMA[ee];ad=SET[e[HARABE[ee].index(p['ad'])%len(e)]][1][0];yKoy(ad,p['x'],p['y']-1);p['yapi']=1
for e in range(9):
    es=KARMA[e];a=alan[e]/alan.sum()
    for kat,n in((0,round(a*34)),(1,round(a*62)),(2,round(a*130))):
        for i in range(max(1,n)):
            ad=SET[es[i%len(es)]][kat][0];r=YB[ad]*.5
            def ks(x,y):
                if el[y,x]!=e or not duz(x,y) or yolM[y,x]>0 or not bos(x,y,r+6) or not dBos(x,y,r+5): return False
                if not yBos(x,y,(75,48,30)[kat]): return False
                q=int(r);k=Hh[y-3:y+4,x-q:x+q+1];return k.max()-k.min()<1.7 and Mt[y-4:y+7,x-q:x+q+1].max()<.5 and (zem[y-4:y+7,x-q:x+q+1]>0).all()
            for x,y in ara(ks,1,120000): yKoy(ad,x,y)
for (o,ad) in((OZEL[0],['fener','dokum']),(OZEL[1],['tapinak','kule_f'])):
    for i,a in enumerate(ad): x,y=o[3]+(-46 if i==0 else 46),o[4]-22;yKoy(a,x,y)
print('yapi',len(yapi))
# ---------------------------------------------------------------- yer duzeltme
yP=[dict(t='yapi',x=x,y=y,r=b*OL[ad]['en']*.42) for ad,x,y,b,_,_ in yapi]
for p in poi+dug+yP:
    h0=max(.3,float(Hh[H(p['x'],p['y'])]));t=p.get('t');mx=p.get('max');z1=2.5 if p.get('yer')=='dag' else p['r'];ge=3 if p.get('yer')=='dag' or mx else 6;K=int(z1+ge)+1
    for y in range(-K,K+1):
        for x in range(-K,K+1):
            X,Y=int(p['x']+x),int(p['y']+y);d=math.hypot(x,y)
            if d>z1+ge or not(2<=X<N-2 and 2<=Y<N-2) or zem[Y,X] in(0,10): continue
            Hh[Y,X]=h0+(Hh[Y,X]-h0)*yum((d-z1)/ge)
            if t=='kamp' and d<p['r'] or t=='baz' and d<p['r']-1 or mx and d<3.4: yolM[Y,X]=max(yolM[Y,X],kis((p['r']+(.6 if mx else 0)-d)/2.5)*(185 if mx else 255))
            if t=='magara' and d<4 and y>-1: yolM[Y,X]=max(yolM[Y,X],200)
            if t in('harabe','cember','boss','cikis') and d<p['r']*.85+vn(X/3,Y/3)*2: zem[Y,X]=6
            if t=='baz':
                for i in range(5):
                    a=i*1.257+.63
                    if abs(x-math.cos(a)*8.6)<2.3 and abs(y-math.sin(a)*8.2)<1.9: zem[Y,X]=6;yolM[Y,X]=0
# ---------------------------------------------------------------- cizimler
SP={s['ad']:s['no'] for s in json.load(open('eski.json'))['sp']}
AP=dict(cam1=0,cam2=1,cam3=2,karli1=3,mese1=4,mese2=5,mese3=6,hus1=7,hus2=8,kizil1=9,kadim1=10,kadim2=11,olu1=12,olu2=13,mese4=14,kizil2=15)
VARA=dict(cam=3,karli=1,mese=4,hus=2,kizil=2,kadim=2,olu=2)
KATI=dict(cam=.042,karli=.042,mese=.052,hus=.034,kizil=.052,kadim=.105,olu=.045,kaya=.33,sivri=.27,dikili=.17,kutuk=.27,cali=.31,bogurtlen=.31,mantar=.2,odun=.4,ates=.3)
eng=[];nes=[];aga=[];ao=np.zeros((N,N),F);agac=np.zeros((N,N),np.uint8);isik=[]
def yuk(x,y):
    a=kis(x-.5,0,N-2);b=kis(y-.5,0,N-2);i=min(int(a),N-2);j=min(int(b),N-2);f=a-i;g=b-j;return float((Hh[j,i]*(1-f)+Hh[j,i+1]*f)*(1-g)+(Hh[j+1,i]*(1-f)+Hh[j+1,i+1]*f)*g)
@njit(cache=True)
def aoBas(ao,x,y,ar,a0):
    N=len(ao);r=int(math.ceil(ar));X=int(x);Y=int(y)
    for yy in range(max(0,Y-r),min(N,Y+r+1)):
        for xx in range(max(0,X-r),min(N,X+r+1)):
            d=math.hypot(xx+.5-x,yy+.5-y)
            if d<ar: ao[yy,xx]=min(.88,ao[yy,xx]+a0*(1-d/ar))
def engel(x,y,q,g=True): eng.append((x,y,q,1. if g else 0.))
def ekle(ad,x,y,b,sabit=False):
    ag=VARA.get(ad)
    if ad in KATI and not(ad=='mantar' and b<1.2): engel(x,y-.1,KATI[ad]*b,b>=3.2)
    if ad=='duvar':
        for q in(-.3,0,.28): engel(x+q*b,y-.1,.17*b,b>=3.2)
    if ag: ad+=str(1+int(rnd()*ag))
    aoBas(ao,x,y,min(9,b*.4) if ag else min(5,b*.42),(.42 if b>10 else .5) if ag else .55 if b>4 else .22)
    (aga if ag else nes).append((x,y,yuk(x,y),-b if sabit else b,(AP if ag else SP)[ad],0 if sabit else rnd()<.5))
yakin=np.zeros((N,N),np.uint8)
for p in poi+dug+yP:
    r=5 if p['t']=='magara' else p['r']+(4 if p['t']=='yapi' else 1);cv2.circle(yakin,(int(p['x']),int(p['y'])),int(r),1,-1)
for a,b,c,d in SERGI: yakin[b-2:d+3,a-2:c+3]|=2
UY=(zem>0)&(zem!=10)&(zem!=6)&(zem!=18)&(yolM<40)&((yakin&1)==0)
BOY=dict(cam=(18,26),karli=(14,21),mese=(16,22),hus=(15,20),kizil=(16,22),kadim=(26,34),olu=(11,17));AI={}
def uzakMi(x,y,m):
    a,b=int(x)//8,int(y)//8;r=math.ceil(m/8)
    for j in range(b-r,b+r+1):
        for i in range(a-r,a+r+1):
            for q in AI.get((i,j),()):
                if (q[0]-x)**2+(q[1]-y)**2<m*m: return False
    return True
def yaz(x,y): AI.setdefault((int(x)//8,int(y)//8),[]).append((x,y))
PI={}
for p in poi+yP:
    for j in range(int(p['y']-40)//40,int(p['y']+40)//40+1):
        for i in range(int(p['x']-40)//40,int(p['x']+40)//40+1): PI.setdefault((i,j),[]).append(p)
def yerAcik(x,y,b):
    for p in PI.get((int(x)//40,int(y)//40),()):
        if p['t']=='yapi': # yapinin onu acik, arkasinda agac olabilir
            if abs(p['x']-x)<p['r']+b*.3 and -4<y-p['y']<b*.75+3: return False
        elif math.hypot(p['x']-x,p['y']-y)<p['r']+(b*.42 if p['t']=='baz' else b*.22): return False
    return dBos(x,y,3.6+b*.1)
OZT={9:(.10,['karli','olu']),10:(.12,['olu','kadim'])};KU={5,8,9,11,14,16,12}
print('agaclar...',flush=True)
for adim,ar,carp,ol in((5.4,8.2,1.15,1),(4.4,5,.42,.56),(3.6,3,.30,.30)):
    n=int((N-10)/adim);J=R.random((n,n,3))
    for v in range(n):
        for u in range(n):
            X=5+u*adim+J[v,u,0]*adim*.9;Y=5+v*adim+J[v,u,1]*adim*.9;j,i=int(Y),int(X)
            if not UY[j,i] or kir[j,i]<2 or yakin[j,i]: continue
            z=zem[j,i];e=el[j,i]
            if Mt[j,i]>2.5:
                if Mt[j,i]<11 and J[v,u,2]<(.10 if e in(0,1,8) else .03) and uzakMi(X,Y,4): ekle('karli' if e in(1,5,8) else 'cam' if e==0 else 'olu',X,Y,(8+rnd()*6)*(.6+ol*.4));yaz(X,Y)
                elif ol<.4 and rnd()<.06: ekle('sivri',X,Y,5+rnd()*6,True)
                continue
            if bo[j,i]<len(BOLGE): d,T=BOLGE[bo[j,i]][7:9]
            else: d,T=OZT[e]
            ku=vn(X/21+7,Y/21+13);d=(.6 if ku>.64 else d*.7) if .06<d<.4 and e in(0,1,4,8) else (.45 if ku>.72 else d*.7) if d<.4 else .06 if ku<.27 else d*1.15
            if J[v,u,2]>=d*carp or not uzakMi(X,Y,ar*(1.3 if T[0]=='kadim' and ol==1 else 1)): continue
            t=T[int(rnd()*len(T))]
            if t=='kadim' and ol<1: t='olu' if e==4 else 'cam'
            b0=BOY[t];b=(b0[0]+rnd()*(b0[1]-b0[0]))*ol*(.9+rnd()*.2)
            if not yerAcik(X,Y,b): continue
            ekle(t,X,Y,b);yaz(X,Y);r=2 if ol==1 else 1;agac[j-r:j+r+1,i-r:i+r+1]=1
            if ol==1 and z not in(7,9,13,14,15,16,17):
                for _ in range(3): ekle('kuruot' if z in KU else 'ot',X+rnd()*3-1.5,Y+.5+rnd()*.8,1.4+rnd()*.8)
print('agac',len(aga))
sak=[];SI={}
def cali(x,y,k=0):
    if not(6<x<N-6 and 6<y<N-6): return False
    j,i=int(y),int(x)
    if not UY[j,i] or yakin[j,i] or Mt[j,i]>.5 or kir[j,i]<4 or zem[j,i] in(7,9,13,14,16,17) or not uzakMi(x,y,3.4) or not bos(x,y,3.5) or not dBos(x,y,7): return False
    if any(math.hypot(a-x,b-y)<9 for a,b in sak[-400:]): return False
    sak.append((x,y));yaz(x,y);ekle('saklan',x-.7,y-1.3,6.4);ekle('saklan',x+.5,y+1.1,6.2);return True
for p,_ in kamplar:
    n=0
    for _ in range(40):
        a=rnd()*6.283;u=p['r']+4+rnd()*9;n+=cali(p['x']+math.cos(a)*u,p['y']+math.sin(a)*u)
        if n>1: break
n=0
for _ in range(60000):
    if n>=420: break
    n+=cali(rnd()*N,rnd()*N)
print('cali',len(sak))
SUS={1:['ot','ot','ot','cicek','cicek','cali','bogurtlen','kaya'],2:['ot','cali','mantar','kutuk','bogurtlen','kaya','cali'],3:['kaya'],4:['saz','saz','ot','mantar','kutuk'],5:['kuruot']*4+['kaya','cali'],7:['kaya','cali','kutuk'],8:['kuruot','mantar','cali','kutuk','bogurtlen'],9:['kaya','kutuk','kaya'],
 11:['kaya','kuruot','kaya','kuruot','kutuk'],12:['ot','mantar','kutuk','saz','cali','mantar'],13:['kaya','kaya','kutuk'],14:['kaya'],15:['kaya','kutuk','kuruot','kuruot'],16:['kaya','kutuk','kaya'],17:['kaya']}
SB=dict(ot=1.7,kuruot=1.9,cicek=1.6,cali=2.4,bogurtlen=2.5,kaya=1.8,mantar=1.5,kutuk=1.9,saz=3)
n=int((N-6)/2.8);J=R.random((n,n,3))
for v in range(n):
    for u in range(n):
        X=3+u*2.8+J[v,u,0]*2.6;Y=3+v*2.8+J[v,u,1]*2.6;j,i=int(Y),int(X)
        if not UY[j,i] or Mt[j,i]>2.5: continue
        z=zem[j,i]
        if .6<kir[j,i]<3.5 and z in(1,2,4,5,8,12) and rnd()<.3: ekle('saz',X,Y,2.4+rnd());continue
        if J[v,u,2]>=(.13+.22*vn(X/7,Y/7))*(1 if z in(1,2,4,8,12) else .6) or not uzakMi(X,Y,2.6): continue
        l=SUS.get(z,SUS[1]);t=l[int(rnd()*len(l))]
        if yakin[j,i]&2 and t in('kaya','kutuk','cali','bogurtlen'): t='ot'
        ekle(t,X,Y,SB[t]*(.8+rnd()*.5),t in('kaya','kutuk','mantar'))
def halka(p,r,n,f,b=0.):
    for i in range(n): a=(i+b)/n*6.283;f(p['x']+math.cos(a)*r,p['y']+math.sin(a)*r)
kucuk=[] # AtlasYapi'dan kucuk parcalar: ad,x,y,boy
def kKoy(ad,x,y,b,en=.3): kucuk.append((ad,x,y,b,rnd()<.5));engel(x,y-.15*b*.5,en*b,b>=6);aoBas(ao,x,y,min(6,b*.5),.45);cv2.circle(yakin,(int(x),int(y)),int(b*.5)+1,1,-1);yaz(x,y)
# yol lambalari
for l in YOL:
    p=np.array(egri(l));kalan=30.
    for a,b in zip(p,p[1:]):
        L=math.hypot(*(b-a));u=kalan
        while u<L:
            c=a+(b-a)*u/L;nx,ny=-(b-a)[1]/L,(b-a)[0]/L;s=1 if rnd()<.5 else -1;x,y=c[0]+nx*s*5.5,c[1]+ny*s*5.5
            if 10<x<N-10 and 10<y<N-10 and UY[int(y),int(x)] and not yakin[int(y),int(x)] and Mt[int(y),int(x)]<.5 and uzakMi(x,y,5) and dBos(x,y,7): kKoy('lamba',x,y,8.5,.05);isik.append((x-1.5,y+.5,12))
            u+=68+rnd()*30
        kalan=u-L
PAR={0:[('boru',5.5),('baca',6),('hurda',5),('dikili',8),('cark',11),('mantar',4.5),('mese',24),('cam',26),('bakir',5),('kutuk',4),('cali',5)],1:[('baca',6.5),('boru',5),('kristal',6.5),('dikili',7)],2:[('kristal',5.5),('hurda',5.5),('dikili',8.5),('boru',5)],
 3:[('komur',6.5),('baca',6.5),('hurda',5.5),('boru',5)],4:[('dikili',8.5),('mantar',5),('kutuk',4.5),('hurda',5),('boru',5)]}
KE=dict(mese=.07,cam=.05,baca=.2,dikili=.24,mantar=.12,cark=.32)
def pk(x,y):
    return UY[y,x] and not yakin[y,x] and Mt[y,x]<.5 and kir[y,x]>4 and uzakMi(x,y,7) and dBos(x,y,8) and bos(x,y,8)
for i,(x,y) in enumerate(ara(pk,1500,900000)):
    es=KARMA[int(el[y,x])];L=PAR[es[i%len(es)]];ad,b=L[int(rnd()*len(L))]
    if ad in('mese','cam') and not yerAcik(x,y,b): continue
    kKoy(ad,x,y,b*(.85+rnd()*.3),KE.get(ad,.3))
print('kucuk parca',len(kucuk))
for ad,x,y,b,f,e in yapi:
    en=b*OL[ad]['en'];r=min(2.6,en*.17);yr=en*.42-r;m=max(2,math.ceil(yr*2/(r*1.1))+1)
    if ad=='kapi_l': # kemerin altindan gecilir
        for q in(-.36,-.26,-.17,.17,.26,.36): engel(x+q*en,y-1.2,en*.075)
    elif ad in('kafes','pilon','kuyu'): engel(x,y-1.2,en*.26);engel(x-en*.18,y-.8,en*.17);engel(x+en*.18,y-.8,en*.17)
    else:
        for i in range(m): engel(x-yr+yr*2*i/(m-1),y-r*.75,r)
    if ad in ISIK: isik.append((x,y+1.4,ISIK[ad]))
n=0
for x,y in ara(lambda x,y:dz(x,y) and UY[y,x] and not yakin[y,x] and bos(x,y,6) and dBos(x,y,8),420):
    p=dict(x=x,y=y);t=n%7;n+=1
    if t==0: halka(p,2.6,6,lambda X,Y:ekle('kaya',X,Y,1.6+rnd()*1.6,True));ekle('sivri',x,y,4.6,True)
    elif t==1 and el[y,x] in(0,4): halka(p,2.8,10,lambda X,Y:ekle('mantar',X,Y,1.4+rnd()*.7,True))
    elif t==2: halka(p,2.4,3,lambda X,Y:ekle('kutuk',X,Y,2,True));ekle('cukur',x,y,2,True)
    elif t==3 and el[y,x]==0:
        for _ in range(16): ekle('cicek',x+rnd()*9-4.5,y+rnd()*7-3.5,1.4+rnd()*.8)
    elif t==4: halka(p,2.8,4,lambda X,Y:ekle('dikili',X,Y,2.4+rnd(),True),.4);ekle('olu',x,y-1,7)
    elif t==5 and el[y,x] in(0,4):
        for _ in range(8): ekle('bogurtlen',x+rnd()*8-4,y+rnd()*6-3,2+rnd())
    else: ekle('duvar',x,y,4.6,True);ekle('duvar',x+3.4,y+1.4,3.4,True);ekle('kutuk',x-2.6,y+1.5,1.8,True)
# ---------------------------------------------------------------- yaratiklar: eski kamplarin kadrolari ornek alinir
es=json.load(open('eski.json'));grup={}
for m in es['mob']: grup.setdefault((m['hx'],m['hy']),[]).append(m)
KAL={}
for (hx,hy),g in grup.items():
    p=min((q for q in es['poi'] if q['t'] in('kamp','boss')),key=lambda q:math.hypot(q['x']-hx,q['y']-hy))
    if p['t']=='kamp': KAL.setdefault((g[0]['tur']//4,p['zor']),[]).append([(m['tur'],m['b'],m['x']-hx,m['y']-hy,m['a']) for m in g])
def kadro(a,z):
    z=min((q for f,q in KAL if f==a),key=lambda q:abs(q-z));l=KAL[(a,z)];return l[int(rnd()*len(l))]
mob=[]
for p,a in kamplar:
    hx,hy=p['x'],p['y']+1.5
    for t,b,dx,dy,al in kadro(a,p['zor']):
        o=1.
        while o>.15 and not all(gor[H(hx+dx*o+q,hy+dy*o+w)] for q in(-1.5,0,1.5) for w in(-1.5,0,1.5)): o-=.1 # suya ya da dağa konmasın
        dx*=o;dy*=o;mob.append(dict(hx=hx,hy=hy,x=round(hx+dx,2),y=round(hy+dy,2),b=b,f=bool(rnd()<.5),t=round(rnd()*4,2),a=al,tur=t))
BOSS={'Boynuzlu Kral’ın halkası':3,'Kül Devi’nin arenası':11,'Donmuş yanardağın kalbi':11,'Fırtına çukurunun dibi':7,'Buzun altındaki':3,'Bakır taç':11,'Şimşek yutan':7,'Külün bekçisi':7}
for p in poi:
    x,y,r,t=p['x'],p['y'],p['r'],p['t']
    if t=='magara':
        ekle('magara',x,y,13 if p['yer']=='dag' else 11,True);isik.append((x-4,y+1.4,11))
        for q in(-3.4,-1.2,1.2,3.4): engel(x+q,y-1.3,1.7)
    if t=='kamp':
        def c(X,Y): ekle('cadir',X,Y-1,6.6+rnd()*1.2,True);engel(X-.9,Y-1.4,1.7);engel(X+.9,Y-1.4,1.7)
        halka(p,r*.62,4 if p['zor']>3 else 3 if p['zor']>1 else 2,c,.75);ekle('ates',x,y+.6,2.3,True);isik.append((x,y+1,15))
    if t=='boss': halka(p,r-.5,14,lambda X,Y:ekle('sivri',X,Y,5+rnd()*2,True),.5);halka(p,r-4,5,lambda X,Y:ekle('dikili',X,Y,4.6,True),.2);mob.append(dict(hx=x,hy=y,x=x,y=y,b=13,f=False,t=2,a=6,tur=BOSS[p['ad']]))
    if t=='cember': halka(p,r*.72,8,lambda X,Y:ekle('dikili',X,Y,7,True));ekle('ates',x,y,2,True);isik.append((x,y+.4,15))
    if t=='harabe': halka(p,r*.95,7,lambda X,Y:ekle('duvar',X,Y,3.6+rnd(),True) if Y>y+3 or abs(X-x)>9 else None,.4);[ekle('kaya',x+q,y+5+rnd()*2,1.8,True) for q in(-6,-2,5)]
    if t=='kule':
        ekle('kule',x,y,19,True);engel(x,y-.8,3);ekle('ates',x+3.4,y+1.5,1.9,True);isik.append((x+3.4,y+1.9,13))
        for j in(-2,-1.3,1.2,1.9): ekle('ot',x+j,y+.3,1.3)
    if t=='cikis':
        ekle('dikili',x-6.4,y+.6,4,True);ekle('dikili',x+6.4,y+.6,4,True)
        for q in(-3.6,-1.8,0,1.8,3.6): engel(x+q,y-1.4,.9)
    if t=='agac': ekle('kadim',x,y,46);halka(p,6,7,lambda X,Y:ekle('mantar',X,Y,2.4,True))
    if t=='baz':
        ekle('ates',x,y+1.4,2.6,True);isik.append((x,y+1.8,20));engel(x-6.6,y+2,.35,False)
        for q in(-2.4,-1,1,2.4): engel(x+q,y-13,.8)
        ekle('dikili',x-3.2,y-12.2,4.4,True);ekle('dikili',x+3.2,y-12.2,4.4,True);ekle('odun',x+4.4,y+.6,1.8,True);halka(p,r+.4,16,lambda X,Y:ekle('kaya',X,Y,1.6+rnd()*1.4,True) if rnd()<.62 else None)
# ---------------------------------------------------------------- bolgeye ozel nesneler (AtlasBolge1-4): zindan kapilari, yeni kamplar, her yere serpilen parcalar
OB=json.load(open('bolge_olcu.json'));RB=np.random.default_rng(4242);rb=RB.random;bn=[];IA={'ates':13,'atesKazan':12,'mangal':11,'mangal2':11,'mangal3':11,'fenerT':10,'fenerC':9,'fenerD':10,'isikM':6,'isikM2':6,'kazan':10}
TB={}
for o in OB: TB.setdefault((o['el'],o['tur']),[]).append(o)
KUL={};SON=[];AGR=dict(kayalik=3,bakirtepe=2,karkaya=3,karkaya2=3,kristal=2.5,kutukY=2,dalK0=2,dalK1=2,dalK2=2,dalK3=2,isikM=2,isikM2=2)
def az(L): # en az kullanilani sec, ardi ardina ayni nesne gelmesin: her cizim haritada dengeli dagilir
    o=min(L,key=lambda o:KUL.get(o['ad'],0)/AGR.get(par(o),1)*(1+.25*rb())+(1e6 if o['ad'] in SON else 0)+rb());KUL[o['ad']]=KUL.get(o['ad'],0)+1;SON.append(o['ad']);del SON[:-3];return o
sec=lambda e,t:az(TB[(e,t)])
par=lambda o:o['ad'].split('_')[1]
def bul(e,adlar):
    A=adlar.split();return [o for o in OB if o['el']==e and par(o) in A]
elm=lambda x,y:(lambda k:k[int(rb()*len(k))])(KARMA[int(el[H(x,y)])])
def bKoy(o,x,y,ol=1.,kati=True,ters=None):
    b=o['boy']*ol*(.92+rb()*.16);f=rb()<.5 if ters is None else ters;w=o['dy']*b;cx=x+o['dk']*b*(-1 if f else 1);bn.append((x,y,0.,-b,o['hucre'],f))
    if kati:
        r=min(1.7,max(.3,w*.36))
        n=max(1,int(math.ceil(w*1.2/(r*1.5))))
        for i in range(n): engel(cx+((i+.5)/n-.5)*max(0,1.7*w-2*r*.8),y-r*.7,r,b>=3.2)
    aoBas(ao,cx,y,min(6,w*1.3+.6),.42);cv2.circle(yakin,(int(x),int(y)),int(w)+2,1,-1);yaz(x,y)
    k=o['ad'].split('_')[1]
    if k in IA: isik.append((x,y+.6,IA[k]))
KORU=[(608,1236),(2175,1782),(1633,1320),(651,1407)] # testlerin olctugu yerler: bos kalir
koru=lambda x,y:all((a-x)**2+(b-y)**2>=30**2 for a,b in KORU)
def yerAc(p): # yeni kampin zemini duzlenir ve toprak olur
    r=p['r'];h0=max(.3,float(Hh[H(p['x'],p['y'])]));K=int(r+6)+1
    for y in range(-K,K+1):
        for x in range(-K,K+1):
            X,Y=int(p['x']+x),int(p['y']+y);d=math.hypot(x,y)
            if d>r+6 or not(2<=X<N-2 and 2<=Y<N-2) or zem[Y,X] in(0,10): continue
            Hh[Y,X]=h0+(Hh[Y,X]-h0)*yum((d-r)/6)
            if d<r and zem[Y,X]!=18: yolM[Y,X]=max(yolM[Y,X],kis((r-d)/2.5)*230)
# eski magaralar zindan kapisi olur
nes[:]=[q for q in nes if q[4] not in(SP['magara'],)]
for p in poi:
    if p['t']=='magara': bKoy(sec(elm(p['x'],p['y']),'kapi'),p['x'],p['y'],1.,False);[engel(p['x']+q,p['y']-1.4,1.6) for q in(-4.8,4.8)]
# eski kamplarin cadiri ve atesi bolgenin olur
kY=[(p['x'],p['y'],p['r']) for p,_ in kamplar];yn=[]
def kampta(x,y): return any(abs(a-x)<c and abs(b-y)<c for a,b,c in kY)
for q in nes:
    if q[4]==SP['cadir'] and kampta(q[0],q[1]): bKoy(sec(elm(q[0],q[1]),'cadir'),q[0],q[1],.95,False)
    elif q[4]==SP['ates'] and kampta(q[0],q[1]): bKoy(sec(elm(q[0],q[1]),'ates'),q[0],q[1],.9,True)
    else: yn.append(q)
nes[:]=yn
TEMA=dict(DOGA={0:'kayalik bakirtepe kutukY',1:'karkaya karkaya2 kayalik dalK0 dalK1 dalK2 dalK3',2:'kayalik kristal dalK1 dalK2',3:'kayalik bakirtepe dalK0 dalK1 dalK2',4:'kayalik kristal kutukY isikM isikM2 dalK1 dalK2 dalK3'},
 KAYA={0:'kayalik bakirtepe bakirkaya',1:'karkaya karkaya2 kayalik',2:'kayalik kristal',3:'kayalik bakirtepe bakirkaya',4:'kayalik kristal'},
 MADEN='vagon vagonD bakirtepe tekerY izgara cekic carkDev',MADENB='matkap bakirkaya carkKristal carkDev kazanBuz tekerY',TAS='run1 run2 run3 sutunK sutun',TAPINAK='sutun sutunK yikikS',SAVAS='kiliclikaya kalkan balista kazik tuzak',
 SU='kaplica boruCicek isikBoru',ANIT='tasMotor kristalHalka dalSise kazan cekicDev carkKristal carkDev kazanBuz',ISIK='fenerC fenerD fenerT isikM isikM2 mangal2',KIR={k:v+' run1 run2 run3 sutunK sutun vagon vagonD tekerY kutukY kiliclikaya kalkan bakirkaya izgara carkDev yikikS'+(' camK1 camK2 camK3' if k==1 else ' fenerC fenerD' if k==4 else '') for k,v in {0:'kayalik bakirtepe',1:'karkaya karkaya2 kayalik dalK0 dalK1 dalK2 dalK3',2:'kayalik kristal dalK1 dalK2',3:'kayalik bakirtepe dalK0 dalK1 dalK2',4:'kayalik kristal isikM isikM2 dalK1 dalK2 dalK3'}.items()},YOL='fenerT fenerC fenerD run1 run2 run3 sutunK')
_tm={}
def tema(e,t):
    if (e,t) not in _tm: v=TEMA[t];_tm[(e,t)]=bul(e,v[e] if isinstance(v,dict) else v)
    return _tm[(e,t)] or tema(e,'DOGA')
def cevre(p,e,n,u,turler,ol=1.):
    """kampin cevresine dizer; onu (guneyi) acik birakir"""
    a0=rb()*6.283
    for i in range(n):
        a=a0+(i+.5*rb())/n*6.283;X,Y=p['x']+math.cos(a)*u,p['y']+math.sin(a)*u
        if math.sin(a)>.75 or not UY2(X,Y,1): continue
        t_=turler[int(rb()*len(turler))];bKoy(az(tema(e,t_)) if t_.isupper() else sec(e,t_),X,Y,ol)
def UY2(x,y,kt=0):
    if not(8<x<N-8 and 8<y<N-8): return False
    j,i=int(y),int(x);return zem[j,i] not in(0,10) and Mt[j,i]<.8 and gor[j,i] and not(yakin[j,i]&2) and koru(x,y) and (kt or not yakin[j,i]) and all((c[0]-x)**2+(c[1]-y)**2>9 for c in kampMob.get((int(x)//12,int(y)//12),()))
kampMob={}
for m in mob: kampMob.setdefault((int(m['x'])//12,int(m['y'])//12),[]).append((m['x'],m['y']))
for p,_ in kamplar:
    e=elm(p['x'],p['y']);cevre(p,e,3+p['zor'],p['r']+2.2,['kamp','kamp','ates'])
    if p['zor']>=3 and rb()<.45 and UY2(p['x']+3,p['y']-p['r']-4,1): bKoy(sec(e,'kule'),p['x']+3,p['y']-p['r']-4)
# yeni kamplar ve zindan kapilari
ADK={0:['Yağmacı ocağı','Pusu düzlüğü','Terk edilmiş konak','Avcı barınağı','Kaçak kampı','Kütük karakolu'],1:['Buz siperi','Kırağı kampı','Donmuş karakol','Beyaz ocak','Sarkıt barınağı','Ayaz nöbeti'],2:['Kıvılcım ocağı','Mor nöbet','Bobin kampı','Gök gürültüsü çemberi','Çarpılmış karakol','Statik barınak'],3:['Köz karakolu','Demirci ocağı','Kül siperi','Kızgın kamp','Cüruf barınağı','Kor nöbeti'],4:['Fısıltı kampı','Yeşil ateş','Kök barınağı','Lanetli ocak','Sisli karakol','Bataklık nöbeti']}
ADZ={0:['Dişli mahzen','Kök altı','Yosunlu geçit','Eski maden','Fıçı dehlizi','Taş sunak'],1:['Buz mahzeni','Donmuş geçit','Kristal dehliz','Beyaz mezar','Sarkıt salonu','Ayaz kapısı'],2:['Bobin dehlizi','Mor sunak','Kıvılcım mahzeni','Gürleyen geçit','Kırık devre','Camdan salon'],3:['Kor mahzeni','Eriyik geçit','Ocak dibi','Cüruf dehlizi','Kızıl zindan','Demir boğaz'],4:['Kök zindanı','Yeşil mahzen','Ölü geçit','Fısıldayan kapı','Çürük dehliz','Işıksız salon']}
say2={}
def adVer(S,e):
    k=(id(S),e);n=say2.get(k,0);say2[k]=n+1;L=S[e];return L[n%len(L)]+(' '+str(n//len(L)+1) if n>=len(L) else '')
def yerBul(n,m,ek,dene=700000):
    k=0
    for _ in range(dene):
        if k>=n: return
        x,y=28+int(rb()*(N-56)),28+int(rb()*(N-56))
        if gor[y,x] and duz(x,y) and yolM[y,x]<1 and koru(x,y) and bUz(x,y)>62 and not sergide(x,y,16) and bos(x,y,m) and yBos(x,y,m*.55) and dBos(x,y,ek+4) and not agac[y-ek:y+ek+1,x-ek:x+ek+1].any() and (zem[y-ek:y+ek+1,x-ek:x+ek+1]>0).all(): k+=1;yield x,y
    print('yer kalmadi',n,k)
yk=0
for x,y in yerBul(60,22,7):
    e=elm(x,y);p=yeni('magara',x,y,adVer(ADZ,e),4,zor=zor(x,y));p['yer']='orman';yerAc(dict(p,r=5));bKoy(sec(e,'kapi'),x,y,1.,False);[engel(x+q,y-1.4,1.6) for q in(-4.8,-3.2,-1.4,1.4,3.2,4.8)];isik.append((x-4,y+1.4,10));cevre(p,e,3,9,['DOGA','DOGA','YOL'],.9);yk+=1
yy=0
for x,y in yerBul(230,14,8):
    e=elm(x,y);z=zor(x,y);a=AILE[int(el[y,x])][int(rb()*len(AILE[int(el[y,x])]))];r=9 if z>3 else 7+int(rb()*2);p=yeni('kamp',x,y,adVer(ADK,e),r,zor=z);yerAc(p);cv2.circle(yakin,(x,y),r+1,1,-1);t=yy%6;yy+=1
    hx,hy=x,y+1.5
    for tt,b,dx,dy,al in kadro(a,z):
        o=1.
        while o>.15 and not all(gor[H(hx+dx*o+q,hy+dy*o+w)] for q in(-1.5,0,1.5) for w in(-1.5,0,1.5)): o-=.1
        m=dict(hx=hx,hy=hy,x=round(hx+dx*o,2),y=round(hy+dy*o,2),b=b,f=bool(rb()<.5),t=round(rb()*4,2),a=al,tur=tt);mob.append(m);kampMob.setdefault((int(m['x'])//12,int(m['y'])//12),[]).append((m['x'],m['y']))
    if t==0:   # cadirli kamp
        bKoy(sec(e,'ates'),x,y);cevre(p,e,3+z//2,r*.95,['cadir']);cevre(p,e,4,r+3,['kamp'])
    elif t==1: # gozcu karakolu
        bKoy(sec(e,'ates'),x,y,.9);bKoy(sec(e,'kule'),x-2,y-r*.85);cevre(p,e,2,r*.95,['cadir']);cevre(p,e,6,r+2.5,['kamp','ates'])
    elif t==2: # ortada buyuk bir sey
        bKoy(az(tema(e,'ANIT')),x,y-1.5);cevre(p,e,5,r+1,['cadir','kamp','ates'])
    elif t==3: # tas cemberi
        bKoy(sec(e,'ates'),x,y,1.1);cevre(p,e,8,r+1,['TAS'],.95)
    elif t==4: # ambar
        bKoy(sec(e,'cadir'),x,y-r*.6,1.15);cevre(p,e,8,r+1,['kamp'])
    else:      # yikinti
        bKoy(sec(e,'kule'),x+r*.5,y-r*.7,.9);bKoy(sec(e,'ates'),x-2,y,.9);cevre(p,e,6,r+1.5,['TAS','SAVAS','kamp'])
# gezgin kucuk suruler
gz=0
for x,y in yerBul(150,11,4):
    a=AILE[int(el[y,x])][int(rb()*len(AILE[int(el[y,x])]))]
    for tt,b,dx,dy,al in kadro(a,1)[:2+int(rb()*2)]:
        X,Y=x+dx*.6,y+dy*.6
        if gor[H(X,Y)] and Mt[H(X,Y)]<.5: mob.append(dict(hx=x,hy=y,x=round(X,2),y=round(Y,2),b=b,f=bool(rb()<.5),t=round(rb()*4,2),a=al,tur=tt));gz+=1
    cv2.circle(yakin,(x,y),4,1,-1)
print('yeni kapi',yk,'yeni kamp',yy,'gezgin',gz)
# her yere: bolgenin kendi parcalari
EH={}
def carpB(x,y,m): # en yakin engelin kenarina uzaklik: iri yaratik gecebilsin
    global EHn
    for a,b,q,_ in eng[EHn:]: EH.setdefault((int(a)//8,int(b)//8),[]).append((a,b,q))
    EHn=len(eng);i,j=int(x)//8,int(y)//8
    return any((a-x)**2+(b-y)**2<(q+m)**2 for v in(-1,0,1) for u in(-1,0,1) for a,b,q in EH.get((i+u,j+v),()))
EHn=0
def acik(x,y,w,ek=2.6):
    if not(10<x<N-10 and 10<y<N-10): return False
    j,i=int(y),int(x);r=int(math.ceil(w))+1
    if not UY[j,i] or not gor[j,i] or Mt[j,i]>.6 or kir[j,i]<2.5 or not koru(x,y): return False
    if yakin[j-r:j+r+1,i-r:i+r+1].any() or (yolM[j-r-1:j+r+2,i-r-1:i+r+2]>30).any(): return False
    return uzakMi(x,y,w+ek) and dBos(x,y,w+5) and not carpB(x,y,min(w,3)*.75+1.55)
def ic(x,y,w,m=.25): # sahne icinde komsuya yaslanabilir, ama govdeye girmez
    if not(10<x<N-10 and 10<y<N-10): return False
    j,i=int(y),int(x);return zem[j,i] not in(0,6,10,18) and gor[j,i] and Mt[j,i]<.8 and yolM[j,i]<30 and not(yakin[j,i]&2) and koru(x,y) and dBos(x,y,w+4) and yBos(x,y,w*.6) and bos(x,y,w*.5) and not carpB(x,y,min(w,3)*.7+m)
def koy2(o,x,y,ol=1.,m=.25,**k):
    if ic(x,y,o['dy']*o['boy']*ol,m): bKoy(o,x,y,ol,par(o)[:4]!='dalK',**k);return 1
    return 0
def yasla(e,x,y,n,ol=.62,tur='DOGA'): # buyugun dibine kucukler: tek basina durmasin
    a=rb()*3.14
    for i in range(n): o=az(tema(e,tur));a+=1.1+rb();u=2.2+o['dy']*o['boy']*ol;koy2(o,x+math.cos(a)*u*1.5,y+abs(math.sin(a))*u*.8+.4,ol*(.8+rb()*.4),.05)
def s_kaya(e,x,y): bKoy(az(tema(e,'KAYA')),x,y,1.15);yasla(e,x,y,3)
def s_maden(e,x,y):
    bKoy(az(tema(e,'MADENB')),x,y-1);f=1 if rb()<.5 else -1
    for u,v in((8.5,2.2),(-7.5,3),(3.5,7)): koy2(az(tema(e,'MADEN')),x+u*f+rb(),y+v+rb())
    yasla(e,x+3*f,y,2,.7,'KAYA')
def s_tapinak(e,x,y): # iki sira sutun, dipte yikik
    f=6.2+rb()*1.5
    for i in(-1,0,1):
        for t in(-1,1):
            if rb()<.82: koy2(az(tema(e,'TAPINAK')),x+t*f+rb()*.8,y+i*5.6+rb(),.85+rb()*.3)
    koy2(az(tema(e,'TAS')),x,y-7.5,1.15)
def s_savas(e,x,y):
    for i in range(5+int(rb()*3)): a=i*2.4+rb();u=1.5+2.5*math.sqrt(i)*1.4;koy2(az(tema(e,'SAVAS')),x+math.cos(a)*u*1.25,y+math.sin(a)*u,.75+rb()*.3)
def s_kamp(e,x,y): # sahipsiz kamp yeri
    bKoy(sec(e,'cadir'),x,y-2.5);koy2(sec(e,'ates'),x+(rb()-.5)*3,y+4.2,.9)
    for t in(-1,1): koy2(sec(e,'kamp'),x+t*(6.3+rb()),y+rb()*2.5,.95)
def s_anit(e,x,y): bKoy(az(tema(e,'ANIT')),x,y,1.1);yasla(e,x,y,4,.6)
def s_halka(e,x,y):
    n=6+int(rb()*2);o=az(tema(e,'TAS'))
    for i in range(n): a=(i+.25)/n*6.283;koy2(o if i%2 else az(tema(e,'TAS')),x+math.cos(a)*7,y+math.sin(a)*6,.85)
    koy2(sec(e,'ates'),x,y,.9)
def s_su(e,x,y): bKoy(az(tema(e,'SU')),x,y);yasla(e,x,y,3,.65)
def s_isik(e,x,y):
    for i in range(4): a=i*1.7+rb();u=1.2+i*1.5;koy2(az(tema(e,'ISIK')),x+math.cos(a)*u*1.3,y+math.sin(a)*u,.85+rb()*.3)
def s_kule(e,x,y): bKoy(sec(e,'kule'),x,y);koy2(sec(e,'ates'),x+4.5,y+2.5,.85);koy2(sec(e,'kamp'),x-4.2,y+2)
SAY={};AD=26;m=int((N-40)/AD);J=RB.random((m*m,4));sira=RB.permutation(m*m)
def dagKenar(x,y): i,j=int(x),int(y);return Mt[max(0,j-15):j+16,max(0,i-15):i+16].max()>3
for q in sira: # harita 26 birimlik karelere bolunur; her kareye oranin yerine uyan bir sahne
    u,v=q%m,q//m;ok=0
    for d in range(22):
        x=20+(u+rb())*AD;y=20+(v+rb())*AD;r=(8,)*7+(7,)*4+(6,6,5,5,4,4,3.2,3.2,2.6,2.6,2.2);r=r[d]
        if acik(x,y,r,1.6): ok=1;break
    if not ok: continue
    e=elm(x,y);i,j=int(x),int(y);su_=4<kir[j,i]<17;dg=dagKenar(x,y)
    if r<4: S='kaya' if r<3 or rb()<.6 or e not in(0,2,4) else 'isik'
    elif r<6: S=['kaya','tapinak' if r>5 else 'kaya','anit','su' if su_ or dg else 'savas','isik' if e in(0,4) else 'kule','savas'][int(rb()*6)]
    else:
        L=['tapinak','savas','kamp','kamp','halka','anit','anit','kaya','kule','kaya']+['maden']*(9 if dg else 1)+['su']*(6 if su_ else 1)+['isik']*(3 if e==4 else 0);S=L[int(rb()*len(L))]
    globals()['s_'+S](e,x,y);SAY[S]=SAY.get(S,0)+1
print('sahneler',SAY)
# yol kenarlari: karsilikli fener ve rün taslari
yl=0
for l in YOL:
    p=np.array(egri(l));kalan=14.
    for a,b in zip(p,p[1:]):
        L_=math.hypot(*(b-a));u=kalan
        while u<L_:
            c=a+(b-a)*u/L_;nx,ny=-(b-a)[1]/L_,(b-a)[0]/L_;o=None
            for s_ in(-1,1):
                x,y=c[0]+nx*s_*8.6,c[1]+ny*s_*8.6
                if 12<x<N-12 and 12<y<N-12 and acik(x,y,1.3,1.8):
                    o=o or az(tema(elm(x,y),'YOL'));bKoy(o,x,y,.85);yl+=1
            u+=34+rb()*22
        kalan=u-L_
# kalan bosluklar: yalniz doga (kaya, kutuk, dal, kristal, karli cam); her biri ikili uclu obek
tk=0
for ad,st in((0,11),(1,8)):
    n=int((N-20)/st);J=RB.random((n,n,4))
    for v in range(n):
        for u in range(n):
            X=10+(u+J[v,u,0])*st;Y=10+(v+J[v,u,1])*st;j,i=int(Y),int(X)
            if not UY[j,i] or yakin[j,i]: continue
            if vn(X/22+31,Y/22+17)>.62 and J[v,u,3]>.3: continue # us kurmaya ve surulere acikliklar
            e=elm(X,Y);o=sec(e,'agac') if (e,'agac') in TB and J[v,u,2]<.25 and ad==0 else az(tema(e,'KIR'));ol=(.75 if ad else .95)+J[v,u,3]*.35
            if acik(X,Y,o['dy']*o['boy']*ol*.9,2.4): bKoy(o,X,Y,ol,par(o)[:4]!='dalK');tk+=1;(J[v,u,2]>.45 and yasla(e,X,Y,1,.5))
KS=sorted(KUL.values());print('yol',yl,'tek',tk,'bolge nesnesi',len(bn),'cizim basina en az/orta/cok',KS[0],KS[len(KS)//2],KS[-1],'kullanilan',len(KUL),'/',len(OB),'mob',len(mob),'poi',len(poi))
if len(KUL)<len(OB): print('hic kullanilmayan',[o['ad'] for o in OB if o['ad'] not in KUL])
EG={}
for x,y,q,_ in eng:
    for j in range(int(y-q-1)//4,int(y+q+1)//4+1):
        for i in range(int(x-q-1)//4,int(x+q+1)//4+1): EG.setdefault((i,j),[]).append((x,y,q))
def carp(x,y,m=.8): return any((a-x)**2+(b-y)**2<(q+m)**2 for a,b,q in EG.get((int(x)//4,int(y)//4),())) or not gor[H(x,y)]
ta=0
for m in mob:
    if m['b']>12 or not carp(m['x'],m['y']): continue
    for t in range(1,160):
        a=t*2.4;u=.35*math.sqrt(t)*1.6;X,Y=m['x']+math.cos(a)*u,m['y']+math.sin(a)*u
        if not carp(X,Y): m['x'],m['y']=round(X,2),round(Y,2);ta+=1;break
print('yaratik disari alindi',ta)
# ---------------------------------------------------------------- kiyilar ve cikti
S=(zem>0).astype(F);k5=np.ones(5,F)/5
for _ in range(2): S=cv2.sepFilter2D(S,-1,k5,k5,borderType=cv2.BORDER_CONSTANT)
m=(zem!=10)&(S<.985);t=np.clip((S-.28)/.4,0,1);t=t*t*(3-2*t);Hh=np.where(m,-1+(np.maximum(.25,Hh)+1)*t,Hh).astype(F)
zg=zem.copy()
for _ in range(3):
    e=zg.copy()
    for s,ax in((1,1),(-1,1),(1,0),(-1,0)):
        q=np.roll(e,s,ax);w=(zg==0)&(e==0)&(q>0)&(q!=10);zg[w]=q[w]
lav=np.isin(el,(ATES,YA,AK,YANAR));zg[(zem==0)&(zg==0)&lav]=30
T=np.dstack([zg,yolM.astype(np.uint8),np.clip(S*255,0,255).astype(np.uint8),(np.clip(1-ao,0,1)*255).astype(np.uint8)]);T.tofile('cikti/zemin.bytes');Hh.tofile('cikti/yukseklik.bytes')
assert ((Mt<2.5)==((np.clip(Mt,0,60)*4).astype(np.uint8)<10)).all()
np.dstack([zem,(np.clip(Mt,0,60)*4).astype(np.uint8),bo]).tofile('cikti/kurallar.bytes')
# ---- son is: nesneler son zemine indirilir, diplerine ot ve cakil serpilir (engel eklemez, haritayi degistirmez)
R2=np.random.default_rng(77);DV=json.load(open('DipVeri.json'));sus=[]
for L,O in((nes,DV['nesne']),(aga,DV['agac'])):
    for i,(x,y,z,b,c,f) in enumerate(L):
        en=O[2*c+1]*abs(b);j,k=H(x,y);z=yuk(x,y)
        if en>.3: z=min(z,yuk(x-en*.8,y),yuk(x+en*.8,y))
        L[i]=(x,y,z,b,c,f);g=zem[j,k]
        if en<.42 or g in(0,6,10,18) or (yakin[j,k]&2): continue
        yesil=g in(1,2,4,5,8,12);n=min(4,1+int(en*1.1));n=n if yesil else max(1,n-1)
        if L is aga and yesil and b>14: n=1
        for _ in range(n):
            q=R2.random(5);u=(q[0]*2-1)*1.12;X=x+O[2*c]*b*(-1 if f else 1)+u*en;Y=y+.12+q[1]*.45+.25*en*(1-u*u if abs(u)<1 else 0)
            if yesil and q[2]<.78: sus.append((X,Y,yuk(X,Y),.75+q[3]*min(1.,.35+en*.25),SP['kuruot' if g in(5,8) else 'ot'],q[4]<.5))
            else: sus.append((X,Y,yuk(X,Y),-(.45+q[3]*.5),SP['kaya'],q[4]<.5))
for x,y,_,b,c,f in bn:
    o=OB[c];w=o['dy']*abs(b);g=zem[H(x,y)]
    if w<.5 or g in(0,6,10,18): continue
    cx=x+o['dk']*abs(b)*(-1 if f else 1);yes=g in(1,2,4,5,8,12)
    for _ in range(min(5,2+int(w*.7))):
        q=R2.random(4);u=(q[0]*2-1)*1.15;X=cx+u*w;Y=y+o['dd']*abs(b)*(math.sqrt(max(0,1-u*u))+.15)+q[1]*.7
        if yes and q[2]<.75: sus.append((X,Y,yuk(X,Y),.8+q[3]*.7,SP['kuruot' if g in(5,8) else 'ot'],q[2]<.4))
        else: sus.append((X,Y,yuk(X,Y),-(.45+q[3]*.6),SP['kaya'],q[2]<.4))
nes+=sus;print('dip susu',len(sus))
for i,(x,y,z,b,c,f) in enumerate(bn):
    o=OB[c];w=o['dy']*abs(b)*.8;bn[i]=(x,y,min(yuk(x,y),yuk(x-w,y),yuk(x+w,y)),b,c,f)
np.array(bn,F).tofile('cikti/BolgeNesne.bytes');DV['bolge']=[v for o in OB for v in(o['dk'],o['dy'])];DV['bolgeOn']=[o['dd'] for o in OB];json.dump(DV,open('cikti/DipVeri.json','w'))
np.array(nes,F).tofile('cikti/nesneler.bytes');np.array(aga,F).tofile('cikti/agaclar.bytes');np.array(eng,F).tofile('cikti/engeller.bytes')
Yp=[dict(ad=a,hucre=OL[a]['hucre'],x=round(float(x),2),y=round(float(y),2),boy=round(b,2),en=round(b*OL[a]['en'],2),ters=bool(f),el=int(e),buyuk=True) for a,x,y,b,f,e in yapi]
Yp+=[dict(ad=a,hucre=OL[a]['hucre'],x=round(float(x),2),y=round(float(y),2),boy=round(b,2),en=round(b*OL[a]['en'],2),ters=bool(f),el=int(el[H(x,y)]),buyuk=False) for a,x,y,b,f in kucuk]
json.dump(dict(yapilar=Yp,elementler=[int(b[1]) for b in BOLGE]+[o[1] for o in OZEL]),open('cikti/YapiVeri.json','w'),ensure_ascii=False,indent=0)
r3=lambda v:round(float(v),3)
J=dict(poi=[{k:(p[k] if k in('t','ad') else int(p[k])) for k in('t','x','y','ad','r','no','sev','zor')} for p in poi],dugum=[{k:p[k] for k in('t','x','y','r','mik','max','yer')} for p in dug],mob=mob,sakla=[dict(x=r3(a),y=r3(b)) for a,b in sak],isik=[dict(x=r3(a),y=r3(b),r=c) for a,b,c in isik],
 kay=es['kay'],bolge=[dict(ad=b[0],x=b[3],y=b[4]) for b in BOLGE]+[dict(ad=o[0],x=o[3],y=o[4]) for o in OZEL],tur=es['tur'],klas=es['klas'],sp=es['sp'],ani=es['ani'])
json.dump(J,open('cikti/HaritaVeri.json','w'),ensure_ascii=False,indent=0)
RN=np.array([[44,68,74],[104,108,60],[62,74,46],[112,104,93],[82,88,60],[140,120,70],[120,112,98],[176,186,190],[132,78,44],[74,54,48],[106,74,46],[92,88,112],[48,56,46],[146,154,186],[100,66,74],[112,124,128],[54,46,46],[150,128,124],[150,186,196]],F);RN=np.vstack([RN,np.zeros((12,3),F)]);RN[30]=(214,92,30)
im=RN[zem].copy();im[(zem==0)&lav]=RN[30];im*=np.where(agac>0,.66,1)[...,None]
dh=np.zeros((N,N),F);dh[1:,1:]=np.clip(1+(2*Hh[1:,1:]-Hh[1:,:-1]-Hh[:-1,1:])*.28,.45,1.4);dh[zem==0]=1;yo=(yolM>150)&(zem!=10);im[yo]=(176,150,104);im*=dh[...,None]
ke=(zem>0);kn=np.zeros((N,N),bool);kn[:-1,:-1]=(ke[:-1,:-1]!=ke[:-1,1:])|(ke[:-1,:-1]!=ke[1:,:-1]);im[kn]*=.35
for y in Yp:
    if y['buyuk']: cv2.circle(im,(int(y['x']),int(y['y'])),6,(40,30,26),-1);cv2.circle(im,(int(y['x']),int(y['y'])),4,(232,204,150),-1)
cv2.imwrite('cikti/KucukHarita.png',cv2.resize(np.clip(im,0,255).astype(np.uint8)[...,::-1],(1600,1600),interpolation=cv2.INTER_AREA))
print({k:len(v) for k,v in J.items()},'nesne',len(nes),'agac',len(aga),'engel',len(eng),'yapi',len(Yp))
