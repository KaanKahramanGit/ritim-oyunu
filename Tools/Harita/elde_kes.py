# Silahi ayri cizilen karakterin kareleri (sira: elde_kes, elde_doku, elde_veri). Ham GIF'ler depoda degildir; cubuk (#FF00FF) elin yerini ve acisini verir.
import numpy as np,cv2,math,json,sys,pickle
from PIL import Image,ImageSequence
from scipy import ndimage as nd
from multiprocessing import Pool
H=360;C=448;AX,AY=224,430
SET=dict(tek=dict(on='c2-',h=['bekleme','yurume','kosma','atak','egilme','dash','darbe','olme']),cift=dict(on='g2-',h=['bekleme','yurume','kosma','atak','egilme','dash','darbe']),surukle=dict(on='s2-',h=['bekleme','yurume','kosma']))
def mag(a): A=a[...,:3].astype(int);return (A[...,0]>120)&(A[...,2]>120)&(A[...,1]<110)&(A[...,0]-A[...,1]>80)&(A[...,2]-A[...,1]>80)&(a[...,3]>0)
def temizle(a):
    A=a[...,:3].astype(int);mx=A.max(2);ac=((A.min(2)>105)&(mx-A.min(2)<22))|(a[...,3]==0);g=np.pad(ac.astype(np.uint8),1,constant_values=1);n,l=cv2.connectedComponents(g,connectivity=4);dis=(l==l[0,0])[1:-1,1:-1]
    dis=dis|(cv2.dilate(dis.astype(np.uint8),np.ones((3,3)))>0)&(A.min(2)>70)
    # kapali beyaz cepler
    bey=(A.min(2)>185)&(mx-A.min(2)<16);L,n=nd.label(bey);s=nd.sum(bey,L,range(1,n+1));dis|=np.isin(L,[i+1 for i,v in enumerate(s) if v>7])
    b=a.copy();b[...,3]=np.where(dis,0,255);b[dis]=0;L,n=nd.label(~dis);s=nd.sum(~dis,L,range(1,n+1));b[np.isin(L,[i+1 for i,v in enumerate(s) if v<150])]=0;return b
def ayir(a):
    m=a[...,3]>60;l,n=nd.label(m,np.ones((3,3)));s=np.array(nd.sum(m,l,range(1,n+1)));o=[int(i)+1 for i in np.argsort(-s)[:3]]
    cx={i:nd.center_of_mass(l==i)[1] for i in o};o.sort(key=cx.get);assert s[np.array(o)-1].min()>.3*s.max(),s[np.array(o)-1]
    r=[];ko=nd.find_objects(l)
    for v in range(3):
        k=[i for i in range(1,n+1) if i==o[v] or (i not in o and s[i-1]>5 and min(range(3),key=lambda q:max(ko[i-1][1].start-ko[o[q]-1][1].stop,ko[o[q]-1][1].start-ko[i-1][1].stop,0))==v)]
        b=a.copy();b[~np.isin(l,k)]=0;r.append(b)
    return r
def ten(a): A=a[...,:3].astype(int);return (A[...,0]>A[...,2]+45)&(A[...,0]>125)&(A[...,1]>75)&(A[...,1]<A[...,0]-20)&(a[...,3]>0)&~mag(a)
def cubuk(a,hs):
    """uc, el, yon; el: yumrugun (iki yumrugun ortasinin) merkezi"""
    m=mag(a);y,x=np.nonzero(m)
    if len(x)<25: return None
    P=np.stack([x,y],1).astype(float);o=P.mean(0);u=np.linalg.svd(P-o,full_matrices=False)[2][0];t=np.sort((P-o)@u);d=np.diff(t);T=ten(a)
    Y,X=np.nonzero(T);K=np.stack([X,Y],1).astype(float)
    def ys(p): return (np.hypot(*(K-p).T)<hs*.045).sum() if len(K) else 0
    bos=[i for i in np.argsort(-d)[:2] if d[i]>hs*.018];yum=[(t[i]+t[i+1])/2 for i in bos]
    if yum:
        e=np.mean(yum);yon=1 if t[-1]-e>e-t[0] else -1
    else: yon=1 if ys(o+u*t[0])>=ys(o+u*t[-1]) else -1
    uc=o+u*(t[-1] if yon>0 else t[0]);al=o+u*(t[0] if yon>0 else t[-1]);u=u*yon
    return dict(uc=uc,alt=al,u=u,yum=[o+u*yon*q for q in yum],boy=np.hypot(*(uc-al)))
