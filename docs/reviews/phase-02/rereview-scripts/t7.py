import sys; sys.path.insert(0,'/home/claude/rr/work/scripts'); from h import *
from datetime import datetime, timezone, timedelta
with sync_playwright() as p:
  for lang in ['ar','en']:
    b,pg,errs=start(p,lang)
    go(pg,'#/dashboard'); print(lang,'updated:',pg.inner_text('.updated'),'| UTC now',datetime.now(timezone.utc).strftime('%H:%M'),'Riyadh',(datetime.now(timezone.utc)+timedelta(hours=3)).strftime('%H:%M'))
    for h in ['#/dashboard','#/assets','#/asset/1','#/new','#/categories','#/users']:
        go(pg,h)
        if h=='#/assets': pg.click('[data-v=list]'); pg.wait_for_timeout(100)
        pg.screenshot(path=SH+f'{lang}-1366-{h.strip("#/").replace("/","-")}.png',full_page=True)
    go(pg,'#/asset/1'); pg.query_selector('.dl').screenshot(path=SH+f'{lang}-1366-details-dl.png')
    go(pg,'#/categories'); pg.query_selector('table').screenshot(path=SH+f'{lang}-1366-categories-table.png')
    print(lang,'errs',errs); b.close()
