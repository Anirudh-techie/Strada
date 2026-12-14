"""Summarise the two short release-candidate drives without using movie clock data."""
import csv, math
from pathlib import Path
import numpy as np

reports=Path(__file__).resolve().parents[1]/'Reports'
svg=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1050 506" font-family="Segoe UI, sans-serif" fill="#f2f3f1">',
     '<rect fill="#101315" width="1050" height="506"/>',
     '<text x="38" y="39" font-size="21" font-weight="600">Camera response during the two drives</text>',
     '<text x="38" y="68" fill="#c1cbd1" font-size="15">Above the line is rearward movement. Below it the camera moves forward. The two scales differ.</text>']
for i,key in enumerate(['LuceChase','LuceDriver']):
    folder=reports/key
    data=np.genfromtxt(folder/'frames.csv',names=True,delimiter=',')
    assert all(np.isfinite(data[name]).all() for name in data.dtype.names)
    assert np.all(np.diff(data['frame'])==1) and np.all(np.diff(data['tick_count'])>=0)
    t=data['elapsed']-data['elapsed'][0]
    ticks=data['tick_count']-data['tick_count'][0]
    assert abs(ticks[-1]/400-t[-1])<.006
    assert data['impacts'].max()==0
    assert np.all(data['camera']==i*2)
    if i:assert data['rain'].max()==1 and data['grip'].min()<.8
    log=(folder/'engine.txt').read_text()
    assert 'Audio WASAPI' in log and 'Crank stream skipped blocks 0 in drive' in log
    assert 'ERROR:' not in log
    with open(folder/'dedicated.csv') as f:mem=[float(row['dedicated_mib']) for row in csv.DictReader(f)]
    print(key, len(data),'frames', round(t[-1],3),'seconds',ticks[-1],'steps in interval')
    print('FPS %.2f, %d intervals above 16.667 ms, peak dedicated %.1f MiB'%((len(data)-1)/t[-1],(data['frame_ms']>1000/60).sum(),max(mem)))
    print('mean, median, p95, p99, max, number of samples')
    for name in ['frame_ms','viewport_gpu_ms','render_cpu_ms','sample_to_physics_ms','sample_to_submit_ms']:
        a=data[name]
        if name.startswith('sample'):a=a[(a>=0)&(data['steer_change']>.0001)]
        print(name,' '.join('%.3f'%x for x in [a.mean(),*np.percentile(a,[50,95,99,100])]),len(a))
    back=data['cam_back_m']*100
    assert back.max()>(2 if i else 38) and back.min()<(-1 if i else -15)
    assert np.corrcoef(data['ax_mps2'],back)[0,1]>.85
    print('Range in cm',round(min(back),2),round(max(back),2),'Correlation with longitudinal acceleration',round(np.corrcoef(data['ax_mps2'],back)[0,1],3))
    print()
    origin=197+i*195
    extent=[55,3][i]
    title=['Dry chase','Wet cockpit'][i]
    svg.append(f'<text x="38" y="{origin-90}" font-weight="600" font-size="16">{title}</text>')
    for value in [-extent,0,extent]:
        y=origin-69*value/extent
        svg.append(f'<text x="91" text-anchor="end" y="{y+5}" fill="#bdc5c9" font-size="13">{value} cm</text>')
        svg.append(f'<path d="M105 {y} h910" stroke="#939b9e" stroke-opacity="{.56 if value==0 else .16}"/>')
    for time in range(0,int(t[-1]+.2),5):
        x=105+910*time/t[-1]
        svg.append(f'<path d="M{x} {origin-69} v138" stroke="#c3c7ca" opacity=".14"/><text x="{x}" y="{origin+89}" font-size="13" fill="#bbc2c6" text-anchor="middle">{time} s</text>')
    points=' '.join(f'{105+910*x/t[-1]:.2f},{origin-69*y/extent:.2f}' for x,y in zip(t,back))
    ink=['#f7bf61','#85d8f3'][i]
    svg.append(f'<polyline points="{points}" fill="none" stroke="{ink}" stroke-width="2.15" stroke-linejoin="round"/>')
svg.append('</svg>')
(reports/'LuceCamera.svg').write_text('\n'.join(svg))
