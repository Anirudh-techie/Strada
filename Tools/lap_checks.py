"""End-to-end Windows export tests. No personal records are read or written."""
from pathlib import Path
import json,subprocess,base64,struct
from datetime import datetime
base=Path(__file__).resolve().parents[1]
root=base/'Reports'/'AltaTrials'
exe=base/'Alta'/'Strada.exe'
codes=['rs','r35','c7','nsx','c110']
if (base/'.cache'/'Alta.pending').exists():raise RuntimeError('Incomplete Windows export')
root.mkdir(exist_ok=True)
records=root/'test-times'
if records.exists():
    # Preserve previous test results. The exported test runner only writes below --out.
    records.rename(root/('earlier-'+datetime.now().strftime('%Y%m%d%H%M%S%f')))
def run(code,identifier,mode,duration,hz=100):
    args=[str(exe),'--headless','--fixed-fps',str(hz),'--','--car='+code,'--seconds='+str(duration),'--out='+str(root),*mode]
    p=subprocess.run(args,capture_output=True,timeout=180,cwd=exe.parent,text=True,errors='replace')
    log=p.stdout+p.stderr
    (root/(identifier+'.log')).write_text(log)
    assert p.returncode==0 and 'ERROR:' not in log and 'Finished ' in log,log[-540:]
    return log
def get(code):
    return json.loads((records/(code+'.json')).read_text())
summary={}
for code in codes:
    log=run(code,code,['--bench','--time-attack','--inside'],365)
    result=get(code)
    assert ' 0 impacts ' in log and ' Standing ' in log and ' Flying ' in log,code
    for start in ['Standing','Flying']:
        v=result[start]['Best']
        assert 0<v['One']<v['Two']<v['Time']
        assert result[start]['Count']==1
        packed=result[start]['Replay']
        assert packed.startswith("SP41-1/")
        poses=list(struct.iter_unpack('<8f',base64.b64decode(packed[7:],validate=True)))
        assert len(poses)>2000 and abs(poses[-1][0]-v['Time'])<.0001
        assert poses[0][:2]==(0,0) and poses[-1][1]>3800
        assert all(a[0]<b[0] and a[1]<=b[1] for a,b in zip(poses,poses[1:]))
    summary[code]=[round(result[start]['Best']['Time'],3) for start in ['Standing','Flying']]
    print(code,*summary[code],flush=True)
before={code:get(code) for code in codes}
assert 'Loaded ghost r35' in run('r35','repeat',['--bench','--time-attack'],170,80)
for code in codes:
    data=get(code)
    if code!='r35':assert data==before[code]
    else:
        assert data['Standing']['Count']==2 and data['Flying']==before[code]['Flying']
        assert data['Standing']['Best']['Time']<=before[code]['Standing']['Best']['Time']
        assert json.loads((records/'r35.json.bak').read_text())==before[code]
run('rs','free',['--bench'],182)
assert get('rs')['FreeReplay'] and get('rs')['Standing']==before['rs']['Standing']
assert 'Loaded ghost rs' in run('rs','free-reload',['--bench'],4)
log=run('nsx','controls',['--verify','--controls-check'],4)
assert 'Session checks passed' in log
print('Sessions, record separation, backups and reload passed',flush=True)
(root/'summary.json').write_text(json.dumps(summary,indent=2))
