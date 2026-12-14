"""Package Poly Haven materials with their separate opacity maps. Run with local venv."""
from Tools.assets import *
from PIL import Image
import shutil, struct
def pack(name,alpha):
    folder=cache/name
    data=json.loads((folder/(name+'.gltf')).read_text())
    buf=bytearray((folder/data['buffers'][0]['uri']).read_bytes())
    for i,img in enumerate(data['images']):
        path=folder/img['uri']
        if alpha and '_diff_' in img['uri']:
            tex=Image.open(path)
            tex.putalpha(Image.open(cache/(name+'_alpha.png')).convert('L'))
            path=cache/(name+'.png')
            tex.save(path)
            img['mimeType']='image/png'
        raw=path.read_bytes()
        buf.extend(b'\0'*(-len(buf)%4))
        del img['uri']
        img['bufferView']=len(data['bufferViews'])
        data['bufferViews'].append({'buffer':0,'byteOffset':len(buf),'byteLength':len(raw)})
        buf.extend(raw)
    for m in data['materials']:
        if m.get('alphaMode')=='BLEND':
            m['alphaMode']='MASK'
            m['alphaCutoff']=.41
    buf.extend(b'\0'*(-len(buf)%4))
    data['buffers']=[{'byteLength':len(buf)}]
    header=json.dumps(data,separators=(',',':')).encode()
    header+=b' '*(-len(header)%4)
    (art/(name+'.glb')).write_bytes(struct.pack('<4sIII4s',b'glTF',2,len(header)+len(buf)+28,len(header),b'JSON')+header+struct.pack('<I4s',len(buf),b'BIN\0')+buf)
    for m in data['meshes'][:2]:
        print(m['name'],sum(data['accessors'][p['indices']]['count']//3 for p in m['primitives']),[(data['accessors'][p['attributes']['POSITION']]['min'],data['accessors'][p['attributes']['POSITION']]['max']) for p in m['primitives']])
for n in ['grass_medium_01','shrub_02','fir_tree_01']:
    key='twig_alpha' if n=='fir_tree_01' else 'Alpha'
    spec(api(n)[key]['1k']['png'],cache/(n+'_alpha.png'))
    if n!='fir_tree_01': pack(n,True)
pack('rock_face_01',False)
twig=Image.open(cache/'fir_tree_01/textures/fir_tree_01_twig_diff_1k.jpg')
twig.putalpha(Image.open(cache/'fir_tree_01_alpha.png').convert('L'))
twig.save(art/'sprig.png')
shutil.copy(cache/'fir_tree_01/textures/fir_tree_01_bark_diff_1k.jpg',art/'bark.jpg')
shutil.copy(cache/'yellow.glb',art/'RS.glb')
sky('alps_field')
shutil.copy(cache/'alps_field.hdr',art/'Alpi.hdr')
