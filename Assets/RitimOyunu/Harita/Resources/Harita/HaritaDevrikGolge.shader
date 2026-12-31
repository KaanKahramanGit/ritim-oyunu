// Devrilen agacin golgesi; agacla birlikte silinir.
Shader "RitimOyunu/Harita/DevrikGolge"{
Properties{[NoScaleOffset]_Atlas("Atlas",2D)="black"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Stencil{Ref 0 Comp Equal Pass IncrSat}
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "HaritaOrtak.hlsl"
TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);
struct V{float4 poz:SV_POSITION;float3 u:TEXCOORD0;};
V vert(float3 poz:POSITION,float3 kb:TEXCOORD0,float2 uv:TEXCOORD1,float4 s:TEXCOORD2){V o;float2 yer=float2(poz.x,-poz.z),golge=_HGolge.xy;float b=abs(kb.z);o.u=float3(uv,s.x);
  float2 r=normalize(float2(golge.y,-golge.x)+float2(cos(yaw),sin(yaw))*.7),q=yer+r*kb.x*b*.85+golge*kb.y*b;
  o.poz=One(Izdus(q,max(YukOku(q),-.6)+.12),.012);return o;}
float4 frag(V i):SV_Target{if(SAMPLE_TEXTURE2D_BIAS(_Atlas,sampler_Atlas,i.u.xy,2.).a<.45)discard;return float4(.02,.02,.03,_HGolG*i.u.z);}
ENDHLSL
}}}
