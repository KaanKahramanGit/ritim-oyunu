// Köyün geçici küpleri: haritanın ışığı, gün döngüsü ve savaş sisiyle (HaritaOrtak.hlsl).
Shader "RitimOyunu/Koy/Kup"{
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+15"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite On AlphaToMask On
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "Assets/RitimOyunu/Harita/Resources/Harita/HaritaOrtak.hlsl"
struct V{float4 poz:SV_POSITION;float2 w:TEXCOORD0;float3 nn:TEXCOORD1;float3 renk:TEXCOORD2;float4 kenar:TEXCOORD3;float hh:TEXCOORD4;float3 govde:TEXCOORD5;};
V vert(float3 poz:POSITION,float3 nn:NORMAL,float4 renk:COLOR,float4 kenar:TEXCOORD0){V o;
  o.poz=TransformWorldToHClip(poz);o.w=float2(poz.x,-poz.z);o.nn=nn;o.renk=renk.rgb;o.kenar=kenar;o.hh=poz.y;o.govde=float3(cam,YukOku(cam)+2.4);return o;}
// Karakterin onunu kapatan yer saydamlasir: bakis yonunde ondan yakinda ve ekranda govdesinin ustundeyse. Kamera egimi .84
float ortme(float3 p,float3 g){float2 d=p.xy-g.xy;float on=dot(d,float2(-sin(yaw),cos(yaw))),yn=dot(d,float2(cos(yaw),sin(yaw))),h=p.z-g.z;
  float yakin=on*.667+h*.745,ust=h*.667-on*.745;
  return smoothstep(.8,1.6,yakin)*(1.-smoothstep(.75,1.15,length(float2(yn/2.,ust/2.7))));}
float4 frag(V i):SV_Target{piksel=i.poz.xy;
  float k=min(min(i.kenar.x,i.kenar.z-i.kenar.x),min(i.kenar.y,i.kenar.w-i.kenar.y));
  float3 c=lerp(i.renk*.4,i.renk,smoothstep(.02,.07,k));
  // yan yuzler zeminden acik olmasin: ustten gelen isik zemindekiyle ayni
  float ndl=clamp(dot(normalize(i.nn),normalize(float3(-_HGolge.x,-_HGolge.y,1.1)))*1.5-.3,0.,1.25);
  c*=lerp(.72,1.,saturate(i.nn.z));
  return float4(goster(i.w,c,ndl),smoothstep(.12,.5,acikMi(i.w))*(1.-.72*ortme(float3(i.w,i.hh),i.govde)));}
ENDHLSL
}}}
