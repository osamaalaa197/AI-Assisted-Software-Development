#!/usr/bin/env python3
"""Methodology share from TIME-LOG (QR-12). Rows whose phase starts with 00 are methodology
(reviews, gate packs, process documents, re-work of documents — WORKFLOW). Prints the figure
that documents must quote; never type it by hand (QR-04)."""
import re, sys
rows = []
for l in open('docs/00-methodology/TIME-LOG.md', encoding='utf-8'):
    m = re.match(r'\| (\d{4}-\d\d-\d\d) \| ([^|]+) \|[^|]*\| ([\d.]+)h \|', l)
    if m: rows.append((m.group(2).strip(), float(m.group(3))))
for l in open('docs/00-methodology/TIME-LOG.md', encoding='utf-8'):   # build task log, minutes (plan v5.0)
    m = re.match(r'\| \d{4}-\d\d-\d\d \| T-\d\d \| S\d+ \| (\d+) \|[^|]*\|[^|]*\| (\d+) \| (\d+) \|', l)
    if m: rows.append(('04', (int(m.group(1)) + int(m.group(2)) + int(m.group(3))) / 60))
tot = sum(h for _, h in rows); meth = sum(h for p, h in rows if p.startswith('00'))
fix = 0.0
for l in open('docs/00-methodology/TIME-LOG.md', encoding='utf-8'):
    m = re.match(r'\| \d{4}-\d\d-\d\d \| (0[1-6]) \| ([^|]*)\| ([\d.]+)h \|', l)
    if m and re.search(r'(?i)re-review fix|review fix', m.group(2)): fix += float(m.group(3))
print(f"Logged {tot:.2f} h; methodology (phase 00…) {meth:.2f} h = {100*meth/tot:.1f} %")
print(f"With review fixes booked on phases 01–06 counted as methodology: {meth+fix:.2f} h = {100*(meth+fix)/tot:.1f} %")
if '--percent' in sys.argv: print(round(100*meth/tot))
