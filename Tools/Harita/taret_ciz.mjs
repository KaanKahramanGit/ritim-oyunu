// Ustanın taretini, davulcunun ultisindeki kocaman davulu ve taretin yetenek simgesini çizer.
//
// Kullanım: node Tools/Harita/taret_ciz.mjs <boş klasör>
// Çıktı: <klasör>/taret.html (1024 x 1024, saydam) ve simge.html (128 x 128). Bir tarayıcıyla PNG'ye çevrilir, örneğin:
//   msedge --headless=new --default-background-color=00000000 --window-size=1024,1024 --screenshot=taret.png taret.html
// AtlasTaret.png: 4 sütun, 256'lık kareler, renk saydamlıkla çarpılmış (ffmpeg premultiply). Dizilişi HaritaTaret.cs okur:
//   satır 0 yan, 1 ön, 2 arka; sütun 0 kurulu, 1 atmış, 2 kızgın kurulu, 3 kızgın atmış; satır 3: davul, vurulan davul, iki kare alev
// Simge, BeceriSimge.png'de 7. sütun 2. satıra (ustanın 2. yeteneği) konur.
import fs from 'fs';import path from 'path';
const cikti=process.argv[2];if(!cikti)throw new Error('Çıktı klasörünü yaz');
const K='#150d09', A1='#7a4a2c', A2='#5a3320', A3='#9a6540', D1='#8d8381', D2='#5f5755', D3='#b9b0aa', KR='#e6cfae', KZ='#9c2f20', TU='#d2591b', IP='#d9c49a';
const s=(w=5)=>`stroke="${K}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const P=(pts,f,w)=>`<path d="${pts}" fill="${f}" ${s(w)}/>`;
const L=(pts,c,w)=>`<path d="${pts}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;
// kalın çizgi: önce mürekkep, sonra renk
const B=(pts,c,w)=>L(pts,K,w+9)+L(pts,c,w);
const C=(x,y,r,f,w=5)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${f}" ${s(w)}/>`;
const E=(x,y,a,b,f,w=5)=>`<ellipse cx="${x}" cy="${y}" rx="${a}" ry="${b}" fill="${f}" ${s(w)}/>`;
const tar=(pts,w=2.6)=>L(pts,K,w); // tarama
const ayak=`${B('M126 168 L160 236',A2,13)}${B('M128 168 L128 226',A2,13)}
${B('M130 168 L78 240',A1,15)}${B('M130 168 L186 242',A1,15)}
${L('M122 176 L84 230',A3,4)}${L('M141 182 L178 232',A3,4)}
${tar('M104 210 l8 6 M98 218 l8 6 M160 212 l-8 7 M167 221 l-8 7')}
${B('M100 212 L164 212',D2,7)}
${P('M66 238 l22 -4 l4 12 l-28 2 z',D1,4)}${P('M176 234 l20 4 l4 10 l-28 0 z',D1,4)}
${P('M108 150 h42 l6 22 q-27 14 -54 0 z',D1)}${L('M114 156 h22',D3,4)}${tar('M138 160 l8 10 M130 162 l6 10')}
${C(129,150,13,D2)}${C(129,150,5,TU,3)}`;
const kizgin=`<g opacity=".95">${L('M116 158 h24',TU,5)}${C(129,150,7,'#ffb13d',3)}</g>`;
const bez=`${P('M112 168 l-6 34 l12 -8 l8 14 l6 -12 l12 8 l-2 -36 z',TU,4)}${tar('M118 176 l-2 16 M134 176 l2 14')}`;
// yandan: ok sağa
function yan(at,kiz){
 const govde=kiz?'#a5512a':A1, uc=kiz?'#ff9a3a':D3, ip=at?'M150 62 L158 92 L150 126':'M150 62 L92 94 L150 126';
 return ayak+bez+(kiz?kizgin:'')+`<g transform="rotate(-4 128 104)">
 ${P('M44 104 L60 92 H196 L204 100 L196 112 H62 L48 126 z',govde)}${L('M66 97 H188',kiz?'#e08a45':A3,4)}${tar('M70 108 h20 M104 108 h14 M132 108 h22')}
 ${P('M120 112 h26 l-3 32 h-20 z',D2)}${L('M126 118 v18',D3,3)}
 ${L(ip,K,7)}${L(ip,IP,3.4)}
 ${at?'':B('M92 92 L206 92',A3,4)+P('M200 82 L232 92 L200 102 L207 92 z',uc,4)+P('M92 92 l-10 -9 h16 l9 9 l-9 8 h-16 z',KZ,3)}
 ${B('M150 60 Q184 74 176 94 Q184 114 150 128',kiz?'#b5532a':A2,11)}${L('M156 66 Q182 78 176 92',kiz?'#ffb15a':A3,3.6)}
 ${P('M166 84 h16 v22 h-16 z',D1)}${L('M170 89 h8',D3,3)}
 ${P('M44 100 h22 v16 h-22 z',D1)}${C(56,122,8,D1,4)}${C(56,122,2.5,K,1)}</g>`;
}
// önden: ok bize
function on(at,kiz){
 const y=kiz?'#b5532a':A2;
 return ayak+bez+(kiz?kizgin:'')+`${P('M114 92 h30 l4 50 h-38 z',kiz?'#a5512a':A1)}${tar('M120 104 h14 M120 116 h10 M124 128 h12')}
 ${L(at?'M58 104 Q129 96 200 104':'M58 104 L129 84 L200 104',K,7)}${L(at?'M58 104 Q129 96 200 104':'M58 104 L129 84 L200 104',IP,3.4)}
 ${B('M56 106 Q92 76 129 80 Q166 76 202 106',y,12)}${L('M66 96 Q96 76 126 76',kiz?'#ffb15a':A3,3.6)}
 ${P('M110 66 h38 v28 q-19 10 -38 0 z',D1)}${L('M116 72 h20',D3,4)}${tar('M138 78 l6 10 M130 80 l5 9')}
 ${at?C(129,78,7,K,1):P('M129 60 L146 80 L129 100 L112 80 z',kiz?'#ff9a3a':D3,5)+L('M129 62 V98',K,2.5)+L('M114 80 H144',K,2)}`;
}
// arkadan
function arka(at,kiz){
 const y=kiz?'#b5532a':A2;
 return ayak+(kiz?kizgin:'')+`${B('M56 92 Q92 66 129 70 Q166 66 202 92',y,12)}${L('M66 84 Q96 66 126 66',kiz?'#ffb15a':A3,3.6)}
 ${L(at?'M58 92 Q129 86 200 92':'M58 92 L129 122 L200 92',K,7)}${L(at?'M58 92 Q129 86 200 92':'M58 92 L129 122 L200 92',IP,3.4)}
 ${P('M112 66 h34 l8 78 h-50 z',kiz?'#a5512a':A1)}${L('M118 72 l-5 62',kiz?'#e08a45':A3,4)}${tar('M134 84 v20 M128 110 v20 M140 112 v18')}
 ${at?'':B('M129 62 V112',A3,4)+P('M129 104 l-10 12 v10 l10 -8 l10 8 v-10 z',KZ,3)}
 ${P('M102 126 h54 v20 h-54 z',D1)}${L('M108 132 h26',D3,4)}${B('M156 136 H176 V122',D2,5)}${C(176,120,6,A3,4)}`;
}
// ultinin kocaman davulu
function davul(vur){
 const d=vur?5:0, t=`M36 ${92+d} Q30 168 58 214 Q128 262 198 214 Q226 168 220 ${92+d} z`;
 let ip='';for(let i=0;i<8;i++){const x0=42+i*22.5,x1=53+i*22.5,X0=62+i*18,a=92+d+Math.sin((i+.4)/9*Math.PI)*26,b=92+d+Math.sin((i+1)/9*Math.PI)*26,y=206+Math.sin((i+.5)/9*Math.PI)*24;ip+=L(`M${x0} ${a} L${X0} ${y} L${x1+11} ${b}`,K,6.5)+L(`M${x0} ${a} L${X0} ${y} L${x1+11} ${b}`,KR,3);}
 return P('M54 206 l-10 34 h22 l8 -22 z',A2)+P('M202 206 l10 34 h-22 l-8 -22 z',A2)+P(t,A1)+L(`M50 ${120+d} Q48 176 66 206`,A3,6)+tar('M196 140 l14 8 M196 152 l12 8 M194 164 l12 8 M190 176 l12 8 M184 188 l12 8 M176 200 l12 7',3)+ip
 +P(`M34 ${88+d} a94 40 0 0 0 188 0 l-2 16 a92 40 0 0 1 -184 0 z`,KZ)+E(128,88+d,94,40,KR,6)+E(128,90+d,80,31,vur?'#fff0cf':'#f0dcb8',2.5)
 +`<g transform="translate(128 ${90+d}) scale(1 .42)" fill="none" stroke="${KZ}" stroke-width="7"><circle r="30"/><circle r="12"/>${[...Array(12)].map((_,i)=>`<path d="M0 -40 V-58" transform="rotate(${i*30})"/>`).join('')}</g>`
 +[...Array(9)].map((_,i)=>{const q=(i+.5)/9*Math.PI;return C(128-Math.cos(q)*93,96+d+Math.sin(q)*39,4.5,D3,3)}).join('')
 +P('M40 212 l-10 -26 l12 4 l2 -14 l12 18 z',KR,4)+P('M216 212 l10 -26 l-12 4 l-2 -14 l-12 18 z',KZ,4);
}
// kızgın taretin çevresindeki alev; iki kare, sağa sola çevrilerek dört kare gibi oynar
function alev(b){
 return b?`${P('M128 246 C70 246 52 204 74 164 C84 184 92 184 96 172 C84 128 112 92 142 44 C138 88 168 104 166 140 C174 136 178 126 176 112 C204 150 206 244 128 246 z','#e4511c',7)}
 <path d="M128 240 C92 240 82 210 100 184 C106 196 114 192 114 180 C110 150 126 130 138 104 C140 134 158 150 154 176 C160 174 164 168 164 160 C178 196 170 240 128 240 z" fill="#ff8f2a"/><path d="M128 238 C106 238 104 214 116 198 C122 204 126 196 126 184 C142 196 152 236 128 238 z" fill="#ffe07a"/>`
 :`${P('M128 246 C60 246 50 196 80 148 C86 166 94 168 100 156 C96 112 120 84 116 36 C150 70 150 104 160 130 C166 124 168 114 164 98 C206 148 200 246 128 246 z','#e4511c',7)}
 <path d="M128 240 C88 240 84 204 102 172 C108 182 116 178 116 166 C116 138 126 124 126 98 C146 124 146 150 154 166 C160 162 160 156 158 146 C180 190 168 240 128 240 z" fill="#ff8f2a"/><path d="M126 238 C104 236 108 208 122 190 C128 196 132 190 132 180 C148 202 150 238 126 238 z" fill="#ffe07a"/>`;
}
const H=[yan(0,0),yan(1,0),yan(0,1),yan(1,1),on(0,0),on(1,0),on(0,1),on(1,1),arka(0,0),arka(1,0),arka(0,1),arka(1,1),davul(0),davul(1),alev(0),alev(1)];
const svg=(h,n)=>`<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024">${h.map((x,i)=>`<g transform="translate(${i%4*256} ${(i/4|0)*256})"><svg width="256" height="256" viewBox="0 0 256 256">${x}</svg></g>`).join('')}</svg>`;
fs.writeFileSync(path.join(cikti,'taret.html'),`<body style="margin:0;background:transparent">${svg(H)}</body>`);
// yetenek simgesi
const sim=`<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 256 256"><defs><radialGradient id="g"><stop offset="0" stop-color="#8a4a22"/><stop offset=".7" stop-color="#3a2014"/><stop offset="1" stop-color="#1a0f0a"/></radialGradient></defs><rect width="256" height="256" fill="url(#g)"/><g transform="translate(128 132) scale(1.05) translate(-136 -148)">${yan(0,1)}</g></svg>`;
fs.writeFileSync(path.join(cikti,'simge.html'),`<body style="margin:0">${sim}</body>`);
