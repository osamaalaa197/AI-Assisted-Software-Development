# RV-AR-23 / RV-AR-13: photo picker by keyboard only (AR+EN, 1366+390), error linking, focus ring
import asyncio,json,os,sys
from playwright.async_api import async_playwright
from h import *
PNG=b'\x89PNG\r\n\x1a\n'+b'\0'*64
async def run(b,lang,w):
    r={};c,pg=await open_page(b,"#/new",w,lang)
    # Tab from the name field until Save; record order
    await pg.focus("#fn");order=[]
    for _ in range(40):
        await pg.keyboard.press("Tab");a=await pg.evaluate(ACT);order.append(a)
        if "primary" in (await pg.evaluate("document.activeElement.className||''")) and (await pg.evaluate("document.activeElement.type"))=="submit":break
    r["tab_order"]=order
    r["photo_btn_in_tab_order"]=[x for x in order if "pick=" in x]
    # Focus ring on photo button reached by keyboard
    await pg.focus("#fn")
    for x in order:
        await pg.keyboard.press("Tab")
        if "pick=fph" in x:break
    r["focus_visible_style"]=await pg.evaluate("(()=>{const e=document.activeElement,s=getComputedStyle(e);return [e.matches(':focus-visible'),s.outlineStyle,s.outlineWidth,s.outlineColor,s.boxShadow]})()")
    # Enter -> chooser -> valid png
    try:
        async with pg.expect_file_chooser(timeout=3000) as fc: await pg.keyboard.press("Enter")
        ch=await fc.value;r["chooser_Enter"]=True
        await ch.set_files({"name":"p.png","mimeType":"image/png","buffer":PNG});await pg.wait_for_timeout(300)
        r["after_choose_focus"]=await pg.evaluate(ACT)
        r["rmPh_visible"]=await pg.evaluate("!document.getElementById('rmPh').hidden")
        r["thumb_html"]=(await pg.evaluate("document.getElementById('thumb').innerHTML"))[:80]
    except Exception as e:r["chooser_Enter"]="NO "+str(e)[:60]
    # Space -> chooser -> wrong type
    await pg.focus("[data-pick=fph]")
    try:
        async with pg.expect_file_chooser(timeout=3000) as fc: await pg.keyboard.press("Space")
        ch=await fc.value;r["chooser_Space"]=True
        await ch.set_files({"name":"x.gif","mimeType":"image/gif","buffer":b"GIF89a"+b"\0"*20});await pg.wait_for_timeout(200)
        r["bad_type_msg"]=await pg.inner_text("#ep")
        r["focus_after_bad"]=await pg.evaluate(ACT)
    except Exception as e:r["chooser_Space"]="NO "+str(e)[:60]
    r["ep_referenced_by"]=await pg.evaluate("[...document.querySelectorAll('[aria-describedby]')].filter(e=>e.getAttribute('aria-describedby').split(' ').includes('ep')).map(e=>e.tagName+(e.id||e.dataset.pick||''))")
    r["ep_role_live"]=await pg.evaluate("[document.getElementById('ep').getAttribute('role'),document.getElementById('ep').getAttribute('aria-live')]")
    r["photo_group_label"]=await pg.evaluate("(()=>{const b=document.querySelector('[data-pick=fph]');return [b.getAttribute('aria-label'),b.innerText.trim(),b.getAttribute('aria-describedby')]})()")
    # remove photo by keyboard
    if await pg.evaluate("!document.getElementById('rmPh').hidden"):
        await pg.focus("#rmPh");await pg.keyboard.press("Enter");await pg.wait_for_timeout(200)
        r["after_remove_focus"]=await pg.evaluate(ACT);r["rmPh_hidden_after"]=await pg.evaluate("document.getElementById('rmPh').hidden")
    # take photo button (mobile)
    r["take_btn_visible"]=await pg.evaluate("(()=>{const b=document.querySelector('[data-pick=fcam]');return !!(b&&b.offsetParent)})()")
    if r["take_btn_visible"]:
        await pg.focus("[data-pick=fcam]")
        try:
            async with pg.expect_file_chooser(timeout=2000) as fc: await pg.keyboard.press("Enter")
            r["take_chooser"]=True
        except Exception: r["take_chooser"]=False
    # empty submit: aria-invalid on name and category (RV-AR-13)
    await pg.evaluate("document.getElementById('fn').value=''");await pg.focus("#fn");await pg.keyboard.press("Enter");await pg.wait_for_timeout(300)
    r["aria_invalid_fn_fcat"]=await pg.evaluate("[fn.getAttribute('aria-invalid'),fcat.getAttribute('aria-invalid')]")
    r["focus_after_invalid"]=await pg.evaluate(ACT)
    await c.close();return r
async def main():
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH);out={}
        for lang in ["ar","en"]:
            for w in [1366,390]:out[f"{lang}-{w}"]=await run(b,lang,w)
        await b.close()
    print(json.dumps(out,ensure_ascii=False,indent=1));print("PAGE ERRORS:",ERRS or "none")
asyncio.run(main())
