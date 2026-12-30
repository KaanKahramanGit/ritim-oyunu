Shader "RitimOyunu/Harita/Zemin"{
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
Pass{Tags{"LightMode"="UniversalForward"} Cull Off ZWrite On
HLSLPROGRAM
#pragma target 4.5
#pragma vertex vert
#pragma fragment frag
#include "HaritaOrtak.hlsl"
struct V{float4 poz:SV_POSITION;float2 p:TEXCOORD0;float h:TEXCOORD1;float3 nn:TEXCOORD2;};
V vert(float3 a:POSITION){V o;float2 v=a.xz+floor(cam);o.p=v+.5;o.h=YukOku(v);
  o.nn=normalize(float3(YukOku(v-float2(1,0))-YukOku(v+float2(1,0)),YukOku(v-float2(0,1))-YukOku(v+float2(0,1)),2.));
  o.poz=Izdus(o.p,o.h);return o;}

float2 h2(float2 p){return float2(h1(p),h1(p+47.3));}
float vn(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3.-2.*f);return lerp(lerp(h1(i),h1(i+float2(1,0)),f.x),lerp(h1(i+float2(0,1)),h1(i+float2(1,1)),f.x),f.y);}
float fbm(float2 p){return vn(p)*.5+vn(p*2.1+7.)*.3+vn(p*4.3+19.)*.2;}
float4 tx(float2 i){return _HMap.Load(int3(clamp((int2)floor(i+.01),0,959),0));}
float kid(float4 a){return floor(a.r*255.+.5);}
float gAO;
float4 sm(float2 p){
  p+=(float2(vn(p*.8),vn(p*.8+31.))-.5)*1.5+(float2(vn(p*3.1),vn(p*3.1+11.))-.5)*.5;
  float2 g=p-.5,i=floor(g),f=g-i;
  float4 a=tx(i),b=tx(i+float2(1,0)),c=tx(i+float2(0,1)),d=tx(i+float2(1,1));
  float wa=(1.-f.x)*(1.-f.y),wb=f.x*(1.-f.y),wc=(1.-f.x)*f.y,wd=f.x*f.y;
  float ia=kid(a),ib=kid(b),ic=kid(c),id=kid(d);
  float sa=wa+(ib==ia?wb:0.)+(ic==ia?wc:0.)+(id==ia?wd:0.);
  float sb=wb+(ia==ib?wa:0.)+(ic==ib?wc:0.)+(id==ib?wd:0.);
  float sc=wc+(ia==ic?wa:0.)+(ib==ic?wb:0.)+(id==ic?wd:0.);
  float sd=wd+(ia==id?wa:0.)+(ib==id?wb:0.)+(ic==id?wc:0.);
  float best=ia,s=sa;if(sb>s){s=sb;best=ib;}if(sc>s){s=sc;best=ic;}if(sd>s){s=sd;best=id;}
  float4 m=a*wa+b*wb+c*wc+d*wd;
  gAO=m.a;return float4(best,clamp(2.*s-1.,0.,1.),m.g,m.b);}
float hatch(float2 p,float ang,float yay,float len,float kal){
  float2 i=floor(p);float r=0.;
  for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){float2 c=i+float2(x,y),q0=h2(c);
    float a=ang+(h1(c+9.)-.5)*yay;float2 q=p-c-q0,d=float2(cos(a),sin(a));
    float t=clamp(dot(q,d),-len,len);float e=length(q-d*t);
    r=max(r,(1.-smoothstep(kal*.35,kal,e+abs(t)/len*kal*.6))*(.4+.6*h1(c+3.)));}
  return r;}
float3 cell(float2 p){float2 i=floor(p);float a=9.,b=9.,k=0.;
  for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){float2 c=i+float2(x,y);float d=length(p-c-h2(c)*.85);
    if(d<a){b=a;a=d;k=h1(c+5.);}else if(d<b)b=d;}
  return float3(a,b-a,k);}
