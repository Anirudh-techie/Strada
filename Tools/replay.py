"""Pair actual movie frames with each fixed-step capture's corresponding CSV rows."""
from pathlib import Path
import csv,json
root=Path(__file__).resolve().parents[1]
runs=[('tour','Tracking',8),('day','Lakeside',13),('drift','Wet exterior',6),('rain','Shower',24),('rail','Barrier',9),('rig','Oblique',4)]
series=['kph','rpm','gear','throttle','brake','grip','rain','steer_rad','impacts']
timeline=[];chapters=[]
for stem,label,seconds in runs:
    a=list(csv.DictReader((root/'.cache'/('film_'+stem)/'frames.csv').open()))
    assert len(a)>=seconds*60
    chapters.append([len(timeline),label])
    for i,row in enumerate(a[:60*seconds]):
        assert int(row['frame'])==i+100 and abs(float(row['elapsed'])-i/60)<.001
        timeline.append([float(row[f]) for f in series])
chapters.insert(4,[33*60+1,'Wet cockpit'])
chapters.insert(5,[46*60,'Wet chase'])
assert len(timeline)==3840
html=(root/'Tools/replay.html').read_text(encoding='utf-8')
(root/'Reports/Drive.html').write_text(html.replace('__DATA__',json.dumps(timeline,separators=(',',':'))).replace('__CHAPTERS__',json.dumps(chapters)),encoding='utf-8')
print(len(timeline),'telemetry samples linked to player frames')
