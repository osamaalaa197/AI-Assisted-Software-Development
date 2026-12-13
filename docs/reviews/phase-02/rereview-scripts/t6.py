import sys; sys.path.insert(0,'/home/claude/rr/work/scripts'); from h import *
def lum(c):
    c=[x/255 for x in c]; c=[x/12.92 if x<=0.03928 else ((x+0.055)/1.055)**2.4 for x in c]; return 0.2126*c[0]+0.7152*c[1]+0.0722*c[2]
def cr(a,b):
    la,lb=sorted([lum(a),lum(b)],reverse=True); return round((la+0.05)/(lb+0.05),2)
import re
def rgb(s):
    m=re.findall(r'[\d.]+',s); return tuple(int(float(x)) for x in m[:3])
with sync_playwright() as p:
    b,pg,errs=start(p,'ar')
    vars_=pg.evaluate("(()=>{const cs=getComputedStyle(document.documentElement);return Object.fromEntries(['--bg','--surface','--surface-2','--text','--muted','--primary','--border','--border-strong','--good','--maint','--out','--good-bg','--maint-bg','--out-bg','--th-bg'].map(v=>[v,cs.getPropertyValue(v).trim()]))})()")
    print(vars_)
    go(pg,'#/new')
    els={'input#fn':'#fn','select#fcat':'#fcat','textarea':'#fno','status tile':'.st-pick label'}
    go(pg,'#/new')
    for k,s in els.items():
        st=pg.evaluate(f"(()=>{{const e=document.querySelector('{s}');const c=getComputedStyle(e);return [c.borderTopColor,c.borderTopWidth,c.backgroundColor,getComputedStyle(e.closest('.panel')||document.body).backgroundColor]}})()")
        print(k,st, 'border/bg', cr(rgb(st[0]),rgb(st[2]) if 'rgba(0, 0, 0, 0)' not in st[2] else rgb(st[3])), 'border/panel',cr(rgb(st[0]),rgb(st[3])))
    go(pg,'#/assets')
    st=pg.evaluate("(()=>{const e=document.querySelector('.chip[aria-pressed=false]');const c=getComputedStyle(e);return [c.borderTopColor,c.backgroundColor,getComputedStyle(document.querySelector('.toolbar')).backgroundColor,getComputedStyle(document.body).backgroundColor,c.color]})()")
    print('chip',st,'border/chipbg',cr(rgb(st[0]),rgb(st[1])),'border/toolbar',cr(rgb(st[0]),rgb(st[2])),'border/body',cr(rgb(st[0]),rgb(st[3])))
    st=pg.evaluate("(()=>{const e=document.querySelector('#q');const c=getComputedStyle(e);const s=getComputedStyle(e.parentElement);return [c.borderTopColor,s.borderTopColor,c.backgroundColor,s.backgroundColor]})()"); print('search',st)
    # badges
    for s in ['GOOD','MAINT','OUT']:
        st=pg.evaluate(f"(()=>{{const e=document.querySelector('.badge.{s}');const c=getComputedStyle(e);return [c.color,c.backgroundColor]}})()"); print('badge',s,st,cr(rgb(st[0]),rgb(st[1])))
    # focus ring
    pg.focus('#q'); print('focus', pg.evaluate("(()=>{const c=getComputedStyle(document.activeElement);return [c.outlineStyle,c.outlineWidth,c.outlineColor,c.boxShadow]})()"))
    b.close()
