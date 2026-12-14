"""Rehydrate the large imported media from this build's private release."""
import hashlib, pathlib, subprocess, sys, zipfile
root = pathlib.Path(__file__).resolve().parents[1]
archive = root / ".cache/Strada-Media.zip"
manifest = root / "Tools/media.sha256"
archive.parent.mkdir(exist_ok=True)
def digest():
    with archive.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()
if "--pack" in sys.argv:
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=2) as z:
        for d in ("Art", "Sound"):
            for p in sorted((root/"Game"/d).rglob("*")):
                if p.suffix in (".png",".bin",".jpg",".wav",".hdr",".glb",".svg"):
                    z.write(p,p.relative_to(root))
    manifest.write_text(digest()+"\n")
else:
    if not archive.exists():
        subprocess.run(["gh","release","download","v1.0.0","-R","Anirudh-techie/Strada","-p",archive.name,"-D",str(archive.parent)],check=True)
    if digest()!=manifest.read_text().strip():
        sys.exit("Unexpected Strada-Media.zip checksum. Restore the matching archive in .cache.")
    with zipfile.ZipFile(archive) as z:
        z.extractall(root)
print(manifest.read_text().strip(),archive.name)
