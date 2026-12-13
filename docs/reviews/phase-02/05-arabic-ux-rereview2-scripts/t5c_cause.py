# Which element sets the asset form width at 390 px (EN): minimal content widths of grid children
import asyncio,json
from playwright.async_api import async_playwright
from h import *
async def main():
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH)
        for lang,s in [("en","#/new"),("ar","#/edit/1"),("ar","#/categories")]:
            c,pg=await open_page(b,s,390,lang);await pg.add_style_tag(content='.leaflet-container,#map,#pickmap,#minimap{overflow:hidden}')
            r=await pg.evaluate("""(()=>{const W=390;const res=[];document.querySelectorAll('main *').forEach(e=>{if(e.scrollWidth>e.clientWidth+2&&getComputedStyle(e).overflowX==='visible'){}});
            // find deepest elements wider than viewport whose children are all narrower
            document.querySelectorAll('main *').forEach(e=>{const w=e.getBoundingClientRect().width;if(w>W-28){const kids=[...e.children];if(kids.length&&kids.every(k=>k.getBoundingClientRect().width<w-30))res.push([e.tagName+(e.id?'#'+e.id:'')+'.'+[...e.classList].join('.'),Math.round(w),getComputedStyle(e).display,getComputedStyle(e).gridTemplateColumns||'',kids.map(k=>k.tagName+'.'+[...k.classList].join('.')+':'+Math.round(k.getBoundingClientRect().width)).slice(0,6).join(' ')])}});return res.slice(0,6)})()""")
            print(lang,s,json.dumps(r,ensure_ascii=False))
            await c.close()
        await b.close()
asyncio.run(main())
