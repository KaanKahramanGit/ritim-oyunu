// Harita denemesi sayfasindaki golgelendiricilerin Unity karsiligi.
// Harita ekseni (x, y, yukseklik) -> Unity (x, yukseklik, -y)
#ifndef HARITA_ORTAK
#define HARITA_ORTAK
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
static const float N=2400.;
float2 _HCam,_HGolge;float _HYaw,_HZaman,_HDoy,_HGor,_HGolG;float3 _HAmb,_HGunes;float4 _HLamba[8];
#define cam _HCam
#define yaw _HYaw
#define time _HZaman
#define doy _HDoy
#define gor _HGor
#define amb _HAmb
#define gunes _HGunes
#define lamba _HLamba
#define res (_ScaledScreenParams.xy)
static float2 piksel=0;static float krk=0;
Texture2D _HMap;Texture2D<float> _HYuk;TEXTURE2D(_HKesif);SAMPLER(sampler_HKesif);
float GMod(float a,float b){return a-b*floor(a/b);}
float KesifOku(float2 w){return SAMPLE_TEXTURE2D_LOD(_HKesif,sampler_HKesif,w/N,0).r;}
float YukOku(float2 v){return _HYuk.Load(int3(clamp((int2)floor(v+.001),0,(int)N-1),0));}
float4 Izdus(float2 xy,float h){return TransformWorldToHClip(float3(xy.x,h,-xy.y));}
// WebGL'deki "z -= k*w" kaydirmasi (yakin 2, uzak 200)
float4 One(float4 c,float k){
#if UNITY_REVERSED_Z
  c.z+=k*.5*c.w;
#else
  c.z-=k*c.w;
#endif
  return c;}
float h1(float2 p){float3 q=frac(float3(p.xyx)*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
float3 isikla(float2 w,float3 c,float n){float3 L=amb+gunes*n;
  for(int i=0;i<8;i++){float d=length(w-lamba[i].xy)/lamba[i].z;float a=max(0.,1.-d*d);L+=float3(1.,.70,.42)*a*a*lamba[i].w;}
  L=lerp(L,min(L,float3(.98,.90,.84)),krk);return c*L;}
float3 bitir(float2 w,float3 c){
  float g=dot(c,float3(.3,.59,.11));c=lerp((g).xxx,c,doy);
  c*=lerp(float3(.80,.96,1.08),float3(1.10,1.,.84),smoothstep(.04,.42,g));
  c=c/(1.+max(c-.75,0.)*.7);c=min(c,(1.).xxx);c=min(c*c*(3.-2.*c)*.45+c*.6,(1.).xxx);
  float2 e=piksel/res-.5;return c*(1.-.86*smoothstep(.10,.52,dot(e,e)));}

float acikMi(float2 w){return max(KesifOku(w),1.-smoothstep(gor*.80,gor,length(w-cam)));}
// savas sisi: hic gorulmemis = karanlik, gorulmus ama uzak = solmus hatira, gorus alani = canli
float3 goster(float2 w,float3 c,float n){
  float d=length(w-cam)+(sin(w.x*.55+w.y*.2)+sin(w.y*.47-w.x*.23))*.9;
  float v=1.-smoothstep(gor*.80,gor,d),e=KesifOku(w);
  float g=dot(c,float3(.3,.59,.11));float3 mem=lerp((g).xxx,c,.38)*float3(.90,.98,1.12)*(.13+.33*clamp(amb.g/.45,0.,1.));
  c=bitir(w,lerp(mem,isikla(w,c,n),v));
  return lerp(float3(.010,.012,.016),c,smoothstep(.12,.75,max(e,v)));}
#endif
