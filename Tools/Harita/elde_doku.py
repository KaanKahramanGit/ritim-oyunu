# Silahi ayri cizilen karakterin kareleri (sira: elde_kes, elde_doku, elde_veri). Ham GIF'ler depoda degildir; cubuk (#FF00FF) elin yerini ve acisini verir.
import numpy as np,cv2,math,json,pickle,sys
from PIL import Image
U='/mnt/user-data/uploads/RitimOyunu/Assets/RitimOyunu/Harita/Resources/Harita/'
T=pickle.load(open('elde/ara.pkl','rb'));S=256/448
AD=dict(bekleme='bekleme',yurume='yurume',kosma='kosma',atak='kilic-vurusu',egilme='egilme',dash='dash',darbe='darbe-alma',olme='olme');MS=dict(bekleme=180,yurume=110,kosma=75,atak=80,egilme=100,dash=65,darbe=80,olme=120)
GAMA=float(sys.argv[1]) if len(sys.argv)>1 else .7
def boya(k):
    al=k[...,3]/255;rgb=np.where(al[...,None]>.02,k[...,:3]/np.maximum(al,.02)[...,None],0).clip(0,255).astype(np.uint8)[...,::-1].copy();rgb[al<.05]=(20,24,32)
    s=cv2.medianBlur(rgb,3);s=cv2.pyrMeanShiftFiltering(s,5,14);lab=cv2.cvtColor(s,cv2.COLOR_BGR2LAB).astype(np.float32);L=lab[...,0]/255
    lab[...,0]=np.clip(L**GAMA*.97+.015,0,1)*255;lab[...,1]=128+(lab[...,1]-128)*1.28;lab[...,2]=128+(lab[...,2]-128)*1.12
    return cv2.cvtColor(np.clip(lab,0,255).astype(np.uint8),cv2.COLOR_LAB2BGR).astype(np.float32),al.astype(np.float32)
def kucult(s,al,mask=None):
    if mask is not None: al=al*mask
    p=cv2.resize(s*al[...,None],(256,256),interpolation=cv2.INTER_AREA);a=cv2.resize(al,(256,256),interpolation=cv2.INTER_AREA)
    if mask is None:
        d=cv2.GaussianBlur(cv2.dilate(a,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(3,3))),(0,0),.5);o=np.maximum(a,d*.95);p=p+np.array([17,20,26],np.float32)*(o-a)[...,None];a=o
    return np.dstack([np.clip(p,0,255)[...,::-1],a*255]).astype(np.uint8)
def el(st,h,R,v,i):
    r=R[v,i];c=r['c'];M=r['M'];ol=r['ol'];don=lambda p:M[:,:2]@p+M[:,2]
    if st=='cift' and v==2 and not (h=='atak' and i==3):
        on=el(st,h,R,1,i)
        if c is None: return np.array([224.,on[0][1]-6]),-12. if i==4 else 10.,-1,.5
        u=c['u'] if c['u'][1]<0 else -c['u'];uc=c['uc'] if c['u'][1]<0 else c['alt']
        D=min(150,on[3]);p=don(uc)-u*D;return p,math.degrees(math.atan2(u[0],-u[1])),-1,1.
    u=c['u']
    if c['yum']: p=don(np.mean(c['yum'],0))
    else: p=don(c['alt'])-u*(21 if st=='cift' else 12)
    a=math.degrees(math.atan2(u[0],-u[1]));L=float(np.hypot(*(don(c['uc'])-p)))
    if st=='cift' and v==1: return p,a,1,L
    kat=1
    if st=='tek' and h=='kosma': a={0:64,1:-18,2:a}[v]
    if st=='tek' and h=='dash' and v==0 and 2<=i<=5: a=70.
    if st=='surukle' and v==1: kat=-1
    return p,a,kat,1.
def uret():
    A=np.zeros((8192,4096,4),np.uint8);no=0;ani=[];E=[];yama=[]
    for (st,h),R in T.items():
        n=len(R)//3;g=dict(ad=AD[h]+('' if st=='tek' else '@'+st),n=n,ms=MS[h])
        for v,yo in enumerate(('yan','on','arka')):
            g[yo]=[]
            for i in range(n):
                s,al=boya(R[v,i]['kare']);A[no//16*256:no//16*256+256,no%16*256:no%16*256+256]=kucult(s,al)
                p,a,k,o=el(st,h,R,v,i)
                if st=='cift' and v==1:o=1.
                u=np.array([math.sin(math.radians(a)),-math.cos(math.radians(a))]);y=-1
                if k>0:
                    t=cv2.warpAffine(cv2.morphologyEx(R[v,i]['ten'].astype(np.uint8),cv2.MORPH_CLOSE,np.ones((5,5)))*255,R[v,i]['M'],(448,448))>100
                    yy,xx=np.mgrid[:448,:448];dx,dy=xx-p[0],yy-p[1];al1=np.clip(dx*u[0]+dy*u[1],-(18 if st=='cift' else 0),18 if st=='cift' else 0);ya=np.hypot(dx-al1*u[0],dy-al1*u[1])<19
                    m=cv2.GaussianBlur(cv2.dilate((t&ya).astype(np.uint8),np.ones((5,5))).astype(np.float32),(0,0),.8);q=kucult(s,al,m);q=np.pad(q,((32,32),(32,32),(0,0)));cx,cy=int(round(p[0]*S)),int(round(p[1]*S));yama.append(q[cy:cy+64,cx:cx+64]);y=len(yama)-1;E.append([p[0]*S,p[1]*S,a,k,o,y,cx,cy])
                else: E.append([p[0]*S,p[1]*S,a,k,o,-1,0,0])
                g[yo].append(no);no+=1
        ani.append(g)
    ilk=no
    for j,q in enumerate(yama): X=ilk*16+j;h,w=(X//16)//16*256+(X%16)//4*64,(X//16)%16*256+(X%16)%4*64;A[h:h+64,w:w+64]=q
    print('kare',no,'yama',len(yama),'son hucre',ilk+len(yama)//16+1);return A,ani,np.array(E,float),ilk
if __name__=='__main__':
    A,ani,E,ilk=uret();pickle.dump((A,ani,E,ilk),open('elde/atlas.pkl','wb'));Image.fromarray(A).save('elde/AtlasSavasci.png')
    e=np.array(Image.open(U+'AtlasSavasci.png'));
    def ort(z): a=z[...,3]>250;return z[a][:,:3].mean(0)
    print('eski',ort(e[256*2:256*3,:2048]),'yeni',ort(A[:256,:2048]))
