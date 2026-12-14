"""Package the complete Windows export or verify an existing package against it."""
import argparse
import hashlib
from pathlib import Path
import zipfile

root = Path(__file__).resolve().parent.parent
build = root / "Alta"
archive = root / "Strada-Alta-MX-Win64.zip"


def package(check_only):
    if (root/'.cache'/'Alta.pending').exists():
        raise RuntimeError('Incomplete Windows export')
    members = {"Strada/" + path.relative_to(build).as_posix(): path
               for path in build.rglob("*") if path.is_file()}
    for name in ("Strada.exe", "Strada.pck", "StradaPhysics.dll", "CONTROLS.txt",
                 "Licenses/ASSETS.md", "Rain.cmd", "Time attack.cmd", "Mouse test.cmd", "data_Strada_windows_x86_64/Strada.dll"):
        if "Strada/" + name not in members:
            raise FileNotFoundError(build / name)
    if not check_only:
        with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=3) as z:
            for name, path in sorted(members.items()):
                z.write(path, name)
    with zipfile.ZipFile(archive) as z:
        if sorted(z.namelist()) != sorted(members):
            raise ValueError("The file list differs from the local build")
        for name, path in members.items():
            with z.open(name) as packed, path.open("rb") as local:
                if hashlib.file_digest(packed, "sha256").digest() != hashlib.file_digest(local, "sha256").digest():
                    raise ValueError("Archive file differs from local build " + name)
    with archive.open("rb") as f:
        print(len(members), "files verified against Alta")
        print(hashlib.file_digest(f, "sha256").hexdigest(), archive.name)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Only check the existing ZIP")
    package(parser.parse_args().check)
