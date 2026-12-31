# Parcalari bolgelere gore isler ve AtlasBolge1..3 + bolge_olcu.json uretir. Elementler: 0 yesil 1 buz 2 yildirim 3 ates 4 karanlik
import cv2,numpy as np,pickle,json,zlib
P=pickle.load(open('P.pkl','rb'));rs=None
def gur(w,h,o,tohum=None):
    n=np.zeros((h,w),np.float32);t=0
    for k in range(3):
        q=max(2,int(w/o)*2**k+2),max(2,int(h/o)*2**k+2);n+=cv2.resize(rs.random((q[1],q[0])).astype(np.float32),(w,h),interpolation=cv2.INTER_CUBIC)*.5**k;t+=.5**k
    return n/t
ALEV={0:None,1:103,2:134,3:None,4:62} # opencv ton (0-180)
def renk(g,e,gu,sivi=1):
    """ana boya; alev ve isiklar ayri tutulur"""
    b=g[...,:3];hsv=cv2.cvtColor(b.astype(np.float32)/255,cv2.COLOR_BGR2HSV);H,S,V=hsv[...,0]/2,hsv[...,1],hsv[...,2]
    alev=((H<30)&(S>.72)&(V>.86));alev=cv2.morphologyEx(alev.astype(np.uint8),cv2.MORPH_CLOSE,np.ones((3,3)))
    siv=((H>24)&(H<36)&(S>.75)&(V>.55)&(alev==0)).astype(np.uint8) if e else np.zeros_like(alev) # simya sivisi
    cam=(((H>74)&(H<112)&(S>.40)&(V>.62))|((e in(1,2,4))&(H>74)&(H<98)&(S>.42)&(V>.30))).astype(np.uint8);siv=siv*sivi;mor=((H>112)&(H<140)&(S>.25)&(V>.75)).astype(np.uint8)
    ay=np.maximum.reduce([cv2.GaussianBlur(m.astype(np.float32),(0,0),1.2) for m in(alev,siv,cam,mor)])[...,None]
    l=(b@np.array([.114,.587,.299],np.float32))[...,None]
    T={0:(np.array([.86,1.02,1.0]),.25,1.0),1:(np.array([1.18,1.02,.86]),.62,1.06),2:(np.array([1.20,.93,1.03]),.58,.92),3:(np.array([.74,.82,1.08]),.62,.84),4:(np.array([.92,1.05,.86]),.55,.92)}[e]
    c=(b*(1-T[1]*gu)+l*T[0]*T[1]*gu)*(1+(T[2]-1)*gu)
    isikli=b.copy();ton=ALEV[e]
    K=np.zeros_like(alev)
    if ton is not None: K=alev|siv|(cam if e in(1,2,4) else 0)|(mor if e in(1,4) else 0)
    elif e==3: K=siv|cam|mor
    else: K=np.zeros_like(alev)
    if K.any():
        h2=hsv.copy();h2[...,0]=(ton if ton is not None else 9)*2;h2[...,1]=np.clip(S*(.58 if e==4 else .8) if ton else S,0,.85)
        if e in(1,2): h2[...,1]*=1.15-np.clip(V,0,1)*.45
        q=cv2.cvtColor(h2.astype(np.float32),cv2.COLOR_HSV2BGR)*255;isikli=np.where(K[...,None]>0,q,isikli)
    return np.dstack([c*(1-ay)+isikli*ay,g[...,3]]).astype(np.float32),ay[...,0]
def ust(al,k):
    """ustu acik, yatiklasan kenarlar"""
    m=al>.5;y=np.zeros_like(al);m=m.astype(np.uint8);yu=np.vstack([np.zeros((k,m.shape[1]),np.uint8),m[:-k]]);return m&(1-yu)
def yaz(g,m,c):
    m=m[...,None];g[...,:3]=g[...,:3]*(1-m)+np.asarray(c,np.float32)*m;g[...,3]=np.maximum(g[...,3],m[...,0]*255)
