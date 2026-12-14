"""First completed lap only, with an independent timing distribution per spatial bin."""
from pathlib import Path
import numpy as np
import math

root=Path(__file__).resolve().parents[1]/'Reports'
runs=[]
for label in ['PrismaChase','PrismaDriver']:
    a=np.genfromtxt(root/label/'frames.csv',delimiter=',',names=True)
    end=np.flatnonzero(np.diff(a['distance'])<-3000)[0]+1
    runs.append(a[:end])
high=max(20,4*math.ceil(max(np.percentile(r['frame_ms'],99.97) for r in runs)/4))
start=82
x=lambda q:start+1060*q/3804
y=lambda ms:385-ms*278/high
out=['<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="468" viewBox="0 0 1200 468" role="img" aria-labelledby="title">',
     '<title id="title">Prisma frame times by distance on the first complete lap</title>',
     '<rect width="1200" height="468" rx="15" fill="#11171c"/>',
     '<g font-family="Segoe UI, Arial, sans-serif" fill="#aebdc8" font-size="15">']
def text(x,y,t,anchor='start',color='#aebdc8',size=15):
    out.append(f'<text x="{x:.2f}" y="{y:.2f}" text-anchor="{anchor}" font-size="{size}" fill="{color}">{t}</text>')
def line(x0,y0,x1,y1,color='#324049',w=1):
    out.append(f'<path d="M{x0:.2f} {y0:.2f} L{x1:.2f} {y1:.2f}" stroke="{color}" stroke-width="{w}"/>')
text(45,43,'Frame times along the pass',color='#f1f4f6',size=26)
text(46,74,'1080p   /   First lap   /   99th percentile every 30 metres')
for a,b,c in [(1110,2460,'#182b35'),(1220,2280,'#1c3542')]:
    out.append(f'<rect x="{x(a)}" y="107" width="{x(b)-x(a)}" height="278" fill="{c}"/>')
text(x(1750),96,'Rain','middle','#95c9e1')
text(42,94,'ms','middle')
for v in range(0,high+1,4):
    line(start,y(v),1142,y(v))
    text(60,y(v)+5,str(v),'end')
line(82,y(1000/60),1142,y(1000/60),'#da8577',1.8)
for pos,title,col in [(672,'Chase','#ebbb5d'),(818,'Cockpit','#7bd9c2'),(978,'60 FPS budget','#da8577')]:
    line(pos,48,pos+26,48,col,3)
    text(pos+36,53,title,color='#ecf0f2')
for n,a in enumerate(runs):
    path=[]
    for d in range(0,3804,30):
        stop=min(3804,d+30)
        samples=a['frame_ms'][(a['distance']>=d)&(a['distance']<stop)]
        if not len(samples):continue
        v=np.percentile(samples,99)
        path.append(f'{x((stop+d)*.5):.2f},{y(min(high,v)):.2f}')
        if v>high:text(x((stop+d)*.5),103,f'{v:.0f}',anchor='middle',color='#da8577')
    out.append('<polyline stroke="'+['#ebbb5d','#7bd9c2'][n]+'" points="'+' '.join(path)+'" stroke-linejoin="round" stroke-width="2.8" fill="none"/>')
for d in [0,500,1000,1500,2000,2500,3000,3500,3804]:
    line(x(d),385,x(d),391)
    text(x(d),413,str(d)+' m','middle')
text(82,446,'Lower is faster. The shaded area includes the damp approaches. See the CSV files for individual stalls.')
out.append('</g></svg>')
(root/'PrismaPacing.svg').write_text('\n'.join(out),encoding='utf8')