float az(float a,float b,float x){return 1.-smoothstep(a,b,x);}
float3 zemin(float id,float2 p){
  float n=fbm(p*.09),k=fbm(p*.6);float3 c;
  if(id<1.5){c=lerp(float3(.27,.31,.17),float3(.45,.44,.25),n*1.4-.2);
    c=lerp(c,float3(.19,.24,.10),hatch(p*1.1,1.45+yaw,.9,.26,.07)*.7);c=lerp(c,float3(.70,.68,.38),hatch(p*.9+40.,1.6+yaw,1.,.2,.05)*.5);}
  else if(id<2.5){c=lerp(float3(.16,.19,.14),float3(.30,.30,.19),n*1.4-.2);
    c=lerp(c,float3(.11,.15,.09),smoothstep(.52,.6,k)*.5);c=lerp(c,float3(.45,.35,.20),hatch(p*1.6,0.,6.28,.24,.06)*.6);}
  else if(id<3.5){float3 v=cell(p*.42+float2(vn(p),vn(p+9.))*.35);c=lerp(float3(.42,.39,.35),float3(.60,.55,.47),n*.7+v.z*.35);
    c=lerp(c,float3(.17,.14,.13),az(.02,.075,v.y)*.8);c=lerp(c,float3(.25,.21,.19),hatch(p*1.3,.7,.5,.3,.045)*.5);}
  else if(id<4.5){float s=fbm(p*.3+5.);c=lerp(float3(.28,.30,.20),float3(.41,.41,.26),n);
    c=lerp(c,float3(.18,.24,.13),hatch(p*1.2,1.5+yaw,.6,.34,.06)*.7);
    c=lerp(c,float3(.15,.23,.23)+.04*sin(p.y*3.+time+vn(p)*5.),smoothstep(.58,.595,s));c=lerp(c,float3(.10,.10,.08),az(.0,.025,abs(s-.585))*.8);}
  else if(id<5.5){c=lerp(float3(.41,.35,.20),float3(.60,.51,.30),n*1.4-.2);
    c=lerp(c,float3(.34,.27,.12),hatch(p*1.,1.4+yaw,.7,.34,.06)*.7);c=lerp(c,float3(.88,.79,.50),hatch(p*.9+20.,1.7+yaw,.8,.3,.05)*.55);}
  else if(id<6.5){float2 q=p*.5+float2(vn(p*.7),vn(p*.7+8.))*.16;q.x+=step(1.,GMod(q.y,2.))*.5;float2 i=floor(q),f=frac(q);
    float e=min(min(f.x,1.-f.x),min(f.y,1.-f.y));c=lerp(float3(.36,.34,.32),float3(.55,.51,.45),h1(i)*.7+n*.4);
    c=lerp(c,float3(.31,.35,.18),step(.74,h1(i+2.))*.85);c=lerp(c,float3(.13,.11,.10),az(.03,.09,e)*.85);}
  else if(id<7.5){c=lerp(float3(.62,.70,.75),float3(.88,.90,.88),n*1.3-.1);
    c=lerp(c,float3(.42,.52,.62),az(.01,.05,cell(p*.16+fbm(p*.5)*.25).y)*.6);c=lerp(c,float3(.44,.52,.60),hatch(p*.8,.25,.5,.36,.045)*.55);}
  else if(id<8.5){c=lerp(float3(.43,.30,.16),float3(.60,.42,.21),n*1.4-.2);
    c=lerp(c,float3(.72,.33,.13),hatch(p*1.7,0.,6.28,.14,.11)*.8);c=lerp(c,float3(.85,.60,.22),hatch(p*1.4+30.,0.,6.28,.12,.09)*.7);c=lerp(c,float3(.25,.16,.09),hatch(p*1.1+9.,1.4+yaw,.9,.24,.05)*.6);}
  else if(id<9.5){float3 v=cell(p*.35+vn(p)*.3);c=lerp(float3(.19,.17,.17),float3(.33,.29,.28),n*1.2);
    c=lerp(c,lerp(float3(.08,.06,.06),float3(.85,.33,.10),smoothstep(.62,.75,vn(p*.12))*(.7+.3*sin(time*1.4+v.z*9.))),az(.015,.06,v.y)*.85);c=lerp(c,float3(.45,.42,.41),hatch(p*1.1,.3,3.,.16,.05)*.5);}
  else{float x=p.x*1.5;float e=abs(frac(x)-.5);c=lerp(float3(.38,.27,.17),float3(.55,.41,.26),h1(float2(floor(x),3.)));
    c=lerp(c,float3(.24,.16,.10),smoothstep(.55,.7,vn(float2(x*2.,p.y*.7)))*.5);c=lerp(c,float3(.08,.05,.04),smoothstep(.41,.47,e));}
  return c*(.86+.28*k);}
