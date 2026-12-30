// Yere yatik koy cizimi: bant, cevher yatagi, ok. Zeminle ayni isigi alir, haritayla doner.
Shader "RitimOyunu/Koy/Yer"{
Properties{[NoScaleOffset]_Atlas("Atlas",2D)="white"{} _Ileri("Kameraya kaydirma",Float)=.3}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+2"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "KoyOrtak.hlsl"
TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);float _Ileri;
struct V{float4 poz:SV_POSITION;float2 u:TEXCOORD0;float2 w:TEXCOORD1;float4 renk:COLOR;};
// kameraya dogru kaydirma ekrandaki yeri degistirmez, yalniz zeminin (okta cevherin) ustune cikarir
V vert(float3 poz:POSITION,float4 renk:COLOR,float2 uv:TEXCOORD0){V o;o.u=uv;o.renk=renk;o.w=float2(poz.x,-poz.z);
  o.poz=Izdus(o.w+kameraYonu()*COSP*_Ileri,poz.y+SINP*_Ileri);return o;}
float4 frag(V i):SV_Target{piksel=i.poz.xy;
  float4 t=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,i.u)*i.renk;
  float ndl=clamp(normalize(float3(-_HGolge.x,-_HGolge.y,1.1)).z*1.5-.3,0.,1.25);
  return float4(goster(i.w,t.rgb,ndl),t.a*smoothstep(.12,.5,acikMi(i.w)));}
ENDHLSL
}}}
