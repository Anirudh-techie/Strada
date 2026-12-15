"""After lap_checks.py, verify the cockpit mirrors in the packaged Windows game.
Uses the isolated test lap only. Requires NumPy and Pillow.
"""
import base64
import json
import math
from pathlib import Path
import struct
import subprocess
import sys
import numpy as np
from PIL import Image

root=Path(__file__).resolve().parents[1]
exe=root/'Alta'/'Strada.exe'

def run(code,out,behind):
    data=json.loads((root/'Reports/AltaTrials/test-times'/(code+'.json')).read_text())
    lap=data['Standing']
    if behind:
        # Ease the fixture 410 ms back and 1.1 m toward the driver's side.
        # Keep the first pose at the start and update the matching test time.
        offset=1.1 if code in ('nsx','c110') else -1.1
        poses=bytearray(base64.b64decode(lap['Replay'][7:]))
        for i in range(0,len(poses),32):
            t,d,x,y,z,yaw,pitch,roll=struct.unpack_from('<8f',poses,i)
            a=min(1,t/1.45)
            x+=a*offset*math.cos(yaw)
            z+=a*offset*math.sin(yaw)
            struct.pack_into('<8f',poses,i,t+.41*a,d,x,y,z,yaw,pitch,roll)
        lap['Replay']='SP41-1/'+base64.b64encode(poses).decode()
        for key in ('One','Two','Time'):
            lap['Best'][key]+=.41
        lap['Last']=lap['Best']
    else:
        lap['Replay']=None
    scores=out/'test-times'
    scores.mkdir(exist_ok=True,parents=True)
    (scores/(code+'.json')).write_text(json.dumps(data))
    (out/'motion200.png').unlink(missing_ok=True)
    result=subprocess.run([str(exe),'--windowed','--resolution','1920x1080','--position','-3800,-200',
        '--audio-driver','Dummy','--fixed-fps','30','--frame-delay','5','--','--bench','--time-attack',
        '--native','--inside','--photos','--offscreen','--seconds=5.05','--out='+str(out),'--car='+code],
        cwd=exe.parent,capture_output=True,timeout=120)
    log=(result.stdout+result.stderr).decode('utf8','replace')
    (out/'verify.log').write_text(log,encoding='utf8')
    assert result.returncode==0 and 'ERROR:' not in log and 'Finished ' in log,log[-500:]
    assert ('Loaded ghost '+code in log)==behind

def check(code,behind):
    out=root/'.cache'/('mirrors-'+code+('-behind' if behind else '-none'))
    if '--existing' not in sys.argv:
        run(code,out,behind)
    # The fixed-size capture at 3.365 seconds includes both pieces of glass.
    with Image.open(out/'motion200.png') as frame:
        rgb=np.asarray(frame.convert('RGB'),dtype=np.int16)
    if code in ('nsx','c110'):
        rear,side=rgb[50:185,190:660],rgb[596:744,1520:1790]
    else:
        rear,side=rgb[60:184,1270:1670],rgb[595:730,152:355]
    for name,region in [('rear',rear),('wing',side)]:
        r,g,b=region.transpose(2,0,1)
        count=np.count_nonzero((b>r+42)&(g>r+34)&(b>124))
        print(out.name,name,count,flush=True)
        assert count>250 if behind else count<40

if __name__=='__main__':
    check('rs',False)
    for car in ('rs','r35','c7','nsx','c110'):
        check(car,True)
