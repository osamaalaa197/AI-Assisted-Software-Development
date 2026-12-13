#!/usr/bin/env python3
"""Consistency check of the methodology (QUALITY-RULES precedence) — run from the repository root.
Fails (exit 1) when skills, workflow and instructions disagree in ways a script can see:
 1. every skill folder has SKILL.md whose `name` equals the folder and whose description is project-neutral
 2. every skill points to PROJECT-PROFILE.md and QUALITY-RULES.md
 3. reviewer skills have the sections Purpose, Inputs, Procedure, Checklist, Pass / Fail criteria, Output
 4. every skill is listed in the skills index and every skill linked from WORKFLOW.md / the index exists
 5. every quality rule QR-nn is applied somewhere (skills, WORKFLOW, LIFECYCLE)
 6. CLAUDE.md defines Business Owner and AI Lead as different roles
 7. relative Markdown links in every document (except archived review reports), skills and READMEs resolve
 8. every report in the review log exists"""
import re, os, glob, sys
fails=[]
PROJECT=re.search(r'^# Project profile — (.+)$',open('docs/00-methodology/PROJECT-PROFILE.md',encoding='utf-8').read(),re.M).group(1).strip()
skills=sorted(d for d in os.listdir('.claude/skills') if os.path.isdir(f'.claude/skills/{d}'))
for d in skills:
    p=f'.claude/skills/{d}/SKILL.md'
    if not os.path.exists(p): fails.append(f'{d}: SKILL.md missing'); continue
    s=open(p,encoding='utf-8').read()
    name=re.search(r'^name: (.+)$',s,re.M); desc=re.search(r'^description: (.+)$',s,re.M)
    if not name or name.group(1).strip()!=d: fails.append(f'{d}: frontmatter name differs from folder')
    if desc and PROJECT.lower() in desc.group(1).lower(): fails.append(f'{d}: description names the project ({PROJECT}); keep skills reusable')
    for ref in ('PROJECT-PROFILE.md','QUALITY-RULES.md'):
        if ref not in s: fails.append(f'{d}: does not point to {ref}')
    if d.startswith('review-'):
        for sec in ('Purpose','Inputs','Procedure','Checklist','Pass / Fail criteria','Output'):
            if not re.search(rf'^## {re.escape(sec)}',s,re.M): fails.append(f'{d}: section "{sec}" missing')
idx=open('.claude/skills/README.md',encoding='utf-8').read(); wf=open('docs/00-methodology/WORKFLOW.md',encoding='utf-8').read()
for d in skills:
    if f'({d}/SKILL.md)' not in idx: fails.append(f'{d}: not listed in .claude/skills/README.md')
for linked in set(re.findall(r'skills/(review-0\d-[a-z0-9-]+|phase-0\d-[a-z0-9-]+)/SKILL\.md',wf+idx))|set(re.findall(r'\((review-0\d-[a-z0-9-]+|phase-0\d-[a-z0-9-]+)/SKILL\.md\)',idx)):
    if linked not in skills: fails.append(f'linked skill {linked} does not exist')
qr=set(re.findall(r'^\| (QR-\d\d) \|',open('docs/00-methodology/QUALITY-RULES.md',encoding='utf-8').read(),re.M))
corpus=''.join(open(f,encoding='utf-8').read() for f in glob.glob('.claude/skills/*/SKILL.md')+['docs/00-methodology/WORKFLOW.md','docs/00-methodology/LIFECYCLE.md','docs/reviews/README.md'])
for q in sorted(qr):
    if q not in corpus: fails.append(f'{q}: not applied by any skill or workflow file')
c=open('CLAUDE.md',encoding='utf-8').read()
if not re.search(r'\*\*Business Owner',c) or not re.search(r'\*\*AI Lead',c): fails.append('CLAUDE.md: roles table must define Business Owner and AI Lead')
if re.search(r'Business Owner \(BO\):\*\*\s*Osama',c): fails.append('CLAUDE.md: the AI Lead is named as Business Owner (QR-01)')
files=[f for f in glob.glob('docs/**/*.md',recursive=True) if '/reviews/phase-' not in f]+glob.glob('.claude/skills/**/*.md',recursive=True)+['CLAUDE.md','README.md']
for f in files:
    for link in re.findall(r'\]\(([^)#\s]+)(?:#[^)]*)?\)',open(f,encoding='utf-8').read()):
        if re.match(r'[a-z]+:',link): continue
        if not os.path.exists(os.path.normpath(os.path.join(os.path.dirname(f),link))): fails.append(f'{f}: broken link {link}')
for rep in re.findall(r'\[report\]\(([^)]+)\)',open('docs/reviews/review-log.md',encoding='utf-8').read()):
    if not os.path.exists(os.path.join('docs/reviews',rep)): fails.append(f'review-log: missing report {rep}')
print(f'{len(skills)} skills, {len(qr)} quality rules, {len(files)} files link-checked')
if fails: print('FAIL\n- '+'\n- '.join(fails)); sys.exit(1)
print('PASS')
