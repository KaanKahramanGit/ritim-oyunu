Shader "RitimOyunu/Harita/Golge"{
Properties{[NoScaleOffset]_Atlas("Atlas",2D)="black"{} _Yumu("Leke",Float)=0 [HideInInspector]_Karsi("Karsi",Float)=3 [HideInInspector]_Islem("Islem",Float)=3}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Stencil{Ref 0 Comp [_Karsi] Pass [_Islem]}
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "HaritaOrtak.hlsl"
TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);float _Yumu;
struct V{float4 poz:SV_POSITION;float2 u:TEXCOORD0;};
V vert(float3 poz:POSITION,float3 kb:TEXCOORD0,float2 uv:TEXCOORD1){V o;float2 yer=float2(poz.x,-poz.z);float b=abs(kb.z);o.u=uv;
  float2 golge=_Yumu>.5?float2(sin(yaw),-cos(yaw))*.42:_HGolge;
  float2 r=normalize(float2(golge.y,-golge.x)+float2(cos(yaw),sin(yaw))*.7),q=yer+r*kb.x*b*.85+golge*kb.y*b;
  o.poz=One(Izdus(q,max(YukOku(q),-.6)+.12),.012);if(b<1.75)o.poz=float4(2.,2.,2.,1.);return o;}
float4 frag(V i):SV_Target{float a=SAMPLE_TEXTURE2D_BIAS(_Atlas,sampler_Atlas,i.u,2.*(1.-_Yumu)).a;if(a<lerp(.45,.02,_Yumu))discard;
  return float4(.02,.02,.03,lerp(_HGolG,.78*a,_Yumu));}
ENDHLSL
}}}
