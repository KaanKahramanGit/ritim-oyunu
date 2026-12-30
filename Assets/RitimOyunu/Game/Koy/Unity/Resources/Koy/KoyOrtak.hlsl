// Koy cizimlerinin ortak parcalari; isik, sis ve izdusum haritanindir.
#ifndef KOY_ORTAK
#define KOY_ORTAK
#include "Assets/RitimOyunu/Harita/Resources/Harita/HaritaOrtak.hlsl"
// kamera egimi .84 (ArtTable.CameraPitch)
static const float SINP=.745,COSP=.667;
float2 kameraYonu(){return float2(-sin(yaw),cos(yaw));}
// yukseklik karelerin ortasinda durur; arasi yumusak
float YukYum(float2 w){float2 g=w-.5,i=floor(g),f=g-i;
  return lerp(lerp(YukOku(i),YukOku(i+float2(1,0)),f.x),lerp(YukOku(i+float2(0,1)),YukOku(i+float2(1,1)),f.x),f.y);}
#endif
