// Renders the listenable spell sounds of SONS_SORTS.md. Run: node docs/audio/sorts/src/gen.mjs
// Sources: CC0 recordings shipped with the sfx-designer skill + a little synthesis. No download, nothing is played.
import { execFileSync } from 'child_process';
import fs from 'fs';
import path from 'path';
import os from 'os';
import { fileURLToPath } from 'url';

const OUT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const LIB = path.join(os.homedir(), '.claude/skills/sfx-designer/library/freesound');
const manifest = JSON.parse(fs.readFileSync(path.join(LIB, 'manifest.json'), 'utf8'));
const files = fs.readdirSync(path.join(LIB, 'originals'));
const SR = 48000, cache = {}, used = {};
let current = null, seed = 7;
const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647) * 2 - 1;
const n = s => Math.round(s * SR);
const db = d => Math.pow(10, d / 20);

function load(id) {
  if (!cache[id]) {
    const m = manifest[`fs${id}.mp3`];
    if (!m.license.includes('publicdomain/zero')) throw new Error(`fs${id} is not CC0`);
    const f = files.find(x => x.startsWith(`fs${id}.`));
    const b = execFileSync('ffmpeg', ['-v', 'error', '-i', path.join(LIB, 'originals', f), '-ac', '1', '-ar', String(SR), '-f', 'f32le', '-'], { maxBuffer: 1e9 });
    cache[id] = new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.length));
  }
  (used[id] ||= new Set()).add(current);
  return cache[id];
}

function biquad(x, type, f, q = 0.707) {
  const w = 2 * Math.PI * f / SR, c = Math.cos(w), a = Math.sin(w) / (2 * q), a0 = 1 + a;
  const [b0, b1, b2] = type === 'hp' ? [(1 + c) / 2, -(1 + c), (1 + c) / 2] : [(1 - c) / 2, 1 - c, (1 - c) / 2];
  let x1 = 0, x2 = 0, y1 = 0, y2 = 0;
  return x.map(v => {
    const y = (b0 * v + b1 * x1 + b2 * x2 + 2 * c * y1 - (1 - a) * y2) / a0;
    x2 = x1; x1 = v; y2 = y1; y1 = y; return y;
  });
}

// loudest 50 ms window, in dBFS: every layer is set by this figure
function loudest(x) {
  const w = n(0.05), h = n(0.01); let m = 1e-12;
  for (let i = 0; i < x.length; i += h) {
    let s = 0; for (let j = i; j < i + w && j < x.length; j++) s += x[j] * x[j];
    m = Math.max(m, s / w);
  }
  return 10 * Math.log10(m);
}

// seamless loop of a region, equal-power crossfade
function loop(src, from, to, dur, xf = 0.15) {
  const a = n(from), len = n(to) - a, x = n(xf), out = new Float32Array(n(dur));
  for (let start = 0, k = 0; start < out.length; start += len - x, k++)
    for (let i = 0; i < len && start + i < out.length; i++) {
      let g = 1;
      if (k && i < x) g = Math.sin(Math.PI / 2 * i / x);
      if (i > len - x) g = Math.cos(Math.PI / 2 * (i - (len - x)) / x);
      out[start + i] += src[a + i] * g;
    }
  return out;
}

// o: from, dur, rate, hp, lp, fin, fout, level (dB, loudest 50 ms), env (t 0..1 -> gain), loopTo
function layer(mix, id, at, o) {
  const src = typeof id === 'number' ? load(id) : id;
  const rate = o.rate || 1;
  let x;
  if (o.loopTo) x = loop(src, o.from, o.loopTo, o.dur, o.xf);
  else {
    x = new Float32Array(n(o.dur));
    for (let i = 0; i < x.length; i++) {
      const p = n(o.from || 0) + i * rate, k = Math.floor(p), f = p - k;
      x[i] = k + 1 < src.length ? src[k] * (1 - f) + src[k + 1] * f : 0;
    }
  }
  if (o.hp) x = biquad(x, 'hp', o.hp);
  if (o.lp) x = biquad(x, 'lp', o.lp);
  const fin = n(o.fin ?? 0.003), fout = n(o.fout ?? 0.03);
  for (let i = 0; i < x.length; i++) {
    let g = Math.min(1, i / Math.max(1, fin), (x.length - 1 - i) / Math.max(1, fout));
    if (o.env) g *= o.env(i / x.length, i / SR);
    x[i] *= g;
  }
  const gain = db(o.level - loudest(x)), s = n(at);
  for (let i = 0; i < x.length && s + i < mix.length; i++) mix[s + i] += x[i] * gain;
}

