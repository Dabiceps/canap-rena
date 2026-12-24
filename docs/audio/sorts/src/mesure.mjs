// Measures the rendered sounds and a 4-spell mix over a fight theme. Run: node docs/audio/sorts/src/mesure.mjs
import { execFileSync, spawnSync } from 'child_process';
import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const OUT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const GAME = path.resolve(OUT, '../../../game/Assets/_Project/Resources');
const SR = 48000;
const names = ['boule_de_feu', 'depart_de_feu', 'eclair', 'nuage', 'vague', 'tourbillon', 'glace_court', 'pierre_court'];
const pcm = (f, extra = []) => {
  const b = execFileSync('ffmpeg', ['-v', 'error', ...extra, '-i', f, '-ac', '1', '-ar', String(SR), '-f', 'f32le', '-'], { maxBuffer: 1e9 });
  return new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.length));
};
const db = v => +(10 * Math.log10(v + 1e-12)).toFixed(1);
const power = (x, a = 0, b = x.length) => { let s = 0; for (let i = a; i < b; i++) s += x[i] * x[i]; return s / Math.max(1, b - a); };
const windows = (x, w, h) => { const r = []; for (let i = 0; i + w <= x.length; i += h) r.push(power(x, i, i + w)); return r; };
const peak = x => { let p = 0; for (const v of x) p = Math.max(p, Math.abs(v)); return db(p * p); };

function fft(re, im) {
  const N = re.length;
  for (let i = 1, j = 0; i < N; i++) {
    let bit = N >> 1; for (; j & bit; bit >>= 1) j ^= bit; j ^= bit;
    if (i < j) { [re[i], re[j]] = [re[j], re[i]];[im[i], im[j]] = [im[j], im[i]]; }
  }
  for (let len = 2; len <= N; len <<= 1) {
    const a = -2 * Math.PI / len;
    for (let i = 0; i < N; i += len) for (let k = 0; k < len / 2; k++) {
      const c = Math.cos(a * k), s = Math.sin(a * k), p = i + k, q = p + len / 2;
      const r = re[q] * c - im[q] * s, t = re[q] * s + im[q] * c;
      re[q] = re[p] - r; im[q] = im[p] - t; re[p] += r; im[p] += t;
    }
  }
}
const BANDS = [[20, 250], [250, 1000], [1000, 4000], [4000, 20000]];
function bands(x) {
  const N = 2048, e = [0, 0, 0, 0]; let num = 0, den = 0;
  for (let i = 0; i < x.length; i += 1024) {
    const re = new Float64Array(N), im = new Float64Array(N);
    for (let j = 0; j < N; j++) re[j] = (x[i + j] || 0) * (0.5 - 0.5 * Math.cos(2 * Math.PI * j / N));
    fft(re, im);
    for (let k = 1; k < N / 2; k++) {
      const f = k * SR / N, p = re[k] * re[k] + im[k] * im[k];
      const b = BANDS.findIndex(([a, z]) => f >= a && f < z); if (b >= 0) e[b] += p;
      num += f * p; den += p;
    }
  }
  const s = e.reduce((a, b) => a + b, 0) || 1;
  return { pct: e.map(v => Math.round(100 * v / s)), centroid: Math.round(num / den), abs: e };
}

const res = {};
for (const name of names) {
  const f = path.join(OUT, `${name}.wav`), x = pcm(f), mp3 = pcm(path.join(OUT, `${name}.mp3`));
  const r = spawnSync('ffmpeg', ['-hide_banner', '-nostats', '-i', f, '-af', 'apad=pad_dur=0.5,ebur128', '-f', 'null', '-'], { encoding: 'utf8' }).stderr;
  const lufs = Math.max(...[...r.matchAll(/ M:\s*(-?[\d.]+)/g)].map(m => +m[1]));
  const w = windows(x, 480, 480).map(db);
  let gap = 0, run = 0; const first = w.findIndex(v => v > -55), last = w.length - 1 - [...w].reverse().findIndex(v => v > -55);
  for (let i = first; i <= last; i++) { run = w[i] < -55 ? run + 1 : 0; gap = Math.max(gap, run); }
  // clicks: a sample step far above its neighbourhood, outside of an attack
  let clicks = 0;
  for (let i = 480; i < x.length - 480; i += 1) {
    const d = Math.abs(x[i] - x[i - 1]); if (d < 0.05) continue;
    let s = 0; for (let j = i - 480; j < i + 480; j++) s += (x[j] - x[j - 1 || 0]) ** 2;
    if (d > 14 * Math.sqrt(s / 960)) { clicks++; i += 48; }
  }
  const b = bands(x);
  res[name] = { durationS: +(x.length / SR).toFixed(2), peakDb: peak(x), peakDbMp3: peak(mp3), loudest50msDb: db(Math.max(...windows(x, 2400, 480))),
    momentaryLufs: lufs, bandsPct_lt250_1k_4k_gt: b.pct, centroidHz: b.centroid, leadSilenceMs: first * 10, longestGapMs: gap * 10,
    edgeSamples: [+x[0].toFixed(4), +x[x.length - 1].toFixed(4)], clicks };
}

