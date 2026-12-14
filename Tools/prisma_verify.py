"""Check loaded geometry, captures, release fixtures and raw timing files."""
import hashlib,json,re,struct
from pathlib import Path

base=Path(__file__).resolve().parents[1]
root=base/'Reports'
def log(src):
    text=(src/'engine.txt').read_text(encoding='utf-8-sig',errors='replace')
    assert 'ERROR:' not in text and 'Unhandled Exception' not in text
    return text

def check_png(src):
    with src.open('rb') as f:
        h=f.read(24)
    assert h[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack('>II',h[16:])==(1920,1080),src
    assert src.stat().st_size>75000,src

gallery=root/'PrismaGallery'
text=log(gallery)
print('Vulkan',next(v for v in text.splitlines() if 'Using Device' in v))
line=next(v for v in text.splitlines() if 'Rest dimensions' in v)
print(line)
# Approximate display model targets in metres, independent of physics tuning.
values=[float(n) for n in re.findall(r'\d+\.\d+',line)]
assert len(values)==8
targets=[4.572,1.900,2.027,1.322,None,2.457,1.630,1.582]
for val,target in zip(values,targets):
    if target is not None:assert abs(val-target)<.004,(target,val)
assert values[4]>values[3]
for i in range(37):check_png(gallery/f'view{i}.png')
html=(root/'Prisma.html').read_text(encoding='utf8')
indices=re.findall(r"^\['.*?',(\d+),",html,flags=re.M)
assert len(indices)>=10
for i in indices: check_png(root/('VettaGallery' if int(i)<29 else 'PrismaSky')/f'view{i}.png')
print('37 full-size frames and',len(indices),'comparison pairs')
for name in ['PrismaChase','PrismaDriver']:
    folder=root/name
    text=log(folder)
    metric=json.loads((folder/'metrics.json').read_text())
    assert '1 laps' in text and metric['impacts']==0 and metric['samples']>20 and abs(metric['tick_error_ms'])<3
    assert '1920, 1080' in metric['capture']
    print(name,metric['fps'],metric['late_pct'],metric['audio'])
assert 'Rail ' in log(root/'PrismaWetImpact')
check_png(root/'PrismaWetImpact'/'event165.png')
assert 'Finished 10.' in log(root/'PrismaLogic')
print('Wet rail collision, post-impact view and logic replay present')
digest=hashlib.file_digest((base/'Strada-Win64.zip').open('rb'),'sha256').hexdigest()
assert digest in (root/'PrismaPack.txt').read_text()
print('ZIP hash matches verified contents',digest)
movie=json.loads((root/'PrismaFilm.json').read_text(encoding='utf-8-sig'))['streams']
assert int(movie[0]['nb_frames'])==1800 and movie[1]['codec_name']=='aac'
print('1800 frames and AAC audio')

motion=json.loads((root/'PrismaMotion.json').read_text())['streams'][0]
assert int(motion['nb_frames'])==1080 and motion['width']==3840 and motion['height']==1080
assert 'ORBIT 939 True' in log(root/'PrismaLogic')
assert 'ORBIT 962 False' in log(root/'PrismaLogic')
assert 'Matched tree views 96' in log(gallery) and 'Reflection cells ' in log(gallery)
assert hashlib.file_digest((base/'Prisma'/'Strada.pck').open('rb'),'sha256').hexdigest() in (root/'PrismaReflections.txt').read_text()
print('Synchronized motion comparison, orbit release, tree library and reflection test digest verified.')

live=json.loads((root/'PrismaWetLive'/'metrics.json').read_text())
assert live['impacts']>=1 and 'skipped blocks 0 in drive' in live['audio']
assert live['sample_to_submit_ms'] is None
print('WASAPI impact replay checked with no dropped audio blocks and no steering changes.')
assert 'Prisma' in (base/'Play Strada.cmd').read_text()
assert (base/'Prisma'/'Strada.exe').is_file()