def kapak(g,e,kal):
    """ustune kar ya da yosun"""
    h,w=g.shape[:2];al=g[...,3]/255;n=gur(w,h,46);n2=gur(w,h,13);kk=(kal*(.35+1.3*n)).astype(np.float32)
    d=np.zeros((h,w),np.float32);run=np.full(w,999.,np.float32)
    for y in range(h):
        bos_=al[y]<.5;run=np.where(bos_,0,run+1);d[y]=run
    # yalniz yatik yerler: komsu sutunda da ust acik olsun
    dd=cv2.blur(d,(19,1));m=((dd<kk*1.5+n2*8-3)&(d<kk*1.6)&(al>.5)).astype(np.float32);m=cv2.medianBlur((m*255).astype(np.uint8),5)/255.
    m[int(h*.93):]=0
    if e==1:
        kab=np.zeros_like(m);p=max(2,int(kal*.35));kab[:-p]=m[p:];kab=np.maximum(kab,m);kab=cv2.morphologyEx(kab.astype(np.float32),cv2.MORPH_CLOSE,cv2.getStructuringElement(2,(9,5)));dis=cv2.dilate(kab,cv2.getStructuringElement(2,(7,7)))
        yaz(g,np.maximum(0,dis-kab),(40,34,28));f=.86+.14*n2;y=np.vstack([kab[int(p*1.2):],np.zeros((int(p*1.2),w))]);c=np.where((y>.5)[...,None],np.array([238,232,222.]),np.array([205,186,168.]))*f[...,None];yaz(g,cv2.GaussianBlur(kab,(0,0),.7),c)
    else:
        c=np.where((n2>.52)[...,None],np.array([52,112,98.]),np.array([34,78,66.])) if e==0 else np.where((n2>.52)[...,None],np.array([56,92,60.]),np.array([34,60,38.]))
        ko=cv2.dilate(m.astype(np.float32),np.ones((3,3)))*(al>.4);yaz(g,np.maximum(0,ko-m)*.8,(22,28,20));yaz(g,m*.92,c)
def sark(g,e,n):
    """sarkit / sarmasik"""
    al=g[...,3]>128;h,w=al.shape;alt=al&~np.vstack([al[1:],np.zeros((1,w),bool)])
    ys,xs=np.where(alt);k=(ys<h*.72)&(ys>h*.12)
    if not k.any(): return
    ys,xs=ys[k],xs[k]
    for i in rs.permutation(len(xs))[:n]:
        x,y=int(xs[i]),int(ys[i]);u=int(rs.integers(14,40));b=int(rs.integers(3,7))
        if e==1:
            p=np.array([(x-b,y-3),(x+b,y-3),(x,y+u)]);cv2.fillPoly(g,[p],(232,214,190,255),cv2.LINE_AA);cv2.line(g,(x-b,y-3),(x,y+u),(60,48,40,255),1,cv2.LINE_AA);cv2.line(g,(x+b,y-3),(x,y+u),(120,96,70,255),1,cv2.LINE_AA)
        else:
            q=x
            for t in range(0,u*2,3):
                q+=int(rs.integers(-1,2));cv2.circle(g,(q,y+t-4),2 if rs.random()<.7 else 4,(40,72,46,255) if rs.random()<.6 else (58,98,66,255),-1,cv2.LINE_AA)
