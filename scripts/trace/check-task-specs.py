#!/usr/bin/env python3
"""Every plan task has a complete technical spec (BO feedback 4 §4; skill phase-03, task-spec-template.md).
Checks docs/03-engineering/task-specs.md against the plan's task table:
  - one '## T-nn — …' section per plan task, none extra;
  - required fields present: Goal, Closes, Read, Fixed decisions, Parts, Depends on;
  - 'Closes' lists exactly the TCs of the plan's 'TC closed' column (ranges expanded), with the same
    '(part…)' marks; a TC marked as a part has exactly one owning task (listed without the mark) that
    depends, directly or through other tasks, on every task holding a part (D-39);
  - every TC / FR / NFR / ADR id mentioned exists; every Parts item ends with a check.
Exit 1 on any problem. Run from the repository root."""
import re, sys
from pathlib import Path
plan = open('docs/03-engineering/implementation-plan.md', encoding='utf-8').read()
specs = open('docs/03-engineering/task-specs.md', encoding='utf-8').read()
tcs = set(re.findall(r'^\| (TC-\d{3}) \|', open('docs/05-qa/test-cases.md', encoding='utf-8').read(), re.M))
srs = open('docs/01-business-analysis/SRS.md', encoding='utf-8').read()
frs = set(re.findall(r'^\| ((?:FR|NFR)-\d{2}) \|', srs, re.M))
# pathlib + as_posix(): the same match with '/' (Linux CI) or '\\' (Windows) separators
adrs = {re.match(r'.*/(ADR-\d{3})', p.as_posix()).group(1) for p in Path('docs/03-engineering/adr').glob('ADR-*.md')}

def expand(text):
    """TC ids in a 'TC closed' / 'Closes' text -> {id: is_part}."""
    out = {}
    for a, b, mark in re.findall(r'(TC-\d{3})(?:\s*[–-]\s*(TC-\d{3}))?(\s*\(part[^)]*\))?', text):
        ids = [f'TC-{i:03d}' for i in range(int(a[3:]), int(b[3:]) + 1)] if b else [a]
        for i in ids:
            out[i] = bool(mark)
    return out

plan_tc, deps = {}, {}
for l in plan.split('\n'):
    m = re.match(r'\| (T-\d\d) \| S\d+ \|', l)
    if m:
        plan_tc[m.group(1)] = expand(l.split('|')[6])
        deps[m.group(1)] = set(re.findall(r'T-\d\d', l.split('|')[8]))
def ancestors(t, seen=None):
    seen = set() if seen is None else seen
    for d in deps.get(t, ()):
        if d not in seen:
            seen.add(d); ancestors(d, seen)
    return seen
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
    got = expand(m.group(1)) if m else {}
    if set(got) != set(plan_tc[t]):
        problems.append(f'{t}: Closes {sorted(set(got) - set(plan_tc[t]))} extra, {sorted(set(plan_tc[t]) - set(got))} missing vs plan')
    for x in set(got) & set(plan_tc[t]):
        if got[x] != plan_tc[t][x]:
            problems.append(f'{t}: {x} is {"a part" if got[x] else "owned"} in the spec but {"a part" if plan_tc[t][x] else "owned"} in the plan')
    for x in set(re.findall(r'TC-\d{3}', body)) - tcs: problems.append(f'{t}: unknown {x}')
    for x in set(re.findall(r'\b(?:FR|NFR)-\d{2}\b', body)) - frs: problems.append(f'{t}: unknown {x}')
    for x in set(re.findall(r'ADR-\d{3}', body)) - adrs: problems.append(f'{t}: unknown {x}')
    dm = re.search(r'\*\*Depends on\.\*\*([^·\n]*)', body)
    got_deps = set(re.findall(r'T-\d\d', dm.group(1))) if dm else set()
    if dm is not None and got_deps != deps.get(t, set()):
        problems.append(f'{t}: Depends on {sorted(got_deps)} differs from the plan {sorted(deps.get(t, set()))}')
    parts = re.search(r'\*\*Parts\.\*\*(.*?)(?=\n\*\*|\Z)', body, re.S)
    if parts:
        items = re.findall(r'(?:^|\s)\d\.\s+([^\n]*?)(?=\s\d\.\s|\n|$)', parts.group(1))
        for it in items:
            if 'check' not in it.lower() and 'TC-' not in it:
                problems.append(f'{t}: part without a check: "{it[:50]}"')
owners, parts = {}, {}
for t, d in plan_tc.items():
    for x, is_part in d.items():
        (parts if is_part else owners).setdefault(x, []).append(t)
for x, ts in sorted(parts.items()):
    own = owners.get(x, [])
    if len(own) != 1:
        problems.append(f'{x}: marked as a part in {ts} but owned by {own or "no task"} (needs exactly one owner)')
        continue
    for t in ts:
        if t not in ancestors(own[0]):
            problems.append(f'{x}: owner {own[0]} does not depend on {t}, which holds a part')
for x, own in sorted(owners.items()):
    if len(own) > 1:
        problems.append(f'{x}: owned by several tasks {own}; mark all but one as a part')
print('\n'.join(problems) if problems else f'Task specs: {len(sections)} sections complete and consistent with the plan')
sys.exit(1 if problems else 0)
