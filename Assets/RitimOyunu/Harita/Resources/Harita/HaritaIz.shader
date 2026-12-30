Shader "RitimOyunu/Harita/Iz"{
Properties{[HideInInspector]_ZT("ZTest",Float)=8}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+40"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite Off ZTest [_ZT] Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V{float4 poz:SV_POSITION;float4 r:COLOR;};
V vert(float3 p:POSITION,float4 r:COLOR){V o;o.poz=TransformWorldToHClip(p);o.r=r;return o;}
float4 frag(V i):SV_Target{return i.r;}
ENDHLSL
}}}
