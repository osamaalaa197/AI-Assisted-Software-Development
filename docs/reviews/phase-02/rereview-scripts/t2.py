import sys; sys.path.insert(0,'/home/claude/rr/work/scripts'); from h import *
with sync_playwright() as p:
    b,pg,errs=start(p,'ar')
    go(pg,'#/assets')
    print(pg.evaluate("[...document.querySelectorAll('[aria-label=Close]')].map(e=>e.outerHTML.slice(0,200)+' | parent:'+e.parentElement.className)"))
    print(pg.evaluate("[...document.querySelectorAll('[title]')].map(e=>e.getAttribute('title')).filter(Boolean)"))
    b.close()
