"""Logic replay at 100 Hz. This headless run cannot supply GPU or timing metrics."""
from pathlib import Path
import subprocess,sys

root=Path(__file__).resolve().parents[1]
reports=root/'Reports'
target=reports/'PrismaLogic'
target.mkdir(parents=True,exist_ok=True)
exe=root/'Prisma'/'Strada.exe'
command=[str(exe),'--headless','--fixed-fps','100','--','--verify','--seconds=10','--out=../Reports/PrismaLogic']
result=subprocess.run(command,cwd=exe.parent,capture_output=True,timeout=45,text=True,errors='replace')
s=result.stdout+result.stderr
(target/'engine.txt').write_text(s)
assert result.returncode==0 and 'ERROR:' not in s and 'Finished 10.' in s,s[-800:]
samples={int(v[1]):v for v in (line.split() for line in s.splitlines() if line.startswith('VERIFY '))}
assert float(samples[70][3])>.08 and float(samples[110][3])<-.04 and float(samples[150][6])==0
assert samples[180][7]=='2' and samples[210][8]=='2' and samples[210][9]=='0000'
assert float(samples[270][5])==1 and float(samples[510][2])<0 and samples[590][7]=='1'
assert 'INERTIA 127 active=False offset=0.0000' in s
assert float(s.split('INERTIA 157 active=True offset=')[1].split()[0])>.25
for expected in ['LENS 168 active=False visible=False','LENS 187 active=True visible=True',
                 'UI 615 help=True paused=False','UI 640 help=False paused=True','UI 668 help=False paused=False']:
    assert expected in s
records={int(v[1]):tuple(map(float,v[2:])) for v in (line.split() for line in s.splitlines() if line.startswith('PEDAL '))}
for step,n in [(704,35),(737,37),(777,-23),(798,0),(814,100),(830,0),(848,0),(875,0),(892,-35),(902,0)]:
    percent,gas,brake,engine,servo=records[step]
    assert percent==n and gas==max(0,n)/100 and brake==(1 if step==830 else max(-n,0)/100)
    if step not in (814,830):
        assert abs(engine-gas)<.002 and abs(servo-brake)<.002
print('Passed headless input replay at 100 Hz. No timing derived from this run.')
print('Steering, mouse recenter, reverse, brakes, shift, switches, help and pause')
print('F2 finish, F3 inertia and ten held-pedal checks')

assert 'ORBIT 939 True 1.092 -0.545 0.00' in s and 'ORBIT 962 False 0.000 0.000 0.00' in s
print('Parked Tab drag rotated the view, held the steering at centre and released the view.')
