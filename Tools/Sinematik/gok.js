// Gökyüzü: gece (yıldızlar, ay) ve onun üstüne kat kat açılan kor kızılı şafak. Güneş dağların ardından yükselir; her
// katı ayrı bir kâğıttır: ışık hüzmeleri, katlanmış ışın kâğıtları, alev dilimli çelenk ve mürekkep taramalı yüz.
// Güneş on iki dilimlidir ve menü döngüsünde tam bir dilim döner, bu yüzden döngünün başı ile sonu birbirine oturur.
import * as THREE from 'three';
import * as P2 from 'papercraft/lib/paperkit-2d.js';
import { FILM, LOOP } from './zaman.js';

const TAU = Math.PI * 2, clamp = (v) => Math.min(1, Math.max(0, v)), ease = (a, b, t) => { const k = clamp((t - a) / (b - a)); return k * k * (3 - 2 * k); };
const out = (a, b, t) => 1 - (1 - clamp((t - a) / (b - a))) ** 3, per = (t, k, ph) => Math.sin(TAU * k * t / LOOP + ph);
const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
const FOLD = 12, SUN_X = 0, SUN_Y = 19; // güneşin dilim sayısı ve durduğu yer

export function buildSky(H) {
  const s = P2.rng(5), R = (a, b) => a + (b - a) * s(); let order = -100;
  const grainOn = (g, w, h, k = 0.3) => { g.save(); g.setTransform(1, 0, 0, 1, 0, 0); g.globalCompositeOperation = 'source-atop'; g.globalAlpha = k; const t = canvas(w, h), q = t.getContext('2d'); q.fillStyle = q.createPattern(H.paper.sheet, 'repeat'); q.fillRect(0, 0, w, h); g.globalCompositeOperation = 'multiply'; const keep = canvas(w, h); keep.getContext('2d').drawImage(g.canvas, 0, 0); g.drawImage(t, 0, 0); g.globalAlpha = 1; g.globalCompositeOperation = 'destination-in'; g.drawImage(keep, 0, 0); g.restore(); };
  const tex = (c) => { const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t; };
  const add = (geo, mat, x, y, z, parent = H.scene) => { const m = new THREE.Mesh(geo, new THREE.MeshBasicMaterial({ transparent: true, depthWrite: false, ...mat })); m.position.set(x, y, z); m.renderOrder = order++; m.frustumCulled = false; parent.add(m); return m; };
  const card = (c, w, h, x, y, z, parent, o = {}) => add(new THREE.PlaneGeometry(w, h), { map: tex(c), ...o }, x, y, z, parent);

  // ---- gece
  {
    const W = 2400, K = 900, n = canvas(W, K), q = n.getContext('2d');
    ['#0c1433', '#121d45', '#1a2a5a', '#23376c', '#30487f'].forEach((col, i) => {
      const y = i ? 190 + i * 120 : -20, a = s() * 9, b = s() * 9; q.save(); q.shadowColor = 'rgba(2,4,18,.7)'; q.shadowBlur = 20; q.shadowOffsetY = -8; q.fillStyle = col; q.beginPath(); q.moveTo(-20, K + 20);
      for (let x = -20; x <= W + 20; x += 6) q.lineTo(x, y + Math.sin(x * 0.004 + a) * 30 + Math.sin(x * 0.012 + b) * 11 + (s() - 0.5) * 5); q.lineTo(W + 20, K + 20); q.fill(); q.restore();
      if (i < 3) for (let k = 0; k < [170, 60, 30][i]; k++) { const x = s() * W, yy = y + 30 + s() * (i ? 110 : 330), r = 0.8 + s() * s() * 3.2; q.fillStyle = `rgba(222,230,255,${(0.35 + 0.6 * s()).toFixed(2)})`; q.beginPath(); for (let j = 0; j < 8; j++) { const a2 = j / 8 * TAU, rr = j % 2 ? r * 0.42 : r * 1.5; q.lineTo(x + Math.cos(a2) * rr, yy + Math.sin(a2) * rr); } q.fill(); }
    });
    grainOn(q, W, K, 0.2); card(n, 250, 94, 0, 30, -94.9);
  }
  const moon = (() => {
    const N = 1024, c = canvas(N, N), g = c.getContext('2d'), m = N / 2, halo = g.createRadialGradient(m, m, 190, m, m, m);
    for (let i = 0; i <= 10; i++) halo.addColorStop(i / 10, `rgba(170,196,255,${(0.36 * (1 - i / 10) ** 2.4).toFixed(3)})`); g.fillStyle = halo; g.fillRect(0, 0, N, N);
    const disc = (r, col, dx = 0, dy = 0) => { g.fillStyle = col; g.beginPath(); for (let i = 0; i < 260; i++) { const a = i / 260 * TAU, q = r + Math.sin(a * 5 + r) * 1.5 + (s() - 0.5) * 2.4; g.lineTo(m + dx + Math.cos(a) * q, m + dy + Math.sin(a) * q); } g.fill(); };
    g.save(); g.shadowColor = 'rgba(4,8,30,.55)'; g.shadowBlur = 20; disc(196, '#aebbdc'); disc(184, '#dfe7f8', -3, -3); g.restore();
    for (const [x, y, r] of [[-74, -62, 38], [62, 48, 54], [84, -84, 22], [-44, 92, 26], [-112, 30, 16], [14, -18, 14], [20, 126, 15]]) { g.fillStyle = '#b9c5e2'; g.beginPath(); g.arc(m + x, m + y, r, 0, 7); g.fill(); g.fillStyle = '#cad5ec'; g.beginPath(); g.arc(m + x + r * 0.16, m + y + r * 0.16, r * 0.8, 0, 7); g.fill(); g.strokeStyle = 'rgba(62,76,122,.5)'; g.lineWidth = 2.4; for (let k = 0; k < 4; k++) { g.beginPath(); g.arc(m + x, m + y, r * (0.93 - k * 0.13), 3.3 + k * 0.12, 4.9 - k * 0.12); g.stroke(); } }
    g.strokeStyle = 'rgba(62,76,122,.34)'; g.lineWidth = 2; for (let k = 0; k < 9; k++) { g.beginPath(); g.arc(m, m, 180 - k * 6, 0.25 + k * 0.05, 1.5 - k * 0.06); g.stroke(); }
    return card(c, 40, 40, 8, 20.5, -94.8);
  })();

  // ---- şafağın kâğıt kabukları: güneşin çevresinde içten dışa açılır
  const dawn = new THREE.Group(); dawn.position.set(SUN_X, 0, 0); H.scene.add(dawn);
  const grain = (() => { const c = canvas(512, 512), g = c.getContext('2d'); g.fillStyle = '#fff'; g.fillRect(0, 0, 512, 512); g.globalCompositeOperation = 'multiply'; g.globalAlpha = 0.32; g.fillStyle = g.createPattern(H.paper.sheet, 'repeat'); g.fillRect(0, 0, 512, 512); const t = tex(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; return t; })();
  const shells = [[150, '#0c0a1e'], [64, '#150e2a'], [53, '#241133'], [44, '#3a1436'], [36.5, '#4c1630'], [30, '#631b2b'], [24.4, '#7c2422']].map(([r, col], i) => {
    const N = 720, a = s() * 9, b = s() * 9, rim = []; for (let k = 0; k < N; k++) { const q = k / N * TAU; rim.push(r * (1 + 0.022 * Math.sin(q * 5 + a) + 0.012 * Math.sin(q * 11 + b) + 0.0035 * Math.sin(q * 37 + a)) + (s() - 0.5) * 0.16); }
    const ring = (f0, c0, f1, c1) => { // iki kenar arasındaki şerit: [yarıçap işlevi, renk ve saydamlık]
      const p = [], c = [], uv = [], ix = [], A = new THREE.Color(c0[0]), B = new THREE.Color(c1[0]);
      for (let k = 0; k <= N; k++) { const q = k / N * TAU, m = rim[k % N]; for (const [f, C, al] of [[f0, A, c0[1]], [f1, B, c1[1]]]) { const v = f(m), x = Math.cos(q) * v * 1.45, y = Math.sin(q) * v; p.push(x, y, 0); c.push(C.r, C.g, C.b, al); uv.push(x / 15, y / 15); } if (k < N) ix.push(k * 2, k * 2 + 1, k * 2 + 2, k * 2 + 1, k * 2 + 3, k * 2 + 2); }
      const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(c, 4)); g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); g.setIndex(ix); return g;
    };
    const G = new THREE.Group(); G.position.set(0, SUN_Y, -94.6 + i * 0.05); dawn.add(G); const light = '#' + new THREE.Color(col).lerp(new THREE.Color('#ff9a6a'), 0.22).getHexString();
    add(ring((m) => m - 0.1, ['#06030f', 0.6], (m) => m + 3.4, ['#06030f', 0]), { vertexColors: true, side: 2 }, 0, 0.25, 0, G);
    add(ring(() => 0, [col, 1], (m) => m, [col, 1]), { vertexColors: true, map: grain, side: 2 }, 0, 0, 0, G); add(ring((m) => m - 0.3, [light, 0.95], (m) => m, [light, 0.95]), { vertexColors: true, map: grain, side: 2 }, 0, 0, 0, G);
    return { G, when: 5 + (6 - i) * 0.17 };
  });

  // ---- güneş
  const sun = new THREE.Group(); sun.position.set(SUN_X, SUN_Y, -94.1); H.scene.add(sun);
  const SIZE = 60, N = 2048, U = N / SIZE, mid = N / 2; // tuval 60 birim: 34 piksel = 1 birim
  const sheet = (draw) => { const c = canvas(N, N), g = c.getContext('2d'); g.translate(mid, mid); g.lineCap = g.lineJoin = 'round'; draw(g); return c; };
  const sectors = (g, n, fn) => { for (let i = 0; i < n; i++) { g.save(); g.rotate(i / n * TAU); fn(g, i); g.restore(); } };
  const shadow = (g, blur, a, col = '60,8,6') => { g.shadowColor = `rgba(${col},${a})`; g.shadowBlur = blur; };
  const INK = 'rgba(48,8,8,';
  const glow = (() => { const c = canvas(512, 512), g = c.getContext('2d'), q = g.createRadialGradient(256, 256, 60, 256, 256, 256); for (let i = 0; i <= 12; i++) q.addColorStop(i / 12, `rgba(255,96,32,${(0.3 * (1 - i / 12) ** 2).toFixed(3)})`); g.fillStyle = q; g.fillRect(0, 0, 512, 512); return card(c, 104, 104, 0, 0, 0, sun, { blending: THREE.AdditiveBlending }); })();
  const beams = (() => { // kabukların üstünden geçen ışık hüzmeleri
    const p = [], c = [], ix = []; for (let i = 0; i < FOLD; i++) for (const [off, w, al] of [[0, 0.085, 0.085], [0.5, 0.045, 0.05]]) { const a = (i + off) / FOLD * TAU, k = p.length / 3; for (const [r, d, v] of [[14, -0.5, al], [14, 0.5, al], [86, -1, 0], [86, 1, 0]]) { p.push(Math.cos(a + d * w) * r, Math.sin(a + d * w) * r, 0); c.push(1, 0.62, 0.3, v); } ix.push(k, k + 2, k + 1, k + 1, k + 2, k + 3); }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(c, 4)); g.setIndex(ix); return add(g, { vertexColors: true, blending: THREE.AdditiveBlending, side: 2 }, 0, 0, 0, sun);
  })();
  /** Ortasından katlanmış ışın kâğıdı: bir yüzü aydınlık, öteki gölgede ve taramalı. bend: alev gibi kıvrılır. */
  const ray = (g, r0, r1, w, bend, lightCol, darkCol, hatch) => {
    const P = (u, side) => { const r = r0 + (r1 - r0) * u, hw = w * (1 - u) ** (bend ? 0.8 : 1) * (bend ? 1 + 0.35 * Math.sin(u * Math.PI) : 1), x = bend * Math.sin(u * Math.PI * 1.5) * (0.35 + u) + side * hw; return [x * U, -r * U]; };
    const half = (side) => { g.beginPath(); for (let i = 0; i <= 24; i++) g.lineTo(...P(i / 24, side)); for (let i = 24; i >= 0; i--) g.lineTo(...P(i / 24, 0)); g.closePath(); };
    g.save(); shadow(g, 26, 0.6); g.fillStyle = darkCol; g.beginPath(); for (let i = 0; i <= 24; i++) g.lineTo(...P(i / 24, -1)); for (let i = 24; i >= 0; i--) g.lineTo(...P(i / 24, 1)); g.fill(); g.restore();
    g.fillStyle = lightCol; half(-1); g.fill(); g.fillStyle = darkCol; half(1); g.fill();
    g.strokeStyle = INK + '.55)'; for (let i = 1; i < hatch; i++) { const u = i / hatch * 0.86, a = P(u, 0.12), b = P(Math.max(0, u - 0.05), 0.5 + 0.38 * Math.abs(Math.sin(i * 2.3))); g.lineWidth = 2.6 * (1 - u * 0.5); g.beginPath(); g.moveTo(...a); g.lineTo(...b); g.stroke(); }
    g.lineWidth = 1.8; g.strokeStyle = INK + '.3)'; for (let i = 1; i < hatch * 0.6; i++) { const u = i / hatch * 0.7; g.beginPath(); g.moveTo(...P(u, -0.92)); g.lineTo(...P(u + 0.03, -0.55)); g.stroke(); }
    g.strokeStyle = INK + '.7)'; g.lineWidth = 3; g.beginPath(); for (let i = 0; i <= 24; i++) g.lineTo(...P(i / 24, 0)); g.stroke();
    g.strokeStyle = 'rgba(255,186,110,.8)'; g.lineWidth = 3; g.beginPath(); for (let i = 0; i <= 24; i++) g.lineTo(...P(i / 24, -1)); g.stroke(); g.strokeStyle = INK + '.75)'; g.beginPath(); for (let i = 0; i <= 24; i++) g.lineTo(...P(i / 24, 1)); g.stroke();
  };
  const paper = (c) => { grainOn(c.getContext('2d'), N, N, 0.26); return c; };
  const outer = card(paper(sheet((g) => { sectors(g, FOLD, (q) => { q.rotate(Math.PI / FOLD); ray(q, 15, 24.6, 2.1, 0, '#c2481f', '#701a16', 16); }); sectors(g, FOLD, (q) => ray(q, 15, 28.6, 2.5, 1.15, '#de6522', '#8a2317', 26)); })), SIZE, SIZE, 0, 0, 0, sun);
  const inner = card(paper(sheet((g) => { sectors(g, FOLD * 2, (q) => ray(q, 14.5, 20.3, 1.75, 0, '#f0912f', '#a8381a', 10)); })), SIZE, SIZE, 0, 0, 0, sun);
  const crown = card(paper(sheet((g) => { // delikli çember: arasından koyu kâğıt görünür
    g.save(); shadow(g, 24, 0.65); g.fillStyle = '#5c1414'; g.beginPath(); g.arc(0, 0, 17.2 * U, 0, 7); g.fill(); g.restore(); g.strokeStyle = 'rgba(255,206,140,.85)'; g.lineWidth = 3; g.beginPath(); g.arc(0, 0, 17.1 * U, 0, 7); g.stroke();
    sectors(g, FOLD * 3, (q, i) => { if (i % 3 === 0) { q.fillStyle = '#f0a040'; q.beginPath(); q.moveTo(0, -16.85 * U); q.lineTo(0.5 * U, -16.3 * U); q.lineTo(0, -15.75 * U); q.lineTo(-0.5 * U, -16.3 * U); q.fill(); } else { q.fillStyle = '#c2501f'; q.beginPath(); q.arc(0, -16.3 * U, 0.26 * U, 0, 7); q.fill(); } });
    g.strokeStyle = INK + '.9)'; g.lineWidth = 2; sectors(g, FOLD * 12, (q) => { q.beginPath(); q.moveTo(0, -17 * U); q.lineTo(0, -16.82 * U); q.stroke(); });
  })), SIZE, SIZE, 0, 0, 0, sun);
  /** Kıvrık alev dilimleriyle kesilmiş bir kat. */
  const licks = (g, r, n, len, twist, col, ph = 0) => { g.beginPath(); for (let i = 0; i < n; i++) { const a = (i + ph) / n * TAU, w = TAU / n, at = (q, v) => [Math.cos(a + q * w) * v * U, Math.sin(a + q * w) * v * U]; if (!i) g.moveTo(...at(0, r)); g.quadraticCurveTo(...at(0.35, r + len * 0.15), ...at(0.5 + twist, r + len)); g.quadraticCurveTo(...at(0.62 + twist * 0.3, r + len * 0.2), ...at(1, r)); } g.closePath(); g.fillStyle = col; g.fill(); };
  const face = card(paper(sheet((g) => {
    g.save(); shadow(g, 22, 0.7); g.fillStyle = '#9c2c14'; g.beginPath(); g.arc(0, 0, 15.3 * U, 0, 7); g.fill(); g.restore();
    [[13.2, 36, 1.7, 0.45, '#bb4216', 0], [11.3, 36, 1.9, 0.5, '#d9651d', 0.5], [9.2, 24, 2.2, 0.55, '#ee8d2c', 0.2], [6.9, 24, 2.2, 0.6, '#f9b048', 0.7], [4.5, 12, 2.3, 0.7, '#ffcf74', 0.1]].forEach(([r, n, len, tw, col, ph]) => {
      g.save(); shadow(g, 15, 0.5, '120,30,6'); licks(g, r, n, len, tw, col, ph); g.restore(); g.strokeStyle = 'rgba(255,214,140,.7)'; g.lineWidth = 2.6; g.stroke();
      // tarama: her dilimin dibinden ucuna kıvrılan mürekkep çizgileri
      for (let i = 0; i < n; i++) for (let k = 0; k < 3; k++) { const w = TAU / n, a = (i + ph + 0.3 + k * 0.16) * w, l = len * (0.95 - k * 0.24); g.strokeStyle = INK + (0.5 - k * 0.08) + ')'; g.lineWidth = 2.6 - k * 0.5; g.beginPath(); g.moveTo(Math.cos(a) * (r - 0.75) * U, Math.sin(a) * (r - 0.75) * U); g.quadraticCurveTo(Math.cos(a + w * 0.08) * (r + l * 0.3) * U, Math.sin(a + w * 0.08) * (r + l * 0.3) * U, Math.cos(a + w * (0.2 + tw * 0.5)) * (r + l * 0.72) * U, Math.sin(a + w * (0.2 + tw * 0.5)) * (r + l * 0.72) * U); g.stroke(); }
    });
    g.save(); shadow(g, 14, 0.45, '120,30,6'); g.fillStyle = '#ffe6a4'; g.beginPath(); g.arc(0, 0, 3.9 * U, 0, 7); g.fill(); g.restore();
    g.strokeStyle = INK + '.5)'; for (let k = 0; k < 3; k++) { g.lineWidth = 2.6 - k * 0.5; g.beginPath(); for (let i = 0; i <= 90; i++) { const u = i / 90, a = k / 3 * TAU + u * 4.4, r = (0.5 + 3 * u) * U; g.lineTo(Math.cos(a) * r, Math.sin(a) * r); } g.stroke(); } // ortadaki sarmal
    for (let i = 0; i < 620; i++) { const a = s() * TAU, r = 14.9 - 10 * s() ** 1.7; g.fillStyle = INK + (0.18 + 0.3 * s()).toFixed(2) + ')'; g.beginPath(); g.arc(Math.cos(a) * r * U, Math.sin(a) * r * U, 1 + 1.9 * s(), 0, 7); g.fill(); } // noktalama
    g.strokeStyle = INK + '.55)'; g.lineWidth = 2.4; for (let i = 0; i < 168; i++) { const a = i / 168 * TAU, l = 0.35 + 0.5 * Math.abs(Math.sin(i * 1.7)); g.beginPath(); g.moveTo(Math.cos(a) * 15.1 * U, Math.sin(a) * 15.1 * U); g.lineTo(Math.cos(a + 0.02) * (15.1 - l) * U, Math.sin(a + 0.02) * (15.1 - l) * U); g.stroke(); }
    g.strokeStyle = 'rgba(255,186,110,.85)'; g.lineWidth = 3.4; g.beginPath(); g.arc(0, 0, 15.25 * U, 0, 7); g.stroke();
  })), SIZE, SIZE, 0, 0, 0, sun);

  // ---- bulutlar: güneşe bakan yanı kor rengi, üç katlı kesme kâğıt
  const clouds = [[-36, 36, 33, 1, -1], [33, 34, 29, 2, 1], [-60, 27.5, 28, 3, -1], [62, 27, 28, 4, 1]].map(([x, y, w, seed, dir]) => {
    const q = P2.rng(seed * 97), W = 1100, K = 420, c = canvas(W, K), g = c.getContext('2d'), sideX = -dir; g.lineCap = 'round';
    const puffs = Array.from({ length: 9 }, (_, i) => { const u = (i + 0.5) / 9; return [70 + u * (W - 140), (46 + 92 * Math.sin(u * Math.PI) ** 0.8) * (0.75 + 0.5 * q())]; });
    const base = 300, shape = (dy, k, grow) => { g.beginPath(); g.moveTo(40 - grow, base + dy); for (const [px, r] of puffs) g.arc(px + k, base + dy - r * 0.62, Math.max(6, r + grow), Math.PI * 0.94, Math.PI * 2.06); g.quadraticCurveTo(W - 20, base + dy + 4, W - 60, base + dy + 12); for (let px = W - 60; px >= 60; px -= 28) g.lineTo(px, base + dy + 15 + 5 * Math.sin(px * 0.021 + seed)); g.closePath(); };
    const tone = (a, b) => { const gr = g.createLinearGradient(0, base - 190, 0, base + 30); gr.addColorStop(0, a); gr.addColorStop(1, b); return gr; };
    [[0, 0, 0, '#1d1030', '#571c34'], [26, sideX * 16, -20, '#271135', '#55203a'], [50, sideX * 30, -42, '#35153a', '#6c2331']].forEach(([dy, k, grow, a, b], i) => {
      g.save(); g.shadowColor = 'rgba(10,2,14,.65)'; g.shadowBlur = 20; g.shadowOffsetY = -5; g.fillStyle = ['#8a3340', '#b54a38', '#e2743a'][i]; shape(dy, k, grow); g.fill(); g.restore(); g.save(); shape(dy, k, grow); g.clip(); g.fillStyle = tone(a, b); shape(dy + 1, k - sideX * 3, grow - 4); g.fill(); g.fillRect(70, base + dy - 40, W - 150, 49);
      g.strokeStyle = 'rgba(8,2,14,.5)'; g.lineWidth = 2.2; for (const [px, r] of puffs) for (let j = 1; j < 5; j++) { const rr = r + grow - j * 9; if (rr > 12) { g.beginPath(); g.arc(px + k, base + dy - r * 0.62, rr, 3.5 + j * 0.09, 4.5 - j * 0.1); g.stroke(); } } g.restore();
    });
    grainOn(g, W, K, 0.28); const m = card(c, w, w * K / W, x, y, -93.9); return { m, x, y, dir, ph: seed * 1.7, far: 20 + 8 * q() };
  });

  // ---- kuzgunlar: güneşin önünden geçen küçük bir sürü
  const birds = [[0, 0], [-2.6, 1.1], [-2.3, -1.5], [-5.2, 2], [-5, -2.7], [-8.1, 0.6]].map(([dx, dy], i) => {
    const wing = () => { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute([0, 0.16, 0, 0.95, 0.34, 0, 0, -0.16, 0, 0.95, 0.34, 0, 1.75, -0.02, 0, 0.8, -0.02, 0, 0, -0.16, 0, 0.95, 0.34, 0, 0.8, -0.02, 0], 3)); return g; };
    const G = new THREE.Group(); G.position.z = -93.5; H.scene.add(G); const col = { color: '#1a0d1c', side: 2 }, a = add(wing(), col, 0, 0, 0, G), b = add(wing(), col, 0, 0, 0, G); return { G, a, b, dx, dy, ph: i * 1.9, k: 17 + i % 3 };
  });

  const warm = [...shells.flatMap((q) => q.G.children), outer, inner, crown, face].map((m) => m.material);
  return (t, roar) => {
    // doğarken parlaktır; kale kalkınca söner ve arkada kalır: göz kaleye ve karakterlere gitsin
    const back = ease(6.8, 9.2, t), dim = 1 - 0.46 * back - 0.14 * ease(14, 18, t) + 0.14 * roar; for (const m of warm) m.color.setRGB(dim, dim * (1 - 0.06 * back), dim * (1 + 0.1 * back));
    for (const q of shells) { const k = out(q.when, q.when + 1.5, t); q.G.visible = k > 0; q.G.scale.setScalar(Math.max(0.001, k)); q.G.position.y = SUN_Y - 16 * (1 - k); }
    const up = out(5.3, 8.2, t); sun.visible = t > 5.3; sun.position.y = SUN_Y - 34 * (1 - up); const turn = (t - FILM) / LOOP * TAU / FOLD;
    outer.rotation.z = beams.rotation.z = turn; inner.rotation.z = -turn; crown.rotation.z = turn; face.rotation.z = -turn;
    outer.scale.setScalar(1 + 0.012 * per(t, 2, 0) + 0.03 * roar); inner.scale.setScalar(1 + 0.014 * per(t, 2, 2) + 0.02 * roar); glow.material.opacity = up * (0.85 - 0.4 * back + 0.06 * per(t, 2, 1) + 0.25 * roar); beams.material.opacity = ease(7, 9, t) * (0.55 + 0.12 * per(t, 1, 0) + 0.4 * roar);
    moon.material.opacity = 1 - ease(4.6, 5.8, t); moon.position.y = 20.5 - 3 * ease(3, 5.8, t);
    for (const c of clouds) { const k = out(5.6, 9, t); c.m.visible = k > 0; c.m.material.opacity = ease(5.6, 6.6, t); c.m.position.set(c.x + c.dir * c.far * (1 - k) + 1.5 * per(t, 1, c.ph), c.y + 0.25 * per(t, 1, c.ph * 2), -93.9); }
    for (const b of birds) { const u = (((t - FILM) / LOOP + 0.36) % 1 + 1) % 1, x = -95 + 190 * u; b.G.visible = t > 8.2; b.G.position.x = x + b.dx; b.G.position.y = 33 + 5 * Math.sin(u * 7) + b.dy + 0.25 * per(t, 3, b.ph); const f = 0.25 + 0.62 * per(t, b.k, b.ph); b.a.rotation.z = f; b.b.rotation.set(0, Math.PI, f); }
  };
}
