#!/usr/bin/env python3
"""Test execution report per feature — run from the repository root.
  python3 scripts/trace/test-report.py --release v0.1 [--junit results/*.xml results.trx ...] [--commit SHA] [--gate]
Reads docs/05-qa/test-cases.md (what must be tested), docs/05-qa/results/<release>.csv (manual + earlier rows)
and optional CI test reports — JUnit XML (Vitest, Playwright) or .trx (dotnet test) — whose test names contain
the TC id, e.g. TC038_..., plus docs/05-qa/results/ci-jobs.csv (TCs verified by a CI job). Writes the merged CSV back,
A TC whose tests ran on the Playwright projects chrome, msedge and firefox is Pass only when it passed on all three (T-17).
A TC made of parts reported by different CI jobs (TC-081: the shell tests in the e2e job, the screen tests in the
tc081-screens job, D-64) is Pass only when every part is in the reports given; a missing part leaves it NotRun.
prints coverage / execution / pass rate per feature and the features NOT ready for acceptance (LIFECYCLE.md §2).
--gate exits 1 if any feature of the release is not ready (use in CI / G5)."""
import re, sys, csv, os, glob, json, argparse, datetime, xml.etree.ElementTree as ET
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
TRX='{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}'
def tests(f):
    """(test name, Pass/Fail/Blocked) for every test of one report: JUnit <testcase>, or .trx <UnitTestResult>."""
    root=ET.parse(f).getroot()
    if root.tag==f'{TRX}TestRun':
        for r in root.iter(f'{TRX}UnitTestResult'):
            o=r.get('outcome','')
            yield r.get('testName',''), 'Pass' if o=='Passed' else 'Blocked' if o in ('NotExecuted','Inconclusive','Pending') else 'Fail', ''
        return
    for suite in root.iter('testsuite'):
      host=suite.get('hostname','')   # Playwright: the project (browser) that ran the file
      for tc_el in suite.findall('testcase'):
        res='Fail' if tc_el.find('failure') is not None or tc_el.find('error') is not None else 'Blocked' if tc_el.find('skipped') is not None else 'Pass'
        yield tc_el.get('name','')+' '+tc_el.get('classname',''), res, host
BROWSERS3=('chrome','msedge','firefox')   # T-17: Chrome, Edge (branded channels) and Firefox
# D-64: TCs whose tests come from more than one CI job. TC -> test-name prefixes that must all be present in the reports
# of the build being reported. TEST_REPORT_PARTS (JSON, same shape) replaces the table; it exists for the unit tests only.
PARTS=json.loads(os.environ['TEST_REPORT_PARTS']) if os.environ.get('TEST_REPORT_PARTS') else {'TC-081':['TC081_shell_','TC081_screen_']}
parts_seen={}   # TC -> prefixes of PARTS found in the reports given
other_fail=set()   # TCs with a failing test that did not run on the three browsers (Vitest, dotnet, Chromium, WebKit)
per_browser={}   # TC -> {browser: Pass/Fail/Blocked} from the Playwright projects above
for f in a.junit:
    for name,res,host in tests(f):
        m=re.search(r'TC[-_]?(\d{3})',name)
        if not m: continue
        k=f'TC-{int(m.group(1)):03d}'
        for prefix in PARTS.get(k,[]):
            if name.startswith(prefix): parts_seen.setdefault(k,set()).add(prefix)
        if host in BROWSERS3:
            b=per_browser.setdefault(k,{})
            b[host]='Fail' if 'Fail' in (res,b.get(host)) else 'Blocked' if 'Blocked' in (res,b.get(host)) else 'Pass'
        elif res=='Fail': other_fail.add(k)
        prev=rows.get(k)
        if prev and prev.get('commit')==a.commit and prev['result']=='Fail': continue   # any failing test of a TC fails the TC
        rows[k]={'tc':k,'result':res,'date':today,'commit':a.commit,'by':'CI','evidence':os.path.basename(f),'notes':name.strip()}
# A TC that ran on Chrome, Edge or Firefox is Pass only when it passed on all three (T-17, D-63): one failure fails it,
# a missing browser leaves it NotRun and names the browser. The Chromium and WebKit results of the other job do not count here.
for k,b in per_browser.items():
    if k in other_fail:
        rows[k]['result']='Fail'; rows[k]['notes']=f'a test of this TC failed outside the three browsers — {rows[k]["notes"]}'
    elif 'Fail' in b.values(): rows[k]['result']='Fail'; rows[k]['notes']=f'failed on {", ".join(x for x in BROWSERS3 if b.get(x)=="Fail")} — {rows[k]["notes"]}'
    elif all(b.get(x)=='Pass' for x in BROWSERS3): rows[k]['result']='Pass'; rows[k]['notes']=f'passed on chrome, msedge, firefox — {rows[k]["notes"]}'
    else: rows[k]['result']='NotRun'; rows[k]['notes']=f'not passed on every browser; missing or blocked: {", ".join(x for x in BROWSERS3 if b.get(x)!="Pass")} — {rows[k]["notes"]}'
