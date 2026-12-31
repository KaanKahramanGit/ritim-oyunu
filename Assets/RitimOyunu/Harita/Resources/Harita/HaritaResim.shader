Shader "RitimOyunu/Harita/Resim"{
// ekrana (piksel olarak) cizilen resimler: yetenek agaci. Dokunun rengi onceden saydamlikla carpilmis
Properties{[NoScaleOffset]_Atlas("Atlas",2D)="black"{}}
SubShader{Pass{Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _Atlas;
struct A{float4 p:POSITION;float4 r:COLOR;float2 u:TEXCOORD0;};
struct V{float4 poz:SV_POSITION;float4 r:COLOR;float2 u:TEXCOORD0;};
V vert(A i){V o;o.poz=UnityObjectToClipPos(i.p);o.r=i.r;o.u=i.u;return o;}
float4 frag(V i):SV_Target{float4 t=tex2D(_Atlas,i.u);return float4(t.rgb*i.r.rgb,t.a)*i.r.a;}
ENDCG
}}}
