// Opens preview/index.html in headless Chrome and uses its controls. Needs Chrome or Chromium; set CHROME to its path
// if it is not found. `--page <file>` checks another copy of the page.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const pageArg = process.argv.indexOf('--page');
const page = pageArg > 0 ? process.argv[pageArg + 1] : join(root, 'preview', 'index.html');

// Runs inside the page, after its own script
function probe() {
  const results = [];
  const check = (name, ok, detail) => results.push([name, !!ok, ok ? '' : JSON.stringify(detail) ?? '']);
  const $ = id => document.getElementById(id);
  const alerts = [];
  window.alert = message => alerts.push(message);
  const set = (id, value, event = 'change') => { $(id).value = value; $(id).dispatchEvent(new Event(event, { bubbles: true })); };
  const exported = () => JSON.parse($('neJsonText').value);
  const importJson = value => {
    $('neJsonText').value = typeof value === 'string' ? value : JSON.stringify(value);
    $('neBtnApplyJson').click();
  };
  const solved = () => /PASS/.test($('neVictoryBadge').textContent);
  const openPuzzle = i => { $('puzzleButtons').children[i].click(); $('btnOpenPuzzleInEditor').click(); return exported(); };

  try {
    $('neBtnToggleJsonBox').click();

    const count = $('puzzleButtons').children.length;
    check('twelve puzzles are listed', count === 12, count);
    for (let i = 0; i < count; i++) {
      const doc = openPuzzle(i);
      check(`puzzle ${i + 1} opens in the editor and is solved`, solved() && doc.victory && doc.description && doc.palette?.length > 1, doc);
      importJson(doc);
      check(`puzzle ${i + 1} survives export and import`, JSON.stringify(exported()) === JSON.stringify(doc), exported());
    }

    const wobble = { ...openPuzzle(1), foldSymmetry: 8, maxTicks: 9, description: 'mine', palette: ['SquareNand', 'FlipLine'] };
    wobble.victory = { targetOutputNode: 'out', targetCodon: 'UUC', targetAminoAcid: 'Phe' };
    importJson(wobble);
    let doc = exported();
    check('every level field is kept', doc.foldSymmetry === 8 && doc.maxTicks === 9 && doc.description === 'mine' &&
      doc.palette.join() === 'SquareNand,FlipLine' && doc.victory.targetCodon === 'UUC' && doc.victory.targetAminoAcid === 'Phe', doc);
    check('codon and amino acid rules are met', solved(), $('neVictoryBadge').textContent);
    set('neTargetCodon', 'aug');
    check('an unmet rule is not shown as solved', !solved() && exported().victory.targetCodon === 'AUG', exported().victory);

    const a = { id: 'a', kind: 'Input', codon: 'AUG' };
    const broken = {
      'not JSON': '{',
      'no nodes': { nodes: [], wires: [] },
      'unknown schema': { schemaVersion: '2.0', nodes: [a], wires: [] },
      'repeated id': { nodes: [a, a], wires: [] },
      'unknown gate': { nodes: [{ id: 'a', kind: 'toString' }], wires: [] },
      'invalid codon': { nodes: [{ ...a, codon: 'AXG' }], wires: [] },
      'invalid line': { nodes: [{ id: 'a', kind: 'FlipLine', lineParam: 7 }], wires: [] },
      'wire to nowhere': { nodes: [a], wires: [{ from: 'a', to: 'ghost' }] },
      'invalid slot': { nodes: [a], wires: [{ from: 'a', to: 'a', slot: 2 }] },
      'invalid hexagram': { nodes: [a], wires: [], victory: { targetHexagram: 65 } },
      'invalid palette': { nodes: [a], wires: [], palette: ['Input'] },
    };
    for (const [name, value] of Object.entries(broken)) {
      importJson(wobble);
      const before = $('neStatusBadge').textContent;
      alerts.length = 0;
      importJson(value);
      check(`import is refused: ${name}`, alerts.length === 1 && $('neStatusBadge').textContent === before, alerts);
    }

    const weave = text => { set('fastaInput', text, 'input'); return peptide(); };
    const peptide = () => [...$('fastaPeptideRibbon').children].map(c => c.textContent).join('');
    check('the loom stops at the first STOP', weave('CCATGAAATAAGGGCCC') === 'MK*', peptide());
    check('the first record is woven', weave('>one\nATGAAA\n>two\nATGCCCCCC') === 'MK', peptide());
    set('fastaRecord', '1');
    check('another record can be chosen', peptide() === 'MPP', peptide());
    const presets = [...$('fastaPresetButtons').children].map((_, i) => { $('fastaPresetButtons').children[i].click(); return peptide(); });
    check('four gene presets are woven', presets.length === 4 && presets.every(p => p.length > 5), presets);

    openPuzzle(0);
    const zh = [document.documentElement.lang, $('neDescription').value];
    $('btnLang').click();
    const en = [document.documentElement.lang, $('neDescription').value];
    check('the language button translates the page', /[一-鿿]/.test(zh[1]) && !/[一-鿿]{4}/.test(en[1]) && zh[0] !== en[0], { zh, en });
    alerts.length = 0;
    importJson(broken['wire to nowhere']);
    check('messages follow the language', alerts.length === 1 && !/[一-鿿]/.test(alerts[0]), alerts);
  } catch (e) {
    check('the page runs without errors', false, String(e.stack));
  }
  document.body.textContent = '';
  const out = document.createElement('pre');
  out.textContent = 'RESULT' + encodeURIComponent(JSON.stringify(results)) + 'END';
  document.body.appendChild(out);
}

const chrome = [
  process.env.CHROME, '/usr/bin/google-chrome', '/usr/bin/chromium', '/usr/bin/chromium-browser',
  '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
].find(p => p && existsSync(p));
if (!chrome) { console.error('Chrome not found. Set CHROME to its path.'); process.exit(1); }

const temp = mkdtempSync(join(tmpdir(), 'biochem-web-'));
try {
  const html = readFileSync(page, 'utf8');
  const end = html.lastIndexOf('</body>');
  const file = join(temp, 'page.html');
  writeFileSync(file, `${html.slice(0, end)}<script>window.addEventListener('load', ${probe});</script>${html.slice(end)}`);
  const dom = execFileSync(chrome, [
    '--headless=new', '--no-sandbox', '--disable-gpu', `--user-data-dir=${join(temp, 'profile')}`, '--no-first-run',
    // The styling CDN is not needed here and must not decide the outcome
    '--host-resolver-rules=MAP * ~NOTFOUND', '--virtual-time-budget=10000', '--dump-dom',
    `${pathToFileURL(file)}?lang=zh-Hant`,
  ], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'], timeout: 60000, maxBuffer: 1 << 26 });
  const match = dom.match(/RESULT(%5B.*?)END/);
  if (!match) throw new Error('The page did not finish loading.');
  const results = JSON.parse(decodeURIComponent(match[1]));
  const failed = results.filter(([, ok]) => !ok);
  for (const [name, , detail] of failed) console.error(`FAIL ${name}: ${detail.slice(0, 300)}`);
  console.log(`${results.length - failed.length} of ${results.length} web checks passed`);
  if (failed.length) process.exitCode = 1;
} finally {
  rmSync(temp, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 });
}
