# Diagnose intermittent chooser: does Enter on the button reach input.click() every time?
import asyncio,json
from playwright.async_api import async_playwright
from h import *
async def main():
    out=[]
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH)
        for i in range(8):
            c,pg=await open_page(b,"#/new",1366,"en")
            await pg.evaluate("window._n=0;document.getElementById('fph').addEventListener('click',()=>window._n++)")
            got=[];pg.on("filechooser",lambda fc:got.append(1))
            await pg.focus("[data-pick=fph]");await pg.keyboard.press("Enter");await pg.wait_for_timeout(1500)
            out.append([await pg.evaluate("window._n"),len(got)]);await c.close()
        await b.close()
    print(json.dumps(out))
asyncio.run(main())
