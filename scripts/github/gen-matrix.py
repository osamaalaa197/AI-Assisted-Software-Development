#!/usr/bin/env python3
"""Regenerate the traceability matrix table and coverage from the documents.
Run from the repository root: python3 scripts/github/gen-matrix.py   (then link-matrix.py once issue-map.tsv exists)"""
import re
GH='https://github.com/osamaalaa197/AI-Assisted-Software-Development'
REL={'S0':'v0.1','S1':'v0.1','S2':'v0.2','S3':'v0.2','S4':'v0.3','S5':'v0.3','S6':'v0.3','S7':'v0.4','S8':'v0.4','S9':'v0.4','S10':'v1.0'}
ORDER=['v0.1','v0.2','v0.3','v0.4','v1.0']
def rows(path,prefix,w=2):
    for l in open(path,encoding='utf-8'):
        if re.match(rf'\| {prefix}-\d{{{w}}} \|',l): yield [c.strip() for c in l.strip().strip('|').split('|')]
def ids(txt,pre,w=2):
    out=set()
    for m in re.finditer(rf'\b{pre}-(\d{{{w}}})(?:\s*[–-]\s*{pre}-(\d{{{w}}}))?',txt):
        a=int(m.group(1));b=int(m.group(2) or a);out.update(range(a,b+1))
    return out
def rng(nums,pre,w=2):
    nums=sorted(nums);out=[];i=0
    while i<len(nums):
        j=i
        while j+1<len(nums) and nums[j+1]==nums[j]+1:j+=1
        f=lambda n:f'{pre}-{n:0{w}d}'
        out.append(f(nums[i]) if i==j else (f'{f(nums[i])}, {f(nums[j])}' if j==i+1 else f'{f(nums[i])}–{f(nums[j])}'));i=j+1
    return ', '.join(out)
slug=lambda h:re.sub(r'[^\w\- ]','',h.lower()).replace(' ','-')
feats={c[0]:c for c in rows('docs/01-business-analysis/features.md','FEAT')}
tasks=list(rows('docs/03-engineering/implementation-plan.md','T'))
tcs=list(rows('docs/05-qa/test-cases.md','TC',3))
scr={}
for c in rows('docs/02-product-design/screen-fr-matrix.md','SCR'):
    for f in re.findall(r'FEAT-\d\d',c[3]):scr.setdefault(f,[]).append(c[0])
scr_head={m.group(1):m.group(0)[3:] for m in re.finditer(r'^## (SCR-\d\d)[^\n]*',open('docs/02-product-design/screen-specs.md',encoding='utf-8').read(),re.M)}
tc_head={m.group(1):m.group(0)[3:] for m in re.finditer(r'^## (FEAT-\d\d)[^\n]*',open('docs/05-qa/test-cases.md',encoding='utf-8').read(),re.M)}
nfr_anchor=slug('Non-functional and architecture')
old=open('docs/05-qa/traceability-matrix.md',encoding='utf-8').read()
adr={};br={}
for l in old.split('\n'):
    m=re.match(r'\| ([^|]*) \| ([^|]*) \| (\[FEAT-\d\d\]|—) .*?\| (\[ADR[^|]*) \|',l)
    if l.startswith('| ') and '[ADR-' in l:
        c=[x.strip() for x in l.strip().strip('|').split('|')]
        f=re.search(r'FEAT-\d\d',c[2]); k=f.group(0) if f else 'FEAT-00'
        adr[k]=c[5]; br[k]=c[0]
br['FEAT-12']='BR-07'; br['FEAT-00']='BR-07 (quality of all BRs)'
fr2f={}
for f,c in feats.items():
    for n in ids(c[2],'FR'):fr2f[n]=f
tc2f={};sec='FEAT-00'
for l in open('docs/05-qa/test-cases.md',encoding='utf-8'):
    m=re.match(r'## (FEAT-\d\d)',l)
    if l.startswith('## '): sec=m.group(1) if m else 'FEAT-00'
    if re.match(r'\| TC-\d{3} \|',l):
        c=[x.strip() for x in l.strip().strip('|').split('|')]
        tc2f[int(c[0][3:])]={sec}|{fr2f[x] for x in ids(c[2],'FR') if x in fr2f}
closed=set()
for t in tasks: closed|=ids(t[5],'TC',3)
L=lambda i,url:f'[{i}]({url})'
import os
MAP=dict(l.rstrip('\n').split('\t') for l in open('scripts/github/issue-map.tsv',encoding='utf-8') if '\t' in l) if os.path.exists('scripts/github/issue-map.tsv') else {}
iss=lambda i:L(f'{i} #{MAP[i]}',f'{GH}/issues/{MAP[i]}') if i in MAP else L(i,f'{GH}/issues?q=is%3Aissue+in%3Atitle+%22{i}%3A%22')
# Result column (LIFECYCLE §5): from docs/05-qa/results/<release>.csv (test-report.py) — per TC its latest row; per
# FEAT "passed / required TCs (release @ commit)", plus failures; "designed" while none of its TCs has a result.
import csv,glob
res={}
for fn in sorted(glob.glob('docs/05-qa/results/v*.csv'),key=lambda x:ORDER.index(os.path.basename(x)[:-4]) if os.path.basename(x)[:-4] in ORDER else 99):
    for r in csv.DictReader(open(fn,encoding='utf-8')):
        n=int(r['tc'][3:])
        if n not in res or r['date']>=res[n]['date']: res[n]={**r,'release':os.path.basename(fn)[:-4]}
