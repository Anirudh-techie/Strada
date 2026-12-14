"""Run from the repo root after a Godot import and dotnet build."""
from pathlib import Path
import subprocess
root=Path.cwd()
engine=next(root.glob('.cache/Godot*/Godot*console.exe'))
output=root/'.cache/shells'
output.mkdir(exist_ok=True)
for code in ('rs','nsx','c7','r35','c110'):
    with (output/(code+'.log')).open('w') as log:
        subprocess.run([engine,'--headless','--path','Game','--fixed-fps','100','--','--bench','--bake-shell','--car='+code,'--seconds=0.14','--out='+str(output)],stdout=log,stderr=subprocess.STDOUT,timeout=100,check=True)
    print(code,(output/(code+'.shell')).stat().st_size,flush=True)