// synthesis: only the cloud hum
function hum(dur) {
  const x = new Float32Array(n(dur)); let p = 0;
  for (let i = 0; i < x.length; i++) {
    const t = i / SR; p += 2 * Math.PI * (92 + 2 * Math.sin(2 * Math.PI * 1.3 * t)) / SR;
    const am = 0.65 + 0.35 * Math.sin(2 * Math.PI * 23 * t);
    x[i] = am * (Math.sin(p) + 0.6 * Math.sin(2 * p) + 0.45 * Math.sin(3 * p) + 0.3 * Math.sin(4 * p) + 0.2 * Math.sin(5 * p) + 0.05 * rnd());
  }
  return x;
}

const SOUNDS = {
  // fire: warm low breath and crackle, never a hard clap
  boule_de_feu: [1.45, m => {
    layer(m, 267887, 0.00, { from: 0.03, dur: 0.30, rate: 1.1, hp: 90, level: -21, fin: 0.04, fout: 0.14 });
    layer(m, 714566, 0.10, { from: 0.20, dur: 0.50, hp: 900, level: -33, fin: 0.05, fout: 0.08 });
    layer(m, 539972, 0.60, { from: 0.00, dur: 0.42, hp: 60, level: -17, fout: 0.20 });
    layer(m, 412558, 0.62, { from: 0.45, dur: 0.30, hp: 120, level: -25, fin: 0.02, fout: 0.18 });
    layer(m, 714566, 0.90, { from: 1.10, dur: 0.40, hp: 1200, level: -30, fout: 0.30 });
  }],
  depart_de_feu: [5.8, m => {
    layer(m, 412558, 0.00, { from: 0.11, dur: 0.14, level: -26, fout: 0.04 });
    layer(m, 267887, 0.04, { from: 0.05, dur: 0.24, rate: 1.35, hp: 250, level: -27, fin: 0.05, fout: 0.10 });
    const grow = (p, t) => Math.min(1, 0.22 + 0.78 * t / 4) * (t > 4.6 ? Math.max(0, 1 - (t - 4.6) / 0.9) : 1);
    layer(m, 714566, 0.30, { from: 0.10, loopTo: 2.10, dur: 5.50, hp: 500, level: -23, fin: 0.15, fout: 0.20, env: grow });
    layer(m, 242721, 0.80, { from: 1.50, dur: 5.00, hp: 70, lp: 1400, level: -27, fin: 1.2, fout: 0.50, env: (p, t) => 0.25 + 0.75 * Math.min(1, t / 3.2) });
    for (const at of [3.1, 3.6]) layer(m, 539972, at, { from: 0.02, dur: 0.16, hp: 300, level: -23, fout: 0.10 });
  }],
  // lightning: dry, high, instant; silence right after
  eclair: [0.75, m => {
    layer(m, 871766, 0.00, { from: 2.00, dur: 0.245, hp: 3000, level: -30, fin: 0.05, fout: 0.008, env: p => 0.35 + 0.65 * p });
    layer(m, 559842, 0.25, { from: 0.176, dur: 0.20, hp: 250, level: -16, fin: 0.001, fout: 0.12 });
    layer(m, 871766, 0.26, { from: 8.10, dur: 0.14, hp: 2000, level: -24, fin: 0.004, fout: 0.09 });
    layer(m, 871766, 0.36, { from: 5.20, dur: 0.07, hp: 3500, level: -27, fout: 0.04 });
  }],
  nuage: [3.85, m => {
    layer(m, 871766, 0.00, { from: 3.10, dur: 0.38, hp: 1800, level: -28, fin: 0.20, fout: 0.10 });
    layer(m, hum(3.0), 0.40, { dur: 3.0, lp: 700, level: -31, fin: 0.35, fout: 0.05, env: (p, t) => t > 2.3 ? 1 + 0.5 * (t - 2.3) / 0.7 : 1 });
    layer(m, 871766, 0.60, { from: 0.40, dur: 2.70, hp: 4000, level: -38, fin: 0.3, fout: 0.1 });
    for (const [at, r, l] of [[2.70, 1.0, -26], [2.98, 1.12, -24], [3.20, 1.25, -22]])
      layer(m, 559842, at, { from: 0.178, dur: 0.035, rate: r, hp: 1500, level: l, fin: 0.001, fout: 0.020 });
    layer(m, 559842, 3.40, { from: 0.176, dur: 0.25, rate: 0.82, hp: 120, level: -15, fin: 0.001, fout: 0.15 });
    layer(m, 760212, 3.405, { from: 1.93, dur: 0.34, hp: 80, lp: 2500, level: -19, fin: 0.005, fout: 0.22 });
    layer(m, 871766, 3.43, { from: 6.30, dur: 0.22, hp: 2200, level: -27, fout: 0.15 });
  }],
  // water: rounded mids that swell and flow, soft attacks
  vague: [1.45, m => {
    layer(m, 611289, 0.00, { from: 0.36, dur: 0.22, hp: 150, lp: 5000, level: -26, fin: 0.06, fout: 0.08 });
    layer(m, 679400, 0.10, { from: 0.45, dur: 0.90, hp: 180, lp: 6000, level: -19, fin: 0.35, fout: 0.14, env: p => 0.35 + 0.65 * p });
    layer(m, 316590, 0.15, { from: 0.10, dur: 0.80, hp: 90, lp: 3500, level: -23, fin: 0.40, fout: 0.15 });
    layer(m, 469608, 0.93, { from: 0.00, dur: 0.48, hp: 120, lp: 7000, level: -18, fin: 0.008, fout: 0.30 });
  }],
  tourbillon: [3.7, m => {
    const spin = (p, t) => 0.68 + 0.32 * Math.sin(2 * Math.PI * (1.1 + 0.5 * p) * t - Math.PI / 2);
    layer(m, 316590, 0.00, { from: 0.15, dur: 0.45, hp: 120, lp: 3000, level: -25, fin: 0.25, fout: 0.20 });
    layer(m, 679400, 0.20, { from: 0.55, loopTo: 1.75, xf: 0.3, dur: 3.45, hp: 150, lp: 2800, level: -23, fin: 0.35, fout: 0.45, env: spin });
    layer(m, 316590, 0.25, { from: 0.25, loopTo: 1.00, xf: 0.25, dur: 3.40, hp: 90, lp: 1200, level: -27, fin: 0.40, fout: 0.50, env: (p, t) => spin(p, t + 0.3) });
  }],
  // ice: short dry cracks, then nothing moves
  glace_court: [0.75, m => {
    layer(m, 624163, 0.00, { from: 0.045, dur: 0.20, hp: 500, level: -19, fin: 0.001, fout: 0.08 });
    layer(m, 764657, 0.07, { from: 0.76, dur: 0.20, hp: 1500, level: -23, fin: 0.002, fout: 0.08 });
    layer(m, 566448, 0.16, { from: 0.325, dur: 0.50, hp: 1800, level: -22, fin: 0.001, fout: 0.30 });
  }],
  // stone: scrape, a gap, one low hit, a few heavy pieces
  pierre_court: [1.25, m => {
    layer(m, 569745, 0.00, { from: 2.35, dur: 0.30, rate: 0.75, hp: 90, lp: 4000, level: -26, fin: 0.08, fout: 0.05 });
    layer(m, 711657, 0.42, { from: 0.005, dur: 0.45, rate: 0.8, hp: 45, level: -17.5, fin: 0.001, fout: 0.20 });
    layer(m, 350749, 0.425, { from: 0.91, dur: 0.30, rate: 0.85, hp: 100, level: -22.5, fin: 0.001, fout: 0.15 });
    layer(m, 569745, 0.55, { from: 0.55, dur: 0.55, rate: 0.7, hp: 150, lp: 5000, level: -28, fin: 0.02, fout: 0.35 });
  }],
};

