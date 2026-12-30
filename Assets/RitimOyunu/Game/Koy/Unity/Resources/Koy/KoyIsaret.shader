// İnşa ızgarası ve önizleme: ışıktan etkilenmez, ağaçların arkasında kalabilir.
Shader "RitimOyunu/Koy/Isaret"{
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+30"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V{float4 poz:SV_POSITION;float4 renk:COLOR;};
V vert(float3 poz:POSITION,float4 renk:COLOR){V o;o.poz=TransformWorldToHClip(poz);o.renk=renk;return o;}
float4 frag(V i):SV_Target{return i.renk;}
ENDHLSL
}}}
