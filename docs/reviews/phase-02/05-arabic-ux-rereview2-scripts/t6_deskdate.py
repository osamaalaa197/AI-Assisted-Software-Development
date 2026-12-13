# Desktop date range by keyboard: open "Registration date", type dates, focus after re-render, chip text, invalid date; edit-screen h1 vs title
import asyncio,json
from playwright.async_api import async_playwright
from h import *
async def main():
    out={}
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH)
        for lang in ["ar","en"]:
            r={};c,pg=await open_page(b,"#/assets",1366,lang);await pg.click("[data-v=list]");await pg.wait_for_timeout(200)
            await pg.focus("#moreBtn");await pg.keyboard.press("Enter");await pg.wait_for_timeout(200);r["after_more"]=await pg.evaluate(ACT)
            await pg.keyboard.press("Tab");r["tab1"]=await pg.evaluate(ACT)
            await pg.keyboard.type("01.03.2026" if lang=="en" else "٠١٠٣٢٠٢٦");await pg.keyboard.press("Tab");await pg.wait_for_timeout(300)
            r["from"]=await pg.evaluate("filt.from");r["focus_after_from"]=await pg.evaluate(ACT)
            await pg.keyboard.type("31/02/2026");await pg.keyboard.press("Tab");await pg.wait_for_timeout(300)
            r["to_invalid"]=await pg.evaluate("[filt.to,ft.getAttribute('aria-invalid'),document.getElementById('to-e').textContent]");r["focus_after_to_invalid"]=await pg.evaluate(ACT)
            r["chips"]=await pg.evaluate("[...document.querySelectorAll('.fchip')].map(e=>e.innerText.trim())")
            r["count"]=await pg.evaluate("(document.querySelector('.count')||{}).textContent")
            await c.close()
            c,pg=await open_page(b,"#/edit/1",1366,lang);r["edit_h1_title"]=[await pg.inner_text("main h1"),await pg.title()];await c.close()
            out[lang]=r
        await b.close()
    print(json.dumps(out,ensure_ascii=False,indent=1));print("PAGE ERRORS:",ERRS or "none")
asyncio.run(main())
