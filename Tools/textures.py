"""Configure standalone 3D texture imports after authoring, before export."""
from pathlib import Path
import re
for f in Path("Game/Art").glob("*.import"):
    if not f.name.endswith(('.png.import','.jpg.import','.hdr.import')): continue
    text=f.read_text()
    if 'mipmaps/generate=false' not in text: continue
    text=text.replace('mipmaps/generate=false','mipmaps/generate=true')
    text=text.replace('compress/mode=0','compress/mode=2').replace('detect_3d/compress_to=1','detect_3d/compress_to=0')
    if 'nor_gl' in f.name:
        text=text.replace('compress/normal_map=0','compress/normal_map=1')
    elif not f.name.endswith('.hdr.import'):
        text=text.replace('compress/high_quality=false','compress/high_quality=true')
    f.write_text(text)
    print(f.name)
