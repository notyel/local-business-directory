// Compila el CSS con Tailwind v4:
//   Styles/app.css             → wwwroot/css/site.css             (general: lo carga _Layout en todas las páginas)
//   Styles/features/{x}.css    → wwwroot/css/features/{x}.css     (por funcionalidad: solo las vistas que la piden)
//
//   node scripts/build-css.mjs           compila todo una vez (minificado) y borra salidas sin fuente
//   node scripts/build-css.mjs --watch   modo watch; detecta hojas nuevas en Styles/features. Termina al cerrarse
//                                        stdin (así lo detiene TailwindWatchService) o con Ctrl+C.
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const cli = path.join(root, 'node_modules', '@tailwindcss', 'cli', 'dist', 'index.mjs');
const featuresSrc = path.join(root, 'Styles', 'features');
const featuresOut = path.join(root, 'wwwroot', 'css', 'features');
const watch = process.argv.includes('--watch');

const features = () => fs.readdirSync(featuresSrc).filter((f) => f.endsWith('.css') && !f.startsWith('_'));

const targets = () => [
  { name: 'site', input: path.join(root, 'Styles', 'app.css'), output: path.join(root, 'wwwroot', 'css', 'site.css') },
  ...features().map((f) => ({ name: `features/${f}`, input: path.join(featuresSrc, f), output: path.join(featuresOut, f) })),
];

const children = new Map();

function run(target) {
  const args = [cli, '-i', target.input, '-o', target.output, '--minify'];
  if (watch) {
    args.push('--watch');
  }
  // stdin en «pipe»: Tailwind v4 cierra su modo watch cuando se cierra su stdin, así no quedan procesos huérfanos.
  const child = spawn(process.execPath, args, { cwd: root, stdio: ['pipe', 'pipe', 'pipe'] });
  const log = (data) => {
    for (const line of data.toString().split(/\r?\n/)) {
      const text = line.replace(/\x1b\[[0-9;]*m/g, '').trim();
      if (text && !text.startsWith('≈')) {
        console.log(`[${target.name}] ${text}`);
      }
    }
  };
  child.stdout.on('data', log);
  child.stderr.on('data', log);
  children.set(target.input, child);
  return new Promise((resolve) => child.on('close', (code) => {
    children.delete(target.input);
    resolve(code ?? 1);
  }));
}

function removeOrphans() {
  if (!fs.existsSync(featuresOut)) {
    return;
  }
  const sources = new Set(features());
  for (const file of fs.readdirSync(featuresOut)) {
    if (file.endsWith('.css') && !sources.has(file)) {
      fs.rmSync(path.join(featuresOut, file));
      console.log(`[features/${file}] eliminado (ya no existe en Styles/features)`);
    }
  }
}

fs.mkdirSync(featuresOut, { recursive: true });
removeOrphans();

if (!watch) {
  const codes = await Promise.all(targets().map(run));
  process.exit(codes.some((c) => c !== 0) ? 1 : 0);
}

targets().forEach(run);

// Hojas nuevas (o renombradas) en Styles/features: se vigilan sin reiniciar.
fs.watch(featuresSrc, () => {
  setTimeout(() => {
    for (const target of targets()) {
      if (!children.has(target.input) && fs.existsSync(target.input)) {
        run(target);
      }
    }
    for (const [input, child] of children) {
      if (!fs.existsSync(input)) {
        child.stdin.end();
      }
    }
    removeOrphans();
  }, 150);
});

const stop = () => {
  for (const child of children.values()) {
    child.stdin.end();
    child.kill();
  }
  process.exit(0);
};
process.stdin.on('end', stop);
process.stdin.on('close', stop);
process.stdin.resume();
process.on('SIGINT', stop);
process.on('SIGTERM', stop);