# TCs verified by a CI job, not by a named test (e.g. TC-079, the supply-chain gates): one row per TC, release and
# commit in docs/05-qa/results/ci-jobs.csv, evidence = the URL of the job run. Used only for the build being reported;
# a failing named test of the same TC on that build still wins.
JOBS='docs/05-qa/results/ci-jobs.csv'
if os.path.exists(JOBS):
    for j in csv.DictReader(open(JOBS,encoding='utf-8')):
        if j['release']!=a.release or j['commit']!=a.commit: continue
        if j['result'] not in ('Pass','Fail','Blocked','NotRun') or not j['evidence'].startswith('https://'):
            sys.exit(f"{JOBS}: {j['tc']}: result must be Pass/Fail/Blocked/NotRun and evidence a job URL")
        prev=rows.get(j['tc'])
        if prev and prev.get('commit')==a.commit and prev['result']=='Fail': continue   # a failing named test wins
        if j['tc'] in per_browser and j['result']=='Pass' and (prev or {}).get('result')!='Pass': continue   # a job cannot lift a missing browser
        rows[j['tc']]={'tc':j['tc'],'result':j['result'],'date':j['date'],'commit':j['commit'],'by':'CI','evidence':j['evidence'],'notes':j['notes']}
# D-64: a TC made of parts from several CI jobs is Pass only when every part is in the reports of this build. A failing
# part still fails it (above); a missing part turns a Pass into NotRun and names the part.
for k,prefixes in PARTS.items():
    r=rows.get(k)
    if not r or r.get('commit')!=a.commit or r['result']!='Pass': continue
    missing=[p for p in prefixes if p not in parts_seen.get(k,set())]
    if missing:
        r['result']='NotRun'; r['notes']=f'{", ".join(p.rstrip("_") for p in missing)} part not in the reports — {r["notes"]}'
# TC parts (task-specs shared rule "TC parts", D-39): a TC passes only when its owning task — the one listing it in
# "Closes." without "(part …)" — is merged; until then a passing part is recorded as NotRun with what has passed.
# Merged tasks = TIME-LOG §Build rows with a Merged time. A failing part still records Fail.
owner={}
spec=open('docs/03-engineering/task-specs.md',encoding='utf-8').read()
for m in re.finditer(r'^## (T-\d\d)[^\n]*\n.*?\*\*Closes\.\*\* ([^\n]*)',spec,re.M|re.S):
    for item in re.split(r',\s*(?![^()]*\))',m.group(2)):
        if '(part' in item: continue
        for x,y in re.findall(r'TC-(\d{3})(?:\s*[–-]\s*TC-(\d{3}))?',item.split('(')[0]):
            for i in range(int(x),int(y or x)+1): owner[f'TC-{i:03d}']=m.group(1)
merged={c[1] for c in ([x.strip() for x in l.strip().strip('|').split('|')] for l in open('docs/00-methodology/TIME-LOG.md',encoding='utf-8'))
        if len(c)>=17 and re.fullmatch(r'T-\d\d',c[1]) and re.fullmatch(r'\d{4}-\d\d-\d\d \d\d:\d\d',c[4])}
for k,r in rows.items():
    o=owner.get(k)
    if r['by']=='CI' and r['result']=='Pass' and o and o not in merged:
        r['result']='NotRun'; r['notes']=f'parts pass; whole TC owned by {o}, not merged yet — {r["notes"]}'
os.makedirs(os.path.dirname(path),exist_ok=True)
with open(path,'w',newline='',encoding='utf-8') as fh:
    w=csv.DictWriter(fh,fieldnames=['tc','result','date','commit','by','evidence','notes']); w.writeheader()
    for k in sorted(rows): w.writerow(rows[k])
feats=sorted({f for v in tcs.values() for f in v['feats']})
# Emoji marks only when the console can print them (Windows cp1252 consoles cannot); otherwise plain text.
def _can_print(s):
    try:
        s.encode(sys.stdout.encoding or 'ascii'); return True
    except (UnicodeEncodeError, LookupError):
        return False
YES,NO=('\u2705','\u274c') if _can_print('\u2705\u274c') else ('Yes','No')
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
    print(f'| {f} | {len(req)} | {len(ex)} | {len(ps)} | {pct(len(ex),len(req))} | {pct(len(ps),len(ex))} | {YES if ready else NO} |')
req_all=[k for k,v in tcs.items() if not v['opt']]
print(f'\nRequired TCs: {len(req_all)} · executed on {a.commit} {sum(rows.get(k,{}).get("commit")==a.commit and rows.get(k,{}).get("result") in ("Pass","Fail","Blocked") for k in req_all)} · passed {sum(rows.get(k,{}).get("commit")==a.commit and rows.get(k,{}).get("result")=="Pass" for k in req_all)} · results file: {path}')
print('Checked by hand, not by this script: no open Critical/Major bug (GitHub issues labelled bug) and the visual comparison TC-081 accepted.')
if notready:
    print('\nNot ready for acceptance:')
    for f,m in notready: print(f'- {f}: {len(m)} required TC(s) without a Pass — {", ".join(m[:8])}{" …" if len(m)>8 else ""}')
    if a.gate: sys.exit(1)
