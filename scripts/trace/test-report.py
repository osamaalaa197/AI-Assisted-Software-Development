#!/usr/bin/env python3
"""Test execution report per feature — run from the repository root.
  python3 scripts/trace/test-report.py --release v0.1 [--junit results/*.xml ...] [--gate]
Reads docs/05-qa/test-cases.md (what must be tested), docs/05-qa/results/<release>.csv (manual + earlier rows)
and optional JUnit XML files from CI (test names contain the TC id, e.g. TC038_...). Writes the merged CSV back,
prints coverage / execution / pass rate per feature and the features NOT ready for acceptance (LIFECYCLE.md §2).
--gate exits 1 if any feature of the release is not ready (use in CI / G5)."""
import re, sys, csv, os, glob, argparse, datetime, xml.etree.ElementTree as ET
ap=argparse.ArgumentParser(); ap.add_argument('--release',required=True); ap.add_argument('--junit',nargs='*',default=[]); ap.add_argument('--gate',action='store_true'); ap.add_argument('--commit',default=os.environ.get('GITHUB_SHA','local'))
a=ap.parse_args()
def ids(txt,pre,w=2):
    out=set()
    for m in re.finditer(rf'(?<![A-Z]){pre}-(\d{{{w}}})(?:\s*[–-]\s*{pre}-(\d{{{w}}}))?',txt):
        x=int(m.group(1));y=int(m.group(2) or x);out.update(range(x,y+1))
    return out
fr2f={}
for l in open('docs/01-business-analysis/features.md',encoding='utf-8'):
    m=re.match(r'\| (FEAT-\d\d) \|[^|]*\| ([^|]*) \|',l)
    if m:
        for n in ids(m.group(2),'FR'): fr2f[n]=m.group(1)
tcs={};sec='FEAT-00'
for l in open('docs/05-qa/test-cases.md',encoding='utf-8'):
    if l.startswith('## '): m=re.match(r'## (FEAT-\d\d)',l); sec=m.group(1) if m else 'FEAT-00'
    m=re.match(r'\| TC-(\d{3}) \|',l)
    if m:
        c=[x.strip() for x in l.strip().strip('|').split('|')]
        tcs[f'TC-{int(m.group(1)):03d}']={'feats':{sec}|{fr2f[n] for n in ids(c[2],'FR') if n in fr2f},'opt':'Optional' in c[1],'prio':c[-1],'auto':c[-2]}
path=f'docs/05-qa/results/{a.release}.csv'
rows={}
if os.path.exists(path):
    for r in csv.DictReader(open(path,encoding='utf-8')): rows[r['tc']]=r
today=datetime.date.today().isoformat()
for f in a.junit:
    for tc_el in ET.parse(f).iter('testcase'):
        m=re.search(r'TC[-_]?(\d{3})',tc_el.get('name','')+' '+tc_el.get('classname',''))
        if not m: continue
        k=f'TC-{int(m.group(1)):03d}'
        res='Fail' if tc_el.find('failure') is not None or tc_el.find('error') is not None else 'Blocked' if tc_el.find('skipped') is not None else 'Pass'
        prev=rows.get(k)
        if prev and prev.get('commit')==a.commit and prev['result']=='Fail': continue   # any failing test of a TC fails the TC
        rows[k]={'tc':k,'result':res,'date':today,'commit':a.commit,'by':'CI','evidence':os.path.basename(f),'notes':tc_el.get('name','')}
os.makedirs(os.path.dirname(path),exist_ok=True)
with open(path,'w',newline='',encoding='utf-8') as fh:
    w=csv.DictWriter(fh,fieldnames=['tc','result','date','commit','by','evidence','notes']); w.writeheader()
    for k in sorted(rows): w.writerow(rows[k])
feats=sorted({f for v in tcs.values() for f in v['feats']})
print(f'# Test report — {a.release}\n\n| Feature | Required TCs | Executed | Passed | Execution | Pass rate | Ready? |\n|---|---|---|---|---|---|---|')
notready=[]
for f in feats:
    req=[k for k,v in tcs.items() if f in v['feats'] and not v['opt']]
    on=lambda k: rows.get(k,{}).get('commit')==a.commit   # only results on the build being reported count (LIFECYCLE §2)
    ex=[k for k in req if on(k) and rows.get(k,{}).get('result') in ('Pass','Fail','Blocked')]
    ps=[k for k in req if on(k) and rows.get(k,{}).get('result')=='Pass']
    ready=len(ps)==len(req)
    if not ready: notready.append((f,[k for k in req if k not in ps]))
    pct=lambda x,y:f'{100*x/y:.0f} %' if y else '—'
    print(f'| {f} | {len(req)} | {len(ex)} | {len(ps)} | {pct(len(ex),len(req))} | {pct(len(ps),len(ex))} | {"✅" if ready else "❌"} |')
req_all=[k for k,v in tcs.items() if not v['opt']]
print(f'\nRequired TCs: {len(req_all)} · executed on {a.commit} {sum(rows.get(k,{}).get("commit")==a.commit and rows.get(k,{}).get("result") in ("Pass","Fail","Blocked") for k in req_all)} · passed {sum(rows.get(k,{}).get("commit")==a.commit and rows.get(k,{}).get("result")=="Pass" for k in req_all)} · results file: {path}')
print('Checked by hand, not by this script: no open Critical/Major bug (GitHub issues labelled bug) and the visual comparison TC-081 accepted.')
if notready:
    print('\nNot ready for acceptance:')
    for f,m in notready: print(f'- {f}: {len(m)} required TC(s) without a Pass — {", ".join(m[:8])}{" …" if len(m)>8 else ""}')
    if a.gate: sys.exit(1)
