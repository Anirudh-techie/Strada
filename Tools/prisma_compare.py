"""Check that local reflections affect the car at matched camera stations.
Read unedited frame buffers only. This is a differential rendering regression
test, not a score for realism, fidelity to reference photography or sharpness.
"""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
import hashlib

root=Path(__file__).resolve().parents[1]/'Reports'
def buffer(tag,n):
    p=root/tag/f'view{n}.png'
    with Image.open(p) as image:
        assert image.size==(1920,1080)
        return np.asarray(image.convert("RGB"),dtype=np.float32)@[.2126,.7152,.0722]

cases={30:[('Door',1475,519,1605,575),('Windscreen',1008,325,1142,378),
           ('Front bumper',603,747,781,797),('Road control',18,647,171,792)],
       29:[('Rear quarter',1160,551,1288,588),('Heated glass',873,267,1038,349)]}
print('Local reflections off and on, same executable and camera. Rec.709 weights on 0 to 255 code values.')
print('Station, material, rectangle x0 y0 x1 y1, mean absolute difference, RMS of 1 to 5 px spatial band off / on')
for n,regions in cases.items():
    a=buffer('PrismaSky',n)
    b=buffer('PrismaGallery',n)
    def band(y):return gaussian_filter(y,1.)-gaussian_filter(y,5.)
    aa,bb=band(a),band(b)
    for mat,x0,y0,x1,y1 in regions:
        key=np.s_[y0:y1,x0:x1]
        rms=lambda x:np.sqrt((x[key]**2).mean())
        diff=np.abs(a[key]-b[key]).mean()
        print(f'{n} {mat:15} {x0:4} {y0:4} {x1:4} {y1:4}   {diff:6.2f}   {rms(aa):6.2f}   {rms(bb):6.2f}')
        if mat in ('Door','Windscreen','Rear quarter'):
            assert diff>2 and rms(bb)>rms(aa),mat
        if mat=='Road control':assert diff<3
print('Tested PCK',hashlib.file_digest((root.parent/'Prisma'/'Strada.pck').open('rb'),'sha256').hexdigest())
