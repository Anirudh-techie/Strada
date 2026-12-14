"""Prepare open elevation data and CC0 source scans for the Summit revision."""
from Tools.assets import cache,art,api,spec,model,get
from concurrent.futures import ThreadPoolExecutor
import gzip,hashlib,shutil

def fetch(key):
    if key=='terrain':
        path=get('https://s3.amazonaws.com/elevation-tiles-prod/skadi/N46/N46E012.hgt.gz',cache/'Cortina.hgt.gz')
        assert len(gzip.decompress(path.read_bytes()))==3601**2*2
        print('Elevation tile',hashlib.sha256(path.read_bytes()).hexdigest(),flush=True)
        return
    info=api(key)
    if key in ('pine_tree_01','pine_sapling_medium','fir_sapling_medium','rock_face_02','rock_moss_set_02','grass_medium_02'):
        model(key)
        for k in info:
            if 'alpha' in k.lower():
                spec(info[k]['1k']['png'],cache/(key+'_'+k+'.png'))
    else:
        for kind in ('Diffuse','nor_gl','Rough'):
            if kind in info:spec(info[kind]['2k']['jpg'],cache/(key+'_'+kind+'.jpg'))
    print('Loaded',key,list(info),flush=True)
if __name__=='__main__':
    with ThreadPoolExecutor(6) as pool:
        jobs=[pool.submit(fetch,key) for key in ('terrain','pine_tree_01','pine_sapling_medium','fir_sapling_medium','rock_face_02','rock_moss_set_02','grass_medium_02','asphalt_04','rock_wall_08','aerial_rocks_02','aerial_grass_rock','grass_path_2')]
        for job in jobs:
            job.result()
    for key in ['asphalt_04','rock_wall_08','aerial_rocks_02','aerial_grass_rock','grass_path_2']:
        for channel in (['Diffuse','nor_gl'] if key in ('rock_wall_08','asphalt_04') else ['Diffuse']):
            name=key+'_'+channel+'.jpg'
            shutil.copy2(cache/name,art/name)
