Shader "RitimOyunu/Harita/Efekt"{
Properties{[NoScaleOffset]_Atlas("Atlas",2D)="black"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+40"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);
struct V{float4 poz:SV_POSITION;float4 r:COLOR;float2 u:TEXCOORD0;};
V vert(float3 p:POSITION,float4 r:COLOR,float2 u:TEXCOORD0){V o;o.poz=TransformWorldToHClip(p);o.r=r;o.u=u;return o;}
// dokunun rengi onceden saydamlikla carpilmis
float4 frag(V i):SV_Target{float4 t=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,i.u);return float4(t.rgb*i.r.rgb,t.a)*i.r.a;}
ENDHLSL
}}}
