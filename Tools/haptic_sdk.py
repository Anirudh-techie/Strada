"""Use Microsoft's versioned C++/WinRT projection for input haptics on older build hosts."""
from pathlib import Path
import hashlib,zipfile,requests

version='10.0.28000.3231'
source='https://api.nuget.org/v3-flatcontainer/microsoft.windows.sdk.cpp/'+version+'/microsoft.windows.sdk.cpp.'+version+'.nupkg'
cache=Path('.cache/winsdk.zip')
headers=Path('.cache/haptic-sdk')
if not cache.exists():
    with requests.get(source,stream=True,timeout=180) as r:
        r.raise_for_status()
        with cache.open('wb') as f:
            for part in r.iter_content(1024*1024):f.write(part)
with cache.open('rb') as f:
    if hashlib.file_digest(f,'sha256').hexdigest()!='bd4d044d4ebde9841fcb89572f803ecf617f13740c433a87a5c1bab6e275fece':
        raise RuntimeError('The cached Microsoft SDK package does not match the tested version.')
with zipfile.ZipFile(cache) as z:
    prefix='c/Include/10.0.28000.0/cppwinrt/'
    for name in z.namelist():
        if name.startswith(prefix+'winrt/') and name.endswith('.h'):
            target=headers/name[len(prefix):]
            target.parent.mkdir(parents=True,exist_ok=True)
            target.write_bytes(z.read(name))
(headers/'ready').write_text(version)
