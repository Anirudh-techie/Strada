"""Split the two exported builds at matching Godot asset boundaries.

No executable content changes. A single desktop download carries the shared
content once. Standard shell tools reassemble the selected ZIP offline.
"""
import hashlib, mmap, struct, shutil, zipfile, copy
from pathlib import Path
root=Path(__file__).resolve().parents[1]
cache=root/'.cache'
out=cache/'desktop-v1'
out.mkdir(exist_ok=True)
parts=out/'Data'
parts.mkdir(exist_ok=True)
limit=32*1024*1024
def digest(path):
    with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def members(z):
    files={}
    for info in z.infolist():
        with z.open(info) as f:files[info.filename]=(hashlib.file_digest(f,'sha256').digest(),info.external_attr>>16)
    return files
def rebuild(which,src):
    archive=cache/(which+'.zip')
    with zipfile.ZipFile(root/src) as original:
        with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=2) as target:
            for original_info in original.infolist():
                info=copy.copy(original_info)
                if info.filename.endswith('.pck'):
                    info.compress_type=zipfile.ZIP_STORED
                    name=info.filename
                else:info._compresslevel=2
                with original.open(original_info) as r,target.open(info,'w') as w:
                    shutil.copyfileobj(r,w,1024*1024)
        with zipfile.ZipFile(archive) as z:
            assert members(z)==members(original)
            entry=z.getinfo(name)
    print(which,'all file contents and permissions match',flush=True)
    with archive.open('rb') as f:
        f.seek(entry.header_offset+26)
        base=entry.header_offset+30+sum(struct.unpack('<HH',f.read(4)))
        f.seek(base);assert f.read(4)==b'GDPC'
        f.seek(base+24);first,table=struct.unpack('<QQ',f.read(16))
        f.seek(base+table)
        result={}
        for i in range(struct.unpack('<I',f.read(4))[0]):
            size=struct.unpack('<I',f.read(4))[0]
            key=f.read(size).rstrip(b'\0')
            offset,length=struct.unpack('<QQ',f.read(16))
            f.read(20)
            result[key]=(base+first+offset,length)
    return archive,result
def export():
    ma,m=rebuild('Mac','Strada-macOS-universal.zip')
    wa,w=rebuild('Windows','Strada-Alta-MX-Win64.zip')
    for item in (root/'Tools/desktop').iterdir():
        if item.is_file():shutil.copyfile(item,out/item.name)
    paths={'Mac':[],'Windows':[]}
    def emit(label,span):
        while len(span):
            packet=span[:limit];span=span[len(packet):]
            name=label+'-'+hashlib.sha256(packet).hexdigest()[:20]+'.part'
            (parts/name).write_bytes(packet)
            for platform in paths:
                if label in (platform,'Shared'):paths[platform].append('Data/'+name)
    with ma.open('rb') as mf,wa.open('rb') as wf,mmap.mmap(mf.fileno(),0,access=mmap.ACCESS_READ) as mac,mmap.mmap(wf.fileno(),0,access=mmap.ACCESS_READ) as win:
        a=b=0
        for key,(x,n) in sorted(m.items(),key=lambda t:t[1]):
            y,length=w.get(key,(0,0))
            if n<1024**2 or n!=length or x<a or y<b:continue
            if mac[x:x+n]!=win[y:y+n]:continue
            emit('Mac',mac[a:x]);emit('Windows',win[b:y]);emit('Shared',mac[x:x+n])
            a,b=x+n,y+n
        emit('Mac',mac[a:]);emit('Windows',win[b:])
    for system,recipe in paths.items():
        (out/(system+'.list')).write_text('\n'.join(recipe)+'\n',encoding='ascii',newline='\n')
        h=hashlib.sha256()
        for item in recipe:h.update((out/item).read_bytes())
        assert h.hexdigest()==digest(cache/(system+'.zip'))
        (out/(system+'.sha256')).write_text(h.hexdigest()+'\n',encoding='ascii',newline='\n')
        print(system,h.hexdigest(),len(recipe),'pieces verified',flush=True)
    print(sum(f.stat().st_size for f in parts.iterdir()),'unique bytes',flush=True)
if __name__=='__main__':export()
