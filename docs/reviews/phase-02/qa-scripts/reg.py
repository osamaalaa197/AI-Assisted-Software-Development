import asyncio
from playwright.async_api import async_playwright
async def main():
  async with async_playwright() as p:
    b=await p.chromium.launch(executable_path="/opt/pw-browsers/chromium-1243/chrome-linux64/chrome");errs=[];n=0
    for lang in ["ar","en"]:
     for cr in ["0","1"]:
      for w in [1366,390]:
       c=await b.new_context(viewport={"width":w,"height":820});pg=await c.new_page();pg.on("pageerror",lambda e:errs.append(f"{lang}{cr}{w}: {e}"))
       await pg.add_init_script(f"localStorage.setItem('ga_lang','{lang}');localStorage.setItem('ga_cr','{cr}')")
       for h in ["#/login","#/dashboard","#/assets","#/asset/1","#/new","#/edit/1","#/categories","#/users","#/nope"]:
         await pg.goto("file:///home/claude/test/ux.html"+h);await pg.wait_for_timeout(250);n+=1
         if h=="#/assets":
           await pg.click("[data-v=list]");await pg.wait_for_timeout(150);await pg.click("[data-v=map]");await pg.wait_for_timeout(150)
       if lang=="ar" and cr=="1" and w==1366:
         await pg.goto("file:///home/claude/test/ux.html#/new");await pg.wait_for_timeout(250);await pg.click("button.primary:has-text('حفظ')");await pg.wait_for_timeout(250);await pg.screenshot(path="ux_form_err.png")
         await pg.goto("file:///home/claude/test/ux.html#/categories");await pg.wait_for_timeout(250);await pg.click("#addC");await pg.keyboard.press("Enter");await pg.wait_for_timeout(200);await pg.screenshot(path="ux_dialog.png")
       await c.close()
    await b.close();print(n,"screens;","\n".join(errs) or "NO PAGE ERRORS")
asyncio.run(main())
