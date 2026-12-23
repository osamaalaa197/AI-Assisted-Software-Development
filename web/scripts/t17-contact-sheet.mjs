// T-17 TC-081: one self-contained HTML page for the AI Lead's review of the screen baselines (no dependency).
// For each screen and region it shows the four variants — AR/EN × 1366/390 px — side by side, labelled with the SCR id,
// the prototype version read from the prototype file, and the commit the baselines were captured from.
//   node scripts/t17-contact-sheet.mjs <baseline-dir> <out.html>
// Environment: CAPTURE_SHA or GITHUB_SHA (commit), GITHUB_SERVER_URL / GITHUB_REPOSITORY / GITHUB_RUN_ID (run link; optional).
import { execFileSync } from 'node:child_process';
import { readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const [dir, out] = process.argv.slice(2);
if (!dir || !out) throw new Error('usage: t17-contact-sheet.mjs <baseline-dir> <out.html>');
const repo = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const protoPath = join(repo, 'docs/02-product-design/prototype/index.html');
const proto = readFileSync(protoPath, 'utf8');

// The prototype's own version marks are CSS section comments like "/* ---- v1.4.5 (2026-12-16 ...". Highest one wins.
const marks = [...proto.matchAll(/\/\*\s*-*\s*v(\d+)\.(\d+)\.(\d+)\b[^*]*/g)].map((m) => ({ v: m.slice(1, 4).map(Number), text: m[0].trim().slice(0, 140) }));
marks.sort((a, b) => a.v[0] - b.v[0] || a.v[1] - b.v[1] || a.v[2] - b.v[2]);
const latest = marks.at(-1);
const version = latest ? `v${latest.v.join('.')}` : 'no version mark found';
const blob = createHash('sha1').update(Buffer.concat([Buffer.from(`blob ${Buffer.byteLength(proto)}\0`), readFileSync(protoPath)])).digest('hex');
let lastCommit = '';
try {
  lastCommit = execFileSync('git', ['log', '-1', '--format=%h %ad', '--date=short', '--', 'docs/02-product-design/prototype/index.html'], { cwd: repo }).toString().trim();
} catch { /* not a git checkout */ }
const sha = process.env.CAPTURE_SHA ?? process.env.GITHUB_SHA ?? 'local';
const run = process.env.GITHUB_RUN_ID && process.env.GITHUB_REPOSITORY
  ? `${process.env.GITHUB_SERVER_URL ?? 'https://github.com'}/${process.env.GITHUB_REPOSITORY}/actions/runs/${process.env.GITHUB_RUN_ID}` : '';

const files = readdirSync(dir).filter((f) => /^screens-.*\.png$/.test(f)).sort();
const screens = new Map();
for (const f of files) {
  const m = /^screens-(scr\d\d-[a-z0-9-]+?)-([a-z0-9]+)-(ar|en)-(1366|390)\.png$/.exec(f);
  if (!m) throw new Error(`unexpected baseline name ${f}`);
  const [, screen, region, lang, size] = m;
  const regions = screens.get(screen) ?? new Map();
  const variants = regions.get(region) ?? {};
  variants[`${lang}-${size}`] = f;
  regions.set(region, variants);
  screens.set(screen, regions);
}
const esc = (s) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;');
const img = (f) => (f ? `<img alt="${esc(f)}" src="data:image/png;base64,${readFileSync(join(dir, f)).toString('base64')}">` : '<em>not captured (region not shown at this width)</em>');

let body = '';
for (const [screen, regions] of screens) {
  body += `<section><h2>${esc(screen.toUpperCase())}</h2>`;
  for (const [region, v] of regions) {
    body += `<h3>${esc(screen)} · ${esc(region)}</h3><div class="grid">`;
    for (const key of ['ar-1366', 'en-1366', 'ar-390', 'en-390']) {
      body += `<figure><figcaption>${esc(screen)} · ${esc(region)} · ${key.replace('-', ' · ')} px</figcaption>${img(v[key])}</figure>`;
    }
    body += '</div>';
  }
  body += '</section>';
}

writeFileSync(out, `<!doctype html><html lang="en"><head><meta charset="utf-8"><title>TC-081 screen baselines — contact sheet</title>
<style>body{font:14px system-ui,sans-serif;margin:16px;background:#fff;color:#111}h1{font-size:20px}h2{margin-top:32px;border-top:2px solid #999;padding-top:8px}h3{margin:16px 0 4px;font-size:14px}
.meta{background:#f3f3f3;padding:8px 12px;border-radius:6px;line-height:1.6}.grid{display:grid;grid-template-columns:1fr 1fr;gap:12px;align-items:start}
figure{margin:0;border:1px solid #ccc;padding:6px;overflow:auto}figcaption{font-size:12px;color:#444;margin-bottom:4px}img{max-width:100%;height:auto;display:block}
@media (max-width:900px){.grid{grid-template-columns:1fr}}</style></head><body>
<h1>TC-081 screen baselines — captured from the G2 prototype, data masked</h1>
<div class="meta">
<div><b>Prototype file:</b> docs/02-product-design/prototype/index.html — latest version mark in the file: <b>${esc(version)}</b>${latest ? ` (“${esc(latest.text)}”)` : ''}</div>
<div><b>Prototype last commit:</b> ${esc(lastCommit)} · <b>blob</b> ${blob}</div>
<div><b>Captured from commit:</b> ${esc(sha)}${run ? ` · <a href="${run}">CI run</a>` : ''}</div>
<div><b>TC-081 (test-cases.md) names:</b> G2 prototype v1.4.4. <b>G2 is not approved</b>; the prototype file was not edited.</div>
<div><b>Masked (magenta):</b> data-bearing parts only — numbers, names, values, inputs. Browser: Chromium, light, Admin, “Show proposals” off. ${files.length} images, ${screens.size} screens.</div>
</div>${body}</body></html>`);
console.log(`contact sheet: ${out} (${files.length} images, ${screens.size} screens, prototype ${version}, commit ${sha})`);
