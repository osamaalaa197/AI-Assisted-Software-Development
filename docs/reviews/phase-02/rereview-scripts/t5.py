import sys; sys.path.insert(0,'/home/claude/rr/work/scripts'); from h import *
SMALL="""(()=>{const out=[];document.querySelectorAll('a[href],button,input,select,textarea,[tabindex]:not([tabindex="-1"]),label.btn').forEach(e=>{if(e.closest('.proto-bar'))return;const r=e.getBoundingClientRect();if(!r.width||!r.height)return;const cs=getComputedStyle(e);if(cs.visibility==='hidden')return;if(e.type==='radio'){const l=e.closest('label');if(l){const q=l.getBoundingClientRect();if(q.height>=44)return}}
 if(r.width<44||r.height<44)out.push(`${e.tagName}${e.id?'#'+e.id:''}${e.className&&typeof e.className==='string'?'.'+e.className.trim().split(/\\s+/).join('.'):''} "${(e.getAttribute('aria-label')||e.textContent||'').trim().slice(0,22)}" ${Math.round(r.width)}x${Math.round(r.height)}`)});return out})()"""
NONAME="""(()=>[...document.querySelectorAll('button,a[href]')].filter(e=>e.offsetParent!==null&&!e.closest('.proto-bar')).filter(e=>!(e.getAttribute('aria-label')||e.innerText.trim()||e.title)).map(e=>e.outerHTML.slice(0,120)))()"""
R={}
with sync_playwright() as p:
  for lang in ['ar','en']:
    r=R.setdefault(lang,{})
    b,pg,errs=start(p,lang,390,844)
    for h in ['#/login','#/dashboard','#/assets','#/asset/5','#/new','#/categories','#/users']:
        go(pg,h)
        if h=='#/assets':
            pg.click('[data-v=list]'); pg.wait_for_timeout(150)
        r.setdefault('small',{})[h]=pg.evaluate(SMALL)
        r.setdefault('noname',{})[h]=pg.evaluate(NONAME)
        pg.screenshot(path=SH+f'{lang}-390-{h.strip("#/").replace("/","-") or "root"}.png',full_page=True)
    # cards
    go(pg,'#/assets'); 
    if pg.query_selector('[data-v=list][aria-pressed=false]'): pg.click('[data-v=list]')
    r['cards_visible']=pg.evaluate("(()=>{const c=document.querySelector('.cards');return c?getComputedStyle(c).display:null})()")
    r['table_visible']=pg.evaluate("(()=>{const c=document.querySelector('table');return c?getComputedStyle(c).display:null})()")
    r['tabbar']=pg.evaluate("[...document.querySelectorAll('.tabbar a')].map(a=>a.textContent.trim())")
    # sheet
    pg.focus('#sheetBtn'); pg.keyboard.press('Enter'); pg.wait_for_timeout(200)
    r['sheet_focus']=pg.evaluate(AE)
    tabs=[]
    for i in range(14):
        pg.keyboard.press('Tab'); tabs.append(pg.evaluate("document.activeElement.closest('.sheet')?'in':'OUT:'+document.activeElement.tagName"))
    r['sheet_tab_trap']=tabs
    pg.keyboard.press('Escape'); pg.wait_for_timeout(200)
    r['sheet_after_esc']=[pg.evaluate("!!document.querySelector('.sheet')"), pg.evaluate(AE)]
    # status chip inside sheet + apply
    pg.focus('#sheetBtn'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150)
    pg.focus('.sheet [data-s=OUT]'); pg.keyboard.press('Space'); pg.wait_for_timeout(100)
    r['sheet_chip_focus']=pg.evaluate(AE)
    pg.focus('.sheet button.primary'); pg.keyboard.press('Enter'); pg.wait_for_timeout(200)
    r['after_apply']=[pg.evaluate(AE), pg.inner_text('h1 .count')]
    # toast position mobile
    go(pg,'#/asset/5'); pg.click('#cpBtn'); pg.wait_for_timeout(150)
    r['toast_rect']=pg.evaluate("(()=>{const t=document.querySelector('.toast');if(!t)return null;const r=t.getBoundingClientRect();return [Math.round(r.top),Math.round(r.bottom),innerHeight]})()")
    r['errs']=errs; b.close()
print(json.dumps(R,ensure_ascii=False,indent=1))
