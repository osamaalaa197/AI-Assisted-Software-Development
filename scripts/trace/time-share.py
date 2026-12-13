#!/usr/bin/env python3
"""Methodology share from TIME-LOG (QR-12). Rows whose phase starts with 00 are methodology
(reviews, gate packs, process documents, re-work of documents — WORKFLOW). Prints the figure
that documents must quote; never type it by hand (QR-04)."""
import re, sys
rows = []
for l in open('docs/00-methodology/TIME-LOG.md', encoding='utf-8'):
    m = re.match(r'\| (\d{4}-\d\d-\d\d) \| ([^|]+) \|[^|]*\| ([\d.]+)h \|', l)
    if m: rows.append((m.group(2).strip(), float(m.group(3))))
tot = sum(h for _, h in rows); meth = sum(h for p, h in rows if p.startswith('00'))
print(f"Logged {tot:.2f} h; methodology (phase 00…) {meth:.2f} h = {100*meth/tot:.1f} %")
if '--percent' in sys.argv: print(round(100*meth/tot))
