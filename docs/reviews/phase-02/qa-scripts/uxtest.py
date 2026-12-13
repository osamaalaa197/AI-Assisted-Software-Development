import asyncio,json
from playwright.async_api import async_playwright
async def main():
  async with async_playwright() as p:
    b=await p.chromium.launch(executable_path="/opt/pw-browsers/chromium-1243/chrome-linux64/chrome");errs=[];res={}
    async def page(lang,hash,w=1366,h=800,cr="0"):
      c=await b.new_context(viewport={"width":w,"height":h},locale="en-US");pg=await c.new_page();pg.on("pageerror",lambda e:errs.append(f"{hash}: {e}"))
      await pg.add_init_script(f"localStorage.setItem('ga_lang','{lang}');localStorage.setItem('ga_cr','{cr}')")
      await pg.goto("file:///home/claude/test/ux.html"+hash);await pg.wait_for_timeout(350);return c,pg
    # AR-01 bidi: names wrapped in bdi
    c,pg=await page("ar","#/assets");await pg.click("[data-v=list]");await pg.wait_for_timeout(200)
    res["AR-01 bdi in list"]=await pg.evaluate("document.querySelectorAll('tbody bdi').length>0")
    res["AR-06 plural header"]=await pg.inner_text(".page-head .count")
    # AR-02 focus kept after status chip toggle
    await pg.focus("[data-s=OUT]");await pg.keyboard.press("Enter");await pg.wait_for_timeout(200)
    res["AR-02 focus after filter"]=await pg.evaluate("document.activeElement.dataset.s||document.activeElement.tagName")
    # AR-07 Arabic-Indic digits search
    await pg.click("[data-clear]");await pg.wait_for_timeout(200);n=await pg.evaluate("assets[0].num");q=n.replace("AST-","");ar="".join("٠١٢٣٤٥٦٧٨٩"[int(d)] for d in q)
    await pg.fill("#q",ar);await pg.wait_for_timeout(500);res["AR-07 arabic digits hits"]=await pg.inner_text(".page-head .count")
    # AR-09 date text field
    await pg.fill("#q","");await pg.wait_for_timeout(450);await pg.click("#moreBtn");await pg.wait_for_timeout(150)
    res["AR-09 date placeholder"]=await pg.get_attribute("#ff","placeholder")
    await pg.fill("#ff","٠١/٠١/٢٠٢٦");await pg.press("#ff","Tab");await pg.wait_for_timeout(200);res["AR-09 parsed filt.from"]=await pg.evaluate("filt.from")
    await pg.fill("#ft","31/02/2026");await pg.press("#ft","Tab");await pg.wait_for_timeout(150);res["AR-09 invalid flagged"]=await pg.get_attribute("#ft","aria-invalid")
    res["AR-14 title"]=await pg.title()
    await c.close()
    # AR-04 sheet on mobile
    c,pg=await page("ar","#/assets",390,844);await pg.click("#sheetBtn");await pg.wait_for_timeout(150)
    res["AR-04 focus in sheet"]=await pg.evaluate("!!document.activeElement.closest('.sheet')")
    for _ in range(12): await pg.keyboard.press("Tab")
    res["AR-04 trap holds"]=await pg.evaluate("!!document.activeElement.closest('.sheet')")
    await pg.keyboard.press("Escape");await pg.wait_for_timeout(200)
    res["AR-04 esc closes, focus back"]=await pg.evaluate("!document.querySelector('.sheet')&&document.activeElement.id")
    await pg.click("[data-v=list]");await pg.wait_for_timeout(150)
    res["AR-18 mobile cards visible"]=await pg.evaluate("getComputedStyle(document.querySelector('.cards')).display")
    res["AR-10 min btn height"]=await pg.evaluate("Math.min(...[...document.querySelectorAll('main .btn')].filter(b=>b.offsetParent).map(b=>b.getBoundingClientRect().height))")
    await pg.screenshot(path="ux_m_list.png");await c.close()
    # AR-03 keyboard marker
    c,pg=await page("ar","#/new");await pg.focus("#pickmap");await pg.keyboard.press("Enter");await pg.wait_for_timeout(200)
    res["AR-03 coords after Enter"]=await pg.inner_text("#coords")
    await pg.screenshot(path="ux_form.png",full_page=True);await c.close()
    # AR-08/13 dialogs
    c,pg=await page("ar","#/categories");await pg.click("#addC");await pg.wait_for_timeout(100);await pg.keyboard.press("Enter");await pg.wait_for_timeout(150)
    res["AR-08 Enter keeps dialog open (validates)"]=await pg.evaluate("!!document.querySelector('dialog[open]')")
    res["AR-13 aria-invalid fields"]=await pg.evaluate("[...document.querySelectorAll('dialog [aria-invalid=true]')].map(x=>x.id)")
    await pg.fill("#car","تجربة");await pg.fill("#cen","Test cat");await pg.press("#cen","Enter");await pg.wait_for_timeout(200)
    res["AR-08 Enter saves"]=await pg.evaluate("cats.some(c=>c.en==='Test cat')")
    res["AR-06 inUse text"]=await pg.evaluate("document.querySelector('.help[id^=iu]')?.innerText")
    await c.close()
    c,pg=await page("ar","#/asset/999999");res["AR-14 404 text"]=await pg.inner_text("main");await c.close()
    c,pg=await page("en","#/users");await pg.click("[data-up]");await pg.keyboard.press("Enter");await pg.wait_for_timeout(100)
    res["AR-13 pw err"]=await pg.inner_text("#np-e");await c.close()
    for th in ["light","dark"]:
      c,pg=await page("ar","#/assets",cr="1");await pg.evaluate(f"theme='{th}';applyTheme()");res[f"border-strong {th}"]=await pg.evaluate("getComputedStyle(document.documentElement).getPropertyValue('--border-strong')");await c.close()
    await b.close();print(json.dumps(res,ensure_ascii=False,indent=1));print("\n".join(errs) or "NO PAGE ERRORS")
asyncio.run(main())
