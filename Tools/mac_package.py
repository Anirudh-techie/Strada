"""Assemble and inspect a universal macOS Godot .NET export on a non-Mac host."""
import hashlib, pathlib, zipfile, subprocess, tempfile, shutil, struct, plistlib
root=pathlib.Path(__file__).resolve().parents[1]
mac=root/'.cache/Mac'
signer=next((root/'.cache/codesign').rglob('rcodesign.exe'))
bundle="Strada - Passo del Vento"
required={'selectCar','geometry','mouseHaptic','engineNm','wheelOpen','wheelFreeSpin','wheelTorque','wheelPanel','wheelWait','wheelClose','wheelPulse','wheelMotor','advanceSensed','railContact','stateBytes'}
def check_lib(data,cpu):
    magic,arch,_,kind,commands=struct.unpack_from('<5I',data)
    assert magic==0xfeedfacf and arch==cpu and kind==6
    i=32;symbols=set()
    for _ in range(commands):
        cmd,size=struct.unpack_from('<II',data,i)
        if cmd==2:
            off,n,tab,_=struct.unpack_from('<4I',data,i+8)
            for j in range(n):
                index,flags=struct.unpack_from('<IB',data,off+j*16)
                if flags&1 and (flags&14)==14:
                    symbols.add(data[tab+index:].split(b'\0',1)[0].decode().lstrip('_'))
        i+=size
    assert not required-symbols,required-symbols
    print("Mach-O",hex(cpu),"all",len(required),"bindings present",flush=True)
def verify(path):
    # Ad hoc signatures have no certificate CMS. Verify each executable
    # page against its CodeDirectory hash, independently of rcodesign.
    binary=path.read_bytes()
    views=[memoryview(binary)]
    if binary[:4]==bytes.fromhex('cafebabe'):
        views=[memoryview(binary)[o:o+l] for _,_,o,l,_ in struct.iter_unpack('>5I',binary[8:48])]
    for data in views:
        commands=struct.unpack_from('<I',data,16)[0]; pos=32; sig=None
        for _ in range(commands):
            cmd,size=struct.unpack_from('<II',data,pos)
            if cmd==29:sig=struct.unpack_from('<I',data,pos+8)[0]
            pos+=size
        assert sig
        magic,size,count=struct.unpack_from('>3I',data,sig)
        assert magic==0xfade0cc0
        slots=dict(struct.iter_unpack('>II',data[sig+12:sig+12+8*count]))
        cd=sig+slots[0]
        magic,_,version,flags,off,ident,special,n,limit,width,kind,_,shift=struct.unpack_from('>9I4B',data,cd)
        assert magic==0xfade0c02 and flags&2 and limit==sig and width>=20
        h={1:hashlib.sha1,2:hashlib.sha256,3:hashlib.sha256,4:hashlib.sha384}[kind]
        for j in range(n):
            start=cd+off+j*width
            assert data[start:start+width]==h(data[j<<shift:min(limit,(j+1)<<shift)]).digest()[:width]
        if path.parent.name=='MacOS':
            for index,key in [(1,'Info.plist'),(3,'_CodeSignature/CodeResources')]:
                start=cd+off-index*width
                assert data[start:start+width]==h((path.parents[1]/key).read_bytes()).digest()[:width]
        print(path.name,n,"signed pages checked",flush=True)
out=root/'Strada-macOS-universal.zip'
with tempfile.TemporaryDirectory(dir=mac) as tmp:
    folder=pathlib.Path(tmp)
    with zipfile.ZipFile(mac/'Strada.zip') as z:z.extractall(folder)
    app=folder/(bundle+'.app')
    contents=app/'Contents'
    exe=contents/'MacOS'/bundle
    plist=contents/'Info.plist'
    meta=plistlib.loads(plist.read_bytes())
    assert meta['CFBundleExecutable']==bundle
    meta['LSMinimumSystemVersionByArchitecture']={'arm64':'12.0','x86_64':'12.0'}
    plist.write_bytes(plistlib.dumps(meta))
    with exe.open('rb') as f:
        hdr=f.read(48)
        assert struct.unpack_from('>II',hdr)==(0xcafebabe,2)
        assert {struct.unpack_from('>I',hdr,pos)[0] for pos in (8,28)}=={0x0100000c,0x01000007}
    fw=contents/'Frameworks'
    fw.mkdir(exist_ok=True)
    for arch in ['x64','arm64']:
        name='StradaPhysics-'+arch+'.dylib'
        shutil.copy2(mac/name,fw/name)
        data=contents/'Resources'/('data_Strada_macos_'+('x86_64' if arch=='x64' else arch))
        for item in ('Strada.dll','Strada.runtimeconfig.json','libcoreclr.dylib','libhostfxr.dylib','GodotSharp.dll'):
            assert (data/item).stat().st_size
    assert (contents/'Resources'/(bundle+'.pck')).stat().st_size>1_000_000_000
    # Ad hoc only. No developer identity or notarization claimed.
    subprocess.run([signer,'sign',app],check=True)
    verify(exe)
    for p in fw.glob('*.dylib'):
        verify(p)
        check_lib(p.read_bytes(),0x0100000c if 'arm64' in p.name else 0x01000007)
    shutil.copytree(root/'Licenses',folder/'Licenses')
    shutil.copy2(root/'CONTROLS.txt',folder)
    (folder/'MAC-README.txt').write_text("""Strada | Passo del Vento
Universal macOS cross-build. Requires macOS 12+ and a GPU capable of Godot Forward+.
This private build has an ad hoc signature only. It has not been notarized or tested on a Mac.
Extract using Archive Utility. Keep the complete .app together. Standard mouse and
keyboard only. Windows MX hardware feedback and the .cmd shortcuts are unavailable.
L starts Time Attack. G toggles the ghost. Home (Fn + Left) returns to the grid.
""")
    with zipfile.ZipFile(out,'w',zipfile.ZIP_DEFLATED,compresslevel=3) as z:
        for p in sorted(folder.rglob('*')):
            if p.is_file():
                info=zipfile.ZipInfo.from_file(p,p.relative_to(folder).as_posix())
                info.create_system=3
                info.external_attr=(0o100755 if p==exe or p.suffix=='.dylib' else 0o100644)<<16
                info.compress_type=zipfile.ZIP_DEFLATED
                info._compresslevel=3
                with z.open(info,'w') as target,p.open('rb') as src:shutil.copyfileobj(src,target,1024*1024)
    with zipfile.ZipFile(out) as z:
        assert z.getinfo(exe.relative_to(folder).as_posix()).external_attr>>16==0o100755
        assert z.testzip() is None
        print(len(z.namelist()),"archive entries verified")
with out.open('rb') as f:print(hashlib.file_digest(f,'sha256').hexdigest(),out.name)
