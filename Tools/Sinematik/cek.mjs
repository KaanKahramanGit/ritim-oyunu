// Açılış filmini çeker. Node 22+, Chrome ve ffmpeg yeter; başka kurulum istemez.
//   node Tools/Sinematik/cek.mjs an 3,8,12 [960x540]     tek kareler (cikti/an_*.png)
//   node Tools/Sinematik/cek.mjs film [1920x1080] [bas son]     cikti/film.mp4 (sessiz) ve cikti/kagit.wav
import http from 'node:http'; import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import { spawn } from 'node:child_process'; import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url)), root = path.resolve(here, '../..'), out = process.env.CIKTI || path.join(here, 'cikti');
const [kind = 'an', a1 = '3', a2, a3, a4] = process.argv.slice(2); fs.mkdirSync(out, { recursive: true });
const size = (kind === 'an' ? a2 : a1 && /x/.test(a1) ? a1 : null) || (kind === 'an' ? '1280x720' : '1920x1080'), [W, K] = size.split('x').map(Number);
const chromePath = process.env.CHROME || ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Google/Chrome/Application/chrome.exe', '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', '/usr/bin/google-chrome'].find((p) => fs.existsSync(p));
if (!chromePath) throw new Error('Chrome bulunamadı: CHROME değişkenine yolunu yazın');
const ff = kind === 'film' ? spawn('ffmpeg', ['-v', 'error', '-y', '-f', 'image2pipe', '-framerate', '30', '-c:v', 'mjpeg', '-i', '-', '-vf', 'scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p', '-c:v', 'libx264', '-profile:v', 'high', '-preset', 'medium', '-crf', '14', '-g', '15', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709', path.join(out, process.env.AD || 'film.mp4')], { stdio: ['pipe', 'inherit', 'inherit'] }) : null;
const types = { '.html': 'text/html', '.js': 'text/javascript', '.png': 'image/png', '.jpg': 'image/jpeg' }, body = (q) => new Promise((ok) => { const p = []; q.on('data', (d) => p.push(d)).on('end', () => ok(Buffer.concat(p))); });
let chrome, failed = false;
const server = http.createServer(async (q, r) => {
  const u = new URL(q.url, 'http://x');
  if (q.method === 'POST') {
    const b = await body(q);
    if (u.pathname === '/log') { console.log(b.toString()); if (b.toString().startsWith('HATA')) { failed = true; setTimeout(() => end(), 300); } }
    if (u.pathname === '/kare') { if (ff) { if (!ff.stdin.write(b)) await new Promise((ok) => ff.stdin.once('drain', ok)); } else fs.writeFileSync(path.join(out, path.basename(u.searchParams.get('ad')) + '.png'), b); }
    if (u.pathname === '/ses') fs.writeFileSync(path.join(out, 'kagit.wav'), Buffer.from(b.toString(), 'base64'));
    r.end('ok'); if (u.pathname === '/bitti') end(); return;
  }
  const f = path.join(root, decodeURIComponent(u.pathname)), ok = [path.join(root, 'Tools', 'Sinematik'), path.join(root, 'Assets', 'RitimOyunu', 'Harita', 'Resources')].some((d) => f.startsWith(d + path.sep));
  if (!ok || !fs.existsSync(f)) { r.writeHead(404); r.end(); return; }
  r.writeHead(200, { 'content-type': types[path.extname(f)] || 'application/octet-stream', 'cache-control': 'no-store' }); fs.createReadStream(f).pipe(r);
});
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'sinematik-'));
function end() { if (ff) { ff.stdin.end(); ff.on('close', close); } else close(); }
function close() { chrome.once('exit', () => { try { fs.rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 }); } catch { /* geçici klasör */ } process.exit(failed ? 1 : 0); }); chrome.kill(); }
server.listen(0, '127.0.0.1', () => {
  const p = new URLSearchParams({ cek: 1, capture: 1, size }); if (kind === 'an') p.set('an', a1); else { p.set('ses', 1); if (a2) p.set('bas', a2); if (a3) p.set('son', a3); }
  chrome = spawn(chromePath, ['--headless=new', '--disable-extensions', '--no-first-run', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--force_high_performance_gpu', '--disable-background-timer-throttling', `--user-data-dir=${profile}`, `--window-size=${W},${K}`, `http://127.0.0.1:${server.address().port}/Tools/Sinematik/index.html?${p}`], { stdio: 'ignore' });
});
