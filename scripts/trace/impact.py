#!/usr/bin/env python3
"""Change-impact report for one or more IDs — run from the repository root:
    python3 scripts/trace/impact.py FR-26            (also: Qnn, C-nn, A-nn, R-nn, NFR-nn, FEAT-nn, US-nn, DD-nn, ADR-nnn, OE-nn)
Finds every place the ID is used, follows it one step down the chain (requirement -> features, stories,
criteria, screens, tasks, test cases) and prints the list of artefacts to update and re-approve."""
import re, sys, glob
FILES=[f for f in glob.glob('docs/**/*.md',recursive=True) if '/reviews/' not in f]+glob.glob('.claude/skills/**/*.md',recursive=True)
def find(i):
    pat=re.compile(rf'(?<![A-Z0-9-]){re.escape(i)}(?!\d)')
    hits=[]
    for f in FILES:
        for n,l in enumerate(open(f,encoding='utf-8'),1):
            if pat.search(l): hits.append((f,n,l.strip()))
    return hits
def rows_ids(hits,pre,w):
    out=set()
    for f,n,l in hits:
        m=re.match(rf'\| ({pre}-\d{{{w}}}) \|',l) or re.match(rf'- \*\*({pre}-\d\d\.\d+)\*\*',l) or re.match(rf'\*\*({pre}-\d\d) ',l)
        if m: out.add(m.group(1))
    return out
for start in sys.argv[1:] or ['FR-26']:
    level1=find(start)
    linked={'FR':set(),'FEAT':set(),'US':set(),'AC':set(),'SCR':set(),'T':set(),'TC':set()}
    for k,w in [('FR',2),('FEAT',2),('US',2),('AC',2),('SCR',2),('T',2),('TC',3)]:
        linked[k]|=rows_ids(level1,k,w)
    # one more step: tasks and TCs of the linked FRs / stories
    done=set()
    while (linked['FR']|linked['US'])-done:
      for i in sorted((linked['FR']|linked['US'])-done):
        done.add(i)
        h=find(i)
        for f,n,l in h:
            if re.match(r'- \*\*AC-',l): linked['TC']|={m for m in re.findall(r'TC-\d{3}',l)}
        linked['T']|=rows_ids(h,'T',2); linked['TC']|=rows_ids(h,'TC',3); linked['SCR']|=rows_ids(h,'SCR',2); linked['FEAT']|=rows_ids(h,'FEAT',2); linked['AC']|=rows_ids(h,'AC',2); linked['US']|=rows_ids(h,'US',2)
    files=sorted({f for f,_,_ in level1})
    print(f'# Impact of changing {start}\n')
    for k,v in linked.items():
        if v: print(f'- **{k}** ({len(v)}): {", ".join(sorted(v))}')
    print(f'\n**Documents that mention {start} ({len(files)}):**')
    for f in files: print(f'- {f} (lines {", ".join(str(n) for g,n,_ in level1 if g==f)})')
    print('\nNext: update each document, re-run scripts/trace/check-coverage.py and the generators, record a CR / D-entry, and get the approver of every affected gate (approvals.md) to accept the change.\n')
