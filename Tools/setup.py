"""Fetch portable engine and release templates locally. No global installation."""
import zipfile, pathlib, hashlib, requests, concurrent.futures, time
folder=pathlib.Path('.cache')
version='4.6.3-stable'
def install(file, checksum):
    name=f'Godot_v{version}_mono_{file}'
    output=folder/name
    url='https://github.com/godotengine/godot/releases/download/'+version+'/'+name
    for attempt in range(4):
        try:
            if not output.exists() or hashlib.file_digest(open(output,'rb'),'sha256').hexdigest()!=checksum:
                with requests.get(url, stream=True,timeout=60) as res:
                    res.raise_for_status()
                    with open(output,'wb') as f:
                        for chunk in res.iter_content(524288): f.write(chunk)
            assert hashlib.file_digest(open(output,'rb'),'sha256').hexdigest()==checksum
            with zipfile.ZipFile(output) as z:
                for entry in z.namelist():
                    if file.endswith('.zip') or 'windows_release_x86_64' in entry or 'windows_debug_x86_64' in entry or entry=='templates/macos.zip' or 'version.txt' in entry:
                        z.extract(entry,folder)
            print('Installed',file,flush=True)
            return
        except Exception as e:
            print(str(e)[:160], flush=True)
            time.sleep(2)
    raise RuntimeError(name)
with concurrent.futures.ThreadPoolExecutor(2) as pool:
    list(pool.map(install,['win64.zip','export_templates.tpz'],['0015a6f2fab16e255919380864e8b5320017b1258c01121d5521b133dbe705f6','6436f474ee085fb0a94d3d296b9821736bdd663b6e91b2228fdf77066f1d1400']))
