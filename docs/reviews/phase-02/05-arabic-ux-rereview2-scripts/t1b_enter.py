# Re-check: Enter on "Choose photo" opens the file chooser, 5 fresh pages per language at 1366 px
import asyncio,json
from playwright.async_api import async_playwright
from h import *
async def main():
    out={}
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH)
        for lang in ["ar","en"]:
            ok=0
            for i in range(5):
                c,pg=await open_page(b,"#/new",1366,lang);await pg.focus("#fno");await pg.keyboard.press("Tab")
                assert await pg.evaluate("document.activeElement.dataset.pick")=="fph"
                try:
                    async with pg.expect_file_chooser(timeout=3000): await pg.keyboard.press("Enter")
                    ok+=1
                except Exception: pass
                await c.close()
            out[lang]=f"{ok}/5"
        await b.close()
    print(json.dumps(out));print("PAGE ERRORS:",ERRS or "none")
asyncio.run(main())
