"""Run the Windows export without visual presentation. Timing comes only from live tests."""
from pathlib import Path
import subprocess, re, sys

root=Path(__file__).resolve().parents[1]
exe=root/'Alta'/'Strada.exe'

if (root/'.cache'/'Alta.pending').exists():raise RuntimeError('Incomplete Windows export')

def replay(code,label,flags,seconds,hz=100):
    folder=root/'Reports'/('Alta'+label+'_'+code)
    folder.mkdir(exist_ok=True)
    cmd=[str(exe),'--headless','--fixed-fps',str(hz),'--','--car='+code,'--out='+str(folder),'--seconds='+str(seconds),*flags]
    result=subprocess.run(cmd,cwd=exe.parent,capture_output=True,timeout=150,text=True,errors='replace')
    log=result.stdout+result.stderr
    (folder/'engine.txt').write_text(log)
    assert result.returncode==0 and 'ERROR:' not in log and 'Finished ' in log,(hex(result.returncode&0xffffffff),log[-670:])
    print(code,label,[s for s in log.splitlines() if s.startswith('Finished ')][0],flush=True)
    return log

def verify(code):
    log=replay(code,'Inputs',['--verify'],10)
    rows={int(v[1]):v for v in (line.split() for line in log.splitlines() if line.startswith('VERIFY '))}
    assert float(rows[70][3])>.06 and float(rows[110][3])<-.04 and float(rows[150][6])==0
    assert rows[180][7]=='2' and rows[210][8]=='2' and rows[210][9]=='0000'
    assert float(rows[270][5])==1 and float(rows[510][2])<0 and rows[590][7]=='1'
    for expected in ['INERTIA 127 active=False offset=0.0000','LENS 168 active=False visible=False',
                     'LENS 187 active=True visible=True','UI 615 help=True paused=False','UI 640 help=False paused=True',
                     'UI 668 help=False paused=False','ORBIT 939 True 1.092 -0.545 0.00','ORBIT 962 False 0.000 0.000 0.00']:
        assert expected in log,(code,expected)
    pedals={int(v[1]):tuple(map(float,v[2:])) for v in (line.split() for line in log.splitlines() if line.startswith('PEDAL '))}
    for step,n in [(704,35),(737,37),(777,-23),(798,0),(814,100),(830,0),(848,0),(875,0),(892,-35),(902,0)]:
        percent,gas,brake,actual,servo=pedals[step]
        assert percent==n and gas==max(0,n)/100 and brake==(1 if step==830 else max(-n,0)/100)
        if step not in (814,830):assert abs(actual-gas)<.002 and abs(servo-brake)<.002
    print('  Steering, gear changes, reverse, camera, assists, pause and pedal checks passed',flush=True)

def main():
    selection=sys.argv[1:] or ['rs','r35','c7','nsx','c110']
    log=replay('rs','Switch',['--bench','--cycle-check'],5)
    assert re.findall(r'^Car (\w+) ',log,re.M)==['rs','r35','c7','nsx','c110','rs']
    for code in selection:verify(code)
    for code in selection:
        log=replay(code,'Crash',['--bench','--rig','--start=1450'],5,90)
        assert 'Rail ' in log and re.search(r'Finished .* [1-9]\d* impacts',log)
    for code in selection:
        log=replay(code,'Lap',['--bench'],190,90)
        assert re.search(r'Finished .* 0 impacts .* [1-9]\d* laps',log),code

if __name__=='__main__':main()
