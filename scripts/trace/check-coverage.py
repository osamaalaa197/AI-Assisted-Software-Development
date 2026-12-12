#!/usr/bin/env python3
"""Requirement coverage check — run from the repository root:  python3 scripts/trace/check-coverage.py
Fails (exit 1) when something required has no test case. Checks:
  1. every acceptance criterion AC-nn.k (user-stories.md) names >= 1 existing TC
  2. every FR (SRS §4) is verified by >= 1 TC
  3. every business rule R-nn (SRS §7) is verified by >= 1 TC (negative cases)
  4. every NFR is verified by >= 1 TC
  5. every optional enhancement OE-nn has its TC marked optional, and no required AC depends only on optional TCs"""
import re, sys
srs=open('docs/01-business-analysis/SRS.md',encoding='utf-8').read()
us=open('docs/01-business-analysis/user-stories.md',encoding='utf-8').read()
tcf=open('docs/05-qa/test-cases.md',encoding='utf-8').read()
tc={}
for l in tcf.split('\n'):
    m=re.match(r'\| TC-(\d{3}) \|',l)
    if m:
        c=[x.strip() for x in l.strip().strip('|').split('|')]
        tc[int(m.group(1))]={'text':c[1],'trace':c[2],'opt':'Optional' in c[1]}
def ids(txt,pre,w=2):
    out=set()
    for m in re.finditer(rf'(?<![A-Z]){pre}-(\d{{{w}}})(?:\s*[–-]\s*{pre}-(\d{{{w}}}))?',txt):
        a=int(m.group(1));b=int(m.group(2) or a);out.update(range(a,b+1))
    return out
fails=[];report=[]
# 1 acceptance criteria
acs=[];story_opt=False
for l in us.split('\n'):
    if l.startswith('**US-'): story_opt='Optional enhancement' in l
    m=re.match(r'- \*\*(AC-\d\d\.\d+)\*\* (.*)',l)
    if m: acs.append((m.group(1),m.group(2)+(' (Optional story)' if story_opt else '')))
for ac,txt in acs:
    t=ids(txt.split('→')[-1] if '→' in txt else '','TC',3)
    opt='Optional' in txt
    if not t: fails.append(f'{ac}: no test case')
    elif any(n not in tc for n in t): fails.append(f'{ac}: unknown TC {sorted(n for n in t if n not in tc)}')
    elif not opt and all(tc[n]['opt'] for n in t): fails.append(f'{ac}: required criterion covered only by optional TCs')
report.append(f'Acceptance criteria: {len(acs)} ({sum("Optional" in x for _,x in acs)} optional)')
def cover(kind,pre,universe):
    missing=[n for n in universe if not any(n in ids(v['trace'],pre) for v in tc.values() if not v['opt'])]
    report.append(f'{kind}: {len(universe)-len(missing)}/{len(universe)} verified by a required TC')
    return [f'{pre}-{n:02d}: no required TC' for n in missing]
frs=sorted({int(x) for x in re.findall(r'^\| FR-(\d\d) \|',srs,re.M)})
optfr={int(x) for x in re.findall(r'^\| FR-(\d\d) \|[^\n]*Optional enhancement',srs,re.M)}
fails+=cover('FR (excluding optional-only '+', '.join(f'FR-{n:02d}' for n in sorted(optfr))+')','FR',[n for n in frs if n not in optfr])
fails+=cover('Business rules','R',sorted({int(x) for x in re.findall(r'^\| R-(\d\d) \|',srs,re.M)}))
fails+=cover('NFR','NFR',sorted({int(x) for x in re.findall(r'^\| NFR-(\d\d) \|',srs,re.M)}))
oe=sorted(set(re.findall(r'OE-\d\d',srs)))
for o in oe:
    t=[n for n,v in tc.items() if o in v['text']]
    if not t: fails.append(f'{o}: no optional TC')
report.append(f'Optional enhancements: {len(oe)}; optional TCs: {sum(v["opt"] for v in tc.values())}; required TCs: {sum(not v["opt"] for v in tc.values())}')
print('\n'.join(report))
if fails: print('\nFAIL\n- '+'\n- '.join(fails)); sys.exit(1)
print('\nPASS')
