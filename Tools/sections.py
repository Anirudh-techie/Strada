"""Report frame pacing by route segment and the accumulated GPU budget misses."""
from pathlib import Path
import csv, sys
import numpy as np

root=Path(__file__).resolve().parents[1]
budget=1000/60
def pace(where):
    d=root/'Reports'/where
    a=np.genfromtxt(d/'frames.csv',names=True,delimiter=',')
    print(where)
    print('Zone             samples   FPS    CPU    GPU    p95    p99    max   misses   longest run   centre')
    rain=a['rain']
    for label,m in [('full run',np.ones_like(rain,dtype=bool)),('dry road',a['road_wet']==0),
                    ('damp edges',(a['road_wet']>0)&(rain<.99)),('heavy rain',rain>=.99)]:
        if not np.any(m):continue
        ft=a['frame_ms'][m]
        over=(a['frame_ms']>budget)&m
        edge=np.diff(np.pad(over.astype(int),(1,1)))
        burst=max(np.where(edge<0)[0]-np.where(edge>0)[0],default=0)
        cpu=a['render_cpu_ms'][m].mean()
        gpu=a['viewport_gpu_ms'][m].mean()
        print(f'{label:15} {len(ft):7} {1000/ft.mean():6.1f} {cpu:6.2f} {gpu:6.2f} {np.percentile(ft,95):6.2f} {np.percentile(ft,99):6.2f} {ft.max():6.2f} {over.sum():8} {burst:13} {abs(a["offset"][m]).max():8.2f}')
    peak=a[np.argmax(a['frame_ms'])]
    print('Worst interval at',round(peak['distance'],1),'m and',round(peak['kph'],1),'km/h. Render CPU and GPU ms',peak['render_cpu_ms'],peak['viewport_gpu_ms'])
    print('Elapsed vs tick time difference in ms',round(1000*(a[-1]['elapsed']-a[0]['elapsed'])-2.5*(a[-1]['tick_count']-a[0]['tick_count']),3))
    mem=d/'dedicated.csv'
    if mem.exists():
        with mem.open() as f: readings=[float(r['dedicated_mib']) for r in csv.DictReader(f)]
        print('Windows peak dedicated memory in MiB',max(readings))
    print()
if __name__=='__main__':
    print('Timings are milliseconds. Centre is maximum absolute lateral distance in metres.')
    print('Each miss exceeds 16.667 ms. Longest run is the number of successive misses.')
    print('FPS in this report uses the mean of all complete intervals including the first sample.\n')
    for name in sys.argv[1:] or ['Chase','Driver','Upscale','Oblique','Collision']:
        pace(name)
