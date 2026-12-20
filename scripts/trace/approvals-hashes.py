#!/usr/bin/env python3
"""Keep the "Today" column of docs/decisions/approvals.md true (QR-02, review finding RV-TR-22).
Rows of the "Changes after approval" tables name a file, its SHA-256 at approval and today (first 12 hex characters).
  python3 scripts/trace/approvals-hashes.py           -> rewrite the Today hashes from the files on disk
  python3 scripts/trace/approvals-hashes.py --check   -> exit 1 if any Today hash is stale (used in CI)
Rows whose Today cell is a word (e.g. "changed", "new") get the real hash too, so nothing stays vague."""
import re, sys, hashlib, glob, os
P='docs/decisions/approvals.md'
DIRS=['docs/01-business-analysis','docs/02-product-design','docs/03-engineering']
def find(name):
    for d in DIRS:
        p=os.path.join(d,name)
        if os.path.exists(p): return p
    return None
def h(p): return hashlib.sha256(open(p,'rb').read()).hexdigest()
lines=open(P,encoding='utf-8').read().split('\n');stale=[];out=[]
for l in lines:
    m=re.match(r'\| ([\w./-]+\.(?:md|html)) \| (`[0-9a-f]{12}`|— \(did not exist\)) \| ([^|]+) \|',l)
    if m and find(m.group(1)):
        full=h(find(m.group(1)));cur=f'`{full[:12]}`'
        cell=m.group(3).strip()
        old=re.match(r'`([0-9a-f]{12})`',cell)
        if not old or old.group(1)!=full[:12]:
            stale.append(f'{m.group(1)}: approvals.md says {cell[:16]}, file is {full[:12]}')
            new=cur+(f' (full: `{full}`)' if 'full:' in cell else '')
            l=l.replace(f'| {m.group(3).strip()} |',f'| {new} |',1)
    out.append(l)
if '--check' in sys.argv:
    if stale: print('STALE approval hashes (run scripts/trace/approvals-hashes.py and record the change):\n- '+'\n- '.join(stale)); sys.exit(1)
    print('approvals.md hashes: PASS'); sys.exit(0)
open(P,'w',encoding='utf-8').write('\n'.join(out))
print(f'updated {len(stale)} row(s)'); [print('-',x) for x in stale]
