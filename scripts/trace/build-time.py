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
act = defaultdict(lambda: [0, 0, 0, 0, 0])   # lead, agent, sendback-review, handfix, tokens
done = set()
for l in open('docs/00-methodology/TIME-LOG.md', encoding='utf-8'):
    m = re.match(r'\| \d{4}-\d\d-\d\d \| (T-\d\d) \| (S\d+) \| (\d+) \| (\d+) \| \d+ \| (\d+) \| (\d+) \| ([\d,]+) \|', l)
    if m:
        a = act[m.group(2)]; a[0] += int(m.group(3)); a[1] += int(m.group(4)); a[2] += int(m.group(5)); a[3] += int(m.group(6)); a[4] += int(m.group(7).replace(',', ''))
        done.add(m.group(1))
slices = sorted({s for s, _ in plan.values()}, key=lambda x: int(x[1:]))
print('| Slice | Plan min (tasks, +20 %) | Actual AI Lead min | Fix ratio | Agent min | Tokens | Tasks logged |\n|---|---|---|---|---|---|---|')
for s in slices:
    p = sum(m for sl, m in plan.values() if sl == s); a = act[s]; n = sum(1 for t, (sl, _) in plan.items() if sl == s)
    lead = a[0] + a[2] + a[3]
    fr = f'{100 * (a[2] + a[3]) / a[0]:.0f} %' if a[0] else '—'
    print(f'| {s} | {round(p * 1.2)} | {lead or "—"} | {fr} | {a[1] or "—"} | {a[4] or "—"} | {sum(1 for t in done if plan.get(t, ("",))[0] == s)}/{n} |')