def catlak(g,e,ay,olc,yog):
    """isikli damarlar"""
    h,w=g.shape[:2];n=30+int(yog*18);pt=rs.random((n,2))*[w,h];Y,X=np.mgrid[0:h:2,0:w:2].astype(np.float32);bk=(gur(w//2,h//2,20)-.5)*46
    d=np.sort(np.sqrt((X[...,None]+bk[...,None]-pt[:,0])**2+(Y[...,None]-bk[...,None]-pt[:,1])**2),2);r=cv2.resize((d[...,1]-d[...,0]).astype(np.float32),(w,h))
    al=g[...,3]/255;yer=np.clip((gur(w,h,120)-.44)*7,0,1)*(np.linspace(.25,1.25,h)[:,None]);ic=cv2.erode(al,np.ones((7,7)));m=np.clip(1-r/olc,0,1)*np.clip(yer,0,1)*ic*(1-ay)
    hale=cv2.GaussianBlur(m.astype(np.float32),(0,0),6)*1.2*al
    R={3:((20,86,238),(110,214,255)),2:((236,96,150),(255,222,236)),1:((220,190,110),(255,250,230)),4:((70,170,60),(170,255,180))}[e]
    g[...,:3]+=hale[...,None]*np.array(R[0])*.55;g[...,:3]*=1-(np.clip(1-r/(olc*2.1),0,1)*np.clip(yer,0,1)*ic*(1-ay)*.55)[...,None];yaz(g,np.clip(m*1.8,0,1)*al,R[0]);yaz(g,np.clip(m*2.4-1.2,0,1)*al,R[1]);np.clip(g,0,255,out=g)
def kristal(g,x,y,b,e,eg=0.):
    R={1:((222,204,150),(188,160,96),(140,108,54)),2:((250,190,214),(222,120,168),(150,62,104)),4:((190,236,170),(120,186,96),(62,110,48)),3:((120,200,255),(40,120,240),(20,50,150)),0:((210,230,150),(170,196,84),(110,130,42))}[e]
    a=b*.23;c,s=np.cos(eg),np.sin(eg);D=lambda u,v:(int(x+u*c+v*s),int(y+u*s-v*c))
    o=[D(-a,0),D(-a*1.1,b*.62),D(-a*.1,b),D(a*1.05,b*.68),D(a*.9,0)];m=D(a*.18,b*.58);m0=D(a*.25,-2)
    cv2.fillPoly(g,[np.array(o)],(*R[1],255),cv2.LINE_AA);cv2.fillPoly(g,[np.array([o[0],o[1],m,m0])],(*R[0],255),cv2.LINE_AA);cv2.fillPoly(g,[np.array([m0,m,o[3],o[4]])],(*R[2],255),cv2.LINE_AA);cv2.fillPoly(g,[np.array([o[1],o[2],m])],(*[min(255,int(v*1.12)) for v in R[0]],255),cv2.LINE_AA)
    cv2.polylines(g,[np.array(o)],True,(34,24,26,255),3,cv2.LINE_AA);cv2.line(g,m,m0,(255,250,250,255),1,cv2.LINE_AA)
def obek(g,x,y,b,e,n=4):
    for i in range(n): u=(i-(n-1)/2)/max(1,n-1);kristal(g,x+u*b*.75,y,b*(1-abs(u)*.9)*(.75+rs.random()*.4),e,u*.9+rs.normal()*.08)
def tumsek(g,e,x0,x1,taban,yk):
    """dibe birikmis toprak: kar, kul, yosun"""
    h,w=g.shape[:2];x=np.arange(w);or_=(x0+x1)/2;ge=(x1-x0)/2*1.06;u=np.clip(1-((x-or_)/ge)**2,0,1);n=gur(w,8,34)[0];n2=gur(w,h,9);y=taban-(yk*(.25+.95*n)*np.sqrt(u));Y=np.arange(h)[:,None]
    m=((Y>y)&(Y<taban+3+4*n)&(u>.02)).astype(np.float32);dis=((Y>y-3.2)&(Y<=y)&(u>.02)).astype(np.float32);der=np.clip((Y-y)/14,0,1)[...,None]
    R={0:((58,118,104),(34,58,58)),1:((240,234,226),(186,166,148)),2:((112,92,96),(62,46,52)),3:((58,56,62),(26,26,32)),4:((60,96,66),(26,38,28))}[e]
    c=(np.array(R[0])*(1-der)+np.array(R[1])*der)*(.84+.32*n2)[...,None];yaz(g,dis*.9,(26,22,20));yaz(g,m,c)
    if e in(0,4):
        for _ in range(int((x1-x0)/11)):
            X=int(x0+rs.random()*(x1-x0));yy=int(y[min(w-1,max(0,X))])+3
            for q in(-1,0,1): cv2.line(g,(X,yy),(X+q*4+int(rs.integers(-2,3)),yy-int(rs.integers(9,20))),((52,128,110,255) if e==0 else (56,100,70,255)) if q else (30,58,46,255),2,cv2.LINE_AA)
        if e==0:
            for _ in range(int((x1-x0)/70)): X=int(x0+rs.random()*(x1-x0));cv2.circle(g,(X,int(y[min(w-1,max(0,X))])-int(rs.integers(6,14))),4,[(226,232,240,255),(70,160,236,255),(190,140,210,255)][int(rs.integers(3))],-1,cv2.LINE_AA)
    if e==3:
        for _ in range(int((x1-x0)/26)): X=int(x0+rs.random()*(x1-x0));yy=int(y[min(w-1,max(0,X))]+rs.random()*12+2);cv2.circle(g,(X,yy),int(rs.integers(1,4)),(40,130,255,255),-1,cv2.LINE_AA)
def etek(g,e,x0,x1,taban):
    """Nesnenin oturdugu yuvarlak toprak etegi. Rengi mor anahtarla yazilir, oyunda bulundugu zeminin rengine donusur (HaritaNesne _Zem)."""
    h,w=g.shape[:2];al=g[...,3]>110;ge=(x1-x0)/2*1.13+7;or_=(x0+x1)/2;lip=float(np.clip(ge*.27,13,78));x=np.arange(w);u=np.clip(1-((x-or_)/ge)**2,0,1);k=np.sqrt(u);n=gur(w,8,30)[0];n1=gur(w,8,11)[0];n2=gur(w,h,8)
    ys=np.where(al.any(1))[0];H=ys.max()-ys.min();alt=np.where(al.any(0),h-1-al[::-1].argmax(0),-1).astype(np.float32)
    gom=min(20,5+H*.035);ust=taban-gom*(.35+1.1*n)*np.minimum(1,k*1.6)
    bosl=(alt>0)&(taban-alt<H*.27)&(u>0);kal=np.where(bosl,np.minimum(ust,alt-5-9*n1),ust) # altta kalan boslugu toprak doldurur
    kal=np.maximum(kal,taban-lip*1.25*k-2);kal=np.minimum(kal,cv2.GaussianBlur(kal.astype(np.float32)[None],(0,0),7)[0]);don=taban+lip*k*(.93+.14*n)
    Y=np.arange(h)[:,None];m=np.clip(np.minimum(Y-kal,don-Y)+.5,0,1)*(u>.004);temas=np.clip((Y-kal)/9,0,1);on=np.clip((Y-taban+2)/(lip*.7),0,1)
    v=(.50+.16*temas+.34*on)*(.93+.14*n2);v=np.clip(v,.42,1)*255
    # temas cizgisi: nesne topraga girdigi yerde koyulasir
    ko=np.clip(1-np.abs(Y-kal+3)/5.5,0,1)*al*.55;g[...,:3]*=(1-ko)[...,None]
    a=m[...,None];key=np.dstack([v,np.zeros_like(v),v]);g[...,:3]=g[...,:3]*(1-a)+key*a;g[...,3]=np.maximum(g[...,3],m*255)
    # etegin ustunde ot, cakil ve kopan parcalar
    for _ in range(int(ge/(9 if e in(0,4) else 42))):
        q=rs.random(3);X=int(or_+(q[0]*2-1)*ge*.9);ku=np.sqrt(max(0,1-((X-or_)/ge)**2));yy=int(taban-3+q[1]*lip*ku*.85)
        if e in(0,4) and q[2]<.8:
            for t in(-1,0,1): cv2.line(g,(X,yy),(X+t*4+int(rs.integers(-2,3)),yy-int(rs.integers(7,17))),((46,112,100,255) if e==0 else (50,88,62,255)) if t else (26,52,42,255),2,cv2.LINE_AA)
        else:
            r=int(rs.integers(3,8));R={0:(92,98,98),1:(150,132,118),2:(104,84,88),3:(58,58,66),4:(70,80,74)}[e];cv2.ellipse(g,(X,yy),(r+1,max(2,int(r*.7))+1),0,0,360,(26,22,22,255),-1,cv2.LINE_AA);cv2.ellipse(g,(X,yy),(r,max(2,int(r*.7))),0,0,360,(*R,255),-1,cv2.LINE_AA);cv2.ellipse(g,(X-1,yy-1),(max(1,r//2),max(1,r//3)),0,0,360,(*[min(255,int(c*1.35)) for c in R],255),-1,cv2.LINE_AA)
    return or_,ge/1.13,lip
def hucre(par,e,gu=1.,kal=None,sus=True,dip=True,catl=None,obk=0,sivi=1):
    """par: [(ad,x,y,boy,ters)] hucre ici konum (taban ortasi) -> 512 hucre"""
    global rs;rs=np.random.default_rng(zlib.crc32(repr((par,e)).encode()));W=720;C=np.zeros((W,W,4),np.float32);T=640
    for ad,x,y,b,f in par:
        p=P[ad].astype(np.float32);p=p[:,::-1] if f else p;q=b/p.shape[0];p[...,:3]*=p[...,3:]/255;p=cv2.resize(p,None,fx=q,fy=q,interpolation=cv2.INTER_AREA if q<1 else cv2.INTER_CUBIC);p=np.clip(p,0,255);h,w=p.shape[:2]
        x0=int(W/2+x-w/2);y0=T+int(y)-h;a0,b0=max(0,-x0),max(0,-y0);t=C[y0+b0:min(W,y0+h),x0+a0:min(W,x0+w)];p=p[b0:b0+t.shape[0],a0:a0+t.shape[1]];t[:]=t*(1-p[...,3:]/255)+p
    a=np.maximum(C[...,3:],1)/255;C[...,:3]=np.minimum(255,C[...,:3]/a);C,ay=renk(C,e,gu,sivi);C=np.ascontiguousarray(C)
    if kal is None: kal={0:7,1:15,2:0,3:0,4:9}[e]
    if catl is None: catl={2:.35,3:.8}.get(e,0)
    if catl: catlak(C,e,ay,{3:3.4,2:2.2}.get(e,3),catl)
    if kal: kapak(C,e,kal)
    if sus and e in(1,4): sark(C,e,14 if e==1 else 9)
    al=C[...,3]>128;ys,xs=np.where(al);k=ys>ys.max()-max(40,(ys.max()-ys.min())*.21);HO=ys.max()-ys.min()+1;WO=xs.max()-xs.min()+1;T0=ys.max()-3;x0,x1=xs[k].min(),xs[k].max();ge=x1-x0
    if obk: # kristal oldugunda dibinde
        for s_ in(-1,1)[:obk]: obek(C,(x0+x1)/2+s_*ge*.46,ys.max()+2,min(120,max(50,ge*.3)),e)
    or_,yg,lip=etek(C,e,x0,x1,T0)
    ys,xs=np.where(C[...,3]>60);X0=xs.min();YB=ys.max();g=C[ys.min():ys.max()+1,xs.min():xs.max()+1].copy();h,w=g.shape[:2];q=min(488/h,496/w);q0=min(488/HO,496/WO);g[...,:3]*=g[...,3:]/255;g=np.clip(cv2.resize(g,(max(1,round(w*q)),max(1,round(h*q))),interpolation=cv2.INTER_AREA if q<1 else cv2.INTER_CUBIC),0,255);h,w=g.shape[:2]
    r=cv2.pyrMeanShiftFiltering(g[...,:3].astype(np.uint8),3,9).astype(np.float32);g[...,:3]=np.minimum(r*.96,g[...,3:]);R=np.zeros((512,512,4),np.uint8);x=256-w//2;R[492-h:492,x:x+w]=g;return R,dict(ol=q0/q,dk=float(((or_-X0)*q+x-256)/512),dy=float(yg*q/512),dd=float((YB-T0)*q*.00236))
# ---------------------------------------------------------------- katalog: ad, tur, element, parcalar, dunya boyu, ayar
K=[]
def E(ad,tur,e,par,boy,**k):
    if isinstance(par,str): par=[(par,0,0,440,False)]
    K.append((ad,tur,e,[tuple(p)+((False,) if len(p)==4 else ()) for p in par],boy,k))
exec(open('katalog.py').read())
if __name__=='__main__':
    import sys
    from concurrent.futures import ProcessPoolExecutor
    def is_(k): return hucre(k[3],k[2],**k[5])
    with ProcessPoolExecutor() as X: G=list(X.map(is_,K))
    na=(len(K)+63)//64;O=[]
    for a in range(na):
        T=np.zeros((4096,4096,4),np.uint8)
        for i in range(a*64,min(len(K),a*64+64)):
            g,M=G[i];j=i-a*64;T[j//8*512:j//8*512+512,j%8*512:j%8*512+512]=g;m=g[...,3]>110;xs=np.where(m.any(0))[0];ys=np.where(m.any(1))[0]
            O.append(dict(ad=K[i][0],tur=K[i][1],el=K[i][2],hucre=i,boy=round(K[i][4]*M['ol'],2),en=round((xs.max()-xs.min())/512,3),yuk=round((ys.max()-ys.min())/492,3),dk=round(M['dk'],3),dy=round(M['dy'],3),dd=round(M['dd'],3)))
        cv2.imwrite(f'AtlasBolge{a+1}.png',T)
    json.dump(O,open('bolge_olcu.json','w'));print(len(K),na)
    zem={0:(60,104,100),1:(190,186,176),2:(112,88,92),3:(48,54,74),4:(46,56,48)}
    for e in range(5):
        L=[i for i in range(len(K)) if K[i][2]==e];w=9;S=np.full(((len(L)+w-1)//w*210,w*210,3),zem[e],np.uint8)
        for n,i in enumerate(L):
            h=cv2.resize(G[i][0],(200,200),interpolation=cv2.INTER_AREA).astype(np.float32);t=S[n//w*210+8:n//w*210+208,n%w*210+5:n%w*210+205];t[:]=t*(1-h[...,3:]/255)+h[...,:3];cv2.putText(S,K[i][0],(n%w*210+4,n//w*210+12),0,.42,(255,255,255),1)
        cv2.imwrite(f'/tmp/k{e}.png',S)
