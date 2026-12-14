"""Put corresponding Vetta and Prisma movie frames in one stream for the slider.
Both source pairs were recorded with --fixed-fps 60 using identical cameras.
"""
from pathlib import Path
import subprocess,json,re
root=Path(__file__).resolve().parents[1]
files=[];filters=[]
for i,(name,duration) in enumerate([('body',7),('grove',11)]):
    for tag in ['vetta','prisma']:
        source=root/'.cache'/f'{tag}_{name}.avi'
        assert source.stat().st_size>50000000
        log=source.with_suffix('.log').read_text(errors='replace')
        assert 'Render buffer (1920, 1080)' in log and int(re.search(r'ticks (\d+) frames',log)[1])>=60*duration
        index=len(files)
        files.append(source)
        filters.append(f'[{index}:v]trim=start_frame=99:end_frame={99+60*duration},setpts=PTS-STARTPTS,format=yuv420p[v{index}]')
    filters.append(f'[v{2*i}][v{2*i+1}]hstack=inputs=2:shortest=1[c{i}]')
filters.append('[c0][c1]concat=n=2:v=1:a=0[out]')
path=root/'Reports/PrismaMotion.mp4'
cmd=['ffmpeg.exe','-hide_banner','-loglevel','error','-y']
for src in files:cmd.extend(['-i',src])
subprocess.run(cmd+['-filter_complex',';'.join(filters),'-map','[out]','-an','-c:v','libx264',
    '-threads','12','-pix_fmt','yuv420p','-crf','16','-preset','fast','-movflags','+faststart',path],check=True)
meta=json.loads(subprocess.check_output(['ffprobe.exe','-v','error','-select_streams','v:0','-show_entries',
    'stream=codec_name,width,height,nb_frames,duration,avg_frame_rate','-of','json',path]))
stream=meta['streams'][0]
assert (stream['width'],stream['height'],int(stream['nb_frames']),stream['avg_frame_rate'])==(3840,1080,1080,'60/1')
print('Verified synchronized left and right captures',stream)
(root/'Reports/PrismaMotion.json').write_text(json.dumps(meta,indent=2))
