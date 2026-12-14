"""Plot time spent per frame across both laps from release CSV logs."""
import csv
import math
from pathlib import Path
from statistics import fmean

reports = Path(__file__).resolve().parent.parent / 'Reports'
width = 1040
left = 66
plot_width = 936
out = ['<svg xmlns="http://www.w3.org/2000/svg" width="1040" height="778" viewBox="0 0 1040 778">',
       '<rect width="1040" height="778" fill="#111d27"/>',
       '<g font-family="Segoe UI,Arial,sans-serif" fill="#f1f4f7" font-size="15">']

def label(x,y,text,style=''):
    out.append(f'<text x="{x}" y="{y}" {style}>{text}</text>')

label(27,34,'Strada   /   1080p frame times', 'font-weight="600" font-size="23"')
for x,colour,name in [(416,'#7ce2d0','GPU mean'),(567,'#f6f7fb','Slowest frame'),(751,'#f5b66d','60 fps budget  ·  16.67 ms')]:
    out.append(f'<path d="M{x} 28h24" stroke="{colour}" stroke-width="3"/>')
    label(x+32,33,name)
for i,(folder,title) in enumerate([('Chase','Chase'),('Driver','Cockpit with live mirror')]):
    bins=[[] for _ in range(140)]
    with (reports/folder/'frames.csv').open() as f:
        for r in csv.DictReader(f):
            bins[min(int(float(r['elapsed'])),139)].append((float(r['frame_ms']),float(r['viewport_gpu_ms'])))
    slowest=[max(f for f,g in sec) for sec in bins]
    gpu=[fmean(g for f,g in sec) for sec in bins]
    top=97+229*i
    ceiling=5*math.ceil(max(19.9,max(slowest))/5)
    def y(value): return top+150*(1-value/ceiling)
    label(left,top-16,title,'font-size="17" font-weight="600"')
    label(width-38,top-16, f'Peak   {max(slowest):.2f} ms','text-anchor="end"')
    for index in range(5):
        ms=ceiling*index/4
        label(left-12,y(ms)+5,f'{ms:g}','fill="#a4b6c4" text-anchor="end"')
        out.append(f'<path d="M{left} {y(ms)}h{plot_width}" stroke="#2f404f"/>')
    for sec in range(0,141,10):
        x=left+sec*plot_width/140
        label(x,y(0)+21,f'{sec}s','fill="#a4b6c4" text-anchor="middle"')
    for series,colour in [(gpu,'#7ce2d0'),(slowest,'#f6f7fb')]:
        points=' '.join(f'{left+(sec+.5)*plot_width/140:.1f},{y(t):.2f}' for sec,t in enumerate(series))
        out.append(f'<polyline points="{points}" fill="none" stroke="{colour}" stroke-width="2" stroke-linejoin="round"/>')
    out.append(f'<path d="M{left} {y(1000/60)}h{plot_width}" stroke="#f5b66d" stroke-width="1.7" stroke-dasharray="7 4"/>')
label(left,542,'Water remaining on the car and road', 'font-size="17" font-weight="600"')
with (reports/'Chase'/'frames.csv').open() as f: allrows=list(csv.DictReader(f))
curves=[[] for _ in range(140)]
for row in allrows: curves[min(139,int(float(row['elapsed'])))].append(row)
for x,colour,name in [(474,'#75a6f7','Rainfall'),(615,'#7ce2d0','Road film'),(771,'#f5b66d','Body film')]:
    out.append(f'<path d="M{x} 537h24" stroke="{colour}" stroke-width="3"/>')
    label(x+32,542,name)
for j in range(3):
    value=j*.5
    label(left-12,687-120*value,f'{value:g}','fill="#a4b6c4" text-anchor="end"')
    out.append(f'<path d="M{left} {682-120*value}h{plot_width}" stroke="#2f404f"/>')
for col,colour in [('beads','#f5b66d'),('road_wet','#7ce2d0'),('rain','#75a6f7')]:
    values=[fmean(float(k[col]) for k in group) for group in curves]
    points=' '.join(f'{left+(s+.5)*plot_width/140:.1f},{682-120*t:.2f}' for s,t in enumerate(values))
    out.append(f'<polyline points="{points}" fill="none" stroke="{colour}" stroke-width="2.7" stroke-linejoin="round"/>')
for sec in range(0,141,10):
    label(left+plot_width*sec/140,706,f'{sec}s','fill="#a4b6c4" text-anchor="middle"')
label(left,741,'Upper plots in ms per frame    /    Weather on a 0–1 scale from the chase run    /    One-second intervals','fill="#bdcbd6"')
label(left,761,'RTX 3070   ·   1080p   ·   VSync off   ·   Real time after warm-up   ·   400 Hz vehicle simulation','fill="#bdcbd6"')
out.append('</g></svg>')
(reports/'frametimes.svg').write_text('\n'.join(out),encoding='utf8')
