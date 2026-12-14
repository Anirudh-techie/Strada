"""Pack selected scanned plants with baked opacity and shape-preserving simplification."""
from Tools.assets import cache,art
import struct,json,subprocess
from PIL import Image
for name,ratio in [('rock_moss_set_01',.18),('namaqualand_stones_01',.024),('fir_sapling',.053),('flower_heliophila',.116),('shrub_01',.043)]:
    folder=cache/name
    g=json.loads((folder/(name+'.gltf')).read_text())
    for i in g['images']:
        if '_diff_' not in i['uri']: continue
        twig=name=='fir_sapling' and 'twigs' in i['uri']
        mask=cache/(name+('_twigs_alpha.png' if twig else '_Alpha.png'))
        if mask.is_file():
            tex=Image.open(folder/i['uri'])
            tex.putalpha(Image.open(mask).convert('L'))
            i['uri']=i['uri'][:-4]+'.png'
            tex.save(folder/i['uri'])
            i['mimeType']='image/png'
    for m in g['materials']:
        if 'twigs' in m['name'] or name in ['flower_heliophila','shrub_01']:
            m.update(alphaMode='MASK',alphaCutoff=.31,doubleSided=True)
    for n in g['nodes']:
        n.pop('translation',None)
    path=folder/'compact.gltf'
    path.write_text(json.dumps(g))
    out=art/(name+'.glb')
    subprocess.run(['node.exe','.cache/geometry/node_modules/gltfpack/cli.js','-i',str(path),'-o',str(out),'-kn','-noq','-sp','-si',str(ratio),'-se','0.048','-sa'],check=True)
    raw=out.read_bytes()
    g=json.loads(raw[20:20+struct.unpack_from('<I',raw,12)[0]])
    print(name,[sum(g['accessors'][p['indices']]['count']//3 for p in m['primitives']) for m in g['meshes']],flush=True)
