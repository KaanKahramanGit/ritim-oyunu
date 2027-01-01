Shader "RitimOyunu/Harita/Nesne"{
Properties{[NoScaleOffset]_Atlas("Atlas",2D)="black"{} _Krk("Karakter",Float)=0 _YurF("Yuruyus",Float)=0 _AdimF("Adim",Float)=0 _GizU("Gizli",Float)=0 _RimU("Kenar",Float)=0 _Ton("Yaratik",Float)=0 _Zem("Etekli",Float)=0 _Kop("Golge kopya",Float)=0 _Boya("Boya",Vector)=(1,1,1,1)}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite On AlphaToMask On
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "HaritaBinaOrtak.hlsl"
TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);float _Krk,_YurF,_AdimF,_GizU,_RimU,_Ton,_Zem,_Kop;float4 _Boya;
struct V{float4 poz:SV_POSITION;float2 u:TEXCOORD0;float2 w:TEXCOORD1;float3 v:TEXCOORD2;float3 e:TEXCOORD3;float2 z:TEXCOORD4;};
V vert(float3 poz:POSITION,float3 kb:TEXCOORD0,float3 uvd:TEXCOORD1){V o;float2 uv=uvd.xy;krk=_Krk;float3 yer=float3(poz.x,-poz.z,poz.y);float2 kose=kb.xy;float boy=kb.z;
float b=abs(boy);float2 r=float2(cos(yaw),sin(yaw));o.u=uv;o.w=yer.xy;o.v.y=kose.y;o.e=float3(kose.x*b+yer.x*3.7,kose.y*b*1.3,b);o.v.x=lerp(.80+.36*h1(floor(yer.xy*7.)),1.,max(krk,_Ton));
  // etekli nesne: cizimin alt ucu etegin on kenaridir, o yuzden govdenin onune (kameraya dogru) kayar
  if(_Zem>.5){float2 on=yer.xy+float2(-sin(yaw),cos(yaw))*uvd.z;yer=float3(on,min(yer.z,YukOku(on)));o.w=on;}o.z=float2(kose.x*b,kose.y*b*1.16);
  float sal=boy>0.?sin(time*1.1+yer.x*.4+yer.y*.3)*kose.y*kose.y*.018*b:0.;
  o.poz=One(Izdus(yer.xy+r*(kose.x*b+sal),yer.z-.12*(1.-krk)+kose.y*b*1.3),krk*(.012+uvd.z*.0001)); // uvd.z: katman; eldeki silah karakterin önünde ya da arkasında, yumruk silahın önünde
  // karakterin onunu kapatan nesne butunuyle ve yumusakca saydamlasir (yaratiklar haric: _Ton)
  float2 g=yer.xy-cam;float on=dot(g,float2(-sin(yaw),cos(yaw))),yn=abs(dot(g,r));
  float tt=on*.745/(.867*b),en=lerp(lerp(b*.05+.8,b*.29+.7,smoothstep(.10,.30,tt)),b*.42+.9,step(b,9.));
  o.v.z=(1.-krk)*(1.-_Ton)*step(2.9,b)*smoothstep(.1,1.2,on)*(1.-smoothstep(b*.95,b*1.14+.4,on))*(1.-smoothstep(en*.75,en*1.15,yn));
  return o;}