def kutu(b):
    y,x=np.nonzero(b[...,3]>60);return x.min(),y.min(),x.max()+1,y.max()+1
def isle(a):
    st,h=a;on=SET[st]['on'];im=Image.open(f'silah/ham/{on}{h}.png');F=[np.array(f.convert('RGBA')) for f in ImageSequence.Iterator(im)]
    if st=='cift' and h=='bekleme': F=[temizle(f) for f in F]
    P=[ayir(f) for f in F];n=len(P);Q=[]
    for p in P:
        r=[]
        for v,b in enumerate(p):
            hs=300;c=cubuk(b,hs);sil=cv2.dilate(mag(b).astype(np.uint8),np.ones((5,5)))>0
            gov=(b[...,3]>0)&~sil;kap=cv2.morphologyEx(gov.astype(np.uint8),cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(17,17)))>0
            rgb=cv2.inpaint(b[...,:3].copy(),sil.astype(np.uint8),4,cv2.INPAINT_TELEA);e=b.copy();e[...,:3]=np.where(sil[...,None],rgb,b[...,:3]);e[...,3]=np.where(sil,np.where(kap,255,0),b[...,3])
            l,k=nd.label(e[...,3]>0,np.ones((3,3)));s=nd.sum(e[...,3]>0,l,range(1,k+1));e[np.isin(l,[i+1 for i,q in enumerate(s) if q<420])]=0;e[e[...,3]==0]=0
            r.append((e,c,b))
        Q.append(r)
    don=h in('bekleme','yurume','kosma');by=[kutu(q[1][0]) for q in Q];bo=[k[3]-k[1] for k in by]
    ref=bo[0] if h not in('yurume','kosma') else max(bo)/(.93 if h=='kosma' else 1);ol=H/ref;R={}
    for v in range(3):
        K=[kutu(q[v][0]) for q in Q];alt=float(np.median([k[3] for k in K])) if don else None
        def gx(i): b=Q[i][v][0];y0,y1=K[i][1],K[i][3];p=b[y0:y0+int((y1-y0)*.45),:,3]>60;return (p.sum(0)*np.arange(p.shape[1])).sum()/p.sum()
        g=[gx(i) for i in range(n)]
        for i in range(n):
            e,c,b=Q[i][v];G=g[i] if don else g[0];yb=alt if don else K[i][3];M=np.float32([[ol,0,AX-G*ol],[0,ol,AY-yb*ol]])
            def war(z,fl=cv2.INTER_LANCZOS4):
                q=z.astype(np.float32);q[...,:3]*=q[...,3:]/255;q=cv2.GaussianBlur(q,(0,0),.5) if ol<1 else q
                return np.clip(cv2.warpAffine(q,M,(C,C),flags=cv2.INTER_AREA if ol<1 else cv2.INTER_CUBIC),0,255)
            R[v,i]=dict(kare=war(e),ten=ten(b),ham=b,M=M,c=c,ol=ol)
    return (st,h),R
if __name__=='__main__':
    with Pool() as p: T=dict(p.map(isle,[(s,h) for s in SET for h in SET[s]['h']]))
    pickle.dump(T,open('elde/ara.pkl','wb'))
    for (s,h),R in T.items():
        for v in range(3):
            print(s,h,'yon',v,'ol %.2f'%R[0,0]['ol'],' '.join('-' if r['c'] is None else f"{len(r['c']['yum'])}:{r['c']['boy']*r['ol']:.0f}:{math.degrees(math.atan2(r['c']['u'][0],-r['c']['u'][1])):.0f}" for r in (R[v,i] for i in range(len(R)//3))))
