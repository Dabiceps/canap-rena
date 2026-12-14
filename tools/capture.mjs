// QA capture (tools-dev, J1 pass 5). The game photographs itself (-capture) and writes events.log; this script
// only launches the exe, waits for it to quit (-quitAfter), and builds ONE contact sheet from the PNGs with ffmpeg.
// Usage: node tools/capture.mjs [--exe path] [--duration 40] [--every 5] [--out dir] [-- game args...]
// Default exe: game/Builds/J1_P5/CanapRena.exe. Output: docs/qa/captures/<date>/ (shot_*.png, events.log, contact.png).
// ffmpeg must be on PATH (or FFMPEG_PATH) for the sheet. No npm dependency.
import { spawn, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readdirSync, readFileSync, statSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const opt = { exe: join(root, 'game', 'Builds', 'J1_P5', 'CanapRena.exe'), duration: 40, every: 5, out: null };
const allArgv = process.argv.slice(2);
const dd = allArgv.indexOf('--');
const argv = dd < 0 ? allArgv : allArgv.slice(0, dd);
const extraArgs = dd < 0 ? [] : allArgv.slice(dd + 1); // forwarded to the game: node capture.mjs --duration 60 -- -suddenDeathStart 12
for (let i = 0; i < argv.length; i += 2) {
  const v = argv[i + 1];
  if (argv[i] === '--exe') opt.exe = resolve(v);
  else if (argv[i] === '--duration') opt.duration = Number(v);
  else if (argv[i] === '--every') opt.every = Number(v);
  else if (argv[i] === '--out') opt.out = resolve(v);
  else { console.error('Unknown argument ' + argv[i]); process.exit(2); }
}
if (!(opt.duration > 0)) { console.error('Bad --duration'); process.exit(2); }
if (!(opt.every > 0)) { console.error('Bad --every'); process.exit(2); }
if (!existsSync(opt.exe)) { console.error('Failed: exe not found: ' + opt.exe); process.exit(2); }

const ffmpeg = process.env.FFMPEG_PATH || 'ffmpeg';
const stamp = new Date().toISOString().replace(/[:T]/g, '-').slice(0, 19);
const outDir = opt.out ?? join(root, 'docs', 'qa', 'captures', stamp);
mkdirSync(outDir, { recursive: true });

function killTree(pid) { spawnSync('taskkill', ['/PID', String(pid), '/T', '/F'], { stdio: 'ignore' }); }

// A previous run may have left an exe behind (it would lock files and steal the GPU).
spawnSync('taskkill', ['/IM', 'CanapRena.exe', '/F'], { stdio: 'ignore' });

const args = ['-mute', '-demo', '-capture', outDir, '-captureEvery', String(opt.every), '-quitAfter', String(opt.duration),
  '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720', ...extraArgs];
const game = spawn(opt.exe, args, { stdio: 'ignore' });
const cleanup = () => { if (game.pid && game.exitCode === null) killTree(game.pid); };
process.on('exit', cleanup);
for (const sig of ['SIGINT', 'SIGTERM', 'SIGBREAK']) process.on(sig, () => { cleanup(); process.exit(130); });

let exitCode = 0;
const timeoutMs = (opt.duration + 30) * 1000;
const done = await new Promise(res => {
  const timer = setTimeout(() => { killTree(game.pid); res('timeout'); }, timeoutMs);
  game.on('error', e => { clearTimeout(timer); console.error('exe error: ' + e.message); res('error'); });
  game.on('exit', code => { clearTimeout(timer); res(code); });
});
if (done === 'timeout') { console.error(`Failed: the game did not quit within ${opt.duration + 30} s, killed.`); exitCode = 1; }
else if (done === 'error') exitCode = 1;
else if (done !== 0) { console.error('Game exit code: ' + done); exitCode = 1; }

// PNGs: a still image (all files the same size) or no file means the capture failed.
const pngs = existsSync(outDir) ? readdirSync(outDir).filter(f => /^shot_.*\.png$/.test(f)).sort() : [];
const sizes = pngs.map(f => statSync(join(outDir, f)).size);
const empty = pngs.length === 0 || (pngs.length > 1 && new Set(sizes).size === 1);
if (empty) { console.log('capture vide : ' + (pngs.length === 0 ? 'aucun PNG' : `${pngs.length} PNG de même taille (${sizes[0]} octets)`)); exitCode = exitCode || 1; }

let sheet = null;
if (pngs.length > 0) {
  // At most 9 frames, evenly picked, 3x3 tiles of 640 px: one readable image.
  const pick = pngs.length <= 9 ? pngs : Array.from({ length: 9 }, (_, i) => pngs[Math.round(i * (pngs.length - 1) / 8)]);
  const cols = Math.min(3, pick.length), rows = Math.ceil(pick.length / cols);
  const inputs = pick.flatMap(f => ['-i', join(outDir, f)]);
  const filter = pick.map((_, i) => `[${i}:v]scale=640:-1[s${i}]`).join(';') + ';' +
    pick.map((_, i) => `[s${i}]`).join('') + `xstack=inputs=${pick.length}:layout=` +
    pick.map((_, i) => `${(i % cols) * 640}_${Math.floor(i / cols) * 360}`).join('|') + '[out]';
  const target = join(outDir, 'contact.png');
  const r = spawnSync(ffmpeg, ['-y', '-loglevel', 'error', ...inputs, '-filter_complex', filter, '-map', '[out]', '-frames:v', '1', target], { stdio: 'inherit' });
  if (r.status === 0 && existsSync(target)) sheet = target;
  else console.error('Contact sheet failed (the PNGs are kept).');
}

const logPath = join(outDir, 'events.log');
console.log('Sheet: ' + (sheet ?? '(none)'));
console.log('Log: ' + (existsSync(logPath) ? logPath : '(missing)'));
if (existsSync(logPath)) {
  const lines = readFileSync(logPath, 'utf8').split(/\r?\n/).filter(l => /\bphase\b|\bsummary\b/.test(l));
  console.log(lines.join('\n') || '(no phase / summary line)');
}
process.exit(exitCode);
