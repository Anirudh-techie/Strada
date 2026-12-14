from pathlib import Path
import requests, concurrent.futures as ft, time, json, hashlib, re, html, sys
cache=Path('.cache')
art=Path('Game/Art')
art.mkdir(parents=True,exist_ok=True)
def get(url,path,md5=None):
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.exists() and (not md5 or hashlib.md5(path.read_bytes()).hexdigest()==md5): return path
    for i in range(4):
        try:
            r=requests.get(url,headers={'User-Agent':'Strada driving demo 1.0 (personal local build)'}, timeout=80)
            r.raise_for_status()
            if md5: assert hashlib.md5(r.content).hexdigest()==md5
            path.write_bytes(r.content)
            return path
        except Exception as e:
            print('retry',path,str(e)[:80],flush=True)
            time.sleep(1)
    raise RuntimeError(str(path))
def api(a):
    return json.loads(get('https://api.polyhaven.com/files/'+a,cache/(a+'.json')).read_text())
def spec(entry,path): return get(entry['url'], path,entry.get('md5'))
def model(a):
    entry=api(a)['gltf']['1k']['gltf']
    print(a,sum(x['size'] for x in entry['include'].values())/1e6)
    for path,item in entry['include'].items(): spec(item,cache/a/path)
    spec(entry, cache/a/(a+'.gltf'))
def tex(a):
    j=api(a)
    for key in ['Diffuse','nor_gl','Rough']:
        if key=='Rough' and a!='asphalt_track': continue
        sz='2k' if a in ['asphalt_track','rock_face_03','grass_ground','rock_wall_02'] else '1k'
        entry=j[key][sz]['jpg']
        spec(entry, art/(a+'_'+key+'.jpg'))
def audio():
    # Preserve the exact Commons filename and URL escapes supplied by the source page.
    import subprocess
    path=cache/'gt3.opus'
    if not path.exists():
        subprocess.run(['curl.exe','-sSfL','https://upload.wikimedia.org/wikipedia/commons/2/22/Porsche_911_GT3_%28997%29_-_engine_and_exhaust_sound_%28YouTube_Eh89UkPfUfA%29.opus','-o',str(path)],check=True)
    assert hashlib.md5(path.read_bytes()).hexdigest()=='23d0dc48cb67e88823d8cc755dcabb1c'
def car():
    page=get('https://willitblender.dev/assets/631920c3-eed7-415e-a7b6-c936a14dd682',cache/'yellow.htm').read_text(encoding='utf8')
    url=html.unescape(re.findall('href="(https[^"]*model.glb[^"]*)',page)[0])
    get(url,cache/'yellow.glb')
def sky(a):
    spec(api(a)['hdri']['8k']['hdr'], cache/(a+'.hdr'))
def thumb(a):
    get('https://cdn.polyhaven.com/asset_img/thumbs/'+a+'.png?width=384&height=384',cache/(a+'.png'))
if __name__=='__main__':
    with ft.ThreadPoolExecutor(6) as pool:
        jobs=[]
        if len(sys.argv)>1 and sys.argv[1]=='thumbs':
            names='alps_field lago_disola montorfano pizzo_pernice shudu_lake kiara_7_late-afternoon grass_ground sparse_grass rock_face_03 rock_wall_02 asphalt_track asphalt_04'.split()
            jobs=[pool.submit(thumb,n) for n in names]
        else:
            jobs=[pool.submit(audio),pool.submit(car)]
            jobs+=[pool.submit(tex,n) for n in 'asphalt_track grass_ground rock_face_03 gravel_ground_01 rock_wall_02'.split()]
            jobs+=[pool.submit(model,n) for n in 'fir_tree_01 shrub_02 grass_medium_01 rock_face_01'.split()]
        for job in ft.as_completed(jobs):
            if job.exception():print(job.exception())
        if len(sys.argv)>1 and sys.argv[1]=='thumbs':
            from PIL import Image,ImageDraw
            out=Image.new('RGB',(1152,4*200))
            for i,n in enumerate(names):
                if not (cache/(n+'.png')).exists(): continue
                im=Image.open(cache/(n+'.png')); im.thumbnail((384,175)); x=i%3*384; y=i//3*200
                out.paste(im,(x,y))
                ImageDraw.Draw(out).text((x,y+177),n)
            out.save(cache/'contact.jpg')
