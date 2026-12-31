// Kameraya donuk koy cizimi. HaritaNesne ile ayni yontem; farki: tek resim, ayak noktasi one kayar, donerken tonu degismez.
Shader "RitimOyunu/Koy/Cizim"{
Properties{[NoScaleOffset]_Atlas("Atlas",2D)="black"{} _Gorun("Gorunurluk",Float)=1 _Bina("Harita atlasindan bina",Float)=0}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite On AlphaToMask On
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "KoyOrtak.hlsl"
TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);float _Gorun,_Bina;
struct V{float4 poz:SV_POSITION;float2 u:TEXCOORD0;float2 w:TEXCOORD1;float3 v:TEXCOORD2;};
// ek: one kayma, yerden yukseklik, gorunurluk, ekrandaki boy
V vert(float3 poz:POSITION,float3 kb:TEXCOORD0,float2 uv:TEXCOORD1,float4 ek:TEXCOORD2){V o;
  float2 orta=float2(poz.x,-poz.z),r=float2(cos(yaw),sin(yaw)),yer=orta+kameraYonu()*ek.x;float b=abs(kb.z);
  float zem=max(YukYum(orta),YukYum(yer))+ek.y;
  o.u=uv;o.w=orta;o.v.x=kb.y*b*1.3*COSP/max(ek.w,.01);
  o.poz=Izdus(yer+r*kb.x*b,zem+kb.y*b*1.3);
  // karakterin onunu kapatan bina butunuyle ve yumusakca saydamlasir
  float2 g=yer-cam;float on=dot(g,kameraYonu()),yn=abs(dot(g,r)),uzak=ek.w/SINP,en=b*.42+.9;
  o.v.y=step(2.9,b)*smoothstep(.1,1.2,on)*(1.-smoothstep(uzak*.95,uzak*1.1+.4,on))*(1.-smoothstep(en*.8,en*1.15,yn));
  o.v.z=ek.z;return o;}
float4 frag(V i):SV_Target{piksel=i.poz.xy;
  float4 t=SAMPLE_TEXTURE2D_BIAS(_Atlas,sampler_Atlas,i.u,-.4);if(t.a<.2)discard;
  float3 h=lerp(t.rgb,t.rgb/t.a,_Bina),c=h*lerp(.82,1.,smoothstep(.0,.22,i.v.x)),s=goster(i.w,c,.85); // haritanin atlaslari alfayla onceden carpilmistir
  // karakterin binasinda ates, kristal ve kazan gece de parlar
  float mx=max(h.r,max(h.g,h.b)),fark=mx-min(h.r,min(h.g,h.b));
  float par=max(smoothstep(.50,.68,fark)*smoothstep(.70,.88,mx),smoothstep(.02,.16,h.b-h.r)*smoothstep(.80,.95,h.b));
  float gece=1.-smoothstep(.10,.36,amb.g),yakin=1.-smoothstep(gor*.8,gor,length(i.w-cam));
  s=max(s,h*par*gece*yakin*_Bina*step(.99,_Gorun));
  return float4(s,smoothstep(.2,.7,t.a)*(1.-.72*i.v.y)*i.v.z*_Gorun*smoothstep(.12,.5,acikMi(i.w)));}
ENDHLSL
}}}
