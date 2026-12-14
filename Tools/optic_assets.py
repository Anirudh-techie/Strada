"""Fetch the original Poly Haven scans at the target texel density. All sources are CC0."""
from Tools.assets import api,spec,cache,art
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import shutil,sys,json,hashlib
src=cache/'optics'
src.mkdir(exist_ok=True)
def entries():
    for asset in ['asphalt_track','asphalt_04','rock_wall_08','rock_face_03','grass_ground','forest_ground_05','gravel_ground_01','grass_path_2','knotted_pine_bark','aerial_rocks_02','aerial_grass_rock','leather_white']:
        channels=['Diffuse','nor_gl']
        if asset=='leather_white':channels=['nor_gl']
        if asset.startswith('aerial_') or asset=='grass_path_2':channels=['Diffuse']
        if asset=='asphalt_track':channels.append('Rough')
        if asset in ['asphalt_04','rock_wall_08']:channels.append('Displacement')
        for k in channels:
            yield asset,k,'8k' if asset=='asphalt_track' and k!='Rough' else '4k','jpg'
    for asset in ['kloofendal_38d_partly_cloudy_puresky','kloofendal_overcast_puresky']:yield asset,'hdri','8k','hdr'
    for asset in ['fir_tree_01','pine_tree_01','pine_sapling_medium','fir_sapling_medium']:
        for k in api(asset):
            if k.startswith('twig') and k.endswith(('_diff','_alpha')):
                yield asset,k,'4k' if asset=='fir_tree_01' else '2k','png' if k.endswith('alpha') else 'jpg'
    for asset in ['rock_face_01','rock_face_02','rock_moss_set_01','rock_moss_set_02','grass_medium_01','grass_medium_02','shrub_01','shrub_02','namaqualand_stones_01','fir_sapling','flower_heliophila']:
        for k in api(asset):
            if k in ['Diffuse','nor_gl','Alpha','twigs_diff','twigs_alpha','twigs_nor_gl','branches_diff','branches_nor_gl']:
                yield asset,k,'4k' if asset.startswith('rock_face') else '2k','png' if k.lower().endswith('alpha') else 'jpg'
def fetch(job):
    key,k,size,fmt=job
    meta=api(key)[k][size][fmt]
    file=src/(key+'_'+k+'_'+size+'.'+fmt)
    spec(meta,file)
    assert file.stat().st_size==meta['size']
    print(file.name,meta['size'],flush=True)
    return dict(source=meta['url'],name=file.name,bytes=file.stat().st_size,md5=meta['md5'])
def path(name,kind):
    return next(src.glob(name+'_'+kind+'_?k.*'))
if __name__=='__main__':
    jobs=list(entries())
    if 'copy' in sys.argv:
        for name,k,size,fmt in jobs:
            if name.startswith('kloofendal'): dest=art/(name+'.hdr')
            elif (art/(name+'_'+k+'.jpg')).is_file() or k=='Displacement':dest=art/(name+'_'+k+'.jpg')
            else:continue
            shutil.copy2(path(name,k),dest)
    else:
        with ThreadPoolExecutor(5) as pool:
            futures=[pool.submit(fetch,job) for job in jobs]
            for j,f in zip(jobs,futures):
                if f.exception():print('ERROR',j,str(f.exception())[:130],flush=True)
            manifest=[f.result() for f in futures if not f.exception()]
            (src/'manifest.json').write_text(json.dumps(manifest,indent=1))
            print('Verified',len(manifest),'of',len(jobs),sum(x['bytes'] for x in manifest),'bytes')
            if len(manifest)!=len(jobs):sys.exit(1)
