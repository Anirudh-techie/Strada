"""Package the standalone, offline-friendly browser edition."""
from pathlib import Path
import hashlib, zipfile
root=Path(__file__).resolve().parents[1]
game=root/'Strada.html'
archive=root/'Strada-Web.zip'
licenses=root/'Web/dist/Licenses'
assert game.stat().st_size>20_000_000 and (licenses/'Three.txt').exists()
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=5) as z:
    z.write(game,game.name)
    for f in licenses.iterdir():z.write(f,"Licenses/"+f.name)
    z.writestr('READ-ME.txt',"""Extract this ZIP, then open Strada.html in a current desktop browser with WebGL 2.
No server or network is required. Keep the file at the same location. Each browser
and origin maintains its own times. Private windows may discard saved laps.
Choose a car with 1 to 5. Accelerate to start a standing lap. R restarts.
Use W / S or scroll for pedals, Shift for fine scroll, middle click to coast.
A / D steers, or click the road and move the mouse. Escape releases the pointer.
C changes the camera, M toggles audio, P pauses, G hides the ghost and splits.
With a recorded ghost, the rear-view mirror shows the car as you pull ahead.
Negative green is faster. The second split shows just the last 100 metres.
A clean finish records your ghost. Contact or leaving the track invalidates the lap.
This edition uses the shared WebAssembly vehicle physics with a lighter WebGL
renderer and sample mix. Desktop-only features include cockpit, flying laps,
free drive, full damage visuals, manual gearbox and MX hardware integration.
""")
with zipfile.ZipFile(archive) as z:assert z.testzip() is None and z.read(game.name)==game.read_bytes()
with archive.open('rb') as f:print(hashlib.file_digest(f,'sha256').hexdigest(),archive.name)
