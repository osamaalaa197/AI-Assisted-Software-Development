# Dates (RV-AR-09/25), targets (RV-AR-10), duplicate ids, titles (RV-AR-14), plurals/digits (TC-064/055), Riyadh time (RV-AR-19)
import asyncio,json
from playwright.async_api import async_playwright
from h import *
SCREENS=["#/login","#/dashboard","#/assets","#/assets?list","#/asset/1","#/new","#/edit/1","#/categories","#/users"]
TARGETS="""(()=>{const out=[];document.querySelectorAll('a[href],button,input:not([type=hidden]),select,textarea,[role=button],[tabindex="0"]').forEach(e=>{if(e.closest('.proto-bar')||e.closest('.fnote'))return;const q=e.getBoundingClientRect();if(!q.width||!q.height||getComputedStyle(e).visibility==='hidden')return;if(e.matches('input[type=radio],input[type=checkbox]')){const l=e.closest('label');if(l){const r=l.getBoundingClientRect();if(r.height>=44&&r.width>=44)return}}if(e.id==='pickmap'||e.id==='map'||e.id==='minimap'||e.closest('.leaflet-pane'))return;if(q.width<44||q.height<44)out.push((e.tagName+(e.id?'#'+e.id:'')+'.'+[...e.classList].join('.')).slice(0,40)+' '+Math.round(q.width)+'x'+Math.round(q.height)+(e.closest('table')?' (table)':''))});return out})()"""
DUP="(()=>{const c={};document.querySelectorAll('[id]').forEach(e=>c[e.id]=(c[e.id]||0)+1);return Object.keys(c).filter(k=>c[k]>1)})()"
async def main():
    out={}
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH)
        for lang in ["ar","en"]:
            # titles + ids on every screen at both widths + targets at 390
            for w in [1366,390]:
                for s in SCREENS:
                    h=s.replace("?list","");c,pg=await open_page(b,h,w,lang)
                    if s.endswith("?list"):await pg.click("[data-v=list]");await pg.wait_for_timeout(200)
                    k=f"{lang}-{w}-{s}"
                    out.setdefault("titles",{})[k]=await pg.title()
                    d=await pg.evaluate(DUP)
                    if d:out.setdefault("dup_ids",{})[k]=d
                    if w==390:
                        t=await pg.evaluate(TARGETS)
                        if t:out.setdefault("small_targets_390",{})[k]=t
                    await c.close()
            # sheet + dialogs ids and targets
            c,pg=await open_page(b,"#/assets",390,lang);await pg.click("#sheetBtn");await pg.wait_for_timeout(200)
            out.setdefault("dup_ids_sheet",{})[lang]=await pg.evaluate(DUP);out.setdefault("sheet_targets",{})[lang]=await pg.evaluate(TARGETS)
            out.setdefault("sheet_date_attrs",{})[lang]=await pg.evaluate("[...document.querySelectorAll('.sheet [data-date]')].map(e=>[e.id,e.getAttribute('inputmode'),e.placeholder,e.getAttribute('aria-describedby'),!!document.getElementById(e.getAttribute('aria-describedby'))])")
            # type dates by keyboard into sheet "from" field
            res={}
            for v in ["01032026","1/3/2026","01-03-2026","1.3.2026","01 03 2026","٠١٠٣٢٠٢٦","٠١/٠٣/٢٠٢٦","31022026","31/02/2026","2026-03-01","1032026","010326"]:
                await pg.evaluate("filt.from='';document.getElementById('sff').value=''");await pg.focus("#sff");await pg.keyboard.type(v);await pg.keyboard.press("Tab");await pg.wait_for_timeout(120)
                res[v]=await pg.evaluate("[filt.from,document.getElementById('sff')?.getAttribute('aria-invalid'),document.getElementById('sff')?.value,(document.getElementById(document.getElementById('sff')?.getAttribute('aria-describedby'))||{}).textContent]")
            out.setdefault("dates_sheet",{})[lang]=res
            await c.close()
            # desktop date fields
            c,pg=await open_page(b,"#/assets",1366,lang)
            out.setdefault("desk_date_attrs",{})[lang]=await pg.evaluate("[...document.querySelectorAll('[data-date]')].map(e=>[e.id,e.getAttribute('inputmode'),e.placeholder,e.getAttribute('aria-describedby'),!!document.getElementById(e.getAttribute('aria-describedby'))])")
            await pg.focus("#ff");await pg.keyboard.type("01.03.2026");await pg.keyboard.press("Tab");await pg.wait_for_timeout(300)
            out.setdefault("desk_date",{})[lang]=await pg.evaluate("[filt.from,document.querySelector('.chips,.fchips')?document.body.innerText.match(/(من|From)[^\\n]{0,14}/)?.[0]:'']")
            out.setdefault("desk_date_focus",{})[lang]=await pg.evaluate(ACT)
            # search digits
            sr={}
            for q in ["12","١٢","۱۲","AST-٠٠٠٠١٢","اشاره","مدرسه"]:
                await pg.fill("#q","");await pg.focus("#q");await pg.keyboard.type(q);await pg.wait_for_timeout(500)
                sr[q]=await pg.evaluate("(document.querySelector('.count,[aria-live]')||{}).textContent||''")
            out.setdefault("search",{})[lang]=sr
            # plurals
            out.setdefault("plurals",{})[lang]=await pg.evaluate("[0,1,2,3,10,11,99,100,101,102,164].map(n=>[pl(n,PLF.results),pl(n,PLF.assets)])")
            out.setdefault("digits_sample",{})[lang]=await pg.evaluate("[fmtN(1234),fmtD(new Date('2026-03-01T22:30:00Z'))]")
            await c.close()
            c,pg=await open_page(b,"#/dashboard",1366,lang)
            out.setdefault("updated",{})[lang]=[await pg.inner_text(".updated"),await pg.evaluate("new Intl.DateTimeFormat('en-GB',{timeZone:'Asia/Riyadh',hour:'2-digit',minute:'2-digit'}).format(new Date())"),await pg.evaluate("new Date().getHours()+':'+new Date().getMinutes()")]
            out.setdefault("dash_bar_label",{})[lang]=await pg.evaluate("document.querySelector('.stack[role=img]')?.getAttribute('aria-label')")
            # login title after visiting dashboard
            await pg.evaluate("location.hash='#/login'");await pg.wait_for_timeout(200);out.setdefault("login_after_nav",{})[lang]=await pg.title()
            await c.close()
            # viewer 403 title
            c,pg=await open_page(b,"#/dashboard",1366,lang);await pg.select_option("#roleSel","VIEWER");await pg.evaluate("location.hash='#/categories'");await pg.wait_for_timeout(250)
            out.setdefault("viewer_403",{})[lang]=[await pg.title(),await pg.evaluate("document.querySelector('main').innerText.slice(0,60)")]
            await c.close()
        await b.close()
    print(json.dumps(out,ensure_ascii=False,indent=1));print("PAGE ERRORS:",ERRS or "none")
asyncio.run(main())
