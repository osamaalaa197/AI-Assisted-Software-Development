# Horizontal overflow (leaflet.css 'overflow:hidden' on map containers re-applied, as the stub run drops leaflet.css) at 390 px on every screen (AR/EN): document scrollWidth and widest offenders
import asyncio,json
from playwright.async_api import async_playwright
from h import *
OV="""(()=>{const W=document.documentElement.clientWidth;const off=[];document.querySelectorAll('main *').forEach(e=>{const q=e.getBoundingClientRect();if(q.width>0&&(q.right>W+1||q.left<-1)&&!e.closest('.leaflet-container,#pickmap,#map,#minimap'))off.push([e.tagName+(e.id?'#'+e.id:'')+'.'+[...e.classList].join('.'),Math.round(q.left),Math.round(q.right)])});return {W,sw:document.documentElement.scrollWidth,off:off.slice(0,8)}})()"""
async def main():
    out={}
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH)
        for lang in ["ar","en"]:
            for s in ["#/login","#/dashboard","#/assets","#/asset/1","#/new","#/edit/1","#/edit/5","#/categories","#/users"]:
                c,pg=await open_page(b,s,390,lang);await pg.add_style_tag(content='.leaflet-container,#map,#pickmap,#minimap{overflow:hidden}');await pg.wait_for_timeout(100);r=await pg.evaluate(OV)
                if r["sw"]>r["W"]:out[f"{lang} {s}"]=r
                await c.close()
        await b.close()
    print(json.dumps(out,ensure_ascii=False,indent=1));print("PAGE ERRORS:",ERRS or "none")
asyncio.run(main())
