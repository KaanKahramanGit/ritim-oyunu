// Köyün geçici küpleri: haritanın ışığı, gün döngüsü ve savaş sisiyle (HaritaOrtak.hlsl).
Shader "RitimOyunu/Koy/Kup"{
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+15"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite On AlphaToMask On
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "Assets/RitimOyunu/Harita/Resources/Harita/HaritaOrtak.hlsl"
struct V{float4 poz:SV_POSITION;float2 w:TEXCOORD0;float3 nn:TEXCOORD1;float3 renk:TEXCOORD2;float4 kenar:TEXCOORD3;};
V vert(float3 poz:POSITION,float3 nn:NORMAL,float4 renk:COLOR,float4 kenar:TEXCOORD0){V o;
  o.poz=TransformWorldToHClip(poz);o.w=float2(poz.x,-poz.z);o.nn=nn;o.renk=renk.rgb;o.kenar=kenar;return o;}
float4 frag(V i):SV_Target{piksel=i.poz.xy;
  float k=min(min(i.kenar.x,i.kenar.z-i.kenar.x),min(i.kenar.y,i.kenar.w-i.kenar.y));
  float3 c=lerp(i.renk*.4,i.renk,smoothstep(.02,.07,k));
  // yan yuzler zeminden acik olmasin: ustten gelen isik zemindekiyle ayni
  float ndl=clamp(dot(normalize(i.nn),normalize(float3(-_HGolge.x,-_HGolge.y,1.1)))*1.5-.3,0.,1.25);
  c*=lerp(.72,1.,saturate(i.nn.z));
  return float4(goster(i.w,c,ndl),smoothstep(.12,.5,acikMi(i.w)));}
ENDHLSL
}}}
