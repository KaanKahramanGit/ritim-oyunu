// Köy küplerinin yere düşen gölgesi; haritadaki çizimlerle aynı yön, koyuluk ve şablon.
Shader "RitimOyunu/Koy/Golge"{
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Stencil{Ref 0 Comp Equal Pass IncrSat}
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "Assets/RitimOyunu/Harita/Resources/Harita/HaritaOrtak.hlsl"
struct V{float4 poz:SV_POSITION;float2 w:TEXCOORD0;};
V vert(float3 poz:POSITION){V o;float2 yer=float2(poz.x,-poz.z);
  float2 q=yer+_HGolge*max(0.,poz.y-YukOku(yer));o.w=q;
  o.poz=One(Izdus(q,max(YukOku(q),-.6)+.12),.012);return o;}
float4 frag(V i):SV_Target{return float4(.02,.02,.03,_HGolG*smoothstep(.12,.5,acikMi(i.w)));}
ENDHLSL
}}}
