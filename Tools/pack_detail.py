"""Keep existing LOD geometry, replacing glTF material images with original larger scans."""
from Tools.optic_assets import path,art,src
from Tools.texel import config,install
from PIL import Image
import struct,json,io

def cutout(diff,opacity):
    rgb=Image.open(diff)
    rgb.putalpha(Image.open(opacity).convert('L'))
    target=io.BytesIO()
    rgb.save(target,format='PNG',compress_level=2)
    return target.getvalue()
def repack(stem):
    target=art/(stem+'.glb')
    archive=src/(stem+'_source.glb')
    if not archive.exists():archive.write_bytes(target.read_bytes())
    raw=archive.read_bytes()
    end=20+struct.unpack_from('<I',raw,12)[0]
    g=json.loads(raw[20:end]);buf=raw[end+8:]
    changed={}
    for img in g['images']:
        name=img.get('name','')
        if '_nor_gl' in name:kind='nor_gl'
        elif '_diff' in name:kind='Diffuse'
        else:continue
        alpha='Alpha'
        if stem=='fir_sapling':
            part='twigs' if 'twigs' in name else 'branches'
            kind=part+'_'+('diff' if kind=='Diffuse' else kind)
            alpha='twigs_alpha' if part=='twigs' else None
        f=path(stem,kind)
        if img['mimeType']=='image/png' and alpha:
            changed[img['bufferView']]=cutout(f,path(stem,alpha))
        else:
            changed[img['bufferView']]=f.read_bytes()
            img['mimeType']='image/jpeg'
    assert changed
    blob=bytearray()
    for idx,view in enumerate(g['bufferViews']):
        assert view['buffer']==0
        start=view.get('byteOffset',0)
        payload=changed[idx] if idx in changed else buf[start:start+view['byteLength']]
        blob.extend(bytes(-len(blob)%4))
        view['byteOffset']=len(blob);view['byteLength']=len(payload)
        blob.extend(payload)
    blob.extend(bytes(-len(blob)%4))
    g['buffers'][0]['byteLength']=len(blob)
    header=json.dumps(g,separators=(',',':')).encode()
    header+=b' '*(-len(header)%4)
    target.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(header)+len(blob),len(header),b'JSON')+header+struct.pack('<I4s',len(blob),b'BIN\x00')+blob)
    for f in art.glob(stem+'_*.import'):
        if '_rough' not in f.name:config(f.with_suffix(''),'nor_gl' in f.name)
    print(stem,len(changed),'maps',len(blob),flush=True)
if __name__=='__main__':
    for stem in 'rock_face_01 rock_face_02 rock_moss_set_01 rock_moss_set_02 grass_medium_01 grass_medium_02 shrub_01 shrub_02 namaqualand_stones_01 fir_sapling flower_heliophila'.split():
        repack(stem)
    combined=src/'sprig.png'
    combined.write_bytes(cutout(path('fir_tree_01','twig_diff'),path('fir_tree_01','twig_alpha')))
    install(combined,art/'sprig.png')
