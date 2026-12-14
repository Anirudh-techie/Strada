"""Check captured release data. No extrapolation from movie time or simulated lap speed."""
import csv, math, statistics, hashlib, wave
from array import array
from pathlib import Path
root=Path(__file__).resolve().parent.parent
reports=root/'Reports'
def rows(where):
    with open(reports/where/'frames.csv',encoding='utf8') as f:
        return [{k:float(v) for k,v in row.items()} for row in csv.DictReader(f)]
def percentile(x,q):
    a=sorted(x)
    i=q*(len(a)-1)
    return a[int(i)]*(1-i%1)+a[math.ceil(i)]*(i%1)
def stats(folder):
    a=rows(folder)
    assert all(math.isfinite(x) for line in a for x in line.values())
    assert all(i['frame']+1==j['frame'] and i['tick_count']<=j['tick_count'] for i,j in zip(a,a[1:]))
    ft=[s['frame_ms'] for s in a]
    wall=a[-1]['elapsed']-a[0]['elapsed']
    assert abs(wall-(a[-1]['tick_count']-a[0]['tick_count'])/400)<.035, 'Clock drift'
    print(folder,len(a),'frames',round(wall,3),'s  ',round((len(a)-1)/wall,2),'fps')
    print('Frames over 16.667 ms',sum(t>1000/60 for t in ft))
    lap=[j['elapsed'] for i,j in zip(a,a[1:]) if i['distance']-j['distance']>3000]
    log=(reports/folder/'engine.txt').read_text()
    assert 'ERROR:' not in log
    assert 'Audio WASAPI' in log and 'Crank stream skipped blocks' in log
    print([s for s in log.splitlines() if 'Crank stream skipped blocks' in s][-1])
    print('Managed runtime GC events',*(int(a[-1][k]-a[0][k]) for k in ['gc0','gc1','gc2']))
    if folder in ('Chase','Driver'):
        assert lap and max(abs(s['offset']) for s in a)<4.5
        assert ' 0 impacts ' in (reports/folder/'engine.txt').read_text()
        print('Timing line crossed',lap)
        assert max(k['rain'] for k in a)>.99
        assert all(k['grip'] == 1 for k in a if k['road_wet']==0)
        wet=[k for k in a if k['rain']>.99]
        assert max(k['wiper'] for k in wet)>.97 and min(k['grip'] for k in wet)<.8
        assert max(k['beads'] for k in a if 2460<k['distance']<2490)>.1
        assert max(k['beads'] for k in a if 3500<k['distance']<3600)<.1
        print('Peak rain',len(wet),'frames, grip min',min(k['grip'] for k in wet),'peak wet p99',round(percentile([k['frame_ms'] for k in wet],.99),3))
        for d in [1070,1240,1450,1750,2050,2320,2460,2780,3500]:
            k=min(a,key=lambda s:abs(s['distance']-d))
            print(d,'m, wet/rain/beads/grip',*(k[key] for key in ('road_wet','rain','beads','grip')))
        with open(reports/folder/'dedicated.csv') as f: mem=[float(r['dedicated_mib']) for r in csv.DictReader(f)]
        print('Dedicated MiB, Windows min/max',min(mem),max(mem),'samples',len(mem))
    if folder in ('Collision','Oblique'):
        assert a[-1]['impacts']>=1 and a[-1]['crush_m']>.03
        assert max(abs(r['offset']) for r in a)<6.0
        assert all(k['crush_m']<=m['crush_m'] for k,m in zip(a,a[1:]))
        assert 'Rail ' in log
        print('Contacts above 1 m/s',a[-1]['impacts'],'sum of permanent zone deformations',a[-1]['crush_m'])
    if folder=='Upscale':
        assert 'Render buffer (2560, 1440)' in log and ' 0 impacts ' in log
    print('Mean / p50 / p95 / p99 / max')
    for key in ['frame_ms','viewport_gpu_ms','render_cpu_ms','render_mib','sample_to_submit_ms']:
        values=[r[key] for r in a]
        print(key,*(round(t,3) for t in (statistics.mean(values),statistics.median(values),percentile(values,.95),percentile(values,.99),max(values))))
    print('Peak speed',max(s['kph'] for s in a),'km/h')
def controls():
    a=rows('Controls')
    assert a[10]['throttle']>0 and a[38]['throttle']==1
    assert a[61]['steer_command']>.98 and a[78]['steer_rad']>.04
    assert a[100]['steer_command']<-.15 and a[139]['steer_rad']<0
    assert a[141]['steer_command']==0 and a[180]['gear']==2
    assert a[266]['brake']==1 and a[470]['gear']==0
    assert a[510]['kph']>0 and a[599]['gear']==1
    log=(reports/'Controls'/'engine.txt').read_text()
    assert 'help=True paused=False' in log and 'help=False paused=True' in log and 'help=False paused=False' in log
    assert 'LENS 168 active=False visible=False' in log and 'LENS 187 active=True visible=True' in log
    print('F2 toggled off then back on through injected events')
    print('Input event frame ID, physics response, frame post draw (ms)')
    for i in [61,84,100,141]:
        print(int(a[i]['frame']),a[i]['sample_to_physics_ms'],a[i]['sample_to_submit_ms'])
    print('Mouse reversal to crossing zero (ms)',round(1000*(next(s['elapsed'] for s in a[100:] if s['steer_rad']<0)-a[100]['elapsed']),2))
    records={int(s[1]):tuple(map(float,s[2:])) for s in (line.split() for line in log.splitlines() if line.startswith('PEDAL '))}
    for frame,value in [(704,35),(737,37),(777,-23),(798,0),(814,100),(830,0),(848,0),(875,0),(892,-35),(902,0)]:
        signed,gas,brake,physical_gas,physical_brake=records[frame]
        assert signed==value and gas==max(0,value)/100 and brake==(1 if frame==830 else max(0,-value)/100)
        if frame in (704,737,777,798,848,875,892,902):
            assert abs(physical_gas-gas)<.002 and abs(physical_brake-brake)<.002
    print('Verified wheel percentages, braking, middle-click, pause and reset',records)
    print('Input assertions passed')
def audio(folder,expected):
    with wave.open(str(reports/folder/'Drive.wav'),'rb') as wav:
        assert wav.getsampwidth()==2 and wav.getnchannels()==2
        rate=wav.getframerate()
        duration=wav.getnframes()/rate
        peak=clips=quiet=blocks=0
        while True:
            data=array('h',wav.readframes(rate//10))
            if not data: break
            high=max(data)
            low=min(data)
            peak=max(peak,high,-low)
            if high>=32767 or low<=-32768:
                clips+=sum(x>=32767 or x<=-32768 for x in data)
            if len(data)==2*(rate//10):
                blocks+=1
                quiet+=max(high,-low)<33 # entire block below approximately -60 dBFS
        print('Stereo master',rate,'Hz',round(duration,3),'s',round(20*math.log10(max(1,peak)/32768),2),'dBFS peak')
        print(clips,'full-scale samples and',quiet,'quiet 100 ms blocks of',blocks)
        assert abs(duration-expected)<.3 and clips==0 and quiet==0
if __name__=='__main__':
    for which,duration in [('Chase',140),('Driver',140),('Upscale',38),('Collision',12),('Oblique',5)]:
        stats(which)
        audio(which,duration)
    controls()
    for file in ['Strada.exe','Strada.pck','StradaPhysics.dll','data_Strada_windows_x86_64/Strada.dll']:
        path=root/'Prisma'/file
        print(hashlib.sha256(path.read_bytes()).hexdigest(),file)
