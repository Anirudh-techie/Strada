"""Build the macOS native libraries and the browser physics module with Zig 0.13."""
import pathlib, subprocess, sys
root = pathlib.Path(__file__).resolve().parents[1]
mac = root/'.cache/Mac'
mac.mkdir(parents=True,exist_ok=True)
web = root/'Web/dist'
web.mkdir(parents=True,exist_ok=True)
def build(target, sources, *args):
    def zig(driver,*opts):
        subprocess.run([sys.executable,'-m','ziglang',driver,'-target',target,'-O3',*opts],cwd=root,check=True)
    objects=[]
    for src in sources:
        obj=mac/(target+'-'+pathlib.Path(src).stem+'.o')
        zig('c++','-std=c++20','-fno-exceptions','-fno-rtti','-c',src,'-o',obj)
        objects.append(obj)
    # The solver uses header-only algorithms and system math. No C++ runtime.
    zig('cc',*objects,*args)
if '--mac' not in sys.argv:
    build('wasm32-wasi',['Web/bridge.cpp'],'-mexec-model=reactor','-Wl,--export-memory','-o',web/'vehicle.wasm')
if '--web' not in sys.argv:
    for arch,cpu in [('arm64','aarch64'),('x64','x86_64')]:
        name=f'StradaPhysics-{arch}.dylib'
        build(cpu+'-macos.12.0',['Native/vehicle.cpp','Native/portable.cpp'],'-shared','-Wl,-headerpad,0x1000','-Wl,-install_name,@rpath/'+name,'-o',mac/name)
