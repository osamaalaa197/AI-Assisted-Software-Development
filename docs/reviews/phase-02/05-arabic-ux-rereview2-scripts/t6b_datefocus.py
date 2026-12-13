# Desktop date field: focus after committing with Tab vs Enter (current and, with UX=..., v1.4.3)
import asyncio,json
from playwright.async_api import async_playwright
from h import *
async def main():
    out={}
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH)
        for w in [1366]:
          for key in ["Tab","Enter","Shift+Tab"]:
            c,pg=await open_page(b,"#/assets",w,"ar");await pg.click("[data-v=list]");await pg.wait_for_timeout(200)
            await pg.focus("#moreBtn");await pg.keyboard.press("Enter");await pg.wait_for_timeout(200);await pg.keyboard.press("Tab")
            await pg.keyboard.type("01/01/2025");await pg.keyboard.press(key);await pg.wait_for_timeout(300)
            out[f"{w} {key}"]=[await pg.evaluate("filt.from"),await pg.evaluate(ACT)]
            await c.close()
        await b.close()
    print(json.dumps(out,ensure_ascii=False));print("PAGE ERRORS:",ERRS or "none")
asyncio.run(main())
