"""Build a local, self-contained trace from one real-time cockpit run."""
import csv,json,sys
from pathlib import Path
from statistics import mean
folder=Path(__file__).resolve().parents[1]/'Reports'
name=sys.argv[1] if len(sys.argv)>1 else 'LineaFull'
data=folder/name
with (data/'frames.csv').open() as f:
    raw=[{k:float(v) for k,v in r.items()} for r in csv.DictReader(f)]
summary=json.loads((data/'metrics.json').read_text())
groups={}
for r in raw:
    groups.setdefault(int(r['elapsed']*4),[]).append(r)
# Each sample spans 250 ms. Keep the slowest frame alongside the mean.
rows=[]
for bucket,group in groups.items():
    def avg(key):return round(mean(r[key] for r in group),3)
    rows.append([avg(k) for k in ['elapsed','distance','kph','throttle','brake','rain','frame_ms','viewport_gpu_ms','render_cpu_ms','gear']]+[max(r['frame_ms'] for r in group)])
assert all(r['camera']==2 for r in raw)
template=(Path(__file__).with_name('trace.html')).read_text(encoding='utf-8')
if name.startswith("Alta"):
    template=template.replace("LINEA","ALTA").replace("Linea.html","Alta.html").replace("Cockpit gallery","Compare builds")
def replace(token,value):
    global template
    template=template.replace('@'+token+'@',str(value))
replace('data',json.dumps(rows,separators=(',',':'),allow_nan=False))
replace('fps',summary['fps'])
replace('p99',round(summary['frame_ms']['p99'],2))
replace('lag',summary['late'])
replace('slow',summary['slowest_second']['frames'])
replace('n',f"{len(raw):,}")
replace('folder',name)
replace('max',summary['peak_kph'])
replace('title',{'AltaFull':'Nissan GT-R · SP 41','AltaForest':'Corvette · Forest','AltaWet':'NSX · Rain','LineaStanding':'Nissan GT-R · Start','LineaFull':'Nissan GT-R · SP 41','LineaWet':'NSX · Rain','LineaForestRepeat':'Corvette · Forest'}.get(name,'SP 41'))
(folder/(name+'.html')).write_text(template,encoding='utf-8')
print('Trace built from',len(raw),'frames and',len(rows),'time windows')
