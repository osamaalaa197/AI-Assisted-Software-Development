# Targeted checks for the fixes after the 2026-12-13 Arabic UX re-review (RV-AR-02, 10, 13, 14, 19, 23, 25)
import asyncio,json
from playwright.async_api import async_playwright
U="file:///home/claude/test/ux.html"
async def main():
  async with async_playwright() as p:
    b=await p.chromium.launch(executable_path="/opt/pw-browsers/chromium-1243/chrome-linux64/chrome");errs=[];r={}
    async def page(h,w=1366,lang="ar"):
      c=await b.new_context(viewport={"width":w,"height":844});pg=await c.new_page();pg.on("pageerror",lambda e:errs.append(str(e)))
      await pg.add_init_script(f"localStorage.setItem('ga_lang','{lang}')");await pg.goto(U+h);await pg.wait_for_timeout(300);return c,pg
    c,pg=await page("#/new")
    await pg.focus("[data-pick=fph]");r["AR-23 photo button focusable"]=await pg.evaluate("document.activeElement.dataset.pick==='fph'")
    r["AR-23 Enter opens file chooser"]=False
    try:
      async with pg.expect_file_chooser(timeout=2000) as fc:
        await pg.keyboard.press("Enter")
      r["AR-23 Enter opens file chooser"]=True
    except Exception as e: r["AR-23 err"]=str(e)[:80]
    await pg.click("button.primary:has-text('حفظ')");await pg.wait_for_timeout(200)
    r["AR-13 aria-invalid on name/category"]=await pg.evaluate("[document.getElementById('fn').getAttribute('aria-invalid'),document.getElementById('fcat').getAttribute('aria-invalid')]")
    await c.close()
    c,pg=await page("#/assets");await pg.click("[data-v=list]");await pg.wait_for_timeout(200)
    await pg.focus("#pn")
    for _ in range(12):
      dis=await pg.evaluate("document.getElementById('pn').disabled")
      if dis: break
      await pg.keyboard.press("Enter");await pg.wait_for_timeout(120)
    r["AR-02 focus at last page"]=await pg.evaluate("document.activeElement.id||document.activeElement.tagName")
    await c.close()
    c,pg=await page("#/categories");await pg.focus("#addC");await pg.keyboard.press("Enter");await pg.wait_for_timeout(150)
    await pg.fill("#car","اختبار");await pg.fill("#cen","Focus test");await pg.press("#cen","Enter");await pg.wait_for_timeout(250)
    r["AR-02 focus after dialog save"]=await pg.evaluate("document.activeElement.id||document.activeElement.tagName")
    await c.close()
    c,pg=await page("#/assets",390);await pg.click("#sheetBtn");await pg.wait_for_timeout(150)
    await pg.fill("#sff","01032026");await pg.press("#sff","Tab");await pg.wait_for_timeout(150)
    r["AR-25 8 digits parsed"]=await pg.evaluate("filt.from")
    await pg.fill("#sft","٣١.١٢.٢٠٢٦");await pg.press("#sft","Tab");await pg.wait_for_timeout(150)
    r["AR-25 dots parsed"]=await pg.evaluate("filt.to")
    r["duplicate ids on page"]=await pg.evaluate("(()=>{const c={};document.querySelectorAll('[id]').forEach(e=>c[e.id]=(c[e.id]||0)+1);return Object.keys(c).filter(k=>c[k]>1)})()")
    await c.close()
    for h in ["#/asset/1","#/new","#/assets"]:
      c,pg=await page(h,390)
      r[f"AR-10 smallest target {h}"]=await pg.evaluate("Math.round(Math.min(...[...document.querySelectorAll('main a,main button,main [role=button]')].filter(e=>e.offsetParent&&!e.closest('.leaflet-container')&&!e.closest('table')).map(e=>{const q=e.getBoundingClientRect();return Math.min(q.width,q.height)})))")
      await c.close()
    for h,lang in [("#/login","ar"),("#/asset/1","ar"),("#/asset/99999","ar"),("#/login","en")]:
      c,pg=await page(h,1366,lang);r[f"AR-14 title {h} {lang}"]=await pg.title();await c.close()
    c,pg=await page("#/dashboard");r["AR-19 updated time"]=await pg.inner_text(".updated");await c.close()
    await b.close();print(json.dumps(r,ensure_ascii=False,indent=1));print("ERRORS:",errs or "none")
asyncio.run(main())
