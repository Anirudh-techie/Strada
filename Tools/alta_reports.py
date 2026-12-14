"""Export the Alta comparison page and report from completed Windows captures."""
from pathlib import Path
from statistics import median
import csv,json,subprocess,sys
from prisma_metrics import check,reports

tool=Path(__file__).resolve().parent
runs={"Chase":"911 GT3 RS · Forest chase","Forest":"C7 · Forest cockpit","Wet":"NSX · Rain cockpit","Full":"R35 · Full lap cockpit"}
stats={}
details={}
rows=[]
for label,title in runs.items():
    name="Alta"+label
    folder=reports/name
    if not (folder/"frames.csv").is_file():raise RuntimeError("Missing "+name)
    check(name)
    m=json.loads((folder/"metrics.json").read_text())
    stats[label]=m
    rows.append(f"""<tr><td><a href="{name}/frames.csv">{title}</a></td><td>{m['fps']:.2f}</td><td>{m['slowest_second']['frames']} fps</td><td>{m['frame_ms']['p99']:.2f} ms</td><td>{m['late']} / {m['frames']:,}</td></tr>""")
    data=list(csv.DictReader((folder/"frames.csv").open()))
    worst=max(data,key=lambda x:float(x['frame_ms']))
    stage=['between_frames_ms','update_ms','to_postdraw_ms']
    for r in data:
        assert abs(sum(float(r[k]) for k in stage)-float(r['frame_ms']))<.006
    details[label]={"worst_frame":worst,
                  "pipeline_count_delta":int(data[-1]["pipelines"])-int(data[0]["pipelines"]),
                  "median_"+stage[1]:median(float(i[stage[1]]) for i in data)}
    if "gc_pause_total_ms" in data[0]:
        def differences(key):
            return [float(b[key])-float(a[key]) for a,b in zip(data,data[1:])]
        pauses=differences("gc_pause_total_ms")
        details[label].update(managed_pause_ms=round(sum(pauses),4),
                      peak_managed_pause_ms=round(max(pauses),4),
                      gc_collections=[int(data[-1][k])-int(data[0][k]) for k in ['gc0','gc1','gc2']],
                      allocated_mib=round(sum(differences('allocated_bytes'))/(1024*1024),2))
    if label=="Full":
        finish=[r for a,r in zip(data,data[1:]) if float(a['distance'])>3500 and float(r['distance'])<1]
        if not finish:raise RuntimeError("No timing line crossed")
        details[label]["finish"]=finish[0]
        # Station reports are rounded to the nearest metre. Retain the
        # complete station 0 window to bracket the interpolated crossing.
        k=data.index(finish[0])
        window=[]
        for row in data[k:]:
            if float(row["distance"])>0:break
            window.append(row)
        details[label]["line_ms"]=max(float(r["frame_ms"]) for r in window)
        details[label]["line_update_ms"]=max(float(r["update_ms"]) for r in window)
    if label=="Forest":
        zone=[r for r in data if 575<=float(r['distance'])<=640]
        details[label]["zone_max_ms"]=max(float(r['frame_ms']) for r in zone)
        details[label]["zone_frames"]=len(zone)
        details[label]["zone_pipeline_count_delta"]=int(zone[-1]['pipelines'])-int(zone[0]['pipelines'])
        details[label]["zone_gc_delta"]=[int(zone[-1][k])-int(zone[0][k]) for k in ['gc0','gc1','gc2']]
    if label!="Chase":
        subprocess.run([sys.executable,tool/'linea_trace.py',name],check=True)
(reports/'AltaStages.json').write_text(json.dumps(details,indent=2))
template=(tool/'alta_viewer.html').read_text(encoding='utf-8')
(reports/'Alta.html').write_text(template.replace('@runs@','\n'.join(rows)),encoding='utf-8')
print('Wrote Alta viewer and stage timings')
for label,m in stats.items():
    fields=[round(m[k]['mean'],3) for k in ['render_cpu_ms','viewport_gpu_ms','sample_to_physics_ms','sample_to_submit_ms']]
    print(label,m["fps"],m["slowest_second"]["frames"],m["frame_ms"]["p99"],m["frame_ms"]["peak"],m["late"],m["frames"],*fields,m["peak_dedicated_mib"])
print('Historical hitch zone',details['Forest']['zone_max_ms'])
