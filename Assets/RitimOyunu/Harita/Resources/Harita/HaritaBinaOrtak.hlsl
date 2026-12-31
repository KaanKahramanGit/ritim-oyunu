// Zemin golgelendiricisindeki gurultu ve cizgi kaliplari; binalar zeminle ayni elden cikmis gorunsun diye.
#ifndef HARITA_BINA_ORTAK
#define HARITA_BINA_ORTAK
#include "HaritaOrtak.hlsl"
float2 h2(float2 p){return float2(h1(p),h1(p+47.3));}
float vn(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3.-2.*f);return lerp(lerp(h1(i),h1(i+float2(1,0)),f.x),lerp(h1(i+float2(0,1)),h1(i+float2(1,1)),f.x),f.y);}
float fbm(float2 p){return vn(p)*.5+vn(p*2.1+7.)*.3+vn(p*4.3+19.)*.2;}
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
float3 toprak(float2 p){float3 c=lerp(float3(.30,.24,.18),float3(.47,.38,.27),fbm(p*.5)),v=cell(p*1.1);
  return lerp(c,float3(.34,.26,.18),step(.7,v.z)*az(.22,.3,v.x)*.8)*(.86+.28*fbm(p*.6));}
float leke(float2 p){return .72+.5*fbm(p*.045+3.);} // zemindeki genis isik golge dalgasi
float3 toprak(float2 p,float el){float3 c=toprak(p);float g=dot(c,float3(.3,.59,.11));
  return el<.5?c:el<1.5?g*float3(1.62,1.78,1.86)+.10:el<2.5?g*float3(.92,.88,1.08):el<3.5?g*float3(.78,.62,.58):g*float3(.56,.62,.50);} // buz, yildirim, ates, karanlik
float zeminNo(float2 w){return floor(_HMap.Load(int3(clamp((int2)floor(w),0,(int)N-1),0)).r*255.+.5);}
bool karli(float id){return abs(id-7.)<.1||abs(id-13.)<.1||abs(id-15.)<.1;}
// nesnelerin dibindeki toprak: bolgenin zeminine uyar, karda yigilmis kar olur
float3 dipRenk(float2 p,float id){float3 c=toprak(p);float g=dot(c,float3(.3,.59,.11));
  if(id<1.5||id==4.||id==5.||id==8.)return c;
  if(id<2.5)return c*float3(.80,.84,.78);if(id<3.5)return g*float3(1.10,1.02,.92);if(id<6.5)return g*float3(1.05,.98,.88);
  if(karli(id)){float k=.80+.34*fbm(p*.7);return (id<7.5?float3(.74,.80,.83):id<13.5?float3(.66,.69,.80):float3(.50,.55,.57))*k;}
  if(id<9.5)return g*float3(.80,.60,.54);if(id<11.5)return g*float3(.92,.88,1.10);if(id<12.5)return g*float3(.52,.60,.46);if(id<14.5)return g*float3(.98,.74,.74);
  if(id<16.5)return g*float3(.62,.56,.54);if(id<17.5)return g*float3(.92,.84,.80);return g*float3(1.1,1.35,1.4);}
#endif
