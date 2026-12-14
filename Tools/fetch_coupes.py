"""Fetch only the four credited Creative Commons Attribution 4.0 files.
Run from the project root. See Licenses/ASSETS.md for credits and changes."""
from pathlib import Path
import hashlib
import json
import struct
import requests

files={
    '000-010/c8cd27c3c8cf4e2d86da031f1e98f8c8':'30b44d970d500b665ae638ca93122df6edb763c76281c754b6fab43565d9e721',
    '000-000/2b509d1bce104224b147c81757f6f43a':'c7221f111744efc688cbdc67b8833d4cc5d7933b790bc2239ae51b6a81561f65',
    '000-009/1cc15628a00a4739a6b6c01128927c8d':'16828f079ff8581ed716b1cb5253d27cdaf35cbf95116fa11fbf628d1f44f379',
    '000-015/1a950b81ee274a0eb8014bd84ba047f5':'9966a92dfe3b85368c90106e7b80611b22046e75872854ed8a93c74ec19a7d83',
}

def fetch():
    folder=Path('.cache/coupes')
    folder.mkdir(exist_ok=True,parents=True)
    for path,expected in files.items():
        key=path.split('/')[1]
        local=folder/(key[:7]+'.glb')
        if local.is_file():
            data=local.read_bytes()
        else:
            url='https://huggingface.co/datasets/allenai/objaverse/resolve/main/glbs/'+path+'.glb'
            req=requests.get(url,timeout=180)
            req.raise_for_status()
            data=req.content
        if hashlib.sha256(data).hexdigest()!=expected:raise ValueError(f'File mismatch for {key}')
        meta=json.loads(data[20:20+struct.unpack_from('<I',data,12)[0]])['asset']['extras']
        if not meta['license'].startswith('CC-BY-4.0 ') or not meta['source'].endswith(key):
            raise ValueError('License or credit mismatch for '+key)
        print(meta['title'],meta['author'],meta['license'])
        if not local.exists():local.write_bytes(data)

if __name__=='__main__':fetch()
