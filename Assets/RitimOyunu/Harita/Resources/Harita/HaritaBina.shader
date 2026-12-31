// Büyük binalar: çizim ekrana düz bakar, kenarda eğilmez; derinliği dik duran nesnelerle aynıdır. Gece ateş, pencere ve kristal parlar.
Shader "RitimOyunu/Harita/Bina"{
Properties{[NoScaleOffset]_Atlas("Atlas",2D)="black"{} _El("Bolge",Float)=0}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite On AlphaToMask On
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "HaritaBinaOrtak.hlsl"
TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);float _El;
struct V{float4 poz:SV_POSITION;float2 u:TEXCOORD0;float2 w:TEXCOORD1;float3 v:TEXCOORD2;float3 y:TEXCOORD3;};
V vert(float3 poz:POSITION,float3 kb:TEXCOORD0,float2 uv:TEXCOORD1){V o;float3 yer=float3(poz.x,-poz.z,poz.y);float2 kose=kb.xy;float b=abs(kb.z);
  float2 r=float2(cos(yaw),sin(yaw)),f=float2(sin(yaw),-cos(yaw));o.u=uv;o.w=yer.xy+r*kose.x*b;o.v=float3(1.,kose.y,0.);o.y=float3(kose.x*b,kose.y*b,b);
  float4 dik=Izdus(yer.xy+r*kose.x*b,yer.z-.12+kose.y*b*1.3),duz=Izdus(yer.xy+r*kose.x*b+f*.7446*kose.y*b*.97,yer.z-.12+.6675*kose.y*b*.97);
  o.poz=duz;o.poz.z=dik.z/dik.w*duz.w;
  float2 g=yer.xy-cam;float on=dot(g,-f),yn=abs(dot(g,r)),en=b*.42+.9; // karakter arkasina gecince saydamlasir
  o.v.z=smoothstep(.1,1.2,on)*(1.-smoothstep(b*1.05,b*1.25+.4,on))*(1.-smoothstep(en*.85,en*1.15,yn));
  return o;}
float4 frag(V i):SV_Target{piksel=i.poz.xy;float2 w=i.w;
  float4 t=SAMPLE_TEXTURE2D_BIAS(_Atlas,sampler_Atlas,i.u,-.5);if(t.a<.2)discard;
  float3 h=t.rgb/t.a;float2 e=i.y.xy+float2(w.y*.37,0.);float ol=.45+i.y.z*.03;     // e: cizim uzerinde birim
  float dip=(.10+.34*vn(float2(e.x*.9,3.))+.20*vn(float2(e.x*3.3,8.)))*ol,ust=e.y-dip;if(ust<0.)discard; // alt kenar topraga gomulu, duz cizgi degil
  float mx=max(h.r,max(h.g,h.b)),fark=mx-min(h.r,min(h.g,h.b));
  float par=max(smoothstep(.50,.68,fark)*smoothstep(.70,.88,mx),smoothstep(.02,.16,h.b-h.r)*smoothstep(.80,.95,h.b));
  float3 c=lerp(dot(h,float3(.3,.59,.11)).xxx,h,.78)*float3(.92,.92,.89);                   // haritanin mat, yesile calan tonu
  c=lerp(c,c*.62,hatch(e*1.05,1.1,.9,.34,.05)*.45);c=lerp(c,c*1.3+.02,hatch(e*.9+30.,1.2,1.,.28,.045)*.35); // agaclardaki firca cizikleri
  c*=lerp(.86,1.10,fbm(e*.55));
  c=lerp(c,(_El<.5||_El>3.5?float3(.25,.28,.13):_El<1.5?float3(.52,.60,.64):_El<2.5?float3(.26,.25,.32):float3(.16,.12,.11))*(.6+.9*dot(c,float3(.3,.59,.11))*2.),smoothstep(.52,.72,fbm(e*.8+17.)+.22*(1.-smoothstep(0.,i.y.z*.28,e.y))-.08)*.55*(1.-smoothstep(0.,i.y.z*.4,e.y))); // dipten tirmanan yosun
  c=lerp(c,toprak(float2(e.x,e.y+w.y),_El),(1.-smoothstep(.0,1.,ust/ol+(vn(e*2.2)-.5)*.7))*.8);  // dipte toprak sicramasi
  c*=lerp(.60,1.02,smoothstep(0.,.34,i.v.y))*leke(w)*1.06;c=lerp(c,h,par);krk=1.;
  float3 s=goster(w,c,.85);
  float gece=1.-smoothstep(.10,.36,amb.g),v=1.-smoothstep(gor*.8,gor,length(w-cam));
  s=max(s,lerp(c*.2,h,par)*gece*v);
  return float4(s,smoothstep(.2,.7,t.a)*(1.-.72*i.v.z)*smoothstep(.12,.5,acikMi(w)));}
ENDHLSL
}}}
