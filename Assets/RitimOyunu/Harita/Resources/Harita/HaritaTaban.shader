// Binanin altindaki basilmis toprak, tas doseme, kapi yolu ve temas golgesi. Zeminin kendi kaliplariyla cizilir.
Shader "RitimOyunu/Harita/Taban"{
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+2"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite Off Blend One OneMinusSrcAlpha
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "HaritaBinaOrtak.hlsl"
struct V{float4 poz:SV_POSITION;float2 p:TEXCOORD0;float3 nn:TEXCOORD1;nointerpolation float4 b:TEXCOORD2;nointerpolation float2 t:TEXCOORD3;};
V vert(float3 a:POSITION,float4 b:TEXCOORD0,float2 t:TEXCOORD1){V o;float2 v=a.xz;o.p=v+.5;o.b=b;o.t=t;
  o.nn=normalize(float3(YukOku(v-float2(1,0))-YukOku(v+float2(1,0)),YukOku(v-float2(0,1))-YukOku(v+float2(0,1)),2.));
  o.poz=One(Izdus(o.p,YukOku(v)+.03),.006);return o;}
float4 frag(V i):SV_Target{piksel=i.poz.xy;float2 p=i.p,d=p-i.b.xy,r=float2(cos(yaw),sin(yaw));float en=i.b.z,toh=i.b.w;
  float s=dot(d,r),o=dot(d,float2(-r.y,r.x)); // s: ekranda sag, o: one dogru
  float2 R=float2(en*.5+1.5,en*.17+2.2);
  float pr=(vn(p*.42+toh)-.5)*2.6+(vn(p*1.5+toh)-.5)*1.1;
  float2 q=float2(s,o+R.y*.25);float k=length(q/R),T=(1.-k)*R.y+pr*.75;            // >0 topragin ici, yaklasik birim
  float yl=R.y+3.+en*.12,sw=(vn(float2(o*.35,toh))-.5)*2.6*smoothstep(0.,yl,o);
  if(o>0.)T=max(T,min(1.25+en*.02-abs(s-sw)-.6*smoothstep(yl*.5,yl,o),yl-o)+pr*.4); // kapidan cikan patika
  float x=max(abs(s)-en*.43,0.),y=o>0.?o*.8:-o*.55,u=length(float2(x,y));
  float ao=.72*exp(-u*.95)+.22*exp(-u*.34)*(1.-smoothstep(3.,7.,u)); // duvar dibinde koyu, disari dogru erir
  if(T<-.1&&ao<.004)discard;
  float3 c=toprak(p,i.t.y);
  float3 v=cell(p*.62+float2(vn(p),vn(p+9.))*.3);float ds=smoothstep(.9,1.5,T+(h1(floor(p*.8))-.5)*.9+(vn(p*.5+toh)-.5)*2.)*i.t.x; // tas doseme
  float3 tc=lerp(float3(.33,.30,.26),float3(.50,.45,.37),fbm(p*.09)*.6+v.z*.45);tc=lerp(tc,float3(.31,.33,.18),step(.82,v.z)*.7);
  tc=lerp(tc,float3(.17,.13,.10),az(.03,.10,v.y)*.85);tc=lerp(tc,float3(.23,.19,.16),hatch(p*1.3,.7,.5,.3,.045)*.5);if(i.t.y>.5)tc=lerp(tc,c*1.15,.55);c=lerp(c,tc,ds);
  float a=smoothstep(-.03,.06,T);
  float ot=hatch(p*1.25,1.5+yaw,.9,.34,.075)*(1.-smoothstep(.2,1.7,T));c=lerp(c,i.t.y<.5?float3(.33,.36,.17):c*.6,step(.35,ot)*.85); // kenardan iceri giren cimen
  c=lerp(c,float3(.14,.10,.07),az(.0,.13,abs(T))*.55);
  c*=leke(p);
  ao=max(ao,.22*smoothstep(-1.8,0.,T));
  float ndl=clamp(dot(normalize(i.nn),normalize(float3(-_HGolge.x,-_HGolge.y,1.1)))*1.5-.3,0.,1.25);
  c=goster(p,c,ndl)*(1.-ao);return float4(c*a,1.-(1.-a)*(1.-ao));}
ENDHLSL
}}}
