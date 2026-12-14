"""Generate the performance table from measured player data."""
from Tools.validate import reports,rows,percentile
import csv,statistics
print('| Camera and target | Seconds | Frames | FPS | CPU mean | GPU mean | Frame p99 | Slowest | Over 16.67 ms | Peak dedicated |')
print('| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |')
for folder,label in [('Chase','1080p chase'),('Driver','1080p cockpit'),('Upscale','1440p FSR2 weather section')]:
    a=rows(folder)
    wall=a[-1]['elapsed']-a[0]['elapsed']
    ft=[s['frame_ms'] for s in a]
    cpu=statistics.mean(s['render_cpu_ms'] for s in a)
    gpu=statistics.mean(s['viewport_gpu_ms'] for s in a)
    with open(reports/folder/'dedicated.csv') as f:mem=max(float(r['dedicated_mib']) for r in csv.DictReader(f))
    print(f'| [{label}]({folder}/frames.csv) | {wall:.0f} | {len(a):,} | {(len(a)-1)/wall:.2f} | {cpu:.2f} ms | {gpu:.2f} ms | {percentile(ft,.99):.2f} ms | {max(ft):.2f} ms | {sum(t>1000/60 for t in ft)} | [{mem:,.0f} MiB]({folder}/dedicated.csv) |')
