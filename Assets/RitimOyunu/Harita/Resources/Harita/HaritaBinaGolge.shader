// Bina golgesi: tabani binanin tabaniyla birebir ayni genislikte baslar, arada bosluk kalmaz.
Shader "RitimOyunu/Harita/BinaGolge"{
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
struct V{float4 poz:SV_POSITION;float2 u:TEXCOORD0;};
V vert(float3 poz:POSITION,float3 kb:TEXCOORD0,float2 uv:TEXCOORD1){V o;float b=abs(kb.z);o.u=uv;
  float2 r=float2(cos(yaw),sin(yaw)),f=float2(r.y,-r.x),q=float2(poz.x,-poz.z)+r*kb.x*b+f*.35+_HGolge*kb.y*b*.85;
  o.poz=One(Izdus(q,max(YukOku(q),-.6)+.12),.014);return o;}
float4 frag(V i):SV_Target{if(SAMPLE_TEXTURE2D_BIAS(_Atlas,sampler_Atlas,i.u,2.5).a<.45)discard;return float4(.02,.02,.03,_HGolG);}
ENDHLSL
}}}
