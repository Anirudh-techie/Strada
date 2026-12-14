"""Read-only diagnostics for camera captures. Scores describe the image, not fidelity."""
from pathlib import Path
from PIL import Image
import numpy as np
from scipy.ndimage import gaussian_filter
reports=Path(__file__).resolve().parents[1]/'Reports'

def rgb(folder,view):
    with Image.open(reports/folder/f'view{view}.png') as im:
        assert im.size==(1920,1080)
        return np.asarray(im.convert('RGB'),dtype=np.float32)

def signal(im):
    y=im @ np.array([.2126,.7152,.0722],dtype=np.float32)
    local=gaussian_filter(y,.65)-gaussian_filter(y,1.8)
    band=float(np.sqrt(np.mean(local[6:-6,6:-6]**2)))
    return float(y.mean()),band,float(np.mean(y>=250)*100)

def compare():
    print("1920 x 1080 gameplay captures. Rectangles measured from top left in display pixels.")
    print("Y is the average weighted display code, 0 to 255. Band is RMS after subtracting")
    print("two Gaussian filters (0.65 px and 1.8 px), cropping six pixels on each border.")
    print("White is the percentage of luma codes at or above 250. These are signal checks.")
    print("Sharpening, noise, lighting, projection and camera pose can affect the numbers.")
    print("Higher band contrast alone does not demonstrate greater physical accuracy.")
    print("Crops use dry scenes without a HUD. The final row for each version covers the full view.\n")
    windows=[("Road",2,(100,825,508,1015)),("Masonry",2,(1595,315,1880,430)),
             ("Leather",11,(1232,688,1390,738)),("Tail assembly",2,(784,609,1136,688)),
             ("Sunlit road",9,(381,848,610,995)),("Car and sky",1,(0,0,1920,1080))]
    for name,view,rect in windows:
        print(f"{name} | view{view}.png | {rect}")
        x,y,u,v=rect
        for key,label in [('SummitRevision/Gallery','Summit'),('Neutral','Dolomiti F2 off'),('Gallery','Dolomiti F2 on')]:
            a,b,c=signal(rgb(key,view)[y:v,x:u])
            print(f'  {label:17} Y {a:7.2f}  band {b:7.3f}  white {c:6.3f}%')
if __name__=='__main__':compare()