float4 frag(V i):SV_Target{piksel=i.poz.xy;krk=_Krk;float2 q=i.u,w=i.w;float ton=i.v.x,ky=i.v.y,sol=i.v.z;
  if(krk>.5){ // yuruyus: ayaklar sirayla kalkar, govde yerden kopmaz
    float lx=frac(i.u.x*4.),alt=1.-smoothstep(.04,.40,ky),yan=smoothstep(.40,.60,lx)*2.-1.,f=sin(_AdimF+yan*1.5708);
    q.y-=_YurF*(max(0.,f)*.050*alt-abs(sin(_AdimF))*.010*smoothstep(.25,.5,ky))*.2412;
    q.x+=_YurF*cos(_AdimF+yan*1.5708)*.022*alt*.25;}
  float4 t=SAMPLE_TEXTURE2D_BIAS(_Atlas,sampler_Atlas,q,-.7*krk);
  if(_RimU>.5&&t.a<.5){float d=.00050,e=max(max(SAMPLE_TEXTURE2D_LOD(_Atlas,sampler_Atlas,q+float2(d,0.),0).a,SAMPLE_TEXTURE2D_LOD(_Atlas,sampler_Atlas,q-float2(d,0.),0).a),max(SAMPLE_TEXTURE2D_LOD(_Atlas,sampler_Atlas,q+float2(0.,d),0).a,SAMPLE_TEXTURE2D_LOD(_Atlas,sampler_Atlas,q-float2(0.,d),0).a));if(e>.5)t=float4(.55,.46,.34,1.);}if(t.a<.2)discard;
  float3 h0=t.rgb/t.a;float ek=0.,par=1.;
  if(_Zem>.5){float m=min(h0.r,h0.b);ek=saturate((m-1.3*h0.g-abs(h0.r-h0.b))/.40);par=ek>.5?max(h0.r,h0.b):.8;h0=max(0.,h0-ek*.8*float3(1.,0.,1.))/max(.25,1.-ek*.9);}
  float3 c=h0*ton*lerp(lerp(.62,1.04,smoothstep(.0,.45,ky)),lerp(.70,1.,smoothstep(.0,.16,ky))*(.88+.42*clamp(amb.g/.45,0.,1.)),krk);
  if(krk>.5)c*=_Boya.rgb; // kendi cizimi olmayan karakterin temsili boyasi
  if(_Kop>.5){float p=dot(h0,float3(.3,.5,.2));c=lerp(float3(.10,.03,.20),float3(.78,.50,1.),p*p*1.5)*(.8+.5*(1.-ky));} // golge kopya: karakterin mor silueti
  if(_Zem>.5){ // mor anahtar: etek, altindaki zeminle ayni topraktir
    c*=lerp(1.,leke(w)*1.06,.75);float id=zeminNo(w);float2 y=w+float2(cos(yaw),sin(yaw))*i.z.x+float2(sin(yaw),-cos(yaw))*i.z.y;
    float3 z=dipRenk(y,id);if(id<2.5||id==4.||id==5.||id==8.||id==12.)z=lerp(z,id>11.5?float3(.16,.21,.11):float3(.33,.36,.17),step(.36,hatch(y*1.5,1.5+yaw,.9,.34,.085))*.55);
    c=lerp(c,z*leke(y)*lerp(.42,1.,saturate((par-.5)*2.6))*(1.-_HGolG*.92),ek); // etek govdenin golgesindedir
    return float4(goster(w,c,lerp(.85,.92,ek)),smoothstep(.2,.7,t.a)*(1.-ek*smoothstep(.66,.95,par+(vn(y*2.3)-.5)*.22))*(1.-.72*sol)*smoothstep(.12,.5,acikMi(w)));}
  if(krk<.5&&_Ton<.5){ // dibi topraga gomulu: alt kenar duz bitmez, bolgenin topragi ya da kari ustune sicrar
    c*=lerp(1.,leke(w)*1.06,.75);float ol=min(1.,i.e.z*.10+.10);
    if(i.e.y<ol*1.6){float id=zeminNo(w);bool kar=karli(id);float dip=(.05+.26*vn(float2(i.e.x*1.4,3.))+.16*vn(float2(i.e.x*4.6,8.)))*ol*(kar?1.35:1.),ust=i.e.y-dip;if(ust<0.)discard;
      c=lerp(c,dipRenk(float2(i.e.x,i.e.y+w.y),id)*leke(w)*(kar?.95:.72),(1.-smoothstep(0.,kar?.85:.65,ust/ol+(vn(float2(i.e.x*2.6,i.e.y*3.))-.5)*.6))*(kar?.95:.82));}}
  return float4(goster(w,c,.85),smoothstep(.2,.7,t.a)*(1.-.72*sol)*(1.-.7*_GizU*krk)*smoothstep(.12,.5,acikMi(w)));}
ENDHLSL
}}}