def result(tcs):
    req=[n for n in tcs if n in closed]
    got=[res[n] for n in req if n in res and res[n]['result'] in ('Pass','Fail')]
    if not got: return 'designed'
    last=max(got,key=lambda r:r['date'])
    fails=sum(r['result']=='Fail' for r in got)
    return f"{sum(r['result']=='Pass' for r in got)}/{len(req)} pass{f', {fails} fail' if fails else ''} ({last['release']} @ {last['commit'][:7]})"
out=[]
for f,c in feats.items():
    ts=[t for t in tasks if f in re.findall(r'FEAT-\d\d',t[3])]
    core=[t for t in ts if t[1]!='S10'] or ts
    rel=max((REL[t[1]] for t in core),key=ORDER.index) if ts else '—'
    frs=ids(c[2],'FR'); frcell=rng(frs,'FR') if frs else 'NFR-01…NFR-12'
    us=sorted(ids(c[3],'US'));uscell=', '.join(L(f'US-{n:02d}','../01-business-analysis/user-stories.md') for n in us) or '—'
    sc=scr.get(f,[]);sccell=', '.join(L(s,'../02-product-design/screen-specs.md#'+slug(scr_head[s])) for s in sc) if sc else L('global','../02-product-design/screen-specs.md#global-states-all-screens')
    mine=sorted(n for n,fs in tc2f.items() if f in fs)
    anchor=slug(tc_head[f]) if f in tc_head else nfr_anchor
    tccell=f"[{rng(mine,'TC',3)}](test-cases.md#{anchor})" if mine else '—'
    out.append(f"| {br.get(f,'—')} | {frcell} | {iss(f)} | {uscell} | {sccell} | {adr.get(f,'—')} | {', '.join(iss(t[0]) for t in ts)} | {tccell} | {result(mine)} | — | {rel} |")
allfr=set(fr2f)
frtask=set().union(*[ids(t[4],'FR') for t in tasks]);allus=set().union(*[ids(c[3],'US') for c in feats.values()])
us_tc=set().union(*[ids(c[2],'US') for c in tcs])
orph=[t[0] for t in tasks if not re.findall(r'FEAT-\d\d',t[3])]
cov=f'''## Coverage (generated by scripts/github/gen-matrix.py)
- FR-01…FR-33: {len(allfr)}/33 mapped to a FEAT; {len(frtask)}/33 have a required task{' (FR-16 is delivered only as optional OE-02)' if 16 not in frtask else ''} ([plan §5](../03-engineering/implementation-plan.md#5-coverage-check)). NFR-01…NFR-12: carried by FEAT-00, each with ≥ 1 task.
- US-01…US-15: {len(allus)}/15 mapped to a FEAT; {len(us_tc & set(range(1,16)))}/15 have test cases.
- TC-001…TC-{len(tcs):03d}: {len(tcs)} test cases; {len(closed & set(range(1,len(tcs)+1)))}/{len(tcs)} closed by a required task; the rest ({', '.join(c[0] for c in tcs if 'Optional' in c[1])}) are optional-enhancement tests (plan §6.1). A TC is listed under the feature whose section holds it in test-cases.md **and** under every feature whose FRs it verifies (so TC-018/019, written for user management but verifying FR-08, also appear under FEAT-01); TCs in the non-functional section sit under FEAT-00.
- Tasks: {len(tasks)}, {sum(int(t[6].split()[0]) for t in tasks)} min of AI Lead time; tasks without a parent feature: {len(orph)}.
- CR-01…CR-05: **not in this matrix** (future roadmap — BO 2026-12-14, D-37; see [change-requests.md](../decisions/change-requests.md)).
'''
head=old[:old.index('|---|')]
head=head[:head.rindex('\n| BR')]
tab='\n| BR | FR ([SRS](../01-business-analysis/SRS.md)) | FEAT (issue) | US ([stories](../01-business-analysis/user-stories.md)) | SCR ([specs](../02-product-design/screen-specs.md)) | ADR | Tasks (issues) | TC ([cases](test-cases.md)) | Result | Bugs | Release |\n|---|---|---|---|---|---|---|---|---|---|---|\n'
# FEAT-00 last
out=out[1:]+out[:1]
open('docs/05-qa/traceability-matrix.md','w',encoding='utf-8').write(head+tab+'\n'.join(out)+'\n\n'+cov)
print(cov)
