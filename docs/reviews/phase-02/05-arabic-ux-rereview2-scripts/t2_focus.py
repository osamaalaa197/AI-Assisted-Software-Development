# RV-AR-02 residue: focus after pager edges, dialogs (save/cancel/Esc/delete), users dialogs; keyboard only
import asyncio,json
from playwright.async_api import async_playwright
from h import *
async def run(b,lang,w):
    r={}
    c,pg=await open_page(b,"#/assets",w,lang);await pg.click("[data-v=list]");await pg.wait_for_timeout(200)
    await pg.focus("#pn");seq=[]
    for i in range(20):
        if await pg.evaluate("document.getElementById('pn').disabled"):break
        await pg.keyboard.press("Enter");await pg.wait_for_timeout(120);seq.append(await pg.evaluate(ACT))
    r["next_to_last_final_focus"]=seq[-1] if seq else None
    r["next_focus_lost_steps"]=sum(1 for x in seq if x=="BODY")
    # now Previous from last back to first, keyboard: focus should be on pp
    await pg.focus("#pp");seq=[]
    for i in range(20):
        if await pg.evaluate("document.getElementById('pp').disabled"):break
        await pg.keyboard.press("Enter");await pg.wait_for_timeout(120);seq.append(await pg.evaluate(ACT))
    r["prev_to_first_final_focus"]=seq[-1] if seq else None
    r["prev_focus_lost_steps"]=sum(1 for x in seq if x=="BODY")
    await c.close()
    # categories: add (Enter save), add (Esc), add (Cancel), edit save, delete confirm
    c,pg=await open_page(b,"#/categories",w,lang)
    async def addcat(ar,en,how):
        await pg.focus("#addC");await pg.keyboard.press("Enter");await pg.wait_for_timeout(150)
        await pg.keyboard.type(ar);await pg.keyboard.press("Tab");await pg.keyboard.type(en)
        if how=="enter":await pg.keyboard.press("Enter")
        elif how=="esc":await pg.keyboard.press("Escape")
        await pg.wait_for_timeout(250);return await pg.evaluate(ACT)
    r["cat_add_enter"]=await addcat("اختبار","Test A","enter")
    r["cat_add_esc"]=await addcat("ب","B","esc")
    # edit the new category with Enter
    eid=await pg.evaluate("(()=>{const b=[...document.querySelectorAll('[data-e]')].pop();return b.dataset.e})()")
    await pg.focus(f"[data-e='{eid}']");await pg.keyboard.press("Enter");await pg.wait_for_timeout(150);await pg.keyboard.press("End");await pg.keyboard.type("2");await pg.keyboard.press("Enter");await pg.wait_for_timeout(250)
    r["cat_edit_enter"]=await pg.evaluate(ACT)
    # delete the (unused) new category
    await pg.focus(f"[data-d='{eid}']");await pg.keyboard.press("Enter");await pg.wait_for_timeout(150)
    r["del_dialog_focus"]=await pg.evaluate(ACT)
    await pg.keyboard.press("Enter");await pg.wait_for_timeout(300)
    r["cat_delete_after"]=await pg.evaluate(ACT);r["cats_rows"]=await pg.evaluate("document.querySelectorAll('tbody tr').length")
    await c.close()
    # users: add user (Enter), edit (Enter), password (Enter), toggle active
    c,pg=await open_page(b,"#/users",w,lang)
    addid=await pg.evaluate("(()=>{const b=[...document.querySelectorAll('main button')].find(x=>!x.closest('table'));return b&&(b.id||b.outerHTML.slice(0,60))})()")
    r["users_add_btn"]=addid
    if addid and not addid.startswith("<"):
        await pg.focus("#"+addid);await pg.keyboard.press("Enter");await pg.wait_for_timeout(150)
        await pg.keyboard.type("مستخدم تجربة");await pg.keyboard.press("Tab");await pg.keyboard.type("tester1")
        # fill remaining by tabbing to password
        await pg.fill("#up","password123");await pg.focus("#up");await pg.keyboard.press("Enter");await pg.wait_for_timeout(300)
        r["user_add_enter"]=await pg.evaluate(ACT);r["user_dialog_open"]=await pg.evaluate("!!document.querySelector('dialog[open]')")
        if r["user_dialog_open"]:r["user_dialog_errors"]=await pg.evaluate("[...document.querySelectorAll('dialog .err')].map(e=>e.textContent).filter(Boolean)")
    await pg.focus("[data-ue='2']");await pg.keyboard.press("Enter");await pg.wait_for_timeout(150);await pg.keyboard.press("Enter");await pg.wait_for_timeout(250)
    r["user_edit_enter"]=await pg.evaluate(ACT)
    await pg.focus("[data-up='2']");await pg.keyboard.press("Enter");await pg.wait_for_timeout(150);await pg.keyboard.type("abcdefgh1");await pg.keyboard.press("Enter");await pg.wait_for_timeout(250)
    r["user_pw_enter"]=await pg.evaluate(ACT)
    await pg.focus("[data-ut='2']");await pg.keyboard.press("Enter");await pg.wait_for_timeout(250)
    r["user_toggle"]=await pg.evaluate(ACT)
    r["user_labels_row2"]=await pg.evaluate("[...document.querySelectorAll('tr')].filter(t=>t.querySelector('[data-ue]')).slice(0,3).map(t=>[...t.querySelectorAll('button')].map(b=>b.getAttribute('aria-label')))")
    await c.close()
    # details: delete dialog cancel via Esc
    c,pg=await open_page(b,"#/asset/1",w,lang)
    btns=await pg.evaluate("[...document.querySelectorAll('main button')].map(b=>(b.id||'')+'|'+b.innerText.trim()).slice(0,12)");r["details_buttons"]=btns
    await c.close();return r
async def main():
    async with async_playwright() as p:
        b=await p.chromium.launch(executable_path=CH);out={}
        for lang in ["ar","en"]:
            for w in [1366,390]:out[f"{lang}-{w}"]=await run(b,lang,w)
        await b.close()
    print(json.dumps(out,ensure_ascii=False,indent=1));print("PAGE ERRORS:",ERRS or "none")
asyncio.run(main())
