"""Check completed Windows runs, independent of the fixed-clock capture."""
import csv,json,re,sys
from pathlib import Path
import numpy as np

reports=Path(__file__).resolve().parents[1]/'Reports'
def check(name):
    folder=reports/name
    a=np.genfromtxt(folder/'frames.csv',delimiter=',',names=True)
    log=(folder/'engine.txt').read_text(encoding='utf-8-sig',errors='replace')
    assert 'Finished ' in log and 'Unhandled Exception' not in log and 'ERROR:' not in log
    assert all(np.isfinite(a[key]).all() for key in a.dtype.names)
    assert (np.diff(a['frame'])==1).all() and (np.diff(a['tick_count'])>=0).all()
    dt=a['elapsed'][-1]-a['elapsed'][0]
    deficit=dt-(a['tick_count'][-1]-a['tick_count'][0])/400
    assert abs(deficit)<.04, deficit
    late=a['frame_ms']>1000/60
    vram=list(csv.DictReader((folder/'dedicated.csv').open(encoding='utf-8-sig')))
    longest=max((len(r) for r in re.findall('1+',''.join(late.astype(int).astype(str)))),default=0)
    result=dict(frames=len(a),seconds=round(float(dt),3),fps=round(float((len(a)-1)/dt),2),
                late=int(late.sum()),late_pct=round(float(100*late.mean()),3),longest_run=longest,
                tick_error_ms=round(float(deficit*1000),3),peak_dedicated_mib=max(float(s['dedicated_mib']) for s in vram),
                peak_shared_mib=max(float(s['shared_mib']) for s in vram),samples=len(vram),
                distance_m=round(float(a['distance'][-1]),2),peak_kph=round(float(max(a['kph'])),2),
                peak_offset_m=round(float(max(abs(a['offset']))),3),impacts=int(max(a['impacts'])),
                capture=next(s for s in log.splitlines() if 'Render buffer' in s),
                audio=next(s for s in log.splitlines() if 'skipped blocks' in s))
    for key in ['frame_ms','render_cpu_ms','viewport_gpu_ms','sample_to_physics_ms','sample_to_submit_ms','render_mib']:
        x=a[key]
        if key.startswith('sample'): x=x[(x>=0)&(a['steer_change']>.0001)]
        # Static steering during the impact fixture yields no input samples.
        if not x.size:
            result[key]=None
            continue
        result[key]=dict(zip(['mean','median','p95','p99','peak'],[round(float(i),4) for i in [x.mean(),*np.percentile(x,[50,95,99,100])]]))
    times=a['elapsed']
    windows=np.flatnonzero(times<=times[-1]-1.)
    spans=np.searchsorted(times,times[windows]+1.)-windows
    lowest=windows[int(spans.argmin())]
    result['slowest_second']={'frames':int(spans.min()),'start_s':float(times[lowest]),'start_m':float(a['distance'][lowest])}
    result['segments']=[]
    for i in range(0,int(dt)+1,10):
        q=a[(a['elapsed']>=i)&(a['elapsed']<i+10)]
        if q.size:
            result['segments'].append([i,round(float(q['distance'][0]),1),round(float(1000/q['frame_ms'].mean()),2),
                                       round(float(np.percentile(q['frame_ms'],99)),3),int((q['frame_ms']>1000/60).sum())])
    (folder/'metrics.json').write_text(json.dumps(result,indent=2))
    print(name,result)
if __name__=='__main__':
    for run in sys.argv[1:] or ['PrismaChase','PrismaDriver']:
        check(run)
