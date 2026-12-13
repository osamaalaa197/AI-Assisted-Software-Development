import sys; sys.path.insert(0,'/home/claude/rr/work/scripts'); from h import *
R={}
with sync_playwright() as p:
  for lang in ['ar','en']:
    r=R.setdefault(lang,{})
    b,pg,errs=start(p,lang)
    # --- RV-AR-02 focus on search flow (list view)
    go(pg,'#/assets'); pg.click('[data-v=list]'); r['after_view_toggle_click']=pg.evaluate(AE)
    pg.focus('[data-v=map]'); pg.keyboard.press('Space'); pg.wait_for_timeout(150); r['after_view_space']=pg.evaluate(AE)
    pg.focus('[data-v=list]'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150); r['after_view_enter']=pg.evaluate(AE)
    pg.focus('[data-s=MAINT]'); pg.keyboard.press('Space'); pg.wait_for_timeout(150); r['after_chip_space']=pg.evaluate(AE)
    pg.focus('#fc'); pg.keyboard.press('ArrowDown'); pg.wait_for_timeout(150); r['after_select_arrow']=pg.evaluate(AE)
    pg.focus('[data-rmf]'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150); r['after_remove_chip']=pg.evaluate(AE)
    pg.focus('[data-clear]') if pg.query_selector('[data-clear]') else None
    pg.keyboard.press('Enter'); pg.wait_for_timeout(150); r['after_clear']=pg.evaluate(AE)
    pg.focus('#pn'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150); r['after_pager_next']=pg.evaluate(AE)
    pg.focus('#pp'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150); r['after_pager_prev_to_page1']=pg.evaluate(AE)+' disabled='+str(pg.evaluate("document.getElementById('pp').disabled"))
    # date filter
    pg.focus('#moreBtn'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150); r['after_moreBtn']=pg.evaluate(AE)
    pg.fill('#ff','٠١/٠٣/٢٠٢٦' if lang=='ar' else '01/03/2026'); pg.keyboard.press('Tab'); pg.wait_for_timeout(200)
    r['after_date_change']=pg.evaluate(AE); r['date_chip']=pg.evaluate("[...document.querySelectorAll('[data-rmf]')].map(e=>e.textContent.trim())"); r['ff_value']=pg.input_value('#ff')
    pg.fill('#ft','31/02/2026'); pg.keyboard.press('Tab'); pg.wait_for_timeout(200)
    r['bad_date']=pg.evaluate("[document.getElementById('ft').getAttribute('aria-invalid'),document.getElementById('to-e').textContent,document.getElementById('ft').getAttribute('aria-describedby')]")
    r['date_placeholder']=pg.get_attribute('#ff','placeholder')
    # search typing digits
    go(pg,'#/dashboard'); go(pg,'#/assets'); pg.click('[data-clear]') if pg.query_selector('[data-clear]') else None
    for q in ['١٢','AST-٠٠٠٠١٢','۱۲','12','5']:
        pg.fill('#q',q); pg.wait_for_timeout(450); r.setdefault('search',{})[q]=pg.inner_text('h1 .count')+' focus='+pg.evaluate(AE)
    pg.fill('#q',''); pg.wait_for_timeout(450)
    # --- categories dialog: Enter behaviour, errors, save focus
    go(pg,'#/categories'); n0=pg.evaluate("document.querySelectorAll('tbody tr').length")
    pg.focus('#addC'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150)
    pg.keyboard.press('Enter'); pg.wait_for_timeout(150)
    r['dlg_empty_enter']=pg.evaluate("(()=>{const d=document.querySelector('dialog');return d?{open:d.open,car:[d.querySelector('#car').getAttribute('aria-invalid'),d.querySelector('#car-e').textContent],cen:[d.querySelector('#cen').getAttribute('aria-invalid'),d.querySelector('#cen-e').textContent],focus:document.activeElement.id}:'closed'})()")
    pg.fill('#car','مواقف السيارات'); pg.fill('#cen','Parking'); pg.focus('#cen'); pg.keyboard.press('Enter'); pg.wait_for_timeout(300)
    r['dlg_valid_enter']={'rows_before':n0,'rows_after':pg.evaluate("document.querySelectorAll('tbody tr').length"),'dialog':pg.evaluate("!!document.querySelector('dialog')"),'focus':pg.evaluate(AE)}
    pg.focus('[data-e]'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150); pg.keyboard.press('Escape'); pg.wait_for_timeout(200); r['after_dialog_esc']=pg.evaluate(AE)
    # dup name message
    pg.focus('#addC'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150); pg.fill('#car','الأشجار'); pg.fill('#cen','Trees'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150)
    r['dlg_dup']=pg.evaluate("[document.querySelector('#car-e').textContent,document.querySelector('#cen-e').textContent]"); pg.keyboard.press('Escape')
    # users dialog
    go(pg,'#/users'); pg.focus('#addU'); pg.keyboard.press('Enter'); pg.wait_for_timeout(150); pg.keyboard.press('Enter'); pg.wait_for_timeout(150)
    r['user_dlg_empty']=pg.evaluate("(()=>{const d=document.querySelector('dialog');return d?['uf','uu','up'].map(i=>[i,d.querySelector('#'+i).getAttribute('aria-invalid'),d.querySelector('#'+i+'-e').textContent]):'closed'})()"); pg.keyboard.press('Escape')
    r['errs']=errs; b.close()
print(json.dumps(R,ensure_ascii=False,indent=1))
