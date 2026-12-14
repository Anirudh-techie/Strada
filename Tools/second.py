"""Optional CC0 source downloads for the Alpine route."""
from Tools.assets import cache,art,api,spec,model,get
from concurrent.futures import ThreadPoolExecutor
def texture(name):
    print(name,flush=True)
    if 'puresky' in name:
        spec(api(name)['hdri']['4k']['hdr'],art/(name+'.hdr'))
    elif name in ['rock_moss_set_01','fir_sapling','flower_heliophila','shrub_01','namaqualand_stones_01']:
        s=api(name)
        if 'gltf' not in s: return
        e=s['gltf']['1k']['gltf']
        print(name,round(sum(x['size'] for x in e['include'].values())/1e6,1),list(s),flush=True)
        model(name)
        for k in s:
            if 'alpha' in k.lower():
                spec(s[k]['1k']['png'],cache/(name+'_'+k+'.png'))
    elif name.isdigit():
        url='https://bigsoundbank.com/UPLOAD/bwf-en/'+name+'.wav'
        p=get(url,cache/(name+'.wav'))
        print(name,p.stat().st_size,p.open('rb').read(10),flush=True)
    else:
        for k in (['nor_gl'] if name=='leather_white' else ['Diffuse','nor_gl']):
            spec(api(name)[k]['2k']['jpg'],art/(name+'_'+k+'.jpg'))
if __name__=='__main__':
    with ThreadPoolExecutor(5) as pool:
        jobs=[pool.submit(texture,n) for n in 'kloofendal_38d_partly_cloudy_puresky kloofendal_overcast_puresky forest_ground_05 leather_white knotted_pine_bark rock_moss_set_01 fir_sapling flower_heliophila shrub_01 namaqualand_stones_01 2369 2371 1295 3111 0971 1776 2358'.split()]
        for j in jobs:
            if j.exception(): print('ERROR',j.exception())
