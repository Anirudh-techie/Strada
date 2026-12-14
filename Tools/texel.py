"""Stage original-resolution surface maps in small groups before each Godot import."""
from Tools.optic_assets import src,api,art,cache,entries
import re,shutil,hashlib,sys
from pathlib import Path
def config(target,normal=False,quality=True):
    f=target.with_suffix(target.suffix+'.import')
    if not f.is_file(): return
    s=f.read_text()
    mode=1 if normal else 0
    for k,v in [('compress/mode','2'),('mipmaps/generate','true'),('detect_3d/compress_to','0'),
                ('compress/high_quality','true' if quality and not normal else 'false'),
                ('compress/normal_map',str(mode)),('process/size_limit','0')]:
        s=re.sub('^'+k+'=.*$',k+'='+v,s,flags=re.M)
    if f.read_text()!=s:f.write_text(s)
def install(f,target,normal=False,quality=True):
    original=cache/'summitArt'
    original.mkdir(exist_ok=True)
    if target.exists() and not (original/target.name).exists():
        shutil.copy2(target,original/target.name)
    if not target.exists() or target.stat().st_size!=f.stat().st_size or hashlib.md5(f.read_bytes()).digest()!=hashlib.md5(target.read_bytes()).digest():
        shutil.copy2(f,target)
        print('Installed',target.name,flush=True)
    config(target,normal,quality)
def stage(group):
    for key,k,res,ext in entries():
        f=src/(key+'_'+k+'_'+res+'.'+ext)
        dest=art/(key+'_'+k+'.jpg')
        if k=='hdri':dest=art/(key+'.hdr')
        if not dest.is_file() and k!='Displacement':continue
        n=0 if key in ('asphalt_04','asphalt_track','grass_ground') else 1 if key in ('rock_face_03','rock_wall_08','grass_path_2','forest_ground_05','gravel_ground_01') else 2 if k!='hdri' else 3
        if group!=n:continue
        if not f.is_file() and 'partial' in sys.argv:continue
        assert hashlib.md5(f.read_bytes()).hexdigest()==api(key)[k][res][ext]['md5']
        install(f,dest,k=='nor_gl',k=='Diffuse')
if __name__=='__main__':
    for arg in sys.argv[1:]:
        if arg.isdigit(): stage(int(arg))
        if arg=='sidewall':config(art/'Sidewall.svg')
        if arg=='trees':
            files=sorted((cache/'opticTrees').glob("*.png"))
            assert len(files)==12
            for f in files:install(f,art/f.name)
