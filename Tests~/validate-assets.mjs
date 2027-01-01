// Checks what `dotnet test` cannot see: page script syntax and every JSON file Unity reads.
import { readFileSync, readdirSync } from 'node:fs';
import { dirname, join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';
import vm from 'node:vm';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const errors = [];
const check = (ok, message) => { if (!ok) errors.push(message); };

function* files(dir) {
  for (const e of readdirSync(dir, { withFileTypes: true })) {
    if (e.name.startsWith('.') || e.name === 'node_modules') continue;
    const path = join(dir, e.name);
    if (e.isDirectory()) yield* files(path); else yield path;
  }
}

let jsonCount = 0;
const asmdefs = [];
for (const path of files(root)) {
  if (!/\.(json|asmdef)$/.test(path)) continue;
  jsonCount++;
  const name = relative(root, path);
  try {
    const data = JSON.parse(readFileSync(path, 'utf8'));
    if (path.endsWith('.asmdef')) asmdefs.push([name, data]);
  } catch (e) { errors.push(`${name}: ${e.message}`); }
}
const known = new Set(asmdefs.map(([, a]) => a.name));
for (const [name, a] of asmdefs) {
  check(a.name, `${name}: missing name`);
  for (const r of a.references ?? []) if (r.startsWith('BioChemBitCodec')) check(known.has(r), `${name}: unknown reference ${r}`);
}

const pkg = JSON.parse(readFileSync(join(root, 'package.json'), 'utf8'));
check(/^com\.[a-z0-9.-]+$/.test(pkg.name ?? ''), 'package.json: invalid name');
check(/^\d+\.\d+\.\d+$/.test(pkg.version ?? ''), 'package.json: invalid version');
check(/^\d{4}\.\d$/.test(pkg.unity ?? ''), 'package.json: invalid unity');
for (const s of pkg.samples ?? []) {
  try { readdirSync(join(root, s.path)); } catch { errors.push(`package.json: sample path ${s.path} not found`); }
}
check(readFileSync(join(root, 'CHANGELOG.md'), 'utf8').includes(`## [${pkg.version}]`), `CHANGELOG.md: no entry for ${pkg.version}`);

const html = readFileSync(join(root, 'preview', 'index.html'), 'utf8');
const scripts = [...html.matchAll(/<script>([\s\S]*?)<\/script>/g)].map(m => m[1]);
check(scripts.length > 0, 'preview/index.html: no inline script found');
for (const s of scripts) {
  try { new vm.Script(s, { filename: 'preview/index.html' }); } catch (e) { errors.push(`preview/index.html: ${e.message}`); }
}

if (errors.length) { console.error(errors.join('\n')); process.exit(1); }
console.log(`OK: ${jsonCount} JSON files, ${asmdefs.length} asmdefs, ${scripts.length} page script(s)`);
