#!/usr/bin/env python3
"""Every plan task has a complete technical spec (BO feedback 4 §4; skill phase-03, task-spec-template.md).
Checks docs/03-engineering/task-specs.md against the plan's task table:
  - one '## T-nn — …' section per plan task, none extra;
  - required fields present: Goal, Closes, Read, Fixed decisions, Parts, Depends on;
  - 'Closes' lists exactly the TCs of the plan's 'TC closed' column (ranges expanded);
  - every TC / FR / NFR / ADR id mentioned exists; every Parts item ends with a check.
Exit 1 on any problem. Run from the repository root."""
import re, sys, glob
plan = open('docs/03-engineering/implementation-plan.md', encoding='utf-8').read()
specs = open('docs/03-engineering/task-specs.md', encoding='utf-8').read()
tcs = set(re.findall(r'^\| (TC-\d{3}) \|', open('docs/05-qa/test-cases.md', encoding='utf-8').read(), re.M))
srs = open('docs/01-business-analysis/SRS.md', encoding='utf-8').read()
frs = set(re.findall(r'^\| ((?:FR|NFR)-\d{2}) \|', srs, re.M))
adrs = {re.match(r'.*/(ADR-\d{3})', p).group(1) for p in glob.glob('docs/03-engineering/adr/ADR-*.md')}

def expand(text):
    out = set()
    for a, b in re.findall(r'(TC-\d{3})(?:\s*[–-]\s*(TC-\d{3}))?', text):
        if b:
            out |= {f'TC-{i:03d}' for i in range(int(a[3:]), int(b[3:]) + 1)}
        else:
            out.add(a)
    return out

plan_tc = {}
for l in plan.split('\n'):
    m = re.match(r'\| (T-\d\d) \| S\d+ \|', l)
    if m:
        plan_tc[m.group(1)] = expand(l.split('|')[6])
sections = dict(re.findall(r'^## (T-\d\d) — .*?\n(.*?)(?=^## |\Z)', specs, re.M | re.S))
problems = []
for t in sorted(set(plan_tc) | set(sections)):
    if t not in sections: problems.append(f'{t}: no spec section'); continue
    if t not in plan_tc: problems.append(f'{t}: spec section but no plan task'); continue
    body = sections[t]
    for field in ('Goal', 'Closes', 'Read', 'Fixed decisions', 'Parts', 'Depends on'):
        if not re.search(r'\*\*' + re.escape(field) + r'[.:]?\*\*', body):
            problems.append(f'{t}: missing "{field}"')
    m = re.search(r'\*\*Closes\.\*\*([^\n]*)', body)
    got = expand(m.group(1)) if m else set()
    if got != plan_tc[t]:
        problems.append(f'{t}: Closes {sorted(got - plan_tc[t])} extra, {sorted(plan_tc[t] - got)} missing vs plan')
    for x in set(re.findall(r'TC-\d{3}', body)) - tcs: problems.append(f'{t}: unknown {x}')
    for x in set(re.findall(r'\b(?:FR|NFR)-\d{2}\b', body)) - frs: problems.append(f'{t}: unknown {x}')
    for x in set(re.findall(r'ADR-\d{3}', body)) - adrs: problems.append(f'{t}: unknown {x}')
    parts = re.search(r'\*\*Parts\.\*\*(.*?)(?=\n\*\*|\Z)', body, re.S)
    if parts:
        items = re.findall(r'(?:^|\s)\d\.\s+([^\n]*?)(?=\s\d\.\s|\n|$)', parts.group(1))
        for it in items:
            if 'check' not in it.lower() and 'TC-' not in it:
                problems.append(f'{t}: part without a check: "{it[:50]}"')
print('\n'.join(problems) if problems else f'Task specs: {len(sections)} sections complete and consistent with the plan')
sys.exit(1 if problems else 0)
