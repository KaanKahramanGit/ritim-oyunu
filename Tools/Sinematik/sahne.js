// Açılış filmi: karanlık orman tek tek ayağa kalkar, Koca Boynuz'un kalesi açılır, yaratıklar kükrer, kamera tepedeki
// sekiz karakterin arkasına çekilir. Son kareden sonrası ana menünün arkasında dönen döngüdür (LOOP saniye).
// Bütün karakter, yaratık, bina ve ağaçlar oyunun kendi atlaslarından kesilir; kâğıt, ışık ve mercek papercraft/ kitidir.
import * as THREE from 'three';
import * as P2 from 'papercraft/lib/paperkit-2d.js';
import { imageCard } from 'papercraft/lib/paperkit-3d.js';
import { createHarness } from './papercraft/harness.js';
import { FILM, LOOP, PERDE, ILK, sahne, perde } from './zaman.js';
import { buildSky } from './gok.js';

const ART = '/Assets/RitimOyunu/Harita/Resources/Harita/';
const rnd = P2.rng(11), R = (a, b) => a + (b - a) * rnd();
const clamp = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v));
const ease = (a, b, t) => { const k = clamp((t - a) / (b - a)); return k * k * (3 - 2 * k); };

// ---------------------------------------------------------------- oyunun çizimlerini kes
const images = {};
const load = async (name) => { const i = new Image(); i.src = ART + name + '.png'; await i.decode(); images[name] = i; };
await Promise.all(['AtlasAgac', 'AtlasYapi', 'AtlasBolge1', 'AtlasBolge2', 'AtlasYaratik', 'AtlasNesne', 'AtlasSavasci', 'AtlasKoruyucu', 'AtlasSuikastci', 'AtlasAvci',
  'AtlasBuyucu', 'AtlasDavulcu', 'AtlasSimyaci', 'AtlasUsta'].map(load));
const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };

