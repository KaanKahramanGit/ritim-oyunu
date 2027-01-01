// Çekilen filmi ve sesi oyunun okuduğu dosyalara çevirir: AcilisFilmi.mp4 (ilk 17,5 sn), MenuDongu.mp4 (sonraki 12 sn), MenuSes.ogg.
//   node Tools/Sinematik/paketle.mjs        (önce cek.mjs film, sonra ses.mjs)
import path from 'node:path'; import { LOOP, PERDE } from './zaman.js'; import { spawn } from 'node:child_process'; import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url)), out = process.env.CIKTI || path.join(here, 'cikti'), game = path.resolve(here, '../../Assets/RitimOyunu/Harita/Resources/Harita');
const ff = (...a) => new Promise((ok, no) => spawn('ffmpeg', ['-v', 'error', '-y', ...a], { stdio: 'inherit' }).on('close', (c) => (c ? no(new Error('ffmpeg ' + c)) : ok())));
const v = ['-c:v', 'libx264', '-profile:v', 'high', '-pix_fmt', 'yuv420p', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709', '-preset', 'slow', '-g', '30', '-bf', '0', /* Unity kare zamanlarını B karesiz ister */ '-movflags', '+faststart'], film = path.join(out, 'film.mp4');
await Promise.all([
  ff('-t', String(PERDE), '-i', film, '-i', path.join(out, 'film.wav'), '-map', '0:v', '-map', '1:a', '-vf', 'fade=t=in:st=0:d=0.3', ...v, '-crf', '25', '-maxrate', '12M', '-bufsize', '18M', '-c:a', 'aac', '-b:a', '192k', '-shortest', path.join(game, 'AcilisFilmi.mp4')),
  ff('-ss', String(PERDE), '-t', String(LOOP), '-i', film, '-an', ...v, '-crf', '25', '-maxrate', '8M', '-bufsize', '12M', path.join(game, 'MenuDongu.mp4')),
  ff('-i', path.join(out, 'menu.wav'), '-c:a', 'libvorbis', '-q:a', '5', path.join(game, 'MenuSes.ogg')),
]);
