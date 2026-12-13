import json, sys
from playwright.sync_api import sync_playwright
CH='/opt/pw-browsers/chromium-1243/chrome-linux64/chrome'
URL='file:///home/claude/rr/work/proto/index.html'
SH='/home/claude/rr/work/shots/'
def start(p, lang='ar', w=1366, h=900, cr='0', role=None):
    b=p.chromium.launch(executable_path=CH)
    ctx=b.new_context(viewport={'width':w,'height':h}, locale='en-US', timezone_id='America/New_York', has_touch=(w<500))
    ctx.add_init_script(f"localStorage.setItem('ga_lang','{lang}');localStorage.setItem('ga_cr','{cr}');localStorage.setItem('ga_theme','light');")
    pg=ctx.new_page(); errs=[]
    pg.on('pageerror', lambda e: errs.append(str(e)))
    pg.goto(URL+'#/dashboard'); pg.wait_for_timeout(300)
    return b,pg,errs
def go(pg,h):
    pg.evaluate(f"location.hash='{h}'"); pg.wait_for_timeout(250)
AE="(()=>{const e=document.activeElement;return e?(e.tagName+(e.id?'#'+e.id:'')+(e.className&&typeof e.className==='string'?'.'+e.className.split(' ').join('.'):'')+' '+(e.getAttribute('data-s')||e.getAttribute('data-v')||e.getAttribute('aria-label')||e.textContent||'').trim().slice(0,30)):null})()"
