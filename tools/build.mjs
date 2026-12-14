// Windows build of IlotTest from the command line (tools-dev, J1 pass 4).
// Usage: node tools/build.mjs [outputFolder]      (default Builds/J1_P5, relative to the project)
// Env: PROJECT_PATH (default <root>/game; the log follows it), UNITY_PATH, BUILD_TIMEOUT_MIN (default 30).
// Unity is found from game/ProjectSettings/ProjectVersion.txt (UNITY_PATH overrides the exe path).
// Only the lines that matter are printed (error CS|Exception|Failed|Build succeeded, 30 max). Exit code = Unity's.
import { spawnSync } from 'node:child_process';
import { existsSync, readFileSync, mkdirSync, rmSync } from 'node:fs';
import { dirname, join, resolve, isAbsolute } from 'node:path';
import { fileURLToPath } from 'node:url';
import os from 'node:os';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
// PROJECT_PATH lets the lead dev build a copy of the project while the editor has game/ open.
const project = process.env.PROJECT_PATH || join(root, 'game');

function findUnity() {
  if (process.env.UNITY_PATH) return process.env.UNITY_PATH;
  const versionFile = join(project, 'ProjectSettings', 'ProjectVersion.txt');
  const m = /m_EditorVersion:\s*(\S+)/.exec(readFileSync(versionFile, 'utf8'));
  if (!m) throw new Error('No m_EditorVersion in ' + versionFile);
  const version = m[1];
  const bases = [];
  if (process.env.ProgramFiles) bases.push(join(process.env.ProgramFiles, 'Unity', 'Hub', 'Editor'));
  if (process.env.APPDATA) {
    try {
      const custom = JSON.parse(readFileSync(join(process.env.APPDATA, 'UnityHub', 'secondaryInstallPath.json'), 'utf8'));
      if (typeof custom === 'string' && custom) bases.push(custom);
    } catch { /* no custom install folder */ }
  }
  for (const b of bases) {
    const exe = join(b, version, 'Editor', 'Unity.exe');
    if (existsSync(exe)) return exe;
  }
  throw new Error(`Unity ${version} not found (looked in: ${bases.join(', ') || 'nothing'}). Set UNITY_PATH.`);
}

const out = process.argv[2] ?? 'Builds/J1_P5';
const outAbs = isAbsolute(out) ? out : join(project, out);
const logDir = join(project, 'Logs');
mkdirSync(logDir, { recursive: true });
const logFile = join(logDir, 'build.log');

let unity;
try { unity = findUnity(); } catch (e) { console.error('Failed: ' + e.message); process.exit(2); }

const args = [
  '-batchmode', '-nographics', '-quit',
  '-projectPath', project,
  '-buildTarget', 'Win64',
  '-executeMethod', 'CanapRena.EditorTools.BuildCommand.BuildIlotTest',
  '-buildOutput', outAbs,
  '-logFile', logFile,
];
console.log('Unity: ' + unity);
console.log('Output: ' + join(outAbs, 'CanapRena.exe'));
const timeoutMin = Number(process.env.BUILD_TIMEOUT_MIN) || 30;
if (existsSync(logFile)) rmSync(logFile); // a stale log must not pass for this run's
const r = spawnSync(unity, args, { stdio: 'ignore', timeout: timeoutMin * 60 * 1000, killSignal: 'SIGKILL' });

let lines = [];
if (existsSync(logFile)) {
  lines = readFileSync(logFile, 'utf8').split(/\r?\n/).filter(l => /error CS|Exception|Failed|Build succeeded/.test(l));
} else {
  console.error('Failed: no build log written: projet déjà ouvert dans Unity ? (use PROJECT_PATH to build a copy)');
}
if (r.error && r.error.code === 'ETIMEDOUT') console.error(`Failed: Unity killed after ${timeoutMin} min (BUILD_TIMEOUT_MIN to change).`);
console.log(lines.slice(0, 30).join('\n') || '(no matching line, see ' + logFile + ')');
if (r.error) { console.error('Failed: ' + r.error.message); process.exit(2); }
process.exit(r.status ?? 1);
