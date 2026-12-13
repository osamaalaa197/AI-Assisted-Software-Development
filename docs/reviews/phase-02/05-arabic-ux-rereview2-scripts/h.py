# helper: open a page with language/time zone/viewport; collect page errors
import os
U="file://"+os.environ.get("UX","/home/claude/scratch/ux/ux.html")
CH="/opt/pw-browsers/chromium-1243/chrome-linux64/chrome"
ERRS=[]
async def open_page(b,h,w=1366,lang="ar",tz="America/New_York",touch=None,extra=""):
    touch=(w<500) if touch is None else touch
    c=await b.new_context(viewport={"width":w,"height":844 if w<500 else 900},timezone_id=tz,has_touch=touch,is_mobile=touch)
    pg=await c.new_page();pg.on("pageerror",lambda e:ERRS.append(f"{h} {lang} {w}: {e}"))
    await pg.add_init_script(f"localStorage.setItem('ga_lang','{lang}');localStorage.setItem('ga_cr','0');localStorage.setItem('ga_theme','light');{extra}")
    await pg.goto(U+h);await pg.wait_for_timeout(350);return c,pg
ACT="""(()=>{const e=document.activeElement;if(!e||e===document.body)return 'BODY';return e.tagName+(e.id?'#'+e.id:'')+(e.dataset&&Object.keys(e.dataset).length?'['+Object.entries(e.dataset).map(([k,v])=>k+'='+v).join(',')+']':'')+(e.getAttribute('aria-label')?' «'+e.getAttribute('aria-label')+'»':'')})()"""
