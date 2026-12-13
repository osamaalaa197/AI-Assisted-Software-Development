#!/usr/bin/env python3
"""Fail when GitHub issues no longer match the generated backlog (RV-TR-22).
Compares, for every row of backlog/index.tsv: an issue exists with the "ID:" title prefix,
the title, the milestone and the body (issue numbers, search hints and lines with the {PARENTS} placeholder are
ignored, because create-backlog.sh fills in issue numbers there). Read-only: uses `gh api`
(GITHUB_TOKEN with issues: read in CI). Fix a failure with `bash scripts/github/create-backlog.sh`."""
import json, os, subprocess, sys
D = 'scripts/github/backlog'
REPO = os.environ.get('GITHUB_REPOSITORY', 'osamaalaa197/AI-Assisted-Software-Development')
issues = []
for page in range(1, 10):
    out = subprocess.run(['gh', 'api', f'repos/{REPO}/issues?state=all&per_page=100&page={page}'],
                         capture_output=True, text=True, check=True).stdout
    batch = [i for i in json.loads(out) if 'pull_request' not in i]
    issues += batch
    if len(json.loads(out)) < 100: break
by_id = {}
for i in issues:
    by_id.setdefault(i['title'].split(':', 1)[0], i)
import re
def norm(t):  # issue numbers and search hints are filled in by create-backlog.sh, so they are ignored
    out = []
    for l in (t or '').replace('\r\n', '\n').split('\n'):
        l = re.sub(r' \(search: `[^`]+` in issues\)', '', re.sub(r'^(- \[[ x]\] )#\d+ ', r'\1', l.rstrip()))
        if l.strip(): out.append(l)
    return out
problems = []
for row in open(f'{D}/index.tsv', encoding='utf-8'):
    kind, id_, title, ms, file, *_ = row.rstrip('\n').split('\t')
    i = by_id.get(id_)
    if not i: problems.append(f'{id_}: no issue'); continue
    if i['title'] != title: problems.append(f'{id_} #{i["number"]}: title differs')
    if (i.get('milestone') or {}).get('title') != ms: problems.append(f'{id_} #{i["number"]}: milestone {(i.get("milestone") or {}).get("title")} ≠ {ms}')
    want = norm(open(f'{D}/{file}', encoding='utf-8').read()); have = norm(i['body'])
    keep = [k for k, l in enumerate(want) if '{PARENTS}' not in l]
    if len(want) != len(have) or any(want[k] != have[k] for k in keep):
        problems.append(f'{id_} #{i["number"]}: body differs')
ids_now = {r.split('\t')[1] for r in open(f'{D}/index.tsv', encoding='utf-8')}
for k, i in by_id.items():
    if re.fullmatch(r'(T|FEAT)-\d{2}', k) and k not in ids_now and i['state'] == 'open':
        problems.append(f'{k} #{i["number"]}: open but no longer in the plan (close it with create-backlog.sh)')
print('\n'.join(problems) if problems else f'Backlog in sync: {sum(1 for _ in open(f"{D}/index.tsv"))} issues match')
sys.exit(1 if problems else 0)
