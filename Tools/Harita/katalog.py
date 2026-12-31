N_=['yesil','buz','yildirim','ates','karanlik']
arka={0:'kayalik',1:'karkaya2',2:'kayalik',3:'bakirkaya',4:'kayalik'}
def kapi(e,p,b=300,boy=15,yan=None,ark=None,**k):
    L=[(ark or arka[e],-30,-6,430),(ark or arka[e],110,-2,300,True),(p,0,0,b)]
    if yan: L+=[(yan,-b*.62-30,4,150),(yan,b*.62+30,4,150,True)]
    E(f'{N_[e]}_{p}','kapi',e,L,boy,**k)
def tek(e,tur,boy,adlar,**k):
    for a in adlar.split(): E(f'{N_[e]}_{a}',tur,e,a,boy,**k)
# ==== yesil
E('yesil_kMaden','kapi',0,'kMaden',17);E('yesil_kKutuk','kapi',0,'kKutuk',14);kapi(0,'kE',yan='fenerT');kapi(0,'kD',b=330,yan='mangal3');E('yesil_kSunak','kapi',0,'kSunak',12,gu=.6)
tek(0,'cadir',8.5,'c3 c6 c0');E('yesil_c1','cadir',0,[('c1',40,0,330),('varil',-150,6,150)],8);E('yesil_c5','cadir',0,'c5',8.5)
tek(0,'ates',3.6,'ates');tek(0,'ates',4.6,'atesKazan')
tek(0,'kamp',3.4,'varil kazik sise ors');tek(0,'kamp',4.6,'mangal3')
tek(0,'kule',20,'ku2 ku1')
tek(0,'buyuk',10,'kaplica bakirkaya carkKristal matkap');tek(0,'buyuk',15,'tasMotor');tek(0,'buyuk',9,'carkDev')
tek(0,'orta',5.2,'vagon vagonD bakirtepe kayalik tekerY');tek(0,'orta',5.5,'run1 run2 run3 kalkan kiliclikaya');tek(0,'orta',4,'kutukY');tek(0,'orta',6.5,'sutunK fenerT')
# ==== buz
kapi(1,'kB',b=290,yan='mangal2',ark='karkaya2',kal=18);E('buz_kMaden','kapi',1,'kMaden',17,kal=18);kapi(1,'kC',b=350,boy=16,ark='karkaya',obk=2);kapi(1,'kE',yan='fenerT2',ark='karkaya');E('buz_kSunak','kapi',1,'kSunak',12)
tek(1,'cadir',8.5,'c2 c3 c7 c5');E('buz_c1','cadir',1,[('c1',40,0,330),('varil',-150,6,150)],8)
tek(1,'ates',3.6,'ates');tek(1,'ates',5.2,'mangal2')
tek(1,'kamp',3.4,'varil kazik sise cekic');
tek(1,'kule',20,'ku0 samandira ku2')
tek(1,'buyuk',10,'kazanBuz carkDev matkap');tek(1,'buyuk',9,'boruCicek',gu=.3,kal=8);tek(1,'buyuk',14,'tasMotor');tek(1,'buyuk',10,'kristalHalka cekicDev',obk=2)
tek(1,'orta',5.2,'karkaya karkaya2 vagon vagonD kayalik');tek(1,'orta',6,'run1 run3 kiliclikaya kalkan sutunK',obk=1);tek(1,'orta',7,'sutun yikikS fenerT');tek(1,'orta',3.4,'izgara',kal=5)
tek(1,'agac',19,'camK1 camK2 camK3',kal=0,sus=False,gu=.3);tek(1,'kucuk',4.6,'dalK0 dalK1 dalK2 dalK3',kal=0,sus=False)
# ==== yildirim
E('yildirim_kSunak','kapi',2,'kSunak',13,obk=2);kapi(2,'kC',b=350,boy=16,yan='mangal2',obk=2);kapi(2,'kB',yan='kDirek');kapi(2,'kA',yan='mangal2');E('yildirim_kMaden','kapi',2,'kMaden',17,obk=1)
tek(2,'cadir',9,'c4');tek(2,'cadir',8.5,'c5 c7 c2 c6')
tek(2,'ates',3.6,'ates');tek(2,'ates',5.2,'mangal2')
tek(2,'kamp',3.4,'kitap sise varil cekic');tek(2,'kamp',4.4,'balista',catl=0)
tek(2,'kule',18,'kDirek kDirek2',gu=.4);tek(2,'kule',20,'ku4')
tek(2,'buyuk',14,'tasMotor');tek(2,'buyuk',10,'carkKristal matkap yikikS isikBoru');tek(2,'buyuk',11,'dalSise kristalHalka cekicDev carkDev',obk=2)
tek(2,'orta',7,'sutun sutunK',obk=1);tek(2,'orta',6,'run1 run2 run3 kalkan kiliclikaya',obk=1);tek(2,'orta',5.2,'kayalik tekerY vagonD',obk=1);tek(2,'orta',3.4,'izgara');tek(2,'kucuk',4.6,'dalK1 dalK2')
E('yildirim_kristal','orta',2,[('kayalik',0,0,200)],5,obk=2)
# ==== ates
kapi(3,'kA',yan='mangal');kapi(3,'kG',yan='mangal3');kapi(3,'kD',b=330,yan='mangal');E('ates_kMaden','kapi',3,'kMaden',17);E('ates_kSunak','kapi',3,'kSunak',13)
tek(3,'cadir',8.5,'c0 c7 c6 c5 c3',catl=.4,gu=.7)
tek(3,'ates',3.6,'ates',gu=.6);tek(3,'ates',5,'mangal mangal3',gu=.6,catl=0)
tek(3,'kamp',3.4,'ors cekic kazik tuzak',gu=.7);
tek(3,'kule',20,'ku0 ku2',gu=.7)
tek(3,'buyuk',8,'kazan',gu=.6,catl=0);tek(3,'buyuk',10,'bakirkaya carkDev cekicDev matkap');tek(3,'buyuk',14,'tasMotor')
tek(3,'orta',5.2,'vagon vagonD kayalik bakirtepe tekerY');tek(3,'orta',6.5,'sutun sutunK yikikS');tek(3,'orta',6,'run1 run2 kalkan kiliclikaya balista');tek(3,'orta',3.4,'izgara');tek(3,'kucuk',4.6,'dalK0 dalK1 dalK2',catl=.2)
# ==== karanlik
E('karanlik_kAgac','kapi',4,'kAgac',19,gu=.3);kapi(4,'kF',yan='mangal2');E('karanlik_kKutuk','kapi',4,'kKutuk',14);kapi(4,'kC',b=350,boy=16,yan='sutunK');kapi(4,'kA',yan='fenerT2')
tek(4,'cadir',8.5,'c2 c3 c6 c0');tek(4,'cadir',9,'c4')
tek(4,'ates',3.6,'ates');tek(4,'ates',5.2,'mangal2');tek(4,'ates',4.6,'atesKazan')
tek(4,'kamp',3.4,'kitap sise kazik tuzak varil')
tek(4,'kule',20,'ku5 ku4');tek(4,'kule',20,'ku1',sivi=0)
tek(4,'buyuk',10,'yikikS tekerY kaplica kazan');tek(4,'buyuk',10,'isikBoru');tek(4,'buyuk',11,'dalSise');tek(4,'buyuk',14,'tasMotor')
tek(4,'orta',7.5,'fenerC fenerD',gu=.4,kal=4);tek(4,'orta',4.2,'isikM isikM2',gu=.2,kal=0,sus=False);tek(4,'orta',4.2,'kutukY');tek(4,'orta',7,'sutun sutunK');tek(4,'orta',6,'run1 run2 kiliclikaya kalkan');tek(4,'orta',5.2,'vagon kayalik carkDev');tek(4,'kucuk',4.8,'dalK1 dalK2 dalK3')
E('karanlik_kristal','orta',4,[('kayalik',0,0,200)],4.5,obk=2)
