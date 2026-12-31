// Agac, kaya, cadir ve butun kucuk nesnelerin altindaki toprak yamasi ve temas golgesi. Yapilarinki HaritaTaban'dir.
Shader "RitimOyunu/Harita/Dip"{
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+3"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite Off Blend One OneMinusSrcAlpha
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "HaritaBinaOrtak.hlsl"
struct V{float4 poz:SV_POSITION;float2 p:TEXCOORD0;nointerpolation float4 b:TEXCOORD1;};
float yukB(float2 p){float2 a=p-.5,i=floor(a),f=a-i;return lerp(lerp(YukOku(i),YukOku(i+float2(1,0)),f.x),lerp(YukOku(i+float2(0,1)),YukOku(i+float2(1,1)),f.x),f.y);}
// b: nesnenin yeri, taban yari eni, ortasinin kaymasi
V vert(float3 a:POSITION,float4 b:TEXCOORD0){V o;float2 r=float2(cos(yaw),sin(yaw));o.p=a.xz+r*b.w;o.b=float4(b.xy+r*b.w,b.z,zeminNo(b.xy));o.poz=One(Izdus(o.p,yukB(o.p)+.04),.008);return o;}
float4 frag(V i):SV_Target{piksel=i.poz.xy;float2 p=i.p,d=p-i.b.xy,r=float2(cos(yaw),sin(yaw));float en=abs(i.b.z),etek=step(i.b.z,0.),id=i.b.w,toh=i.b.x*.7+i.b.y*.3;
  float s=dot(d,r),o=dot(d,float2(-r.y,r.x));bool kar=karli(id);
  float buy=smoothstep(.4,1.5,en);float2 R=float2(en*1.35+lerp(.35,.85,buy),en*.55+lerp(.38,.85,buy));float pr=(vn(p*1.3+toh)-.5)*1.1+(vn(p*3.7+toh)-.5)*.5;
  float T=(1.-length(float2(s,o-R.y*.22)/R))*R.y+pr*min(.55,R.y*.55);
  float x=max(abs(s)-en*.82,0.),y=o>0.?o:-o*.8,u=length(float2(x,y))/min(1.35,.34+en*.26),ao=lerp(lerp(.34,.66,buy),.40,etek)*exp(-u*1.7)+.16*exp(-u*.6)*(1.-smoothstep(2.,4.5,u));
  if(T<-.05&&ao<.01)discard;
  bool sert=abs(id-6.)<.1||abs(id-10.)<.1||abs(id-18.)<.1;                       // tas doseme, kopru, buz: toprak yok, yalniz golge
  float a=sert?0.:smoothstep(-.03,.07,T)*(kar?.92:.88);float3 c=dipRenk(p,id);
  if(a>0.){
    if(id<2.5||id==4.||id==5.||id==8.||id==12.){float ot=hatch(p*1.5,1.5+yaw,.9,.34,.085)*(1.-smoothstep(.05,.7,T));c=lerp(c,id>11.5?float3(.16,.21,.11):float3(.33,.36,.17),step(.32,ot)*.85);}
    c=lerp(c,c*(kar?.72:.38),az(.0,kar?.10:.07,abs(T))*(kar?.45:.6));c*=leke(p);}
  c=goster(p,c,.92)*(1.-ao);return float4(c*a,1.-(1.-a)*(1.-ao));}
ENDHLSL
}}}