const meta = {};
for (const [name, [dur, build]] of Object.entries(SOUNDS)) {
  current = name; seed = 7;
  let m = new Float32Array(n(dur));
  build(m);
  m = biquad(m, 'hp', 40);
  const fout = n(0.02);
  for (let i = 0; i < fout; i++) m[m.length - 1 - i] *= i / fout;
  let pk = 0; for (const v of m) pk = Math.max(pk, Math.abs(v));
  const trim = Math.min(1, db(-3) / pk);
  const buf = Buffer.alloc(44 + m.length * 2);
  buf.write('RIFF', 0); buf.writeUInt32LE(36 + m.length * 2, 4); buf.write('WAVEfmt ', 8); buf.writeUInt32LE(16, 16);
  buf.writeUInt16LE(1, 20); buf.writeUInt16LE(1, 22); buf.writeUInt32LE(SR, 24); buf.writeUInt32LE(SR * 2, 28);
  buf.writeUInt16LE(2, 32); buf.writeUInt16LE(16, 34); buf.write('data', 36); buf.writeUInt32LE(m.length * 2, 40);
  for (let i = 0; i < m.length; i++) buf.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(m[i] * trim * 32767))), 44 + i * 2);
  const wav = path.join(OUT, `${name}.wav`);
  fs.writeFileSync(wav, buf);
  execFileSync('ffmpeg', ['-v', 'error', '-y', '-i', wav, '-b:a', '192k', path.join(OUT, `${name}.mp3`)]);
  meta[name] = +(20 * Math.log10(trim)).toFixed(1);
}

let md = '# Sources des sons de sorts\n\nEnregistrements CC0 1.0 (domaine public), livrés avec le skill `sfx-designer` sur cette machine. Synthèse : le seul bourdon du Nuage. Aucun téléchargement. Fichier écrit par `src/gen.mjs`.\n\n| Source | Auteur | Licence | Utilisé dans |\n|---|---|---|---|\n';
for (const [id, set] of Object.entries(used)) {
  const s = manifest[`fs${id}.mp3`];
  md += `| [${s.name}](${s.url}) | ${s.username} | CC0 1.0 | ${[...set].join(', ')} |\n`;
}
fs.writeFileSync(path.join(OUT, 'SOURCES.md'), md);
console.log('peak trims (dB):', JSON.stringify(meta));
