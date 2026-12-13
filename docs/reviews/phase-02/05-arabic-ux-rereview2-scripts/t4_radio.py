# status radios on the asset form at 390 px: size of the clickable label; dashboard status rows; brand link
import asyncio,json
from playwright.async_api import async_playwright
from h import *
async def main():
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH);r={}
        c,pg=await open_page(b,"#/new",390,"ar")
        r["radio_labels"]=await pg.evaluate("[...document.querySelectorAll('input[type=radio]')].map(e=>{const l=e.closest('label')||document.querySelector('label[for='+e.id+']');const q=(l||e).getBoundingClientRect();return [l?l.tagName:'none',Math.round(q.width),Math.round(q.height)]})")
        await c.close()
        c,pg=await open_page(b,"#/dashboard",390,"ar")
        r["st_rows"]=await pg.evaluate("[...document.querySelectorAll('.st-row')].map(e=>{const q=e.getBoundingClientRect();return [Math.round(q.width),+q.height.toFixed(1)]})")
        r["brand"]=await pg.evaluate("(()=>{const q=document.querySelector('a.brand').getBoundingClientRect();return [Math.round(q.width),Math.round(q.height)]})()")
        await pg.screenshot(path="ar-390-dashboard.png")
        await c.close()
        c,pg=await open_page(b,"#/new",390,"ar");await pg.screenshot(path="ar-390-new.png",full_page=True);await c.close()
        c,pg=await open_page(b,"#/new",1366,"en");await pg.focus("[data-pick=fph]");await pg.keyboard.press("Shift+Tab");await pg.keyboard.press("Tab");await pg.locator(".drop").screenshot(path="en-1366-photo-focus.png");await c.close()
        c,pg=await open_page(b,"#/assets",390,"ar");await pg.click("#sheetBtn");await pg.wait_for_timeout(200);await pg.screenshot(path="ar-390-sheet.png");await c.close()
        await b.close()
    print(json.dumps(r,ensure_ascii=False));print("PAGE ERRORS:",ERRS or "none")
asyncio.run(main())
