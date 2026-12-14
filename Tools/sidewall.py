"""Compact stroked size markings for the radial tyre material. No font dependencies."""
from pathlib import Path
glyphs={
'0':'M3 1 L9 1 11 4 11 16 9 19 3 19 1 16 1 4Z',
'1':'M1 5 L7 1 7 19 M2 19 L11 19',
'2':'M1 5 L1 3 3 1 9 1 11 3 11 7 1 16 1 19 11 19',
'3':'M1 1 L10 1 10 4 5 10 9 10 11 12 11 17 9 19 3 19 1 17',
'5':'M11 1 L2 1 1 10 3 9 9 9 11 11 11 17 9 19 2 19 1 17',
'7':'M1 1 L11 1 11 4 4 19',
'/':'M11 0 L1 20',
'R':'M1 19 L1 1 9 1 11 3 11 9 9 11 1 11 M6 11 L11 19'}
def write():
    svg=['<svg xmlns="http://www.w3.org/2000/svg" width="2048" height="384" viewBox="0 0 256 48">',
         '<rect width="256" height="48" fill="#000"/>',
         '<g fill="none" stroke="#fff" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round">']
    for i,label in enumerate(['275/35 R20','335/30 R21']):
        for j,c in enumerate(label):
            if c==' ':continue
            svg.append(f'<path transform="translate({51+j*16} {2+i*24})" d="{glyphs[c]}"/>')
        for x in (6,16,26,220,230,240):
            svg.append(f'<path transform="translate({x} {2+i*24})" d="M0 3 L7 10 0 17"/>')
    svg.append('</g></svg>')
    Path('Game/Art/Sidewall.svg').write_text('\n'.join(svg),encoding='utf8')
if __name__=='__main__':write()
