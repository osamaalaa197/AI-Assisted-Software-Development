#!/usr/bin/env python3
"""Plan vs actual per slice for the build (plan v5.0), from TIME-LOG.md §Build and the plan's task table.
AI Lead minutes only; agent minutes and tokens are reported beside them (machine cost, plan §0d).
Run from the repository root: python3 scripts/trace/build-time.py"""
import re
from collections import defaultdict
plan = {}
for l in open('docs/03-engineering/implementation-plan.md', encoding='utf-8'):
    m = re.match(r'\| (T-\d\d) \| (S\d+) \|.*\| (\d+) min \| [^|]*\|\s*$', l)
    if m: plan[m.group(1)] = (m.group(2), int(m.group(3)))
act = defaultdict(lambda: [0, 0, 0, 0, 0, 0, 0, 0.0])   # lead, agent, sendback-review, handfix, tokens, CI min, defects after merge, cost
done = set()
for l in open('docs/00-methodology/TIME-LOG.md', encoding='utf-8'):
    c = [x.strip() for x in l.strip().strip('|').split('|')]
    if len(c) >= 16 and re.fullmatch(r'\d{4}-\d\d-\d\d', c[0]) and re.fullmatch(r'T-\d\d', c[1]):
        n = lambda x: int(x.replace(',', '')) if x.replace(',', '').isdigit() else 0
        a = act[c[2]]; a[0] += n(c[5]); a[1] += n(c[6]); a[2] += n(c[9]); a[3] += n(c[10]); a[4] += n(c[13])
        a[5] += n(c[7]); a[6] += n(c[11]); a[7] += float(c[14] or 0) if re.fullmatch(r'[\d.]+', c[14] or '') else 0
        done.add(c[1])
slices = sorted({s for s, _ in plan.values()}, key=lambda x: int(x[1:]))
print('| Slice | Plan min (tasks, +20 %) | Human Active min | Fix ratio | Agent Run min | Machine (CI) min | Defects after merge | Tokens | Cost USD | Tasks logged |\n|---|---|---|---|---|---|---|---|---|---|')
for s in slices:
    p = sum(m for sl, m in plan.values() if sl == s); a = act[s]; n = sum(1 for t, (sl, _) in plan.items() if sl == s)
    lead = a[0] + a[2] + a[3]
    fr = f'{100 * (a[2] + a[3]) / a[0]:.0f} %' if a[0] else '—'
    print(f'| {s} | {round(p * 1.2)} | {lead or "—"} | {fr} | {a[1] or "—"} | {a[5] or "—"} | {a[6] if a[0] else "—"} | {a[4] or "—"} | {a[7] or "—"} | {sum(1 for t in done if plan.get(t, ("",))[0] == s)}/{n} |')
print('Total Elapsed Time per task = Merged − Started (columns 4–5); Calendar Delivery Time per release is reported with v0.1 (plan §0e).')
