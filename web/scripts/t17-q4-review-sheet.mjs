// T-17 Q4: one self-contained HTML page with exactly the baselines of the AI Lead's review set (t17-q4-review-set.json),
// each read from git at the commit that wrote it, numbered and named, with its SHA-256, size and whether it is the
// baseline in use now (same bytes as the working tree) or superseded by a later commit. Nothing is captured here.
//   node scripts/t17-q4-review-sheet.mjs scripts/t17-q4-review-set.json <out.html>   (needs the full git history)
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const [setPath, out] = process.argv.slice(2);
if (!setPath || !out) throw new Error('usage: t17-q4-review-sheet.mjs <review-set.json> <out.html>');
const repo = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const BASE = 'web/src/test/visual/baseline';
const git = (...args) => execFileSync('git', args, { cwd: repo, maxBuffer: 64 * 1024 * 1024 });
const set = JSON.parse(readFileSync(setPath, 'utf8'));
const esc = (s) => String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
const sha256 = (b) => createHash('sha256').update(b).digest('hex');
const head = process.env.CAPTURE_SHA ?? process.env.GITHUB_SHA ?? git('rev-parse', 'HEAD').toString().trim();
const run = process.env.GITHUB_RUN_ID && process.env.GITHUB_REPOSITORY
  ? `${process.env.GITHUB_SERVER_URL ?? 'https://github.com'}/${process.env.GITHUB_REPOSITORY}/actions/runs/${process.env.GITHUB_RUN_ID}` : '';

const rows = set.files.map((entry, i) => {
  const full = git('rev-parse', entry.commit).toString().trim();
  const bytes = git('show', `${full}:${BASE}/${entry.file}`);
  const current = existsSync(join(repo, BASE, entry.file)) ? readFileSync(join(repo, BASE, entry.file)) : null;
  const inUse = current !== null && Buffer.compare(current, bytes) === 0;
  const later = inUse ? '' : git('log', '-1', '--format=%h', `${full}..HEAD`, '--', `${BASE}/${entry.file}`).toString().trim();
  return {
    n: i + 1, ...entry, full, sha: sha256(bytes), width: bytes.readUInt32BE(16), height: bytes.readUInt32BE(20),
    status: inUse ? 'baseline in use at this commit' : `superseded by ${later || 'a later commit'} (not in use)`,
    inUse, data: bytes.toString('base64'),
  };
});
if (rows.length !== 15) throw new Error(`the review set has ${rows.length} files, expected 15`);

const html = `<!doctype html><html lang="en"><head><meta charset="utf-8"><title>TC-081 Q4 review set — ${rows.length} baselines</title>
<style>body{font:14px system-ui,sans-serif;margin:16px;color:#111}table{border-collapse:collapse;margin:12px 0}td,th{border:1px solid #ccc;padding:4px 8px;text-align:left;font-size:12px}
.meta{background:#f3f3f3;padding:8px 12px;border-radius:6px;line-height:1.6}figure{margin:16px 0;border:1px solid #ccc;padding:8px}figcaption{font-size:13px;margin-bottom:6px}
.sup{background:#fff4e5}img{display:block;max-width:100%;height:auto;border:1px dashed #999}code{font-size:12px}</style></head><body>
<h1>TC-081 — Q4 review set: ${rows.length} prototype baselines</h1>
<div class="meta"><div>${esc(set.note)}</div>
<div><b>Sheet built from commit:</b> ${esc(head)}${run ? ` · <a href="${esc(run)}">CI run</a>` : ''}</div>
<div><b>Status:</b> for the AI Lead's review. These files do not count until he reviews them (Q4 open for this set only).</div></div>
<table><tr><th>#</th><th>File</th><th>Written by</th><th>Size (px)</th><th>SHA-256</th><th>Status</th></tr>
${rows.map((r) => `<tr${r.inUse ? '' : ' class="sup"'}><td>${r.n}</td><td><code>${esc(r.file)}</code></td><td>${esc(r.commit)}</td><td>${r.width}×${r.height}</td><td><code>${r.sha}</code></td><td>${esc(r.status)}</td></tr>`).join('\n')}
</table>
${rows.map((r) => `<figure${r.inUse ? '' : ' class="sup"'}><figcaption><b>${r.n}. ${esc(r.file)}</b> — ${esc(r.commit)} · ${r.width}×${r.height} · ${esc(r.status)}</figcaption><img alt="${esc(r.file)} at ${esc(r.commit)}" src="data:image/png;base64,${r.data}"></figure>`).join('\n')}
</body></html>`;
writeFileSync(out, html);
console.log(rows.map((r) => `${r.n}\t${r.commit}\t${r.file}\t${r.width}x${r.height}\t${r.sha}\t${r.status}`).join('\n'));
