"""Replace title-search links in the traceability matrix with direct issue links,
using scripts/github/issue-map.tsv written by create-backlog.sh.  Run: python scripts/github/link-matrix.py"""
import re, pathlib
root = pathlib.Path(__file__).resolve().parents[2]
mp = dict(l.split('\t') for l in (root / 'scripts/github/issue-map.tsv').read_text(encoding='utf-8').split('\n') if '\t' in l)
p = root / 'docs/05-qa/traceability-matrix.md'
s = p.read_text(encoding='utf-8')
def sub(m):
    i = m.group(1); n = mp.get(i)
    return f"[{i} #{n}]({m.group(2)}/issues/{n})" if n else m.group(0)
s2 = re.sub(r'\[((?:FEAT|T)-\d\d)\]\((https://github\.com/[^/]+/[^/]+)/issues\?q=[^)]+\)', sub, s)
p.write_text(s2, encoding='utf-8', newline='\n')
count = len(re.findall(r'/issues/\d+', s2))
print(f"linked {count} references")
