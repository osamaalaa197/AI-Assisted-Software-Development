# Find the element that widens the asset form at 390 px (EN) and test whether the v1.4.4 mobile min-width rule is the cause
import asyncio,json
from playwright.async_api import async_playwright
from h import *
WID="""(()=>{const W=document.documentElement.clientWidth;return [...document.querySelectorAll('main *')].map(e=>{const q=e.getBoundingClientRect();return [e.tagName+(e.id?'#'+e.id:'')+'.'+[...e.classList].join('.'),Math.round(q.width),Math.round(q.right),e.children.length]}).filter(x=>x[2]>W).sort((a,b)=>b[2]-a[2]).filter(x=>x[3]===0).slice(0,6)})()"""
async def main():
    out={}
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH)
        for lang,s in [("en","#/new"),("ar","#/new"),("ar","#/categories")]:
            c,pg=await open_page(b,s,390,lang)
            out[f"{lang} {s} leaves"]=await pg.evaluate(WID)
            # experiment: drop the v1.4.4 '.btn,.icon-btn{min-width:44px}' and '.back{min-height}' rules
            out[f"{lang} {s} sw"]=await pg.evaluate("document.documentElement.scrollWidth")
            await pg.add_style_tag(content="#fph,#fcam{display:none!important}")
            out[f"{lang} {s} sw_without_hidden_file_inputs"]=await pg.evaluate("document.documentElement.scrollWidth")
            await c.close()
        await b.close()
    print(json.dumps(out,ensure_ascii=False,indent=1))
asyncio.run(main())
