// T-17 TC-081: one self-contained HTML page listing every difference above the threshold between the app and the
// prototype baselines: screen, region, language, size, expected (prototype) / actual (app) / diff image, and the
// numbers Playwright printed. It lists; it never accepts or waives anything (AI Lead / design approver decide).
//   node scripts/t17-diff-sheet.mjs <test-results-dir> <out.html>
import { readFileSync, readdirSync, statSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const [dir, out] = process.argv.slice(2);
if (!dir || !out) throw new Error('usage: t17-diff-sheet.mjs <test-results-dir> <out.html>');
const sha = process.env.CAPTURE_SHA ?? process.env.GITHUB_SHA ?? 'local';

// Sizes come from the PNG headers (the log mixes several regions of one test, so its numbers are not attributable).
const dims = (file) => { const b = readFileSync(file); return `${b.readUInt32BE(16)}×${b.readUInt32BE(20)} px`; };

const walk = (d) => readdirSync(d).flatMap((n) => (statSync(join(d, n)).isDirectory() ? walk(join(d, n)) : [join(d, n)]));
const items = new Map();
for (const file of walk(dir)) {
  if (/-retry\d+[\\/]/.test(file)) continue;
  const m = /screens-(scr\d\d-[a-z0-9-]+?)-([a-z0-9]+)-(ar|en)-(1366|390)-(expected|actual|diff)\.png$/.exec(file);
  if (!m) continue;
  const key = `${m[1]}|${m[2]}|${m[3]}|${m[4]}`;
  const item = items.get(key) ?? { screen: m[1], region: m[2], lang: m[3], size: m[4] };
  item[m[5]] = file;
  items.set(key, item);
}
const esc = (s) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;');
const img = (f) => (f ? `<img src="data:image/png;base64,${readFileSync(f).toString('base64')}" alt="">` : '<em>n/a</em>');
const rows = [...items.values()].sort((a, b) => `${a.screen}${a.region}${a.lang}${a.size}`.localeCompare(`${b.screen}${b.region}${b.lang}${b.size}`));
let body = '';
for (const r of rows) {
  body += `<section><h3>${esc(r.screen)} · ${esc(r.region)} · ${r.lang.toUpperCase()} · ${r.size} px</h3>
<p class="n">prototype ${r.expected ? dims(r.expected) : 'n/a'} · app ${r.actual ? dims(r.actual) : 'n/a'}</p>
<div class="grid"><figure><figcaption>prototype (baseline)</figcaption>${img(r.expected)}</figure><figure><figcaption>app</figcaption>${img(r.actual)}</figure><figure><figcaption>diff</figcaption>${img(r.diff)}</figure></div></section>`;
}
writeFileSync(out, `<!doctype html><html lang="en"><head><meta charset="utf-8"><title>TC-081 screens — differences above 2 %</title>
<style>body{font:14px system-ui,sans-serif;margin:16px}h3{margin:20px 0 2px;border-top:2px solid #999;padding-top:8px}.n{margin:0 0 6px;color:#444}
.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:8px;align-items:start}figure{margin:0;border:1px solid #ccc;padding:4px;overflow:auto}figcaption{font-size:12px;color:#444}img{max-width:100%;height:auto;display:block}
@media (max-width:900px){.grid{grid-template-columns:1fr}}</style></head><body>
<h1>TC-081 screens — ${rows.length} differences above the 2 % threshold</h1>
<p>Compared on commit ${esc(sha)}. Prototype baselines are captured on the same runner and are not committed. Nothing here is accepted or waived: each item is a defect or an acceptance request for the AI Lead to decide.</p>${body}</body></html>`);
console.log(`diff sheet: ${out} (${rows.length} differences)`);
