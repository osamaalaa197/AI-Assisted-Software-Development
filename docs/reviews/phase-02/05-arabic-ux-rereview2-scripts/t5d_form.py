# Asset form at 390 px: which element's min-content exceeds the viewport (nowrap text)
import asyncio,json
from playwright.async_api import async_playwright
from h import *
async def main():
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH)
        for lang,s in [("en","#/new"),("ar","#/edit/1")]:
            c,pg=await open_page(b,s,390,lang);await pg.add_style_tag(content='.leaflet-container,#map,#pickmap,#minimap{overflow:hidden}')
            r=await pg.evaluate("""[...document.querySelectorAll('main *')].filter(e=>getComputedStyle(e).whiteSpace==='nowrap'||e.scrollWidth>e.clientWidth+2).map(e=>[e.tagName+(e.id?'#'+e.id:'')+'.'+[...e.classList].join('.'),Math.round(e.getBoundingClientRect().width),e.scrollWidth,e.clientWidth,getComputedStyle(e).whiteSpace,(e.innerText||'').slice(0,50)]).filter(x=>x[1]>300||x[2]>360)""")
            print(lang,s,json.dumps(r,ensure_ascii=False))
            await c.close()
        await b.close()
asyncio.run(main())
