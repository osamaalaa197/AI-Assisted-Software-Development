import sys; sys.path.insert(0,'/home/claude/rr/work/scripts'); from h import *
R={}
with sync_playwright() as p:
  for lang in ['ar','en']:
    b,pg,errs=start(p,lang)
    r=R.setdefault(lang,{})
    r['html']=pg.evaluate("[document.documentElement.lang,document.documentElement.dir,localStorage.getItem('ga_lang')]")
    for h in ['#/dashboard','#/assets','#/asset/5','#/new','#/categories','#/users','#/asset/99999','#/nosuch','#/login']:
        go(pg,h); r.setdefault('titles',{})[h]=pg.title()
        r.setdefault('arialabels',{})[h]=sorted(set(pg.evaluate("[...document.querySelectorAll('[aria-label]')].map(e=>e.getAttribute('aria-label'))")))
        if h in('#/asset/99999','#/nosuch'): r[h]=pg.inner_text('main') if pg.query_selector('main') else pg.inner_text('#app')
    # plurals
    r['plurals']={str(n):pg.evaluate(f"[pl({n},PLF.results),pl({n},PLF.assets)].map(s=>s.replace(/<[^>]+>/g,''))") for n in [0,1,2,3,10,11,99,100,101,102,164]}
    r['errs']=errs; b.close()
print(json.dumps(R,ensure_ascii=False,indent=1))
