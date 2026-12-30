Shader "RitimOyunu/Harita/Nesne"{
Properties{[NoScaleOffset]_Atlas("Atlas",2D)="black"{} _Krk("Karakter",Float)=0 _YurF("Yuruyus",Float)=0 _AdimF("Adim",Float)=0 _GizU("Gizli",Float)=0 _RimU("Kenar",Float)=0}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite On AlphaToMask On
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "HaritaOrtak.hlsl"
TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);float _Krk,_YurF,_AdimF,_GizU,_RimU;
struct V{float4 poz:SV_POSITION;float2 u:TEXCOORD0;float2 w:TEXCOORD1;float3 v:TEXCOORD2;};
V vert(float3 poz:POSITION,float3 kb:TEXCOORD0,float2 uv:TEXCOORD1){V o;krk=_Krk;float3 yer=float3(poz.x,-poz.z,poz.y);float2 kose=kb.xy;float boy=kb.z;
float b=abs(boy);float2 r=float2(cos(yaw),sin(yaw));o.u=uv;o.w=yer.xy;o.v.y=kose.y;o.v.x=lerp(.80+.36*h1(floor(yer.xy*7.)),1.,krk);
  float sal=boy>0.?sin(time*1.1+yer.x*.4+yer.y*.3)*kose.y*kose.y*.018*b:0.;
  o.poz=One(Izdus(yer.xy+r*(kose.x*b+sal),yer.z-.12*(1.-krk)+kose.y*b*1.3),krk*.012);
  // karakterin onunu kapatan nesne butunuyle ve yumusakca saydamlasir
  float2 g=yer.xy-cam;float on=dot(g,float2(-sin(yaw),cos(yaw))),yn=abs(dot(g,r));
  float tt=on*.745/(.867*b),en=lerp(lerp(b*.05+.8,b*.29+.7,smoothstep(.10,.30,tt)),b*.42+.9,step(b,9.));
  o.v.z=(1.-krk)*step(2.9,b)*smoothstep(.1,1.2,on)*(1.-smoothstep(b*.95,b*1.14+.4,on))*(1.-smoothstep(en*.75,en*1.15,yn));
  return o;}
float4 frag(V i):SV_Target{piksel=i.poz.xy;krk=_Krk;float2 q=i.u,w=i.w;float ton=i.v.x,ky=i.v.y,sol=i.v.z;
  if(krk>.5){ // yuruyus: ayaklar sirayla kalkar, govde yerden kopmaz
    float lx=frac(i.u.x*4.),alt=1.-smoothstep(.04,.40,ky),yan=smoothstep(.40,.60,lx)*2.-1.,f=sin(_AdimF+yan*1.5708);
    q.y-=_YurF*(max(0.,f)*.050*alt-abs(sin(_AdimF))*.010*smoothstep(.25,.5,ky))*.2412;
    q.x+=_YurF*cos(_AdimF+yan*1.5708)*.022*alt*.25;}
  float4 t=SAMPLE_TEXTURE2D_BIAS(_Atlas,sampler_Atlas,q,-.7*krk);
  if(_RimU>.5&&t.a<.5){float d=.00050,e=max(max(SAMPLE_TEXTURE2D_LOD(_Atlas,sampler_Atlas,q+float2(d,0.),0).a,SAMPLE_TEXTURE2D_LOD(_Atlas,sampler_Atlas,q-float2(d,0.),0).a),max(SAMPLE_TEXTURE2D_LOD(_Atlas,sampler_Atlas,q+float2(0.,d),0).a,SAMPLE_TEXTURE2D_LOD(_Atlas,sampler_Atlas,q-float2(0.,d),0).a));if(e>.5)t=float4(.55,.46,.34,1.);}if(t.a<.2)discard;
  float3 c=t.rgb/t.a*ton*lerp(lerp(.62,1.04,smoothstep(.0,.45,ky)),lerp(.70,1.,smoothstep(.0,.16,ky))*(.88+.42*clamp(amb.g/.45,0.,1.)),krk);
  return float4(goster(w,c,.85),smoothstep(.2,.7,t.a)*(1.-.72*sol)*(1.-.38*_GizU*krk)*smoothstep(.12,.5,acikMi(w)));}
ENDHLSL
}}}
