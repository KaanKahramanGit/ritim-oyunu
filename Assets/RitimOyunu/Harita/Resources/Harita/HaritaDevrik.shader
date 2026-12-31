// Kesilip devrilen agac: iki parca, sonunda yavasca silinir. Rengi HaritaNesne'deki ayakta duran agacla aynidir.
Shader "RitimOyunu/Harita/Devrik"{
Properties{[NoScaleOffset]_Atlas("Atlas",2D)="black"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+27"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "HaritaBinaOrtak.hlsl"
TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);
struct V{float4 poz:SV_POSITION;float2 u:TEXCOORD0;float2 w:TEXCOORD1;float3 v:TEXCOORD2;};
// s: gorunurluk, govdedeki yukseklik, kokun yeri
V vert(float3 poz:POSITION,float3 kb:TEXCOORD0,float2 uv:TEXCOORD1,float4 s:TEXCOORD2){V o;krk=0.;float2 yer=float2(poz.x,-poz.z);float b=abs(kb.z);
  o.u=uv;o.w=yer;o.v=float3(s.x,s.y,.80+.36*h1(floor(s.zw*7.)));
  o.poz=One(Izdus(yer+float2(cos(yaw),sin(yaw))*kb.x*b,poz.y-.12+kb.y*b*1.3),0.);return o;}
float4 frag(V i):SV_Target{piksel=i.poz.xy;krk=0.;float4 t=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,i.u);if(t.a<.02)discard;
  float3 c=t.rgb/t.a*i.v.z*lerp(.62,1.04,smoothstep(.0,.45,i.v.y));c*=lerp(1.,leke(i.w)*1.06,.75);
  return float4(goster(i.w,c,.85),t.a*i.v.x*smoothstep(.12,.5,acikMi(i.w)));}
ENDHLSL
}}}
