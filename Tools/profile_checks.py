"""Restart the Windows player with isolated settings and lap files."""
import json
from pathlib import Path
import subprocess
import tempfile
import sys

root = Path(__file__).resolve().parent.parent
game = root / "Alta" / "Strada.exe"
if (root / ".cache/Alta.pending").exists():
    raise RuntimeError("Incomplete export")
work = Path(tempfile.mkdtemp(dir=root / ".cache", prefix="profile-check-"))
times = work / "test-times"
times.mkdir()
settings = work / "test-driver-v1.json"
# The optional legacy fixture is read only. No write goes to Godot user data.
if len(sys.argv) == 2:
    legacy = Path(sys.argv[1]).read_bytes()
else:
    lap = {"Time":118.25, "One":32.4, "Two":85.2, "When":"2026-10-01", "Setup":"Auto"}
    legacy = json.dumps({"Standing":{"Best":lap,"Last":lap,"Count":1},"Flying":{"Count":0}}).encode()
(times / "rs.json").write_bytes(legacy)

def run(phase, *extra):
    process = subprocess.run([str(game), "--headless", "--fixed-fps", "100", "--",
        "--verify", "--profile-check="+phase, "--seconds=0.75", "--out="+str(work), *extra],
        cwd=game.parent, text=True, capture_output=True, timeout=75)
    log = process.stdout + process.stderr
    (work / (phase+".log")).write_text(log,encoding="utf8")
    assert process.returncode==0 and "ERROR:" not in log and "Finished " in log, log[-1500:]
    expected = "Profile test changed settings" if phase=="write" else "Driver restart passed"
    assert expected in log, log[-1500:]
    assert (times/"rs.json").read_bytes()==legacy
    if phase!="write":
        assert str(json.loads(legacy)["Standing"]["Best"]["Time"])[:7] in log
    print(next(line for line in log.splitlines() if expected in line),flush=True)

run("write")
saved=settings.read_bytes()
assert json.loads(saved)["Car"]=="nsx"
run("read")
run("override","--car=r35","--inside","--start=1450")
assert settings.read_bytes()==saved
run("read")
backup = settings.with_suffix(".json.bak")
assert backup.exists()
backup.write_bytes(saved)
settings.write_text("{")
run("recover")
print("Isolated process restarts, shortcut overrides, backup and legacy PB passed",flush=True)
