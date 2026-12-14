"""Report actual Godot 4.6 Windows texture payloads, ignoring stale import variants."""
from pathlib import Path
import re, struct
root=Path(__file__).resolve().parent.parent
game=root/'Game'
def directory(pack):
    # Read only the unencrypted Windows PCK v3 exported by this project.
    magic,fmt,major,minor,patch,flags,base,index=struct.unpack('<4s5IQQ',pack.read(40))
    assert (magic,fmt,major,minor)==(b'GDPC',3,4,6) and flags==2
    pack.seek(index)
    count,=struct.unpack('<I',pack.read(4))
    entries={}
    for _ in range(count):
        size,=struct.unpack('<I',pack.read(4))
        key=pack.read(size).rstrip(b'\0').decode('utf8')
        at,size,_,options=struct.unpack('<QQ16sI',pack.read(36))
        assert not options
        entries[key]=(at+base,size)
    return entries

def audit(pack):
    out=[]
    entries=directory(pack)
    for link in sorted((game/'Art').glob('*.import')):
        metadata=link.read_text(encoding='utf8')
        if 'type="CompressedTexture2D"' not in metadata:continue
        name=link.stem
        m=re.search(r'^path(?:\.(s3tc|bptc))?="res://([^"]+)"',metadata,re.M)
        if not m:raise RuntimeError(name)
        blob=game/m[2]
        offset,sz=entries[m[2]]
        pack.seek(offset)
        header=pack.read(52)
        assert blob.stat().st_size==sz
        with blob.open('rb') as f:
            assert header==f.read(52)
            # Compare byte for byte with the current result of the importer.
            while block:=f.read(1024*1024):assert block==pack.read(len(block)),name
        assert header[:4]==b'GST2' and struct.unpack_from('<I',header,4)[0]==1
        width,height,levels,fmt=struct.unpack_from('<HHII',header,40)
        assert width and height and levels<20,(name,blob)
        if name in ('asphalt_track_Diffuse.jpg','asphalt_track_nor_gl.jpg'):
            assert (width,height,levels)==(8192,8192,13)
        if name.endswith('_Displacement.jpg'):assert width==height==4096 and levels==12
        if width>=2048 and 'RS_' not in name:assert levels>0,name
        fmt={17:'BC1',18:'BC2',19:'BC3',20:'BC4',21:'BC5',22:'BC7',23:'BC6HS',24:'BC6HU'}.get(fmt,'IMG'+str(fmt))
        out.append((name,width,height,levels+1,fmt,blob.stat().st_size))
    print("Godot 4.6.3 Windows release. Dimensions read from GST2 headers inside Prisma/Strada.pck.")
    print("All listed payloads match the current import files byte for byte.")
    print("Count includes unused resources. File bytes are not runtime VRAM. Levels include base.")
    print("Textures",len(out)," Total bytes",sum(t[-1] for t in out))
    print("width  height  levels   format     bytes     name")
    for n,w,h,l,f,b in sorted(out,key=lambda q:(-q[1]*q[2],q[0])):
        print(f'{w:5} {h:7} {l:7} {f:8} {b:10}     {n}')
if __name__=='__main__':
    with (root/'Prisma/Strada.pck').open('rb') as pack:audit(pack)