// Mix: game volumes (SfxPlayer 0.6 x 0.8, MusicPlayer 0.38), 4 spells at once, on the loudest and the quietest fight theme
const SFX = 0.48, MUS = 0.38;
const scenes = { feu_eclair_eau_feu: ['boule_de_feu', 'eclair', 'vague', 'depart_de_feu'], pire_cas: ['nuage', 'tourbillon', 'depart_de_feu', 'vague'] };
const mix = {};
for (const theme of ['big_mojo', 'ibn_al_noor']) {
  const music = pcm(path.join(GAME, `Music/combat/${theme}.ogg`), ['-ss', '30', '-t', '6']).map(v => v * MUS);
  for (const [scene, list] of Object.entries(scenes)) {
    const bus = new Float32Array(music.length);
    // impacts lined up on purpose: everything lands around 3.4 s
    const offs = { boule_de_feu: 2.8, eclair: 3.15, vague: 2.45, depart_de_feu: 0.2, nuage: 0, tourbillon: 0.9 };
    for (const n of list) { const x = pcm(path.join(OUT, `${n}.wav`)), s = Math.round(offs[n] * SR); for (let i = 0; i < x.length && s + i < bus.length; i++) bus[s + i] += x[i] * SFX; }
    const total = bus.map((v, i) => v + music[i]);
    const act = []; const W = 4800;
    for (let i = 0; i + W <= bus.length; i += W) { const s = power(bus, i, i + W); if (s > 1e-6) act.push(db(s) - db(power(music, i, i + W))); }
    act.sort((a, b) => a - b);
    mix[`${theme} / ${scene}`] = { peakDb: peak(total), musicDb: db(power(music)), sfxDb: db(power(bus)), sfxOverMusicDb_median: +act[act.length >> 1].toFixed(1), sfxOverMusicDb_max: +act[act.length - 1].toFixed(1) };
  }
}
// each sound alone against the same theme: best 100 ms, in its best band (is it audible at all?)
const audible = {};
const music = pcm(path.join(GAME, 'Music/combat/big_mojo.ogg'), ['-ss', '30', '-t', '6']).map(v => v * MUS);
const mb = bands(music).abs.map(v => v / (music.length / 1024));
const refWav = ['epee_1', 'touche_1', 'tir_1'];
for (const name of [...names, ...refWav]) {
  const x = pcm(refWav.includes(name) ? path.join(GAME, `Sfx/${name}.wav`) : path.join(OUT, `${name}.wav`)).map(v => v * SFX);
  let best = [-99, 0, 0, 0];
  best = BANDS.map(() => -99);
  for (let i = 0; i < x.length; i += 4800) {
    const seg = x.subarray(i, Math.min(x.length, i + 4800)); const e = bands(seg).abs.map(v => v / Math.max(1, seg.length / 1024));
    e.forEach((v, k) => best[k] = Math.max(best[k], 10 * Math.log10((v + 1e-12) / mb[k])));
  }
  audible[name] = best.map(v => Math.round(v));
}
// reference: the game's current sounds, same measure
const ref = {};
for (const n of ['epee_1', 'touche_1', 'tir_1', 'sort_geste', 'spell', 'explosion'])
  ref[n] = db(Math.max(...windows(pcm(path.join(GAME, `Sfx/${n}.wav`)), 2400, 480)));
const all = { sounds: res, mix, peakBandOverMusicDb: audible, referenceLoudest50msDb: ref };
fs.writeFileSync(path.join(OUT, 'mesures.json'), JSON.stringify(all, null, 1));
console.log(Object.entries(res).map(([k, v]) => k + ' ' + JSON.stringify(v)).join('\n'));
console.log(JSON.stringify(mix, null, 1), JSON.stringify(audible), JSON.stringify(ref));
