import sys; sys.path.insert(0,'/home/claude/rr/work/scripts'); from h import *
R={}
with sync_playwright() as p:
  for lang in ['ar','en']:
    r=R.setdefault(lang,{})
    b,pg,errs=start(p,lang)
    go(pg,'#/assets'); pg.click('#moreBtn'); pg.wait_for_timeout(100)
    pg.focus('#ff'); pg.keyboard.type('01/03/2026'); pg.keyboard.press('Enter'); pg.wait_for_timeout(200)
    r['date_enter']=[pg.evaluate(AE), pg.evaluate("[...document.querySelectorAll('[data-rmf]')].length")]
    pg.keyboard.press('Tab'); pg.wait_for_timeout(200); r['date_tab']=[pg.evaluate(AE), pg.evaluate("[...document.querySelectorAll('[data-rmf]')].length")]
    pg.keyboard.press('Tab'); r['next_tab_after']=pg.evaluate(AE)
    # --- register by keyboard only
    go(pg,'#/new'); pg.wait_for_timeout(200)
    seq=[]
    pg.focus('#fn')
    for i in range(22):
        seq.append(pg.evaluate(AE)); pg.keyboard.press('Tab')
    r['form_tab_order']=seq
    pg.focus('#fn'); pg.keyboard.type('عمود Test 12'); pg.keyboard.press('Tab')  # to category
    pg.keyboard.press('ArrowDown'); pg.wait_for_timeout(100)
    r['cat_value']=pg.input_value('#fcat')
    pg.focus('#pickmap'); pg.keyboard.press('Enter'); pg.wait_for_timeout(200)
    r['after_enter_map']={'coords':pg.inner_text('#coords'),'msg':pg.inner_text('#loc-msg'),'focus':pg.evaluate(AE),'live':pg.get_attribute('#loc-msg','aria-live')}
    pg.screenshot(path=SH+f'{lang}-1366-new-after-enter.png',full_page=True)
    # submit via keyboard: focus save button and press Enter
    pg.focus('#af button.primary'); pg.keyboard.press('Enter'); pg.wait_for_timeout(400)
    r['after_submit']=[pg.evaluate('location.hash'), pg.title()]
    # form errors
    go(pg,'#/new'); pg.wait_for_timeout(150); pg.focus('#af button.primary'); pg.keyboard.press('Enter'); pg.wait_for_timeout(200)
    r['form_errors']=pg.evaluate("['fn','fcat'].map(i=>{const e=document.getElementById(i);return [i,e.getAttribute('aria-invalid'),e.getAttribute('aria-describedby'),document.getElementById(e.getAttribute('aria-describedby')).textContent]})")
    r['form_err_focus']=pg.evaluate(AE); r['locmsg']=pg.inner_text('#loc-msg')
    r['photo_inputs']=pg.evaluate("['fph','fcam'].map(i=>{const e=document.getElementById(i);return [i,e.hidden,e.tabIndex,e.getAttribute('aria-describedby'),e.offsetParent!==null]})")
    r['photo_label_focusable']=pg.evaluate("[...document.querySelectorAll('.drop label')].map(l=>[l.textContent.trim(),l.tabIndex,l.getAttribute('role')])")
    pg.screenshot(path=SH+f'{lang}-1366-new-errors.png',full_page=True)
    # --- proximity bidi: category 1 + centre
    go(pg,'#/new'); pg.select_option('#fcat','1'); pg.click('#ctr'); pg.wait_for_timeout(200)
    r['prox_html']=pg.inner_html('#loc-msg')[:900]
    r['prox_text']=pg.inner_text('#loc-msg')
    el=pg.query_selector('#loc-msg'); el.screenshot(path=SH+f'{lang}-1366-proximity.png')
    r['errs']=errs; b.close()
print(json.dumps(R,ensure_ascii=False,indent=1))
