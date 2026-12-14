#!/usr/bin/env python3
"""Plan vs actual per slice and the five time categories (plan §0e), from TIME-LOG.md §Build and the plan's task table.
Columns of §Build: Date | Task | Slice | Started | Merged | AI Lead min | PR review min | Agent min | CI min | Send-backs |
Send-back review min | Hand-fix min | Defects after merge | Tests added | Tokens | Cost USD | Notes.
Run from the repository root: python3 scripts/trace/build-time.py"""
import re
from collections import defaultdict
from datetime import datetime
from statistics import median
plan = {}
for l in open('docs/03-engineering/implementation-plan.md', encoding='utf-8'):
    m = re.match(r'\| (T-\d\d) \| (S\d+) \|.*\| (\d+) min \| [^|]*\|\s*$', l)
    if m: plan[m.group(1)] = (m.group(2), int(m.group(3)))
F = ['lead', 'review', 'agent', 'ci', 'sendbacks', 'sbreview', 'handfix', 'defects', 'tests', 'tokens']
act = defaultdict(lambda: defaultdict(float)); elapsed = defaultdict(list); spans = defaultdict(list); done = set()
num = lambda x: float(x.replace(',', '')) if re.fullmatch(r'[\d.,]+', x or '') else 0.0
when = lambda x: datetime.strptime(x, '%Y-%m-%d %H:%M') if re.fullmatch(r'\d{4}-\d\d-\d\d \d\d:\d\d', x or '') else None
for l in open('docs/00-methodology/TIME-LOG.md', encoding='utf-8'):
    c = [x.strip() for x in l.strip().strip('|').split('|')]
    if len(c) >= 17 and re.fullmatch(r'\d{4}-\d\d-\d\d', c[0]) and re.fullmatch(r'T-\d\d', c[1]):
        a = act[c[2]]
        for k, i in zip(F, [5, 6, 7, 8, 9, 10, 11, 12, 13, 14]): a[k] += num(c[i])
        a['cost'] += num(c[15])
        s, e = when(c[3]), when(c[4])
        if s and e:
            elapsed[c[2]].append((e - s).total_seconds() / 60); spans[c[2]].append((s, e))
        done.add(c[1])
fmt = lambda v: '—' if not v else (f'{v:.2f}' if v != int(v) else f'{int(v)}')
slices = sorted({s for s, _ in plan.values()}, key=lambda x: int(x[1:]))
print('| Slice | Plan min (tasks, +20 %) | Human Active min | of which PR review | Fix ratio | Agent Run min | Machine (CI) min | Elapsed median / total min | Send-backs | Defects after merge | Tests added | Tokens | Cost USD | Tasks logged |')
print('|' + '---|' * 14)
for s in slices:
    p = sum(m for sl, m in plan.values() if sl == s); a = act[s]; n = sum(1 for t, (sl, _) in plan.items() if sl == s)
    human = a['lead'] + a['sbreview'] + a['handfix']
    fr = f"{100 * (a['sbreview'] + a['handfix']) / a['lead']:.0f} %" if a['lead'] else '—'
    el = f"{median(elapsed[s]):.0f} / {sum(elapsed[s]):.0f}" if elapsed[s] else '—'
    logged = sum(1 for t in done if plan.get(t, ('',))[0] == s)
    print(f"| {s} | {round(p * 1.2)} | {fmt(human)} | {fmt(a['review'])} | {fr} | {fmt(a['agent'])} | {fmt(a['ci'])} | {el} | "
          f"{fmt(a['sendbacks']) if logged else '—'} | {fmt(a['defects']) if logged else '—'} | {fmt(a['tests'])} | {fmt(a['tokens'])} | {fmt(a['cost'])} | {logged}/{n} |")
releases = [('v0.1', ['S0', 'S1']), ('v0.2', ['S2', 'S3']), ('v0.3', ['S4', 'S5', 'S6']), ('v0.4', ['S7', 'S8', 'S9']), ('v1.0', ['S10'])]
print('\n| Release | Calendar Delivery Time (first Started → last Merged) | Tasks logged |\n|---|---|---|')
for r, ss in releases:
    sp = [x for s in ss for x in spans[s]]; n = sum(1 for t, (sl, _) in plan.items() if sl in ss)
    k = sum(1 for t in done if plan.get(t, ('',))[0] in ss)
    cal = f"{(max(e for _, e in sp).date() - min(s for s, _ in sp).date()).days + 1} day(s)" if sp else '—'
    print(f'| {r} | {cal}{" (partial)" if sp and k < n else ""} | {k}/{n} |')
