// Filmin sesi: müzik, kalkan ağaçların dal çıtırtısı, açılışta doğal orman sesi ve yaratıklar. Rüzgâr ya da sürekli uğultu yoktur.
// ses/muzik.mp3 varsa müzik o olur; yoksa aşağıda koddan çalınan geçici müzik. ses/kukreme.mp3 varsa yaratıklar onunla bağırır.
//   node Tools/Sinematik/ses.mjs        cikti/film.wav (17,5 sn) ve cikti/menu.wav (12 sn, dikişsiz döner)
import fs from 'node:fs'; import path from 'node:path'; import { execFileSync } from 'node:child_process'; import { fileURLToPath } from 'node:url';
import { LOOP, PERDE, perde } from './zaman.js';
const here = path.dirname(fileURLToPath(import.meta.url)), out = process.env.CIKTI || path.join(here, 'cikti'), SR = 48000, TAU = Math.PI * 2, END = PERDE + LOOP * 2, N = Math.round(SR * END);
const read = (f, filter = 'anull') => { const b = execFileSync('ffmpeg', ['-v', 'error', '-i', f, '-af', filter, '-ac', '2', '-ar', SR, '-f', 'f32le', '-'], { maxBuffer: 1 << 28 }); return new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.length - b.length % 8)); };
const write = (f, x) => { const b = Buffer.alloc(44 + x.length * 2); b.write('RIFF', 0); b.writeUInt32LE(36 + x.length * 2, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(2, 22); b.writeUInt32LE(SR, 24); b.writeUInt32LE(SR * 4, 28); b.writeUInt16LE(4, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(x.length * 2, 40); x.forEach((v, i) => b.writeInt16LE(Math.round(32000 * Math.tanh(v)), 44 + i * 2)); fs.writeFileSync(f, b); };
const dry = new Float32Array(N * 2), wet = new Float32Array(N * 2); let seed = 7; const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647) * 2 - 1;
/** Mono sesi t saniyesine koyar. pan -1..1, send: yankıya giden pay. */
const put = (x, t, g, pan = 0, send = 0.3) => { const o = Math.round(t * SR), l = g * Math.cos((pan + 1) * Math.PI / 4) * 1.3, r = g * Math.sin((pan + 1) * Math.PI / 4) * 1.3; for (let i = 0; i < x.length && o + i < N; i++) { if (o + i < 0) continue; const k = (o + i) * 2; dry[k] += x[i] * l; dry[k + 1] += x[i] * r; wet[k] += x[i] * l * send; wet[k + 1] += x[i] * r * send; } };
const CRY = 4.4, hz = (m) => 440 * 2 ** ((m - 69) / 12), memo = new Map(), once = (k, f) => memo.get(k) || (memo.set(k, f()), memo.get(k));

// ---- çalgılar
const strings = (m, len, att = 0.25, rel = 0.6, top = 9) => once('s' + [m, len, att, rel, top], () => { const n = Math.round((len + rel) * SR), x = new Float32Array(n), f = hz(m); for (const d of [-0.0035, 0, 0.004]) { const H = Math.min(top, Math.floor(7000 / f)); for (let h = 1; h <= H; h++) { const a = 0.33 / h ** 1.25, ph = (rnd() + 1) * Math.PI; for (let i = 0; i < n; i++) { const t = i / SR; x[i] += a * Math.sin(TAU * f * h * (1 + d) * t + ph + h * 0.05 * Math.sin(TAU * 5.2 * t) * Math.min(1, t * 2)); } } } for (let i = 0; i < n; i++) { const t = i / SR; x[i] *= Math.min(1, t / att) * (t > len ? (1 - (t - len) / rel) ** 2 : 1); } return x; });
const horn = (m, len) => once('h' + m + len, () => { const rel = 0.35, n = Math.round((len + rel) * SR), x = new Float32Array(n), f = hz(m), w = [1, 0.75, 0.5, 0.3, 0.17, 0.09, 0.05]; for (let i = 0; i < n; i++) { const t = i / SR, e = Math.min(1, t / 0.07) * (t > len ? (1 - (t - len) / rel) ** 2 : 1), br = 0.55 + 0.45 * Math.min(1, t / 0.18), v = 0.0035 * Math.sin(TAU * 5 * t) * Math.min(1, t * 1.5); let s = 0; for (let h = 0; h < 7; h++) s += w[h] * br ** h * Math.sin(TAU * f * (h + 1) * t + v * f * (h + 1) * 0.16); x[i] = s * e * 0.45; } return x; });
const drum = (f0 = 62, len = 1.3) => once('d' + f0 + len, () => { const n = Math.round(len * SR), x = new Float32Array(n); let ph = 0, lp = 0; for (let i = 0; i < n; i++) { const t = i / SR; ph += TAU * (f0 + 75 * Math.exp(-t * 36)) / SR; lp += (rnd() - lp) * 0.22; x[i] = (Math.sin(ph) * Math.exp(-t * 4.5) + lp * 0.55 * Math.exp(-t * 45)) * Math.min(1, (n - i) / 400); } return x; });

// ---- ağaçlar: gerçek dal kırılma kayıtları tek tek kesilir, her ağaca biri düşer. İnce dallar olduğu gibi, gövdeler yavaşlatılıp kalınlaştırılarak çalınır.
const SES = (n) => path.join(here, 'ses', n), mono = (f, rate = 1, extra = 'anull') => read(SES(f), `aresample=${SR},asetrate=${Math.round(SR * rate)},aresample=${SR},${extra}`).filter((_, i) => i % 2 === 0);
const DAL = ['dal-1.ogg', 'dal-2.ogg', 'dal-3.ogg'], snaps = (files, rate, len, extra) => files.flatMap((f) => { // ses yükselişlerinden keser
  const x = mono(f, rate, extra), w = 240, out = []; let slow = 1e-4; for (let i = 0; i + w < x.length; i += w) { let pk = 0; for (let k = 0; k < w; k++) pk = Math.max(pk, Math.abs(x[i + k])); if (pk > 0.1 && pk > slow * 5) { const a = Math.max(0, i - 240), n = Math.min(Math.round(len * SR), x.length - a), c = x.slice(a, a + n); let m = 0; for (const v of c) m = Math.max(m, Math.abs(v)); out.push(c.map((v, k) => Math.tanh(v / m * 4) * Math.min(1, k / 100) * Math.min(1, (n - k) / (n * 0.5)))); i += Math.round(0.16 * SR / w) * w; slow = 1e-4; } else slow = Math.max(slow * 0.9, pk); } return out; });
const thin = snaps(DAL, 1, 0.35, 'highpass=f=200'), thick = snaps(DAL, 0.5, 0.7, 'lowpass=f=5200,bass=g=7:f=180'), steps = mono('dal-3.ogg', 0.8, 'highpass=f=150,acompressor=threshold=-34dB:ratio=5:makeup=10'); if (process.env.AYRINTI) console.log('ince', thin.length, 'kalın', thick.length);
{ const end = 3.7; for (let t = 0.05, i = 0; t < end; i++) { const u = t / end, p = Math.sin(i * 2.4) * 0.75; if (i % 3 === 0) put(thick[(i * 5) % thick.length], t, 0.85 - 0.25 * u, p * 0.6, 0.4); else put(thin[(i * 7) % thin.length], t, 0.5 - 0.15 * u + 0.1 * Math.sin(i), p, 0.35); t += 0.14 + 0.05 * Math.sin(i * 1.7) + 0.05 * Math.abs(rnd()); }
  const rustle = steps.slice(0, Math.round(3.6 * SR)).map((v, i) => v * Math.min(1, i / SR) * Math.min(1, (3.6 * SR - i) / SR)); put(rustle, 0.4, 0.3, 0.2, 0.3); }
// ---- orman: kuşlu doğal kayıt; alçak uğultusu süzülür, kale görünürken susar
{ const o = read(SES('orman.ogg'), 'highpass=f=1300,highpass=f=1300,afftdn=nr=14:nf=-48,loudnorm=I=-24:TP=-6'); for (let i = 0; i < o.length && i < dry.length; i++) { const t = (i >> 1) / SR; dry[i] += o[i] * 0.9 * Math.min(1, t / 0.3) * Math.max(0, Math.min(1, (5.4 - t) / 1.8)); } }

// ---- kale: her parça kendi anında (sahne saniyesi) taş sürtünmesi ve tok bir oturma sesiyle kalkar
const piece = (x, a, len) => x.slice(Math.round(a * SR), Math.round((a + len) * SR)).map((v, i, c) => v * Math.min(1, i / 1500) * Math.min(1, (c.length - i) / (c.length * 0.45)));
{ const slab = mono('tas-kayma.ogg', 0.62, 'bass=g=6:f=120,loudnorm=I=-16:TP=-2'), rock = snaps(['tas-dusme.ogg'], 0.55, 1, 'bass=g=8:f=110,lowpass=f=4200'), rubble = mono('moloz.ogg', 0.8, 'loudnorm=I=-18:TP=-2');
  const rise = (s, g, a, len, pan) => { put(piece(slab, a, len), perde(s), g * 1.5, pan, 0.45); put(rock[Math.round(s * 20) % rock.length], perde(s) + 0.02, g * 1.5, pan, 0.5); };
  rise(6.5, 1, 0, 1.9, 0); rise(6.75, 0.5, 1.2, 0.8, -0.4); rise(7, 0.65, 2.1, 0.8, 0.35); rise(7.05, 0.4, 3, 0.7, 0.6); rise(7.35, 0.5, 3.6, 0.8, -0.6); rise(7.75, 0.75, 0.6, 1, 0.1); put(rubble, perde(6.8), 0.7, 0.15, 0.5);
  for (let i = 0; i < 9; i++) put(thick[(i * 4) % thick.length], perde(7.6 + i * 0.05), 0.3, (i % 2 ? 1 : -1) * (0.15 + i * 0.07), 0.35); // kazıklar
  [7.9, 8.05, 8.15, 8.3, 8.45].forEach((s, i) => put(thick[(i * 5 + 2) % thick.length], perde(s), 0.42, (i % 2 ? 1 : -1) * 0.45, 0.35)); } // çadırlar
// ---- yaratıkların gelişi: ağır adım ve boğuk homurtu; asıl bağırma aşağıda
{ const step = snaps(['agir-adim.ogg'], 0.6, 0.5, 'bass=g=10:f=95,lowpass=f=1400,lowpass=f=1400'), goat = [mono('teke-1.ogg', 0.6, 'bass=g=5:f=150,loudnorm=I=-16:TP=-2'), mono('teke-2.ogg', 0.5, 'bass=g=5:f=150,loudnorm=I=-16:TP=-2')], growl = mono('hirilti.ogg', 0.7, 'bass=g=5:f=120,loudnorm=I=-16:TP=-2');
  if (process.env.AYRINTI) console.log('adım', step.length);
  [[8.75, -0.35, 1], [8.85, 0.4, 1], [8.9, -0.6, 0.6], [9, 0.25, 0.6], [9.1, 0.65, 0.8], [9.2, -0.8, 0.6]].forEach(([s, p, g], i) => put(step[(i * 3) % step.length], perde(s), 0.7 * g, p, 0.3));
  put(piece(goat[0], 0.05, 0.7), perde(8.78), 0.34, -0.4, 0.4); put(piece(goat[1], 0.05, 0.8), perde(9.02), 0.34, 0.45, 0.4); put(step[1], perde(9.25), 1.1, 0, 0.5); put(step[4 % step.length], perde(9.6), 0.8, 0, 0.5); put(piece(growl, 0, 1.5), perde(9.3), 0.5, 0, 0.45); }

// ---- yaratıklar: tek ses, boya göre inceltilip kalınlaştırılır. Önce küçükler, sonra patron. Müziğin üstünde durması için ayrı toplanır.
const rf = path.join(here, 'ses', 'kukreme.mp3'), cries = [], duck = new Float32Array(N).fill(1);
if (fs.existsSync(rf)) {
  const cry = (rate, extra, len = 9) => read(rf, `silenceremove=start_periods=1:start_threshold=-38dB,loudnorm=I=-14:TP=-1.5,aresample=${SR},asetrate=${Math.round(SR * rate)},aresample=${SR},${extra},atrim=0:${len},afade=t=out:st=${len - 0.35}:d=0.35`).filter((_, i) => i % 2 === 0);
  const small = cry(1.7, 'highpass=f=250', 0.8), mid = cry(1.3, 'highpass=f=120', 1.1), boss = cry(0.86, 'bass=g=4:f=110', 3), under = cry(0.55, 'lowpass=f=700', 3);
  cries.push([small, 10.1, 0.3, -0.6], [small, 10.35, 0.26, 0.55], [mid, 10.6, 0.36, -0.35], [mid, 10.95, 0.34, 0.4], [boss, 11.72, 1.25, 0], [under, 11.72, 0.6, 0]);
  const a = perde(11.72); for (let i = 0; i < N; i++) { const t = i / SR, k = Math.min(1, Math.max(0, (t - a) / 0.15)) * Math.min(1, Math.max(0, (a + 2.9 - t) / 0.9)); duck[i] = 1 - 0.6 * k; }
}

// ---- müzik: karanlık, la minör. Alçak yaylılar nefes alır gibi kabarıp söner (sürekli uğultu yok), davullar orman kapanırken hızlanır.
const mf = path.join(here, 'ses', 'muzik.mp3');
if (fs.existsSync(mf)) { const m = read(mf); for (let i = 0; i < m.length && i < dry.length; i++) dry[i] += m[i] * 0.9; }
else {
  const hit = (t, g, f = 62, len) => put(drum(f, len), t, g, 0, 0.4), film = (s, g, f, len) => hit(perde(s), g, f, len); // film: sahne saniyesiyle
  // kabaran akor: notalar, başlangıç, süre, güç
  const swell = (notes, t, len, g, att = len * 0.45) => notes.forEach((m, i) => put(strings(m, len, att, 0.9, m < 48 ? 16 : 9), t, g * (m < 48 ? 0.3 : 0.17), (i % 2 ? 1 : -1) * 0.12 * i, 0.5));
  const call = (m, t, len, g) => { put(horn(m, len), t, g, -0.15, 0.6); put(horn(m - 12, len), t, g * 0.8, 0.15, 0.5); };
  // orman
  swell([33, 40, 45], 0, 2.3, 1, 0.5); swell([34, 41, 46], 2.5, 1.5, 1.1); [0.3, 1, 1.7].forEach((t) => hit(t, 0.5)); for (let t = 2.2, d = 0.4; t < 4.2; t += d, d = Math.max(0.15, d * 0.9)) hit(t, 0.34 + 0.12 * (t - 2.2), 70, 0.7);
  // kale: alçak bir çağrı, la - si bemol - la - mi
  film(6.55, 1, 44, 2.2); swell([33, 40, 45, 48], perde(6.55), 2, 1.3, 0.12); call(57, perde(6.55) + 0.1, 0.95, 0.5); call(58, perde(6.55) + 1.15, 0.7, 0.5); call(57, perde(6.55) + 1.95, 0.55, 0.45); [7.05, 7.75, 8.15, 8.6].forEach((s) => film(s, 0.55));
  // patron çıkar: akor daralır, gerilim büyür
  film(9.3, 0.9, 42, 2.2); swell([34, 40, 46, 52], perde(9.3), 2.1, 1.35, 1.8); call(52, perde(9.3) + 0.15, 1.1, 0.5); [9.9, 10.4, 10.8, 11.1, 11.35, 11.55].forEach((s, i) => film(s, 0.35 + i * 0.07, 74, 0.6));
  film(11.72, 1.35, 36, 2.8); film(11.72, 0.7, 66, 1); [33, 34, 45, 51, 57].forEach((m, i) => put(strings(m, 1.1, 0.03, 1.4, 14), perde(11.72), 0.26, (i - 2) * 0.3, 0.6));
  // geri çekiliş ve tepe
  [14, 14.75, 15.5, 15.9].forEach((s, i) => film(s, 0.5 + i * 0.08)); swell([33, 40, 45, 52], perde(13.9), 2, 1.25); swell([29, 41, 45, 48, 53], perde(16), 1.7, 1.25, 0.6); call(57, perde(14), 1.3, 0.4); call(60, perde(15.4), 0.5, 0.4); call(59, perde(16), 1.3, 0.42); film(17.1, 0.8, 48, 2.2); swell([28, 40, 44, 47, 52], perde(18), 1.7, 1.2, 0.6); film(18.6, 0.6, 48, 2);
  // menü: dört akor (Am, F, Dm, E), iki tur çalınır, ikinci tur alınır (yankılar dikişi kapatır)
  for (const t of [PERDE, PERDE + LOOP]) {
    [[33, 40, 45, 48, 52], [29, 41, 45, 48, 53], [38, 41, 45, 50, 53], [28, 40, 44, 47, 52]].forEach((c, i) => swell(c, t + i * 3, 2.5, 0.85, 1.1));
    call(57, t + 0.4, 1.9, 0.24); call(60, t + 3.3, 1.9, 0.22); call(62, t + 6.3, 1.1, 0.22); call(60, t + 7.6, 1, 0.2); call(59, t + 9.3, 1.9, 0.22);
    hit(t, 0.55, 46, 2.2); hit(t + 0.4, 0.3, 46, 1.5); hit(t + 6, 0.5, 46, 2.2); hit(t + 6.4, 0.28, 46, 1.5);
  }
}
if (cries.length) { for (let i = 0; i < N * 2; i++) { dry[i] *= duck[i >> 1]; wet[i] *= duck[i >> 1]; } for (const [x, t, v, p] of cries) put(x, perde(t), v * CRY, p, 0.35); }
// ---- salon yankısı (Schroeder)
for (const c of [0, 1]) {
  const sum = new Float32Array(N); for (const [d, g] of [[1687, 0.79], [1871, 0.78], [2053, 0.77], [2251, 0.76]]) { const D = d + c * 37, b = new Float32Array(D); let lp = 0; for (let i = 0, j = 0; i < N; i++) { const y = b[j]; lp += (y - lp) * 0.45; b[j] = wet[i * 2 + c] + lp * g; sum[i] += y * 0.25; j = (j + 1) % D; } }
  for (const d of [347, 113]) { const b = new Float32Array(d); for (let i = 0, j = 0; i < N; i++) { const y = b[j], v = sum[i] + y * 0.6; b[j] = v; sum[i] = y - 0.6 * v; j = (j + 1) % d; } }
  for (let i = 0; i < N; i++) dry[i * 2 + c] += sum[i];
}
// çarpan sabittir: bir sesi açmak ötekileri kısmaz, tepeleri tanh yumuşatır
let pk = 0; for (const v of dry) pk = Math.max(pk, Math.abs(v)); const gain = +process.env.KAZANC || 0.44; if (process.env.AYRINTI) console.log('tepe', pk.toFixed(2), 'çarpan', gain); for (let i = 0; i < dry.length; i++) dry[i] *= gain;
const at = (t) => Math.round(t * SR) * 2; write(path.join(out, 'film.wav'), dry.subarray(0, at(PERDE))); write(path.join(out, 'menu.wav'), dry.slice(at(PERDE + LOOP), at(PERDE + LOOP * 2)));
