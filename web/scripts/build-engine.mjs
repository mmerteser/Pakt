// Publishes the engine to WebAssembly and copies the runtime into public/engine,
// where the app's Web Worker loads it from. Run before `ng build` or `ng serve`.
import { execFileSync } from 'node:child_process';
import { cpSync, mkdtempSync, readdirSync, rmSync, statSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';

const root = resolve(import.meta.dirname, '..', '..');
const target = resolve(import.meta.dirname, '..', 'public', 'engine');
const out = mkdtempSync(join(tmpdir(), 'pakt-engine-'));

execFileSync(
  'dotnet',
  ['publish', join(root, 'src', 'Pakt.Engine.Wasm'), '-c', 'Release', '-o', out, '--nologo'],
  { stdio: 'inherit' },
);

rmSync(target, { recursive: true, force: true });
cpSync(join(out, 'wwwroot', '_framework'), target, { recursive: true });
rmSync(out, { recursive: true, force: true });

let raw = 0;
let brotli = 0;
for (const name of readdirSync(target)) {
  const size = statSync(join(target, name)).size;
  if (name.endsWith('.br')) brotli += size;
  else if (!name.endsWith('.gz')) raw += size;
}
const kb = (n) => `${(n / 1024).toFixed(0)} KB`;
console.log(`engine: ${kb(raw)} raw, ${kb(brotli)} brotli -> ${target}`);
