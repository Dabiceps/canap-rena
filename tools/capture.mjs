// QA capture (tools-dev, J1 pass 4): runs the build in -mute -demo, records its window with ffmpeg (gdigrab),
// extracts still frames and ONE contact sheet (6 frames) for the QA to read.
// Usage: node tools/capture.mjs [--exe path] [--duration 40] [--shots 3,10,20,30] [--out dir]
// Default exe: game/Builds/J1_P4/CanapRena.exe. Output: docs/qa/captures/<date>/ (video.mp4, shot_*.png, contact.png).
// ffmpeg must be on PATH (or FFMPEG_PATH). No npm dependency.
import { spawn, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const opt = { exe: join(root, 'game', 'Builds', 'J1_P4', 'CanapRena.exe'), duration: 40, shots: [3, 10, 20, 30], out: null };
const argv = process.argv.slice(2);
for (let i = 0; i < argv.length; i += 2) {
  const v = argv[i + 1];
  if (argv[i] === '--exe') opt.exe = resolve(v);
  else if (argv[i] === '--duration') opt.duration = Number(v);
  else if (argv[i] === '--shots') opt.shots = v.split(',').map(Number).filter(n => Number.isFinite(n));
  else if (argv[i] === '--out') opt.out = resolve(v);
  else { console.error('Unknown argument ' + argv[i]); process.exit(2); }
}
if (!(opt.duration > 0)) { console.error('Bad --duration'); process.exit(2); }
if (!existsSync(opt.exe)) { console.error('Failed: exe not found: ' + opt.exe); process.exit(2); }

const ffmpeg = process.env.FFMPEG_PATH || 'ffmpeg';
const stamp = new Date().toISOString().replace(/[:T]/g, '-').slice(0, 19);
const outDir = opt.out ?? join(root, 'docs', 'qa', 'captures', stamp);
mkdirSync(outDir, { recursive: true });
const video = join(outDir, 'video.mp4');

const sleep = ms => new Promise(r => setTimeout(r, ms));

function windowTitle(pid) {
  const ps = spawnSync('powershell', ['-NoProfile', '-Command', `(Get-Process -Id ${pid} -ErrorAction SilentlyContinue).MainWindowTitle`], { encoding: 'utf8' });
  return (ps.stdout || '').trim();
}

function killTree(pid) {
  spawnSync('taskkill', ['/PID', String(pid), '/T', '/F'], { stdio: 'ignore' });
}

const game = spawn(opt.exe, ['-mute', '-demo', '-force-d3d11', '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720'], { stdio: 'ignore' });
let exitCode = 0;
// Never leave the exe running: kill it on any exit path, including Ctrl+C.
const cleanup = () => { if (game.pid && game.exitCode === null) killTree(game.pid); };
process.on('exit', cleanup);
for (const sig of ['SIGINT', 'SIGTERM', 'SIGBREAK']) process.on(sig, () => { cleanup(); process.exit(130); });
game.on('error', (e) => { console.error('exe error: ' + e.message); });
try {
  if (!game.pid) throw new Error('could not start the exe');
  let title = '';
  for (let i = 0; i < 40 && !title; i++) { await sleep(500); title = windowTitle(game.pid); }
  if (!title) throw new Error('game window not found after 20 s');
  console.log('Window: ' + title);
  await sleep(1500); // let the scene settle

  const rec = spawnSync(ffmpeg, [
    '-y', '-loglevel', 'error', '-f', 'gdigrab', '-framerate', '30', '-i', 'title=' + title,
    '-t', String(opt.duration), '-vf', 'scale=trunc(iw/2)*2:trunc(ih/2)*2', '-c:v', 'libx264', '-preset', 'veryfast', '-pix_fmt', 'yuv420p', video,
  ], { stdio: 'inherit', timeout: (opt.duration + 30) * 1000, killSignal: 'SIGKILL' });
  if (rec.error || rec.status !== 0 || !existsSync(video)) throw new Error('ffmpeg recording failed' + (rec.error ? ': ' + rec.error.message : ''));

  for (const t of opt.shots) {
    if (t >= opt.duration) continue;
    spawnSync(ffmpeg, ['-y', '-loglevel', 'error', '-ss', String(t), '-i', video, '-frames:v', '1', join(outDir, `shot_${String(t).padStart(3, '0')}s.png`)], { stdio: 'inherit' });
  }
  // Contact sheet: 6 frames evenly spaced over the video, 3x2.
  const sheet = spawnSync(ffmpeg, [
    '-y', '-loglevel', 'error', '-i', video,
    '-vf', `fps=6/${opt.duration},scale=640:-1,tile=3x2`, '-frames:v', '1', join(outDir, 'contact.png'),
  ], { stdio: 'inherit' });
  if (sheet.status !== 0) console.error('Contact sheet failed (stills and video are kept).');
  console.log('Output: ' + outDir);
  console.log('Read: ' + join(outDir, 'contact.png'));
} catch (e) {
  console.error('Failed: ' + e.message);
  exitCode = 1;
} finally {
  if (game.pid && game.exitCode === null) killTree(game.pid);
}
process.exit(exitCode);
