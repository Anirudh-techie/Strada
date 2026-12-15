# Strada / Passo del Vento · Alta

[Latest release](https://github.com/Anirudh-techie/Strada/releases/tag/v1.1.0) · [Source and port builds](PORTS.md) · [Asset register](Licenses/ASSETS.md)

| Package | How to play |
| --- | --- |
| [Windows and Mac download](https://github.com/Anirudh-techie/Strada/archive/1dab9334c5394ec976f32cea381213dbb2b09013.zip) · Windows | Extract the entire folder and run **Get Windows.cmd**. Extract the resulting ZIP and run Strada.exe. |
| [Windows and Mac download](https://github.com/Anirudh-techie/Strada/archive/1dab9334c5394ec976f32cea381213dbb2b09013.zip) · Mac | Extract the entire folder and run **Get Mac.command**. Open the resulting ZIP with Archive Utility. Universal ad hoc signed cross-build. Unnotarized and untested on macOS. |
| [Strada-Web.zip](https://github.com/Anirudh-techie/Strada/releases/download/v1.1.0/Strada-Web.zip) | Extract the archive and open Strada.html in Chrome. All content runs locally in one file. No server required. |
| [Strada-Media.zip](https://github.com/Anirudh-techie/Strada/releases/download/v1.0.0/Strada-Media.zip) | Source assets for rebuilding only. The playable builds contain their own content. |

## Race your ghost

On desktop, press **L** for Time Attack. **Home** starts a fresh attempt. **J** shows the per-car times. **G** hides or reveals the ghost and split panel without stopping recording. The first clean lap from the grid records the standing start. Continuing across the line starts a separate flying lap. Free drive also has its own record and replay. After a roadside reset, cross the start line before beginning a full free lap.

The translucent car follows your previous run by elapsed time. In the cockpit, check the rearview and driver-side mirrors as you pull ahead. In the browser, a rearview mirror appears during ghost playback. **G** toggles the ghost in every view. It fades when you overlap and cannot collide with you. The large split compares first arrival at the same point on the course. Green negative numbers mean you are ahead. The second split covers only the last 100 metres, so you can see a good corner even when still behind overall.

A pre-update personal best retains its original time and splits. Older saves contain no poses. Until you match or beat that time, the fastest complete recorded run is marked **Recorded lap**. Desktop paths are sampled at 25 Hz from the 400 Hz simulation and stored alongside each record, with a 30 minute capture limit. Keep the whole per-car JSON file when backing up your PB. No personal data is shipped.

The [browser edition](https://github.com/Anirudh-techie/Strada/releases/download/v1.1.0/Strada-Web.zip) uses the native solver compiled to WebAssembly, the SP 41 road, five detailed exterior models and a smaller audio mix. The WebGL 2 renderer targets 1080p with hardware acceleration. Local reflections, shaded forest canopies, roadside signs, tyre spray and a wet road with visible grip variations are included. Browser driving uses two chase cameras and automatic gears. It supports **standing starts** only. **R** retries and **G** toggles the ghost. Its times are stored separately in the browser. Keep the same browser profile and file location. There is no cloud sync.

## Circuit

A local driving simulator built around five sports cars on a fictional Italian Alpine road. The route climbs from a lake through two rock cuts to a high saddle and returns through the forest. The course is 3,804 m long. The height difference is 71 m, the smallest centre-line radius about 50 m and the maximum grade about 12.2%.

## Drive

Use [Play Strada.cmd](Play%20Strada.cmd) or run [Strada.exe](Alta/Strada.exe) from the complete Alta folder. The older Linea, Corsa, Prisma, Build, Summit, Dolomiti, Luce, Selva and Vetta folders are separate versions. It launches in fullscreen and captures the mouse. Press W to accelerate, S to brake and move the mouse sideways or use A and D to steer. Hold the mouse still to maintain an angle and right-click to return to centre. Use C to cycle through two chase cameras and the cockpit. Press Esc to release the pointer and Enter while paused to quit.

**Choose a car.** Stop or pause and use the number row. The switch loads a fresh car at the current course station and resets lap timing. You can also double-click a **Drive** launcher inside the Alta folder. [Compare all five cars against Linea](Reports/Alta.html), [explore the full GT-R lap](Reports/AltaFull.html) or read the [measurements and limitations](Reports/Alta.md).

| Key | Car | Direct launch argument |
|---|---|---|
| 1 | Porsche 911 GT3 RS | `--car=rs` |
| 2 | Nissan GT-R R35 | `--car=r35` |
| 3 | Chevrolet Corvette Stingray C7 | `--car=c7` |
| 4 | Honda NSX NA1 | `--car=nsx` |
| 5 | Nissan Skyline GT-R C110 | `--car=c110` |

For instance, `Alta\Strada.exe -- --car=nsx --inside --start=1450` starts the NSX in the wet section. The additional cars use original artist models under CC BY 4.0, separate driver-space models with custom instruments and the existing recording bank adapted to each engine. See [credits and provenance](Licenses/ASSETS.md).

**Drive by mouse.** Wheel up increases throttle. Wheel down reduces it and then applies the brakes. Ordinary scroll stops at zero to catch a spinning wheel. Let it settle briefly and scroll again to cross. A click changes the target by five points. Shift or horizontal scroll trims by one. Ctrl changes it by twenty. The fine and fast controls bypass the catch. Middle-click to coast, right-click to straighten and hold left to brake. Keyboard pedals, pause, focus loss and recovery cancel the stored command. Hold Back to reposition the mouse and Forward to temporarily go to full throttle in automatic. Back and Forward shift in manual.

**MX Master 4.** Use [Mouse test.cmd](Mouse%20test.cmd) while parked. The wheel defaults to free-spin. Shift + F7 selects fixed light clicks, initially 6%. Press Shift + F10 to link the Haptic Sense panel to the same traction-control switch as T. Shift + F6 steps through six feedback previews while parked and toggles tyre telemetry while driving. Enter leaves the parked test. A and D temporarily override the saved mouse angle. Right-click clears it. See the [controls](CONTROLS.txt), [feedback verification](Reports/Grip.md) and [Bluetooth measurements](Reports/MX.md).

**Saved preferences.** In-game changes to the car, mode, controls, assists, MX settings, camera and display save automatically in `driver-v1.json` beside the lap folder. Launch flags are temporary. Press J for each car’s free-drive, standing and flying PBs. Free-drive laps are tracked independently of clean Time Attack laps.

**Time attack.** Press L or start [Time attack.cmd](Alta/Time%20attack.cmd). Accelerate to start, follow all three sectors in order and continue across the line for flying laps. Home or R starts a fresh attempt. J opens the records table. Clean results are stored per car and start type under `%APPDATA%\Godot\app_userdata\Strada - Passo del Vento\times-v1-SP41`. Press L again to return to free drive.

Use [Rain.cmd](Alta/Rain.cmd) to start in the cockpit on the wet side of the summit. R repairs and repositions the car, clears the rail damage and marks the current lap invalid. Home restarts at the original timing line. F1 shows the controls and active settings. A session starts with VSync off and the render rate limited to 158 fps. Press V for synchronised presentation if you see tearing.

The [control guide](CONTROLS.txt) covers reverse, shifting, assists, sensitivity and smoothing. See the [Prisma measurements](Reports/Prisma.md), [interactive frame comparison](Reports/Prisma.html), [30-second game capture](Reports/Prisma.mp4), [previous Vetta report](Reports/Vetta.md) and [credits](Licenses/ASSETS.md). The [older test report](Reports/RESULTS.md), [rendering review](Reports/Rendering.md), [synchronised drive](Reports/Drive.html) and [gameplay video](Reports/Strada.mp4) cover the previous Dolomiti build.

The [portable ZIP](Strada-Alta-MX-Win64.zip) contains the same build. Extract the entire Strada folder before running the executable. Use `python Tools/package.py --check` to compare the archive with the local build, or `python Tools/package.py` to make a new archive after rebuilding.

## Alta rendering and performance

The comparison opens locally. Choose a car and angle, then drag the divider to inspect the bodywork, glass or cockpit. Each side uses an actual 1920 × 1080 capture from its Windows build. The [forest view](Reports/AltaGallery/view8.png) and [forest timing trace](Reports/AltaForest.html) are separate passes.

Alta adds an adjusted Blender lattice for the 911, new glass and visible cabin geometry, a revised paint and reflection model, shadow calibration and a second layer of ground cover. It also groups nearby plants into smaller areas for culling. Live engine sample production now runs separately from graphics. See the [Alta test report](Reports/Alta.md) for remaining limitations.

## Prisma rendering changes

The [door comparison](Reports/Prisma.html) isolates local reflections in two captures of the same car. Choose **Compare in motion** for synchronized Vetta and Prisma tracking, chase and cockpit footage. The [drive](Reports/Prisma.mp4) includes rain and game audio. All three media files are local. Keep the gallery folders and MP4 files beside Prisma.html.

Paint, glass, wheel finishes, mirrors and carbon sample the sky and simplified local scenery along a reflected ray from each visible surface. The 55 m tracing range fades to the distant environment. There is no history blending in this lookup. The Blender body cage and tangent fit shape the shoulders. The wheel-arch returns use a rough dark lining. The wing and door mirror housings occlude part of the reflected view. Reflections can diverge from the main scene at steep angles, on wet roads or after contact.

The [cockpit](Reports/PrismaGallery/view11.png) uses an additional windscreen return from rays traced into the Blender trim at authoring time. Its reprojection follows small movements of the driver. The ABS and traction switches follow the active assists. The two mirrors share render geometry and alternate camera updates. Their road shadows come from the same fixed sunlight field as the paint. Both sets of articulated [wipers](Reports/Wipers.md) share a motor.

Six nearby tree models now have 16 pre-rendered directions each. At intermediate distances the two neighbouring views blend as you drive. The handoff uses the same trunk location, rotation and dimensions. Roadside shrubs and grass taper out over distance. The [older forest notes](Reports/Forest.md) cover the terrain, distant stands and canopy lighting inherited from Vetta.

## Image quality

At 1080p the default view renders the 3D scene at 115% per axis, targeting 2208 × 1242 before the final 1920 × 1080 image. The cabin has a 2304 × 768 instrument display, an 896 × 240 rear camera and a 480 × 224 left mirror camera. At desktop heights of at least 1400 pixels the game requests FSR2 at 75% per axis. SMAA is the default 1080p edge filter. Use `Strada.exe -- --scale=1.0` for native rendering with SMAA or add `--taa` to use temporal filtering. The HUD is drawn after the camera pass.

**F3** toggles acceleration, braking and lateral camera movement. For a session without this response, launch `Strada.exe -- --fixed-camera`. The camera follows a damped response to measured acceleration at the 400 Hz physics rate. Its movement does not affect the steering rack or suspension. Pausing slows the renderer and focus loss pauses the car at 15 FPS.

Hold **Tab** from either chase view for the front three-quarter camera. At a stop, hold Tab and drag with the left mouse button to inspect the car. Release Tab to return to chase. Press H for a clear picture. Press **F2** to compare the camera finish in place. The finish uses a multiscale print curve over AgX with local contrast, highlight scatter, a glare response gated by visible sunlight, edge-limited sharpening and fine dither, plus a depth-checked velocity blur with a nominal 3.8 ms shutter at speed. The optical centre stays clear. Far focus falloff is reserved for tracking shots. F2 leaves lighting, materials, resolution, weather, AgX and the selected edge filter in place. `Strada.exe -- --clean` starts with the finish disabled.

[Texture audit](Reports/PrismaTextures.txt) reads the Windows pack and compares the listed texture payloads with the active Godot imports. The pavement uses 8192 × 8192 colour and normal scans, with separate aggregate height, binder and roughness at 4096 × 4096. Materials use filtered mip chains. The wall has a short parallax correction for recessed mortar. Wood, leather and major ground scans use 4K sources. Most plant cutouts and small stone surfaces use 2K. This release keeps some 1K secondary maps. The [source manifest](Reports/Sources.json) records the earlier asset downloads reused here.

The contiguous, resampled bonnet incorporates two radiator openings with a recessed screen, an enamel crest and a filtered carbon weave. The exterior and cockpit share a single deforming mesh for the visible front clip. The camera crops the closed deck behind the windscreen. The recessed vents are modelled surfaces with a grille material. The projector lenses have individual optics inside a stepped housing. The cockpit receives warm and cool light from the window directions, with a roof, rear bulkhead and pillars in the shadow pass. Additional interior bounce is approximated with local lights.

The dash, redrawn seals and windscreen air outlets come from Blender. A shader adds local nap variation to the leather. Carbon twill and tread features are filtered by pixel footprint. The distant tree panels are fitted to their full-resolution alpha channels with four trapezoids per tree and a margin for mip filtering. Tyre spray combines a low ribbon of droplets with a finer cloud, with lateral drift from body motion. The sunlight, terrain shadow bake and sky highlight use the same direction. Shadowed mist handles local shafts through trees. The [comparison](Reports/Compare.html) includes the previous Summit build and separate Dolomiti captures without the camera finish. Weather and temporal effects can vary between captures.

## Architecture and tradeoffs

- The inspected Windows machine had the Epic launcher without an Unreal Engine installation. The installed Unity 6000.0.37f1 editor rejected a batch-mode HDRP project because it had no valid editor entitlement. Godot 4.6.3 .NET runs here with a portable toolchain. No account changes, purchases or external asset publishing were required.
- Godot Forward+ on Vulkan supplies the renderer, scene graph, SMAA, optional temporal antialiasing, optional FSR2, directional shadow cascades, sky lighting, screen-space reflections, ambient occlusion and indirect light. LocalLight.gdshaderinc handles body reflections. Screen-space reflections are reserved for the wet stretch. The exterior glazing uses view-dependent projections of seat shapes and roll bars over the solid cabin shell. The 896 × 240 mirror is a separate live camera in the cockpit. [Godot rendering information](https://docs.godotengine.org/en/4.6/classes/class_renderingserver.html) and [resolution scaling](https://docs.godotengine.org/en/4.6/tutorials/3d/resolution_scaling.html) describe the APIs.
- A C++17 DLL integrates the vehicle at 400 Hz. C# feeds the wheels the same heights, grades, cambers and shoulders used to draw the course. Godot's [VehicleBody3D documentation](https://docs.godotengine.org/en/stable/classes/class_vehiclebody3d.html) cautions about realistic vehicle use. [Project Chrono](https://api.projectchrono.org/development/wheeled_tire.html) offers more elaborate multibody and tyre modelling. The available public data do not include measured tyre coefficients, joint locations or damper curves for this car. A reduced-order model makes the assumed values explicit and permits independent testing.
- The simulation uses an accumulator with 2.5 ms steps and up to 100 ms catch-up per render frame to avoid runaway recovery after a stall. There is no separate physics thread. Driving input affects each tick, while fresh device samples arrive through the rendered frame loop. A long stall loses simulation time.
- The closed alignment uses measured arc length from a hand-authored periodic cubic spline with 44 survey points. A baked elevation grid gives the terrain gradual cut and fill, shorelines and open sightlines. Vegetation placement uses deterministic variations. Dense fir assets are rendered in Blender Cycles for the distant forest. Near pines use boughs, stems and cutout foliage. Foreground rocks, brush, ground and pavement use Poly Haven material scans. Cottages and signage are local geometry. The circuit and place names are fictional. The wider setting is a rotated elevation grid from near Cortina d'Ampezzo, blended into the outer slopes and shaded using a baked sun-visibility field. The highest-detail geometry and the 400 Hz road sampling remain local to the course.
- The exterior uses a reshaped CC0 base mesh with fitted lamp lenses, a second wing element, a new bumper, a honeycomb mesh shader and more detailed vents. The added trim follows the same displacement fields in a collision. A [Porsche press kit](https://newsroom.porsche.com/dam/jcr%3A46a23375-e7ee-4507-a577-d9761b784d33/992%20911%20GT3%20RS%20Press%20Kit%201.pdf) informed the design. The wing remains at a fixed setting. Interior surfaces combine Blender-authored dash components with a separately simulated steering wheel, fixed paddle models and live displays.

## Original Porsche vehicle model

[Porsche's 2022 technical data](https://newsroom.porsche.com/dam/jcr%3A1d390f77-93c3-49c0-89c7-634f5f02b26a/S22_3515_en.pdf) supplies the 2.457 m wheelbase, 1.630 / 1.582 m tracks, 1,450 kg DIN mass and transmission. A 75 kg driver brings the simulated mass to 1,525 kg. The 39/61 static front/rear split is rounded from a [secondary 992 reference](https://en.drivar.de/porsche-992-gt3-rs/). It should be treated as an estimate.

| Component | What the model does | Limits |
| --- | --- | --- |
| Engine | Interpolates full-load torque through 465 Nm at 6,300 rpm and 386 kW at 8,500 rpm. Rev cut near 9,000 rpm | Intermediate torque, inertia response, engine braking and clutch launch are estimated |
| Transmission | Seven published ratios, 4.27 final drive and 3.42 reverse, 84 ms shift transient, automatic shift map, rear torque transfer from wheel-speed difference | Simplified clutch and limited-slip behaviour. No factory PDK controller |
| Tyres | Independent wheel angular velocity and combined-slip saturation with load sensitivity and post-peak falloff, extra substeps at low speed | Estimated effective rolling radii of 342 / 358 mm for 275/35 ZR20 and 335/30 ZR21. No measured tyre files or wet grip data. No heat, pressure or wear simulation |
| Body | Integrated longitudinal, lateral, yaw, heave, roll and pitch motion. Each wheel samples the road independently. Load transfer arises from force moments, corner springs and dampers and anti-roll coupling | Estimated 460 mm CG height, inertia, camber gain, 88.5 / 118 kN/m wheel rates and 4.42 / 5.65 kN s/m damping. No unsprung mass or linkage-level double wishbone or multi-link solver |
| Steering | Partial Ackermann at the front and small speed-dependent rear steer. Steering wheel animation uses the nominal 14.1 ratio | Geometric approximation with speed-sensitive input limits |
| Aero | Fixed high-downforce setup, quadratic drag and downforce, 35% front balance. Anchored to [409 kgf at 200 km/h](https://newsroom.porsche.com/en/2022/products/porsche-911-gt3-rs-world-premiere-29177.html) | Drag and balance are estimates. No active wing, DRS or air brake |
| Assists | Per-wheel ABS brake modulation, traction-based engine torque reduction and differential braking for excess yaw | User-switchable, approximate control laws |
| Barriers | Bevelled contact shape, normal and friction impulses, yaw moment, sprung-body kick and accumulated rail bends. Front, rear and four corner crush fields change the body mesh, aerodynamic forces, wheel toe, drag and grip | Stiffness and deformation are estimates. No finite-element solution, structural failure analysis, rollover, traffic, occupant injury or open-world collisions |

## Weather, surface and sound

The wet road starts at 1.11 km. Rain falls between 1.22 and 2.28 km. The pavement dries by 2.46 km. Clouds, sun, mist, headlamps, stop light reflection, water film and tyre spray vary across that section. In the thickest haze the renderer shortens the visible range and disables the sun's shadow pass and screen-space indirect lighting. Ground cover includes mossy boulders, small firs, shrubs, stones and flowers. Distant trees use single upright views rendered from high-detail tree scans. They can still reveal their flat shape from above or during a quick camera move.

The surface shader and tyre sampler share a longitudinal dampness function and a broad pooling pattern. Small visual ripples and patch edges are shader detail. Each tyre receives a friction multiplier based on speed and the water under its contact point. The friction loss, exposure and drying rates are estimates. The simulator has no fluid solver, temperature model or tyre-specific water evacuation data. The showers occupy a fixed part of the course. A [screen-reading material](https://docs.godotengine.org/en/4.6/tutorials/shaders/screen-reading_shaders.html) refracts the scene on a tilted windscreen. Two physical blades and a swept-area calculation clear the droplets. Small drops cling to the finish as the film drains. Two faster layers move along the glass and body in response to integrated forward and sideways airflow. Their velocities scale with the square of speed in straight-line travel. A small difference in the red, green and blue refraction offsets gives chromatic fringes inside wet droplets. A separate reflection term follows the rear light strip over the water film when the car blocks the screen-space rays. These are real-time visual approximations.

The native solver uses a rigid body and a compliant damage approximation. It transfers angular momentum at the contact point and uses normal impact work to estimate local permanent compression. Geometry changes use the original vertices with six displacement fields. A finite pool of fragments bounces off the road. The last eight rail bends affect both rendering and the position of subsequent contacts. Marks fade and use a bounded ring buffer. Large frontal impulses can fracture the windscreen. Contact is limited to the two rail boundaries. Severe collisions can cause visual overlap, especially around the lamps, wheels and body seams.

The engine stream waits eleven frames for the initial rendering work and then fades in over 15 ms. The flat-six mixer advances the edited recording by crank angle and aligns selected engine orders across banks. Load, engine speed, camera and the proximity of rock cuts affect the blend. Wipers, tyre slide, rain and impact layers use additional recordings. The car sound is an interpretation of a 997 rally recording, with designed intake filtering and echoes. All source notes are in the [asset register](Licenses/ASSETS.md).

## Build and tests

A Git checkout needs the matching media archive. Run `python Tools/media.py` with GitHub CLI signed in, or put the release's `Strada-Media.zip` in `.cache` before running it. The script checks SHA-256 before extracting. Rebuilding on this machine uses PowerShell, Visual Studio 2022 Community x64 C++ tools, .NET SDK 9.0.102 targeting .NET 8, and the portable Godot toolchain under `.cache`. Run `.\Build.ps1` from the project root after closing Strada. The script will fetch the pinned Godot editor and templates with SHA-256 verification if missing. That bootstrap needs Python 3.11+ and network access. Native physics tests can run separately with `.\Tools\compile.cmd`.

The local source content under Game/Art and Game/Sound is sufficient for the build. Optional authoring tools in Tools use Python 3.13, requests, numpy, scipy, soundfile, Pillow and Blender 5.1.2. Run Tools/pass.py to regenerate the course data. Tools/assets.py fetches original content into .cache. Run `python -m Tools.content` from this folder to pack it, then use Blender in background mode with Tools/bake.py to bake the trees. Tools/scan.py and Tools/sound.py analyse the recording and build the sample bank. The public source URLs and upstream files can change.

### Road car assets

The packaged game and normal build use the baked files. To regenerate them with the pinned, credited source assets, install Python packages requests, numpy, scipy and embreex into the project environment. From the root run `.cache\py\Scripts\python.exe Tools\fetch_coupes.py` and then `.cache\py\Scripts\python.exe Tools\road_bake.py`. The source hashes and embedded credit metadata must match. The loader also checks the native geometry profile against the mesh header at startup.

### Additional asset preparation

The shipped art and sound already include these changes. To regenerate them after the original sources, use the project's Python environment with `embreex`, `meshoptimizer==0.2.30a0`, SciPy, NumPy, soundfile, requests and Pillow. Run `npm.cmd install --prefix .cache/geometry --no-fund --no-audit --ignore-scripts gltfpack@1.3.0` for the mesh simplifier. Then run these commands from the project root, keeping the indicated order.

```powershell
python -m Tools.second
python -m Tools.flora
python Tools/coachwork.py
python -m Tools.rain
python -m Tools.impacts
```

The sound scripts import Tools.powertrain to build the phase-aligned engine bank. To regenerate the Summit landscape, first export Pass.bin with Tools/pass.py if needed. The terrain baker verifies the elevation file hash. These commands use several gigabytes of temporary space in .cache.

```powershell
python -m Tools.alpine_assets
python -m Tools.pack_summit
python Tools/ridges.py
.\Tools\BakeForest.ps1 -Blender "D:/blender/blender.exe"
& "D:/blender/blender.exe" -b --python-exit-code 1 -P Tools/cockpit.py
python Tools/textures.py
.\Build.ps1
```

The preceding steps create the original landscape assets. The subsequent Dolomiti authoring pass uses the higher-resolution downloads and Cycles renders below. Only use these commands to regenerate the artwork. The mesh packer saves a copy of each existing GLB in the project cache on its first run. Keep the supplied import settings with the assets.

```powershell
python -m Tools.optic_assets
python -m Tools.pack_detail
.\Tools\BakeCanopy.ps1 -Blender "D:/blender/blender.exe"
python Tools/crown_bounds.py
python Tools/sidewall.py
python -m Tools.texel 0 1 2 3 trees sidewall
python Tools/ridges.py
python Tools/timberline.py
python Tools/crown_relief.py
python Tools/horizon_groves.py
python Tools/forest_horizon.py
python Tools/check_canopy.py
& "D:/blender/blender.exe" -b --python-exit-code 1 -P Tools/coach_lattice.py
& "D:/blender/blender.exe" -b --python-exit-code 1 -P Tools/aerokit.py
& "D:/blender/blender.exe" -b --python-exit-code 1 -P Tools/cockpit.py
python Tools/interior_bake.py
python Tools/dash_return.py
.\Tools\BakeCrownViews.cmd
.\Build.ps1
python Tools/texture_audit.py
```

Regenerate the four additional cabins with `Tools/tailor.ps1` using Blender 5.x, NumPy, SciPy and Embreex. `Tools/haptic_sdk.py` caches the pinned Microsoft WinRT headers during the native build. The cockpit combines the Blender mouldings with the live display and driver geometry in Cabin.cs and Leather.cs. Texture settings are stored in the matching .import files. Tools/textures.py assumes Godot has already made those files. The game needs none of the external authoring tools at runtime.

### Performance and regression tests

Run `python Tools/profile_checks.py` to exercise profile recovery and separate launches, and `python Tools/lap_checks.py` to test the timer and lap records. Run `python Tools/road_checks.py` against the Alta export for the selection, input, impact and lap replays. The [Corsa report](Reports/Corsa.md) gives the live graphics test arguments. Older reports below refer to their respective release folders.

The [Prisma report](Reports/Prisma.md) lists the measured runs and commands. Run `python Tools/prisma_metrics.py` to verify their CSV files and regenerate the summaries. Use `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/prisma_film.ps1` for the 30-second capture, recorded at a fixed simulation rate. The interactive [viewer](Reports/Prisma.html) reads original PNGs from VettaGallery, PrismaSky and PrismaGallery. Use `python Tools/prisma_motion.py` after recording both releases for the motion wipe.

Run `python Tools/prisma_check.py` to replay the control checks against the Prisma executable without graphics. Use `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/smoke.ps1 -FixtureClock` to check the extracted archive and record the wet impact at a fixed simulation step. Neither test measures real-time graphics speed.

For the older suite and its original report names, use `powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/release.ps1` for the full Windows suite. It overwrites corresponding report folders, so preserve any earlier logs you need. The suite runs one player process at a time. Tests issue steering and pedal commands through the same vehicle model as normal driving. Warm-up is excluded from the real-time results. The real-time release drives use Windows audio with a quiet in-process master fader and record the pre-fader stereo mix. This leaves Windows volume and mute settings untouched. The input and still-image tests use the dummy driver. The release profiler collects numeric samples and defers CSV formatting until after each run. Separate screenshot runs stall while encoding PNG files. Exclude them from timing comparisons.

Run `python Tools/validate.py` and `python Tools/frametimes.py` for the checks and plot. Use `python -m Tools.orders` for the engine pitch check against the exported mix. Run `python Tools/handling.py` to call the exported physics DLL directly and test steering reversal, identical per-tick input across frame schedules, straight-line stopping, steering saturation, throttle-induced slides, left/right collision symmetry and the effect of damage on straight-line travel. Use `python Tools/summary.py Reports/Driver` for additional time slices. The 1080p display can test rendering to a 1440p buffer with FSR2, but cannot show the final result on a native 1440p panel. Run `powershell.exe -File Tools/film.ps1` to create the separate demonstration using FFmpeg and Godot's movie clock. It uses a fixed movie clock and is unsuitable for measuring live frame pacing. Follow with `python Tools/replay.py` to attach per-frame readings from the same take to Reports/Drive.html. Run `powershell.exe -File Tools/smoke.ps1` after packaging to unpack the archive into a new directory under .cache and run a cockpit impact in the wet section. Results go to Reports/WetImpact. Use `powershell.exe -File Tools/probe.ps1 -Test Neutral -Mode views -Save -Options "--clean"` to generate the comparison with F2 off. Use `powershell.exe -File Tools/probe.ps1 -Test Gallery1440 -Mode views -Save -Options "--test1440"` for the larger image links. Run `python Tools/compare_detail.py` to inspect fixed-region band contrast. The offline viewer needs SummitRevision/Gallery, Neutral, Gallery and Gallery1440 beside Compare.html.