float4 frag(V i):SV_Target{piksel=i.poz.xy;float2 p=i.p;float h=i.h;float3 nn=i.nn;
  float4 m=sm(p);float3 c;float3 n=normalize(nn);
  float3 top=lerp(float3(.34,.25,.17),float3(.17,.12,.09),smoothstep(-.1,-.9,h)*.0+clamp(-h*1.4,0.,1.));
  if(m.x<.5||h<0.){
    if(h>-.55)c=top*(.65+.7*fbm(p*1.6));else{
    float d=fbm(p*.09+time*.02);c=lerp(float3(.07,.13,.15),float3(.15,.25,.25),d+m.w*.9);
    float dal=sin(p.y*1.1+p.x*.3+fbm(p*.35)*9.+time*.8);c=lerp(c,float3(.38,.53,.50),smoothstep(.96,1.,dal)*smoothstep(.45,.62,vn(p*.4+3.))*.6);
    float ko=m.w+.05*sin(time*.9+vn(p*.3)*6.)+vn(p*1.7)*.05;c=lerp(c,float3(.68,.74,.66),az(.0,.035,abs(ko-.36))*.6);}
  }else{
    c=zemin(m.x,p);
    float yol=m.z+(vn(p*1.3)-.5)*.25;
    if(yol>.5&&m.x<9.5){float3 yc=lerp(float3(.30,.24,.18),float3(.47,.38,.27),fbm(p*.5));float3 v=cell(p*1.1);
      yc=lerp(yc,float3(.34,.26,.18),step(.7,v.z)*az(.22,.3,v.x)*.8);c=lerp(c,yc,.92);}
    if(m.x<9.5)c=lerp(c,float3(.14,.10,.07),az(.0,.04,abs(yol-.5))*.5);
    float el=.13+.2*vn(p*2.3);c=lerp(lerp(c,float3(.07,.05,.05),.75),c,smoothstep(el*.5,el,m.y));
    // yamaclar: tabakali kaya yuzu
    float dik=az(.66,.84,n.z);if(dik>0.){float kat=h*1.7+fbm(p*.4)*2.2;float3 kc=lerp(float3(.33,.29,.26),float3(.52,.46,.39),vn(float2(floor(kat),p.x*.2)));
      if(m.x>6.5&&m.x<7.5)kc=lerp(kc,float3(.62,.67,.71),.55);
      kc=lerp(kc,float3(.11,.09,.08),smoothstep(.38,.48,abs(frac(kat)-.5))*.75);kc=lerp(kc,float3(.13,.11,.10),smoothstep(.62,.7,vn(float2((p.x+p.y)*1.7,h*.5)))*.5);c=lerp(c,kc,dik);}
    c*=lerp(.42,1.,gAO);
    c*=.72+.5*fbm(p*.045+3.);}
  float ndl=clamp(dot(n,normalize(float3(-_HGolge.x,-_HGolge.y,1.1)))*1.5-.3,0.,1.25);
  c=goster(p,c,ndl);
  return float4(c,1.);}
ENDHLSL
}}}
