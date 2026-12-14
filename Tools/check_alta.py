"""Audit the installation, comparison frames, screencast metadata and drive traces."""
import csv, json, struct, subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[1]
reports=root/"Reports"
for file in ("Strada.exe","Strada.pck","StradaPhysics.dll","data_Strada_windows_x86_64/Strada.dll",
            "Licenses/ASSETS.md","CONTROLS.txt","Rain.cmd","Time attack.cmd"):
    assert (root/"Alta"/file).stat().st_size>0
assert "Alta" in (root/"Play Strada.cmd").read_text()
for car in ("rs","r35","c7","c110","nsx"):
    for folder in ("AltaBefore_"+car,"AltaGallery" if car=="rs" else "AltaView_"+car):
        assert "ERROR:" not in (reports/folder/"engine.txt").read_text("utf-8-sig",errors="replace")
        for view in (11,12,16,20,29,30):
            p=reports/folder/f"view{view}.png"
            with p.open("rb") as f:
                assert f.read(8)==b"\x89PNG\r\n\x1a\n"
                f.seek(16)
                assert struct.unpack(">II",f.read(8))==(1920,1080)
    print("Image pairs verified",car)
movie=json.loads(subprocess.check_output(["ffprobe","-loglevel","error","-show_streams","-of","json",str(reports/"Alta.mp4")]))
video=next(s for s in movie["streams"] if s["codec_type"]=="video")
assert (video["width"],video["height"],video["avg_frame_rate"],int(video["nb_frames"]))==(1920,1080,"60/1",2100)
assert next(s for s in movie["streams"] if s["codec_type"]=="audio")["channels"]==2
for name in ["Full","Wet","Chase","Forest"]:
    p=reports/("Alta"+name)
    summary=json.loads((p/"metrics.json").read_text())
    rows=list(csv.DictReader((p/"frames.csv").open()))
    assert len(rows)==summary["frames"] and summary["impacts"]==0
    assert all(abs(sum(float(r[k]) for k in ("between_frames_ms","update_ms","to_postdraw_ms"))-float(r["frame_ms"]))<.006 for r in rows)
    for key in ["pipelines","gc_pause_total_ms","allocated_bytes","tick_count","stream_skips"]:
        assert all(float(a[key])<=float(b[key]) for a,b in zip(rows,rows[1:])),key
    print(name,summary["fps"],"fps",summary["frame_ms"]["p99"],"ms p99",summary["late"],"late")
assert "Timed r35 Standing" in (reports/"AltaFull"/"engine.txt").read_text(encoding='utf-8-sig')
assert "@runs@" not in (reports/"Alta.html").read_text(encoding='utf-8')
print("Media and measurements verified")