/** Atlasın bir hücresi. skirt: bölge çizimlerinin altındaki mor zemin maskesini siler. box verilmezse boş kenarlar kırpılır. */
function cell(atlas, no, cols, { skirt = false, box = null, flip = false, tint = null, cut = null } = {}) {
  const img = images[atlas], s = img.width / cols, c = canvas(s, s), g = c.getContext('2d', { willReadFrequently: true });
  if (flip) { g.translate(s, 0); g.scale(-1, 1); }
  g.drawImage(img, (no % cols) * s, Math.floor(no / cols) * s, s, s, 0, 0, s, s);
  g.setTransform(1, 0, 0, 1, 0, 0);
  if (cut) cut(g, s);
  if (tint) { g.globalCompositeOperation = 'source-atop'; g.fillStyle = tint; g.fillRect(0, 0, s, s); g.globalCompositeOperation = 'source-over'; }
  const d = g.getImageData(0, 0, s, s), p = d.data; let x0 = s, y0 = s, x1 = 0, y1 = 0;
  for (let i = 0; i < p.length; i += 4) {
    if (skirt && Math.min(p[i], p[i + 2]) - p[i + 1] > 38) p[i + 3] = 0;
    if (p[i + 3] > 110) { const q = i / 4, x = q % s, y = (q - x) / s; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  }
  if (skirt) g.putImageData(d, 0, 0);
  const b = box || [x0, y0, x1 + 1, y1 + 1], o = canvas(b[2] - b[0], b[3] - b[1]);
  o.getContext('2d').drawImage(c, -b[0], -b[1]); o.box = b; o.cellSize = s; return o;
}
/** Çizimdeki yanan yerler (kızgın damarlar, göz, ateş): kartta ışık haritası olur. */
function hotMap(src, test = (r, g, b) => r > 175 && g > 70 && r - b > 95) {
  const c = canvas(src.width, src.height), g = c.getContext('2d', { willReadFrequently: true }); g.drawImage(src, 0, 0);
  const d = g.getImageData(0, 0, c.width, c.height), p = d.data;
  for (let i = 0; i < p.length; i += 4) if (p[i + 3] < 128 || !test(p[i], p[i + 1], p[i + 2])) { p[i] = p[i + 1] = p[i + 2] = 0; p[i + 3] = 255; }
  g.putImageData(d, 0, 0); return c;
}

// ---------------------------------------------------------------- dünya: ay altında lacivert, kalenin ardında kor kızılı
const C = { ground: '#3d473c', path: '#6b6257', camp: '#54483f', ink: '#1b1720', haze: '#2a2b48' };
const NIGHT = { key: '#c3d2ff', ki: 2.9, dir: [-0.72, 0.8, 0.28], fill: '#8fa2e0', fi: 1.5, sky: '#6f8ad8', skyG: '#39406a', si: 1.5, leak: '#1f2c74', wrap: 0.4, glow: 1.2, lamp: 5,
  post: { exposure: 1.06, tint: [0.97, 0.99, 1.04], saturation: 0.92, haze: '#26335e', hazeStart: 4, hazeEnd: 95, hazeAmount: 0.6, vignette: 0.3, vignetteColor: '#05060f', shadowTint: '#0f1538', shadowLift: 0.03 } };
const EMBER = { key: '#ffdcc2', ki: 3.0, dir: [-0.8, 0.62, 0.35], fill: '#a9a4d8', fi: 1.7, sky: '#aaa4dc', skyG: '#6b566c', si: 1.35, leak: '#4a2f78', wrap: 0.4, glow: 1.3, lamp: 5,
  post: { exposure: 1.04, tint: [1.02, 0.99, 0.99], saturation: 0.9, haze: '#8a4a58', hazeStart: 42, hazeEnd: 165, hazeAmount: 0.62, vignette: 0.16, vignetteColor: '#0c0814', shadowTint: '#1a1436', shadowLift: 0.03 } };
const H = createHarness({
  bounds: { x0: -88, x1: 88, z0: -96, z1: 60 }, ground: C.ground, stock: '#eceaf0', view: { pitch: 20, dist: 40, target: [0, 3, -20], fov: 26 },
  autoOpen: false, roam: true, crossTurn: 30, moods: { night: NIGHT, ember: EMBER }, mood: 'night', size: null,
  light: { shadowExtent: 64, distance: 130, softness: 0.3, maxPenumbra: 1.6 },
  lens: { depthWeight: 1, focusBand: 0.5, ramp: 0.5, maxBlur: 9, ao: 1.1, edgeLine: 0.25, grain: 0.014 },
});
H.scene.background = new THREE.Color('#0a0c18');

const pathX = (z) => Math.sin(z * 0.085 + 0.6) * 2.6 + Math.sin(z * 0.21) * 0.9;
H.printGround((t) => {
  t.washes(['#39443a', '#47513f', '#2f3a38', '#4d543f', '#343d33']);
  t.torn(t.band(pathX, (z) => 1.5 + 0.35 * Math.sin(z * 0.5), -48, 60), C.path, 'rgba(226,214,196,0.5)');
  const camp = []; for (let i = 0; i < 40; i++) { const a = i / 40 * Math.PI * 2, k = 1 + 0.1 * Math.sin(a * 3 + 1) + 0.06 * Math.sin(a * 7); camp.push([Math.cos(a) * 25 * k, -45 + Math.sin(a) * 15 * k]); }
  t.torn(camp, C.camp, 'rgba(232,206,178,0.5)');
}, { ppu: 14 });

const sky = buildSky(H); // gece, şafak, güneş, bulutlar: gok.js

// ---------------------------------------------------------------- yerleştirme
const art = (img, height, o = {}) => imageCard(img, { height, paper: H.paper, rim: 0.045, back: 'mirror', tooth: 0.4, contact: 0.3, maxPx: 720, ...o });
const thin = (node) => { node.traverse((o) => { if (o.isMesh && !o.castShadow) o.userData.core = true; }); const dead = []; node.traverse((o) => { if (o.userData.core) dead.push(o); }); dead.forEach((o) => o.removeFromParent()); return node; };
/** Aynı baskıyı başka bir kartta kullanır: doku bir kez üretilir. */
function copy(proto) {
  const c = proto.clone(); const src = [], dst = []; proto.traverse((o) => src.push(o)); c.traverse((o) => dst.push(o));
  src.forEach((o, i) => { if (o.customDepthMaterial) dst[i].customDepthMaterial = o.customDepthMaterial; });
  if (c.children.length === 3) { const [, a, b] = c.children; c.userData.follow = (p) => { const k = clamp((p - 0.12) / 0.7), e = k * k * (3 - 2 * k) * Math.PI / 2; a.rotation.y = b.rotation.y = -e; }; }
  return c;
}
const put = (node, x, z, o = {}) => { const h = H.popup(null, null, { node, x, z, height: o.height || 4, yaw: o.yaw ?? 0, scale: o.scale ?? 1 }); h.wind = o.wind || 0; h.group.position.y += o.y || 0; h.when = o.when; return h; };

// Orman. Geniş bir koridor boş kalır: kamera oradan geri çekilir, kale oradan görünür.
const treeArt = [[0, 7.6], [1, 7.2], [2, 7.8], [0, 7], [12, 6.4], [13, 6], [10, 6.2], [11, 6]].map(([n, h]) => { const p = thin(art(cell('AtlasAgac', n, 4, { cut: n === 2 ? (g) => { g.globalCompositeOperation = 'destination-out'; g.beginPath(); for (const [x, y] of [[430, 50], [506, 50], [505, 104], [466, 172], [430, 172]]) g.lineTo(x, y); g.fill(); g.globalCompositeOperation = 'source-over'; } : null }), h, { cross: true })); p.h = h; return p; });
treeArt.push(...[[16, 6.6], [13, 6.2]].map(([n, h]) => { const p = thin(art(cell('AtlasYapi', n, 8), h, { cross: true })); p.h = h; return p; }));
const trees = [], spots = [];
const free = (x, z, d) => spots.every(([a, b, r]) => Math.hypot(a - x, b - z) > d + r);
const half = (z) => (z > -12 ? 2.5 + Math.max(0, z) * 0.06 : z > -30 ? 2.5 + (-12 - z) * 0.5 : z > -36 ? 11.5 + (-30 - z) * 2 : 24);
// Yolun iki yanındaki nesneler: film bunlarla dolu açılır. [atlas, hücre, boy, x, z] (x: yolun ortasından uzaklık)
const props = [], lanterns = [], Y = 'AtlasYapi', B1 = 'AtlasBolge1';
[[Y, 25, 4.3, 3.0, -13.5], [B1, 34, 3.1, -3.3, -14.5], [Y, 18, 2.6, -5.4, -13], [Y, 28, 2.9, 5.6, -15.5], [B1, 25, 2.7, -4.2, -18], [Y, 21, 2.5, 3.6, -18.5], [Y, 14, 4.4, -7.4, -19.5], [B1, 30, 3, 4.6, -22.5], [B1, 37, 3.6, -3.4, -22],
  [Y, 24, 3, 7.6, -20], [Y, 26, 3.1, -6.6, -24.5], [Y, 27, 2.3, 6.8, -25.5], [B1, 31, 3.2, -5.2, -28.5], [B1, 15, 2, 5.4, -29], [Y, 17, 2.3, -9.6, -16], [B1, 32, 3.2, 9.4, -17.5], [Y, 22, 2.4, 9.8, -24], [B1, 14, 2.1, -9.8, -22.5], [Y, 13, 6.4, 10.6, -28.5], [B1, 1, 5.2, -11, -29], [Y, 23, 2, 4.2, -12], [Y, 20, 1.9, -7.2, -15.2],
  [B1, 22, 3, -12.6, -25], [B1, 29, 3, 12.4, -22], [Y, 18, 2.4, 8, -14], [Y, 17, 2, 7.4, -30], [B1, 33, 3.2, -7.6, -32], [Y, 19, 2, 3.6, -31.5]].forEach(([a, n, h, x, z], i) => {
  const im = cell(a, n, 8, { skirt: a === B1 }), lit = n === 25 && a === Y || n === 37, X = pathX(z) + x, q = put(art(im, h, { maxPx: 640, glow: lit || n === 20 || n === 13 ? hotMap(im, lit ? undefined : (r, g, b) => g > 120 && g - r > 30 || r > 190 && r - b > 110) : null, glowColor: lit ? '#ffc46a' : '#ff9a4a', glowIntensity: 1.3 }), X, z, { height: h, yaw: -Math.sign(x) * R(0.02, 0.25) });
  q.when = 0.02 + i * 0.03; q.wind = 0; props.push(q); spots.push([X, z, h * 0.32]); if (lit) lanterns.push([X, h * 0.72, z + 1.2, q.when]);
});
for (let i = 0; i < 40000 && trees.length < 780; i++) {
  const z = i < 9000 ? R(-36, 0) : R(-64, 24), x = i < 9000 ? R(-17, 17) : R(-58, 52), near = z > -32 && Math.abs(x) < 20;
  if (Math.abs(x - pathX(z) * (z > -30 ? 1 : 0)) < half(z) || z < -58 && Math.abs(x) < 26 || Math.abs(x) > 24 + (30 - z) * 0.55 || z > -7 && z < 16 && Math.abs(x) < 4.8 || !free(x, z, near ? 0.62 : 1.2)) continue;
  const k = R(0.82, 1.28), no = Math.floor(rnd() * (rnd() < 0.72 ? 4 : treeArt.length)), p = treeArt[no]; spots.push([x, z, near ? 0.6 : 1.1]);
  const h = put(copy(p), x, z, { yaw: R(-0.5, 0.5), scale: k, height: p.h, wind: 1 }); h.treeH = p.h * k; trees.push(h);
}
for (let i = 0; i < 84; i++) { const x = -46 + i * 1.1 + R(-0.6, 0.6), z = -65 - (i % 4) * 2.3 + R(-0.6, 0.6), p = treeArt[i % 4], k = R(1.25, 1.7), h = put(copy(p), x, z, { yaw: R(-0.3, 0.3), scale: k, height: p.h, wind: 1 }); h.treeH = p.h * k; h.when = 0.05 + i % 9 * 0.17 + R(0, 0.15); trees.push(h); }
// alt bitki örtüsü
const low = [[17, 1.9], [18, 2.1], [19, 1.7], [20, 1.6], [23, 1.8], [22, 1.6]].map(([n, h]) => [thin(art(cell('AtlasYapi', n, 8), h, { maxPx: 320 })), h]);
low.push(...[[22, 1.3], [55, 1.5], [16, 1.3], [20, 1.2]].map(([n, h]) => [thin(art(cell('AtlasNesne', n, 8, { tint: 'rgba(40,52,84,.28)' }), h, { maxPx: 320 })), h]));
const scrub = [];
for (let i = 0; i < 5000 && scrub.length < 320; i++) {
  const z = R(-34, 22), x = R(-24, 24); if (Math.abs(x - pathX(z)) < 1.9 || Math.abs(x) > 15 + (6 - z) * 0.4 || !free(x, z, 0.75)) continue;
  spots.push([x, z, 0.55]); const [p, h] = low[Math.floor(rnd() * low.length)]; scrub.push(put(copy(p), x, z, { yaw: R(-0.25, 0.25), scale: R(0.75, 1.2), height: h, wind: 0.5 }));
}
// Kalkış sırası: önce tek tek, sonra çığ gibi.
const front = (h) => h.z > -19.5 && Math.abs(h.x - pathX(h.z)) < 0.44 * (6 - h.z) + 1; // açılışta nesnelerin önünde duracak ağaçlar: sonra kalkar
trees.forEach((h) => { if (front(h)) h.when = 2.1 + (h.z + 19.5) * 0.06 + R(0, 1.1); });
const rank = trees.filter((h) => h.when == null && h.z > -40 && h.z < 3).map((h) => ({ h, d: Math.hypot(h.x * 0.9, h.z + 23) + R(0, 5) })).sort((a, b) => a.d - b.d).map((o) => o.h);
const first = ILK; rank.forEach((h, i) => { h.when = i < first.length ? first[i] : 0.5 + 2.7 * ((i - ILK.length + 1) / (rank.length - ILK.length + 1)) ** 0.8; });
trees.forEach((h) => { if (h.when === undefined) h.when = h.z >= 3 ? R(2.6, 5) : 2.6 + (-h.z - 40) * 0.05 + R(0, 0.7); });
scrub.forEach((h) => { h.when = 0.1 + Math.hypot(h.x, h.z + 16) * 0.07 + R(0, 0.35); });

// Uzak sırtlar: üst üste kâğıt dağlar
const ridge = (w, h, seed, j) => { const s = P2.rng(seed), p = [[-w / 2, 0]], a = s() * 9, b = s() * 9; for (let i = 0; i <= 90; i++) { const x = -w / 2 + w * i / 90; p.push([x, h * (0.55 + 0.26 * Math.sin(x * 0.05 + a) + 0.16 * Math.sin(x * 0.13 + b)) + (s() - 0.5) * j]); } p.push([w / 2, 0]); return p.reverse(); };
const paintRidge = (c0, c1, lip) => (P) => { P.fill(c0); P.gradient(c0, c1); P.marks('hatch', { color: lip, alpha: 0.16, size: 0.05, density: 0.6 }); };
const ridges = [[-88, 21, '#33223f', '#5a2c46', 3], [-82, 15, '#231c38', '#40264a', 8], [-76, 10, '#191a30', '#2c2342', 12]].map(([z, h, a, b, s], i) => { const q = H.popup(ridge(190, h, s, 1.1), paintRidge(a, b, '#c87a6a'), { x: 0, z, yaw: 0, res: 0.4 }); q.when = 0.05; q.wind = 0; return q; });

// ---------------------------------------------------------------- Koca Boynuz'un kalesi ve kampları
const Z = -60, builds = [];
const add = (when, img, h, x, z, o = {}) => { const q = put(art(img, h, { maxPx: 1024, glow: hotMap(img), glowColor: '#ffae50', glowIntensity: 1, ...(o.card || {}) }), x, z, { height: h, yaw: o.yaw || 0 }); q.when = when; if (o.tall !== 0) H.glowing(q.group); builds.push(q); return q; };
const lift = (c, k) => { const o = canvas(c.width, c.height), g = o.getContext('2d'); g.filter = `brightness(${k})`; g.drawImage(c, 0, 0); return o; };
const keep = lift(cell('AtlasYapi', 3, 8), 1.25), gate = cell('AtlasBolge1', 17, 8, { skirt: true }), tower = cell('AtlasBolge1', 18, 8, { skirt: true }), stakes = cell('AtlasBolge1', 13, 8, { skirt: true });
// surlar: kalenin iki yanında arkaya kaçan üç sıra taş kart
const wall = (w, h) => { const p = [[-w / 2, 0], [w / 2, 0]], n = Math.round(w / 1.6); for (let i = n; i > 0; i--) { const x1 = -w / 2 + w * i / n, x0 = -w / 2 + w * (i - 0.5) / n, x2 = -w / 2 + w * (i - 1) / n; p.push([x1, h], [x0, h], [x0, h - 0.9], [x2, h - 0.9]); } return p; };
const paintWall = (c) => (P) => { P.fill(c); P.marks('brick', { color: '#14121c', alpha: 0.55, size: 0.11, width: 1.6 }); P.marks('leaf', { color: '#3d5138', alpha: 0.7, size: 0.07, density: 0.35 }); P.gradient('rgba(10,8,18,.55)', 'rgba(10,8,18,0)'); };
for (const s of [-1, 1]) {
  for (const [x, z, w, h, c, t] of [[17, Z + 1, 15, 7.5, '#57525c', 6.75], [29, Z + 3.5, 15, 6, '#4a4752', 7.05]]) { const q = H.popup(wall(w, h), paintWall(c), { x: s * x, z, yaw: -s * 0.2, res: 0.6 }); q.when = t; q.wind = 0; builds.push(q); }
  add(7.0, tower, 13, s * 10.6, Z + 1.8, { card: { glow: null } }); add(7.35, tower, 10.5, s * 24, Z + 3.6, { card: { glow: null } }); add(7.75, gate, 11, s * 14.5, -49);
  for (let i = 0; i < 9; i++) { const q = add(7.6 + i * 0.05, stakes, 3.1 + (i % 3) * 0.3, s * (7.2 + i * 2.05), -42.5 - Math.sin(i * 0.5) * 1.4 - (i > 5 ? (i - 5) * 0.8 : 0), { card: { maxPx: 300 }, yaw: -s * i * 0.04 }); q.wind = 0; }
}
const fort = add(6.5, keep, 25, 0, Z + 0.6, { card: { glow: hotMap(keep, (r, g, b) => g > 120 && g - r > 30), glowColor: '#7dffa6' } });
const tents = [[5, 5.6, -19, -37, 7.9], [6, 6.6, 18.5, -38, 8.05], [7, 5.2, -11.5, -51, 8.2], [5, 5, 10.8, -52, 8.3], [9, 5.6, -25, -46, 8.15], [6, 6, 26, -47, 8.35], [11, 3.3, 9.6, -36.4, 8.45], [10, 2, -8.8, -36, 8.3], [16, 2.9, -5, -50.5, 8.1], [16, 2.9, 5, -50.5, 8.12], [10, 2, 13, -44, 8.5]];
const fires = [];
for (const [n, h, x, z, t] of tents) { const im = cell('AtlasBolge1', n, 8, { skirt: true }); add(t, im, h, x, z, { yaw: x > 0 ? -0.12 : 0.12 }); fires.push([x + (n === 6 ? -0.5 : n === 10 || n === 16 ? 0 : -1.5), h * 0.3, z + 1.3, t]); }
for (const [x, y, z] of fires) H.lamp(x, y + 0.6, z, 1.5, 15);
H.lamp(0, 3, -47, 1.6, 22);

// ---------------------------------------------------------------- yaratıklar
const beasts = [];
/** Kükreyen kart: ön ayağını kaldırıp kafasını savurur. mouth: kükreme başlangıcı. */
function beast(no, h, x, z, when, roar, flip) {
  const im = cell('AtlasYaratik', no, 4, { flip }), card = art(im, h, { glow: hotMap(im), glowColor: '#ffa63a', glowIntensity: 0.9, maxPx: 512 });
  const g = new THREE.Group(); g.add(card); const q = put(g, x, z, { height: h }); q.when = when;
  beasts.push({ q, card, roar, side: flip ? -1 : 1, w: card.userData.card.width, ph: rnd() * 6.28 }); return q;
}
beast(1, 5, -7.6, -40.5, 8.75, 10.35, false); beast(1, 4.8, 8, -41, 8.85, 10.75, true);
beast(0, 2.9, -11.6, -36.8, 8.9, 10.1, false); beast(0, 2.7, -4.6, -36.6, 9.05, 10.55, false); beast(0, 2.9, 5, -36.2, 9.0, 10.25, true); beast(0, 2.8, 12.6, -37.4, 9.12, 10.9, true);
beast(2, 7.4, -13.4, -44, 8.95, 10.6, false); beast(2, 7.2, 14.2, -46.5, 9.1, 10.5, true);
beast(0, 2.8, -17.6, -33.4, 9.2, 10.7, false); beast(0, 2.9, 18.2, -33.8, 9.15, 10.4, true);

// ---------------------------------------------------------------- ufuk: dağlar boydan boya öteki yaratıkların kampı. Solda Kök, sağda Taş ailesi; geriye gittikçe küçülüp sıklaşır
const U3 = P2.rng(4242), horizon = [];
const peak = (w, h, seed) => { const q = P2.rng(seed), a = q() * 9, b = q() * 9, y = (x) => h * (0.74 + 0.15 * Math.sin(x * 0.055 + a) + 0.1 * Math.sin(x * 0.15 + b)) * (1 - 0.5 * Math.exp(-(((x - 1) / 17) ** 2))); // ortası alçak: kale güneşin önünde kalır
  const p = [[-w / 2, 0]]; for (let i = 0; i <= 120; i++) { const x = -w / 2 + w * i / 120; p.push([x, y(x) + (q() - 0.5) * 0.7]); } p.push([w / 2, 0]); return { y, outline: p.reverse() }; };
const proto = (atlas, no, cols, h, flip) => { const im = cell(atlas, no, cols, { skirt: atlas.startsWith('AtlasBolge'), flip }); return { h, n: art(im, h, { maxPx: 300, contact: 0, glow: hotMap(im, (r, g, b) => r > 185 && g > 80 && r - b > 70 || b > 190 && b - g > 50), glowColor: atlas === 'AtlasBolge2' ? '#b48aff' : '#ffa03c', glowIntensity: 1.6 }) }; };
const kin = { // k: kule, K: kale
  kok: { k: [proto('AtlasBolge2', 38, 8, 5.4)], K: [8, 1].map((n) => proto('AtlasYapi', n, 8, 9)) },
  tas: { k: [17, 18].map((n) => proto('AtlasBolge1', n, 8, 5.4)), K: [7, 2].map((n) => proto('AtlasYapi', n, 8, 9)) } };
// Elle dizilir, aralarında boş sırt kalır: yalnız kaleler, kuleler, yaratıklar ve yamaçta çam kümeleri; yerde ufak tefek yoktur. Binalar [x, tür, hangisi, yamaçtaki yeri], yaratıklar [x, no, boy].
const camps = [
  { z: -74.5, h: 18.5, seed: 21, c: ['#1c1a34', '#35213f'], k: 1, build: [[-67, 'K', 1], [-57, 'k', 0], [-26, 'K', 0], [-17.5, 'k', 0], [23.5, 'k', 0], [42, 'K', 0], [-44, 'k', 0, 0.8]], herd: [[-50, 5, 5.2], [-37, 6, 6.2], [-61.5, 4, 3], [18, 8, 3.2], [32, 9, 5], [51, 10, 6]],
    trees2: [[-63, 0.78, 6], [-52, 0.86, 5], [-41, 0.76, 7], [-31.5, 0.84, 5], [-21, 0.84, 4], [27.5, 0.86, 5], [37, 0.84, 5], [47, 0.82, 6]] },
  { z: -80.5, h: 25, seed: 34, c: ['#281d3b', '#4a2a48'], k: 0.78, build: [[-66, 'K', 0], [-56, 'k', 0], [-32, 'k', 0], [23, 'k', 1], [47, 'K', 1], [54, 'k', 0], [29, 'k', 0, 0.78], [44, 'k', 1, 0.8]], herd: [[-46, 7, 12], [-60.5, 5, 4.2], [35, 11, 11]],
    trees2: [[-71, 0.86, 5], [-53, 0.84, 6], [-38, 0.86, 5], [-27, 0.84, 6], [26, 0.84, 5], [40, 0.86, 6], [50, 0.82, 5]] },
  { z: -86.5, h: 32, seed: 55, c: ['#382541', '#66324a'], k: 0.56, build: [[-74, 'k', 0], [-57, 'K', 0], [-49, 'k', 0], [-38, 'K', 1], [-23, 'k', 0], [25, 'k', 0], [31, 'K', 1], [41, 'k', 1], [55, 'K', 0], [-30.5, 'K', 0, 0.82], [-25, 'k', 0, 0.74]], herd: [[-43.5, 6, 3.6], [47, 10, 3.6]],
    trees2: [[-64, 0.9, 6], [-52, 0.86, 7], [-35, 0.88, 7], [-28, 0.9, 5], [-21.5, 0.8, 6], [28, 0.88, 6], [37, 0.9, 6], [51, 0.9, 6]] }];
camps.forEach(({ z, h, seed, c, k, build, herd, trees2 }, row) => {
  const m = peak(200, h, seed), q = H.popup(m.outline, paintRidge(c[0], c[1], '#c87a6a'), { x: 0, z, yaw: 0, res: 0.4 }); q.when = 5.5 + row * 0.22; q.wind = 0; horizon.push(q);
  const foot = (x, w) => Math.min(m.y(x - w * 0.36), m.y(x), m.y(x + w * 0.36)) - 0.45 * k; // yokuşta alçak ayağa göre oturur, kalanını sırt örter
  for (const [x, kind, n, lv] of build) { const p = kin[x < 0 ? 'kok' : 'tas'][kind][n], e = put(copy(p.n), x, lv ? z + 0.2 : z - 0.35, { height: p.h * k, scale: k, y: lv ? m.y(x) * lv : foot(x, p.n.userData.card.width * k), yaw: 0 }); e.when = 6.5 + row * 0.4 + Math.abs(x) * 0.022; e.wind = 0; horizon.push(e); }
  const pines = (x0, lv, n) => { for (let i = 0; i < n; i++) { const x = x0 + (i - (n - 1) / 2) * 1.5 * k + (U3() - 0.5) * k, p = treeArt[i % 4], sc = k * (0.42 + 0.26 * U3()), e = put(copy(p), x, z + 0.3 + (i % 3) * 0.12, { height: p.h * sc, scale: sc, y: m.y(x) * lv - (i % 3) * 0.35 * k, yaw: 0 }); e.when = 6 + row * 0.3 + Math.abs(x) * 0.018; e.wind = 0; horizon.push(e); } };
  for (const [x, lv, n] of trees2) pines(x, lv, n + 2); // dağın yamacındaki çam kümeleri
  // korular arasındaki boş yamaçlar: sırtın altında üç sıra; yamaçtaki yapıların önü açık kalır
  [0.84, 0.74, 0.64].forEach((lv, tier) => { for (let x = -80 + tier * 2; x < 64; x += (5.2 + 2.6 * U3()) * k ** 0.6) {
    if (Math.abs(x) < 13 || U3() < 0.16 || build.some(([bx, , , bl]) => bl && Math.abs(bx - x) < 5 * k) || trees2.some(([tx, tl]) => Math.abs(tx - x) < 3.4 * k && Math.abs(tl - lv) < 0.06)) continue;
    pines(x, lv - 0.03 * U3(), 3 + Math.floor(U3() * 3));
  } });
  for (const [x, no, hh] of herd) {
    const flip = x > 0, im = cell('AtlasYaratik', no, 4, { flip }), card = art(im, hh, { glow: hotMap(im), glowColor: '#ffa63a', glowIntensity: 1.3, maxPx: hh > 8 ? 700 : 320, contact: 0 }), g = new THREE.Group(); g.add(card);
    const e = put(g, x, z - 0.3, { height: hh, y: foot(x, card.userData.card.width) }); e.when = 7.9 + row * 0.5 + Math.abs(x) * 0.008; beasts.push({ q: e, card, roar: 11.9 + Math.abs(x) * 0.012, side: flip ? -1 : 1, w: card.userData.card.width, ph: U3() * 6.28 });
  }
});

// Boss üç parçalı kâğıt kukladır: gövde, sopalı kol, boynuzlu kafa. Kükrerken kol kalkar, kafa geri savrulur.
const S = 512, bossH = 11.5;
const HEAD = [[166, 60], [196, 12], [256, 6], [306, 40], [330, 66], [342, 10], [386, 6], [418, 54], [418, 176], [384, 176], [366, 128], [358, 150], [352, 172], [334, 166], [318, 132], [300, 128], [262, 106], [236, 94], [236, 130], [196, 134], [168, 150]];
const ARM = [[148, 240], [160, 196], [196, 196], [210, 236], [202, 284], [199, 322], [184, 354], [172, 416], [152, 492], [90, 486], [90, 424], [128, 368], [148, 332]];
const poly = (g, p) => { g.beginPath(); p.forEach(([x, y], i) => (i ? g.lineTo(x, y) : g.moveTo(x, y))); g.closePath(); };
const only = (p) => (g) => { g.globalCompositeOperation = 'destination-in'; poly(g, p); g.fill(); g.globalCompositeOperation = 'source-over'; };
const bossBox = [84, 0, 424, 492], bw = bossBox[2] - bossBox[0], bh = bossBox[3] - bossBox[1], U = bossH / bh;
const part = (cut, glow = true) => { const im = cell('AtlasYaratik', 3, 4, { box: bossBox, cut }); return art(im, bossH, { maxPx: 1024, contact: 0, ...(glow ? { glow: hotMap(im), glowColor: '#ff9a2e', glowIntensity: 1 } : {}) }); };
const bodyCard = part((g) => {
  g.globalCompositeOperation = 'destination-out'; poly(g, HEAD); g.fill(); poly(g, ARM); g.fill(); g.globalCompositeOperation = 'destination-over';
  g.fillStyle = '#33211b'; g.beginPath(); g.ellipse(268, 142, 74, 52, 0.25, 0, 7); g.fill(); g.beginPath(); g.ellipse(204, 220, 20, 30, 0.2, 0, 7); g.fill(); g.globalCompositeOperation = 'source-over';
});
const pivoted = (card, px, py, z) => { const g = new THREE.Group(), x = (px - bossBox[0] - bw / 2) * U, y = (bossBox[3] - py) * U; g.position.set(x, y, z); card.position.set(-x, -y, 0); g.add(card); return g; };
const head = pivoted(part(only(HEAD)), 322, 150, 0.34), arm = pivoted(part(only(ARM)), 186, 212, 0.2), bossGroup = new THREE.Group();
// çene: kafanın arkasındaki kemik parça, kükrerken aşağı açılır. Önündeki koyu parça ağzın içidir.
const local = (p) => { const s = new THREE.Shape(); p.forEach(([x, y], i) => s[i ? 'lineTo' : 'moveTo']((x - 322) * U, (150 - y) * U)); return new THREE.ShapeGeometry(s); };
const mouth = new THREE.Mesh(local([[322, 122], [348, 160], [336, 172], [318, 166], [312, 146]]), new THREE.MeshBasicMaterial({ color: '#4a0f08', side: THREE.DoubleSide }));
const snout = part(only([[322, 118], [340, 112], [354, 124], [352, 172], [334, 166]])), jaw = new THREE.Group(), jx = (326 - 322) * U, jy = (150 - 122) * U;
snout.position.set(-(326 - bossBox[0] - bw / 2) * U, -(bossBox[3] - 122) * U, 0); jaw.position.set(jx, jy, -0.06); mouth.position.z = -0.03; jaw.scale.set(0.86, 0.9, 1); jaw.add(snout); head.add(mouth, jaw);
bossGroup.add(bodyCard, head, arm);
const boss = put(bossGroup, -1.8, -44.5, { height: bossH }); boss.when = 9.25;
const bossLit = [bodyCard, snout, head.children[0], arm.children[0]];

// ---------------------------------------------------------------- tepe ve sekiz karakter (arkadan)
const HX = -9.6, crest = (x) => 7.1 + 0.28 * Math.sin(x * 0.33 + 1) + 0.12 * Math.sin(x * 0.9) - Math.max(0, Math.abs(x) - 11) ** 2 * 0.011;
const sail = (w, f, seed) => { const s = P2.rng(seed), p = [[-w / 2, 0], [w / 2, 0]]; for (let i = 0; i <= 160; i++) { const x = w / 2 - w * i / 160; p.push([x, Math.max(0.3, f(x) + (s() - 0.5) * 0.09)]); } return p; };
const paintSail = (c, c2) => (P) => { P.fill(c); P.gradient(P2.shade(c, -0.35), c2); P.marks('leaf', { color: '#8d9a6c', alpha: 0.3, size: 0.045, density: 0.7 }); P.marks('dab', { color: '#1d2430', alpha: 0.3, size: 0.06, density: 0.7 }); };
const sails = [[30.45, 74, crest, '#3f4b46', '#66705a'], [33.6, 78, (x) => 5.2 + 0.6 * Math.sin(x * 0.19 + 2) + 0.2 * Math.sin(x * 0.7), '#333f42', '#515e52'], [37.4, 84, (x) => 3.5 + 0.7 * Math.sin(x * 0.16 + 4), '#28333a', '#3d4a48']]
  .map(([z, w, f, a, b], i) => { const q = H.popup(sail(w, f, 31 + i), paintSail(a, b), { x: HX, z, yaw: 0, level: true, res: 0.7 }); q.when = 7; q.wind = 0; return q; });
const heroes = [];
// [atlas, ilk arka bekleme karesi, kare sayısı, döngüdeki tur sayısı]
const cast = [['AtlasAvci', 14, 7, 10], ['AtlasKoruyucu', 16, 8, 9], ['AtlasSuikastci', 16, 8, 11], ['AtlasSavasci', 36, 6, 11], ['AtlasBuyucu', 16, 8, 10], ['AtlasDavulcu', 16, 8, 11], ['AtlasSimyaci', 16, 8, 9], ['AtlasUsta', 16, 8, 10]];
cast.forEach(([atlas, f0, n, turns], i) => {
  const g = new THREE.Group(), frames = []; const x = (i - 3.5) * 2.45 + [0, 0.1, 0, 0.05, -0.05, 0, 0.05, 0][i], hh = 4.55;
  for (let k = 0; k < n; k++) { const im = cell(atlas, f0 + k, 16, { box: [20, 14, 236, 248] }), c = thin(art(im, hh, { rim: 0.05, contact: 0, maxPx: 256, tooth: 0.3 })); c.visible = k === 0; g.add(c); frames.push(c); }
  const q = put(g, HX + x, 30 + (i % 2 ? 0.0 : 0.22), { height: hh, y: crest(x) - 0.13 }); q.when = 7; q.wind = 0; heroes.push({ q, frames, turns, ph: i * 0.37, x });
});
// tepenin otları
const tuft = thin(art(cell('AtlasNesne', 23, 8, { tint: 'rgba(60,60,60,.35)' }), 1.1, { maxPx: 300 }));
for (let i = 0; i < 46; i++) { const k = i % 2, x = R(-34, 34), q = put(copy(tuft), HX + x, k ? 30.7 : 33.9, { y: (k ? crest(x) : 5.2 + 0.6 * Math.sin(x * 0.19 + 2)) - 0.35, scale: R(0.55, 1.1), height: 1, wind: 1.6 }); q.when = 7; }
H.lamp(HX - 6, crest(0) + 5, 37, 2.6, 26); H.lamp(HX + 7, crest(0) + 5, 37, 2.6, 26);
for (const [x, y, z] of lanterns) H.lamp(x, y, z, 2.2, 15);

// ---------------------------------------------------------------- korlar ve yapraklar: LOOP'a bölünen sürelerle döner
const motes = [];
{
  const geo = new THREE.PlaneGeometry(0.13, 0.13), hot = ['#ffb04a', '#ff8a30', '#ffd27a'].map((c) => new THREE.MeshBasicMaterial({ color: new THREE.Color(c).multiplyScalar(1.7), side: THREE.DoubleSide }));
  const ls = new THREE.Shape(); ls.moveTo(-0.15, 0); ls.quadraticCurveTo(0, 0.1, 0.16, 0); ls.quadraticCurveTo(0, -0.1, -0.15, 0); const leaf = new THREE.ShapeGeometry(ls), dry = ['#a1552f', '#7d4a33', '#8c7a3e'].map((c) => new THREE.MeshLambertMaterial({ color: c, side: THREE.DoubleSide }));
  const make = (n, fn) => { for (let i = 0; i < n; i++) { const o = fn(i); H.scene.add(o.m); motes.push(o); } };
  make(90, (i) => { const f = fires[i % fires.length]; return { m: new THREE.Mesh(geo, hot[i % 3]), from: f[3] + 0.5, x: f[0], y: f[1], z: f[2], up: R(5, 11), dx: R(-1.5, 3.5), dz: R(-1, 1), per: LOOP / Math.floor(R(3, 6)), ph: rnd(), wob: R(0.2, 0.8), hot: 1 }; });
  make(46, (i) => ({ m: new THREE.Mesh(geo, hot[i % 3]), from: 14, x: HX + R(-19, 20), y: R(3, 8), z: R(26, 46), up: R(4, 9), dx: R(1, 5), dz: R(-2, 2), per: LOOP / Math.floor(R(1, 3)), ph: rnd(), wob: R(0.3, 1), hot: 0.75 }));
  make(40, (i) => ({ m: new THREE.Mesh(leaf, dry[i % 3]), from: 0, x: R(-16, 10), y: R(7, 11), z: R(-32, -8), up: -R(6, 10), dx: R(2, 6), dz: R(-1, 2), per: LOOP / Math.floor(R(1, 3)), ph: rnd(), wob: R(0.5, 1.4), leaf: 1 }));
}

// ---------------------------------------------------------------- zaman çizgisi
const ROAR = 11.75, ROAR_END = 13.5;
const all = [...props, ...trees, ...scrub, ...ridges, ...horizon, ...builds, ...beasts.map((b) => b.q), boss, ...sails, ...heroes.map((h) => h.q), ...H.hinges.filter((h) => h.wind === 1.6)];
for (const h of all) H.cue(perde(Math.max(0.05, h.when)), () => H.fold(h));
for (const h of all) { h.size0 = h.group.scale.clone(); h.born = Math.max(0.05, h.when); }
const TAU = Math.PI * 2, per = (t, k, ph) => Math.sin(TAU * k * t / LOOP + ph);
const roarAt = (t, a, b) => ease(a, a + 0.28, t) * (1 - ease(b - 0.55, b, t));
H.onStep((ekran) => {
  const t = sahne(ekran);
  for (const h of all) { h.group.visible = t >= h.born - 0.001; if (t < h.born + 0.4) h.group.scale.copy(h.size0).multiplyScalar(0.25 + 0.75 * ease(h.born, h.born + 0.22, t)); }
  const k = ease(5.2, 9, t); H.mixMood('night', 'ember', k);
  sky(t, roarAt(t, ROAR, ROAR_END));
  H.lampLights.forEach((P, i) => { const on = i < fires.length ? ease(fires[i][3], fires[i][3] + 0.5, t) : i === fires.length ? ease(9.3, 10, t) + roarAt(t, ROAR, ROAR_END) * 1.5 : i < fires.length + 3 ? ease(13.5, 16, t) : ease(lanterns[i - fires.length - 3][3] + 0.25, lanterns[i - fires.length - 3][3] + 0.7, t); P.intensity *= on * (1 + 0.14 * per(t, 7 + i % 4, i) + 0.1 * per(t, 17 + i % 5, i * 2.1)); });
  // kükremenin dalgası ağaçları geriye yatırır
  const wave = (h) => { const d = Math.hypot(h.x, h.z + 44), q = t - ROAR - 0.15 - d / 42; return q > 0 && t < 18 ? Math.exp(-q * 1.5) * Math.sin(Math.min(q * 7, 40)) * 0.3 * clamp(1.25 - d / 75) : 0; };
  for (const h of H.hinges) if (h.wind) h.sway = h.wind * (0.018 * per(t, 2, h.x * 0.17 + h.z * 0.11) + 0.010 * per(t, 5, h.x * 0.4 - h.z * 0.23)) - (h.z > -44 ? -1 : 1) * wave(h);
  for (const b of beasts) {
    const q = roarAt(t, b.roar, b.roar + 1.15) + 0.75 * roarAt(t, 12.1, 13.4), idle = 0.02 * per(t, 8, b.ph), c = b.card, a = b.side * (0.3 * q + idle), w = b.w * 0.36 * b.side;
    c.rotation.z = a; c.position.set(-w + Math.cos(a) * w, Math.sin(a) * w * 1 + 0.02, 0); c.rotation.z += 0.03 * q * Math.sin(t * 46 + b.ph);
    c.userData.setGlow(0.7 + 0.25 * per(t, 6, b.ph) + 2 * q);
  }
  const wind = ease(ROAR - 0.75, ROAR - 0.1, t) * (1 - ease(ROAR - 0.05, ROAR + 0.18, t)), r = roarAt(t, ROAR, ROAR_END), tr = Math.sin(t * 52) * 0.018 * r;
  head.rotation.z = 0.025 * per(t, 4, 0) - 0.2 * wind + 0.42 * r + tr; arm.rotation.z = 0.03 * per(t, 4, 1.2) + 0.12 * wind - 0.95 * r + tr;
  jaw.visible = r > 0.03; jaw.rotation.z = -0.95 * r + Math.sin(t * 47) * 0.05 * r; mouth.visible = r > 0.05; mouth.scale.set(1, 0.2 + 0.8 * r, 1);
  bossGroup.rotation.x = 0.07 * wind - 0.09 * r; bossLit.forEach((c) => c.userData.setGlow(0.75 + 0.2 * per(t, 6, 1) + 2.6 * r));
  for (const h of heroes) { const n = h.frames.length, f = Math.floor((((t - FILM) / LOOP * h.turns + h.ph) % 1 + 1) % 1 * n); h.frames.forEach((c, i) => { c.visible = i === f; }); }
  for (const o of motes) {
    const u = ((t / o.per + o.ph) % 1 + 1) % 1, s = Math.sin(Math.PI * u) * clamp((t - o.from) * 1.2) * (o.hot === 0.75 ? 1 : 1); o.m.visible = s > 0.03 && (!o.leaf || t < 9.4);
    o.m.position.set(o.x + o.dx * u + Math.sin(u * 9 + o.ph * 6) * o.wob, o.y + o.up * u, o.z + o.dz * u); o.m.scale.setScalar(Math.max(0.01, Math.min(1, s * 1.6))); o.m.rotation.set(u * 9 + o.ph * 5, u * 7, u * 5);
  }
});

// ---------------------------------------------------------------- kamera: tek çekim
const KEYS = [ // t, konum, bakılan yer, odak bandı
  [0, [-0.9, 3.9, 2], [0.1, 3.3, -17], 0.75], [2.4, [-0.5, 4.7, 4.6], [0.1, 3.8, -19], 0.8], [5.4, [0, 9.4, 12.5], [0, 5.6, -30], 1], [8.5, [-0.4, 14, 23], [0, 9, -52], 1.2], [9.5, [0, 13.2, 20], [0.1, 8.6, -51], 1.2],
  [11.4, [0.2, 7.6, -11.5], [-0.9, 6.4, -46], 0.9], [13.3, [-0.2, 7.4, -14.5], [-0.9, 6.9, -46], 0.9], [15.9, [-9.5, 19.5, 52], [-7.5, 10, -12], 1.2], [18.3, [-13.6, 12.6, 69], [-13.2, 10.9, 30], 1], [FILM, [-13.2, 11.6, 64.5], [-13.2, 11.0, 30], 1]];
function pchip(ts, ys) { // tekdüze kübik: hedefi aşmaz, durduğu yerde durur
  const n = ts.length, d = [], m = []; for (let i = 0; i < n - 1; i++) d.push((ys[i + 1] - ys[i]) / (ts[i + 1] - ts[i]));
  for (let i = 0; i < n; i++) m.push(i === 0 || i === n - 1 ? 0 : d[i - 1] * d[i] <= 0 ? 0 : 2 * d[i - 1] * d[i] / (d[i - 1] + d[i]));
  return (t) => { if (t <= ts[0]) return ys[0]; if (t >= ts[n - 1]) return ys[n - 1]; let i = 0; while (t > ts[i + 1]) i++; const h = ts[i + 1] - ts[i], s = (t - ts[i]) / h, s2 = s * s, s3 = s2 * s; return (2 * s3 - 3 * s2 + 1) * ys[i] + (s3 - 2 * s2 + s) * h * m[i] + (-2 * s3 + 3 * s2) * ys[i + 1] + (s3 - s2) * h * m[i + 1]; };
}
const T = KEYS.map((k) => k[0]), track = (get) => pchip(T, KEYS.map(get)), px = [0, 1, 2].map((i) => track((k) => k[1][i])), tx = [0, 1, 2].map((i) => track((k) => k[2][i])), band = track((k) => k[3]);
H.setCameraController((ekran, dt, ctx) => {
  const t = sahne(ekran);
  const L = Math.max(0, t - FILM), a = 1 - Math.cos(TAU * L / LOOP), b = Math.sin(TAU * L / LOOP) ** 2, r = roarAt(t, ROAR, ROAR_END + 0.1), sh = 0.16 * r + 0.05 * roarAt(t, 10.3, 11.6);
  ctx.camera.position.set(px[0](t) + 0.35 * b + Math.sin(t * 61) * sh, px[1](t) + 0.12 * a + Math.sin(t * 73 + 1) * sh, px[2](t) - 0.55 * a);
  ctx.target.set(tx[0](t) + Math.sin(t * 57 + 2) * sh * 0.8, tx[1](t) + Math.cos(t * 67) * sh * 0.8, tx[2](t)); ctx.camera.lookAt(ctx.target);
  ctx.setFocus?.(tx[0](t), tx[1](t), tx[2](t)); ctx.post.o.focusBand = band(t); ctx.post.o.hazeSky = 0.3 - 0.1 * ease(5, 6.5, t) + 0.32 * ease(6.8, 9.2, t); ctx.post.o.skyBlur = 0.1 + 0.4 * ease(6.8, 9.2, t) + 0.3 * ease(14, 18, t); ctx.fitShadow(ctx.lights, new THREE.Vector3(tx[0](t), 0, Math.min(18, tx[2](t) + 8)));
});
H.start();

// ---------------------------------------------------------------- çekim: cek.mjs kareleri buradan ister
const Q = new URLSearchParams(location.search), FPS = 30, api = window.__papercraft, say = (m) => fetch('/log', { method: 'POST', body: String(m) });
addEventListener('error', (e) => say('HATA ' + e.message + ' ' + e.lineno)); addEventListener('unhandledrejection', (e) => say('HATA ' + (e.reason?.stack || e.reason)));
const shoot = async (name, type, q) => { const blob = await new Promise((ok) => H.renderer.domElement.toBlob(ok, type, q)); await fetch('/kare?ad=' + name, { method: 'POST', body: blob }); };
if (Q.has('cek')) {
  await say(`kuruldu ${api.buildMs} ms, kart ${H.hinges.length}, agac ${trees.length}, hayat ${motes.length}`); api.restart(); let t = 0;
  if (Q.has('an')) for (const s of Q.get('an').split(',').map(Number)) { const n = Math.round((s - t) * FPS); for (let i = 0; i < n; i++) api.step(1 / FPS); t += n / FPS; await shoot('an_' + s.toFixed(1), 'image/png'); }
  else {
    const a = Number(Q.get('bas') || 0), b = Number(Q.get('son') || PERDE + LOOP); let n = 0; const t0 = performance.now();
    for (let f = 1; f <= Math.round(b * FPS); f++) { api.step(1 / FPS); if (f <= Math.round(a * FPS)) continue; await shoot('film', 'image/jpeg', 0.97); if (++n % 60 === 0) await say(`${(f / FPS).toFixed(0)} sn, ${(n / (performance.now() - t0) * 1000).toFixed(1)} kare/sn`); }
    if (Q.has('ses')) { const w = await api.renderAudio(b, {}); if (w.paperWavB64) await fetch('/ses', { method: 'POST', body: w.paperWavB64 }); }
  }
  await fetch('/bitti', { method: 'POST' });
}
