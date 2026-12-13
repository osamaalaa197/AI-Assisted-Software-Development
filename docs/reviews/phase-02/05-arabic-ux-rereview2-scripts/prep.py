# Builds an offline copy of the prototype: unpkg scripts -> lstub6.js, external CSS/fonts removed.
# usage: python3 prep.py <repo> <outdir>
import re,sys,shutil,os
repo,out=sys.argv[1],sys.argv[2];os.makedirs(out,exist_ok=True)
s=open(f"{repo}/docs/02-product-design/prototype/index.html",encoding="utf-8").read()
s=s.replace('<script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>','<script src="lstub6.js"></script>')
s=s.replace('<script src="https://unpkg.com/leaflet.markercluster@1.5.3/dist/leaflet.markercluster.js"></script>','')
s=re.sub(r'<link[^>]*(googleapis|unpkg)[^>]*>','',s)
assert "unpkg" not in s
open(f"{out}/ux.html","w",encoding="utf-8").write(s)
shutil.copy(f"{repo}/docs/reviews/phase-02/qa-scripts/lstub6.js",out)
