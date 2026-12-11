# Northline Phase 11 · Signal Breach

AdaM404's Phase 11 version of the hospital (PR #52): main menu, settings,
three save slots, the HUD, the K-7 forearm cannon and the Signal Breach
hack. It is a separate Unity project (`NETRunner92_Hospital/`, Unity
`6000.6.2f1`, HDRP), not part of the root project.

This version lives on the branch `feature/phase11-standard` (draft PR #62;
it was Codex's `CODEX-TEST` until 2026-11-25). [#55](https://github.com/AdaM404-dev/NET.runner-92/issues/55)
brought it to the [repository coding standard](../../docs/architecture/coding-standards.md)
in five steps, all done:

1. `main`'s feature folders and assemblies.
2. The menu's quality preset drives `main`'s Low, Medium and High levels.
3. The Phase 11 features to the standard (Signal Breach, the K-7 cannon
   and breach, saves, preferences, menu, HUD, room schedule).
4. `main`'s Player, World and Diagnostics work (#43–#45), including the
   scene builders split by feature. Codex added the F4 performance panel,
   frame pacing and the occlusion bake along the way.
5. This README and `agent.md`.

Whether and how it comes into `main` is decided on #55 and PR #62.

**Checks.** Linux, 2026-11-25 and 26 (Unity 6000.6.2f1, Vulkan):
compile 0 errors and no warnings, EditMode 306/306, PlayMode 100/100
(all 95 hospital checks), the route benchmark through the whole route
(all 12 checks, 641.4 m). The rebuilt scenes and assets were compared with
the builders before step 4: identical. Windows (Codex, 2026-11-12, before
step 4): EditMode 295/295, PlayMode 100/100, release acceptance 55/55,
and the view benchmark.

## LATCH OS

This branch builds on `alpha-test-9` (ca7e911). See the
[field guide](../../docs/systems/latch-os.md) for all 17 apps, the
optional checkpoint field, screen magnification, controls and tests.
Use the project in this folder for the tablet overhaul.

## Open and run

1. Clone `feature/latch-os` with Git LFS, then add
   `NETRunner92_Hospital/` in Unity Hub with Unity 6000.6.2f1.
2. Open `Assets/NETRunner92/Scenes/MainMenu.unity` and press Play.
   The hospital alone (`Hospital_Exploration.unity`) runs without the
   pause menu and saves, as the tests and benchmarks use it.
3. On Linux the player builds with Vulkan; Windows uses Direct3D 11.

## Studio intro

The game starts with the 30-second Sanhilzon Studio intro instead of
Unity's logo ([#66](https://github.com/AdaM404-dev/NET.runner-92/issues/66)),
then opens the main menu. **Space** skips it. Checks and benchmarks
(`-net92-benchmark`, `-net92-route-benchmark`, `-net92-menu-check`,
`-net92-menu-reload-check`, `-net92-input-check`) and `-net92-skip-intro`
go straight to the menu. If the video fails, or shows no frame within 5
seconds, the menu opens anyway.

## GPU load (#36, round 3)

The game stops the GPU computing what nobody sees ([#36](https://github.com/AdaM404-dev/NET.runner-92/issues/36), item 5, step 1):

- **Pause:** the hospital is no longer rendered behind the pause menu. The
  player camera draws one last frame, which the menu shows dimmed; after
  that no camera renders and the engine draws only the UI (`Menu/Scripts/PausedView.cs`).
- **Intro and main menu:** no camera either. A camera that draws no
  objects still runs HDRP's whole frame at full resolution, which kept
  integrated graphics at full load in the intro (alpha test 6). With no
  camera on, HDRP leaves the UI to the engine; an audio listener plays the
  sound.
- **In the background:** the game pauses while its window is not in focus
  (`runInBackground` off; `NET.runner-92 → Apply player settings` sets it
  without rebuilding the scene). The benchmarks and checks switch running
  in the background back on.
- **Dynamic resolution** runs only below a 100% render scale.
- **Motion vectors** are drawn only when something reads them: TAA, STP,
  motion blur or ambient occlusion (`Core/Scripts/MotionVectorRule.cs`).
  On Windows (Direct3D 11) they are off on Low and Medium. The building
  and grounds use the motion vector mode *Camera Motion Only*, so HDRP
  draws them once while motion vectors are on; with *Force No Motion*,
  which the importer set until 2026-11-29, it drew all 7,040 a second time
  to write zero motion (`MotionVectorModeTests`; South checkpoint +8–10%).
- **No colour pyramid:** HDRP built one every frame for refraction and
  distortion, which no material uses; the player camera now skips both
  (+12–24% on the laptop, pictures unchanged). Shadow maps of point and
  spot lights stop beyond the level's shadow distance, and the pause runs
  at the menu's 30 FPS limit (`FramePacing.LimitFor`).
- **Unused features skipped** (#36 round 4): the player and CCTV cameras
  skip shadowmask, subsurface scattering and transmission. No light is
  Mixed and no material uses them; `SkippedFeaturesTests` fails if new art
  does. The CCTV camera culls near detail beyond 24 m at runtime.
- **Screen-space reflections only on High** (#36 round 5,
  `Core/Scripts/ReflectionRule.cs`): on Medium they cost about a fifth of
  the GPU's power at 60 FPS and showed on no floor in the five benchmark
  views. Low's pipeline has none. There is no menu switch.
- **Baked lighting** ([#79](https://github.com/AdaM404-dev/NET.runner-92/issues/79)):
  the 245 lamps whose light never changes are baked into lightmaps and
  light probes, so only 23 lamps are lit live (17 pulsing, the 4
  residual-power lamps, the lightning and the lift light;
  `Core/Scripts/LightBakeRules.cs`).
  - `World/Editor/HospitalLighting.cs` runs last in the hospital build, and on its own with
    `-executeMethod NetRunner.World.Editor.HospitalLighting.Bake -force-vulkan`
    (HDRP must run). It takes about 1.5 minutes with the GPU lightmapper,
    which needs an OpenCL driver (Arch: `opencl-nvidia`).
  - The importer gives every mesh lightmap UVs.
  - Wide static surfaces are lightmapped; small and thin ones are lit by the probes.
  - The fog's GI dimmer is 0.1 (`FogLights.BakedGiDimmer`): at HDRP's 1 the baked probes filled the rooms with haze.
  - Baked lamps make no glints on glossy floors.
- **Lights in the fog** (step 2): on Medium the point and spot lights no
  longer light the volumetric fog; High keeps them (`Core/Scripts/FogLights.cs`,
  applied by `PreferencesRuntime`). Alpha test 6 measured +10–19% on Medium,
  and screenshots barely change. Fading distant lights out (+2–8% on Low)
  was left out: it turned the far end of long corridors dark (Samuel,
  2026-11-26).

The video is `Assets/NETRunner92/Intro/Sanhilzon_Studio_Intro_1080p60.webm`
(Git LFS): AdaM404's original 4K H.264 MP4 from the school-test release,
transcoded to 1920 × 1080 at 60 FPS in VP8 with Vorbis sound (5 MB),
because Unity on Linux plays only VP8 and the test machine's screen is
1080p. **NET.runner-92 › Intro › Create studio intro scene** builds
`Scenes/StudioIntro.unity`, switches Unity's splash screen off and puts the
intro first in Build Settings, then the menu and the hospital.

## Windows player

Use **NET.runner-92 › Main Menu › Build Windows player** in the editor to
build `../Builds/Phase_11_Frame_Pacing/NETRunner92_Hospital.exe`. Run the
executable with the rest of its build folder beside it.

**Direct3D 12 comparison (#97 step 1).** **NET.runner-92 › Main Menu ›
Build Windows player (Direct3D 11 and 12 comparison)** builds the same
release game into `../Builds/Phase_11_Direct3D12/`. It starts on Direct3D
11 like the normal build, and on Direct3D 12 with `-force-d3d12`. There HDRP
has hardware dynamic resolution, so Low and Medium upscale with STP instead
of plain software scaling, as on Linux. The project itself stays on
Direct3D 11 only. Put `tools/run-api-comparison.bat` next to that build's
exe and double-click it. It runs the view benchmark on Low (with
pictures), Low at 30 FPS and Medium, and the smearing check on Low, each
on both APIs (about 12 minutes), and collects everything in an
`api-comparison` folder for #97.

Press **F4** in the menu or hospital to toggle the performance panel. It
shows the CPU, GPU, RAM, graphics memory capacity, rendering API, quality,
resolution, render scale and live frame statistics. CPU and GPU timings are
shown when Unity's frame timing counters are available. F4 is reserved for
the panel. Existing profiles that assigned F4 get a free default key for
that action.

The main menu uses a 30 FPS software limit and renders no camera. New
profiles and Restore Defaults use the Low preset on integrated graphics
(Intel UHD/Iris, AMD Radeon Graphics; `Core/Scripts/GraphicsHardware.cs`)
and Medium otherwise (Samuel, 2026-11-26, #36). Their gameplay limit is
30 FPS on integrated graphics, so a chip that cannot hold 60 FPS is not kept
at full load, and 60 FPS otherwise (Samuel, 2026-11-28, #36 round 4;
`PreferenceRules.FirstStartFrameLimit`). Existing profiles keep their
saved quality and limit. When VSync is requested, the game uses hardware
sync if the display can match the limit or runs slower, and uses software
pacing otherwise. The F4 panel shows the active limit and VSync interval.

## How the pieces connect

| Piece | Where | Note |
| --- | --- | --- |
| Settings | `Assets/NETRunner/Settings/` | One `Preferences` asset (`Settings/Resources/`), applied by `PreferencesRuntime`, created at start. The player's controller references it; F2 picks the next quality level's preset. |
| Saves | `Assets/NETRunner/Saves/` | `slot-1.json` to `slot-3.json` in the profile folder (`-net92-profile <folder>` to choose one). |
| Menu and run | `Assets/NETRunner/Menu/` | The menu hands the slot to the `RunSession` asset (`Menu/Data/`); `HospitalRun` in the hospital scene takes it. |
| HUD | `Assets/NETRunner/Hud/` | Layout in `Assets/NETRunner92/UI/HospitalHud.uxml`. |
| Rules | `Assets/NETRunner/Core/` | `SignalBreach`, `CannonCycle`, `CheckpointRules`, `PreferenceRules`, `QualityPreset`, `RoomPlan`, with EditMode tests. |

After rebuilding a scene with the hospital's builders, run
**NET.runner-92 › Phase 11 › Install runtime references**: it sets the
references the features need (no component searches the scene at runtime).

## Hospital rendering

See [the detailed Phase 11 optimization and GPU measurements](PERFORMANCE_HU.md)
for the implementation, test setup and results in Hungarian.

The hospital scene uses baked occlusion culling, following [#36](https://github.com/AdaM404-dev/NET.runner-92/issues/36).
Walls and floors can hide geometry behind them. Glass can be hidden but
does not hide other objects. Doors, the lift and the K-7s remain dynamic.
Each of the 108 doorways has an occlusion portal (#99): while its door is
shut the portal is closed and hides the room behind it like a wall; it
opens the moment the door is asked to open, before a leaf moves
(`Core/Scripts/DoorRules.cs`, `SeesThrough`). **NET.runner-92 › Occlusion
portals in the doorways** (`World/Editor/HospitalDoorPortals.cs`) adds
them to the saved scene and bakes again; a full scene build adds them
before its bake.
The built-in Umbra module lets player builds use the baked data.
The hospital player camera also skips HDRP's decal pass because the scene
has no decal projectors.
After changing the imported building geometry, run **NET.runner-92 › Bake
Occlusion Culling** in the editor to regenerate the scene's culling data.
**NET.runner-92 › Build Hospital Exploration Scene** bakes it last as well.

The scene builders follow `main`'s split by feature (#44, taken over in
#55 step 4): `World/Editor/HospitalSceneBuilder` builds the hospital and
calls the builders in `Player/Editor`, `Enemy/Editor`, `Atmosphere/Editor`
and `Hud/Editor`; `Menu/Editor/MainMenuBuilder` builds the menu scene; and
`World/Editor/RuntimeReferencesInstaller` (**Phase 11 › Install runtime
references**) wires the shared assets afterwards. The editor menu items are
unchanged.

In the local Windows comparison (RTX 3060 Ti, Direct3D 11, 1920×1080
offscreen, Medium), both modes used the same development build and camera
positions. P95 is total frame time. The offscreen run returned no GPU
timestamps. The CSVs and screenshots are under `Logs/OcclusionUmbra/`.

| View | Triangles per frame, off → on | P95 frame time, off → on |
| --- | ---: | ---: |
| South checkpoint | 7.86M → 3.07M | 14.60 → 10.01 ms |
| Reception | 4.26M → 0.73M | 10.03 → 6.26 ms |
| Ward | 6.26M → 0.86M | 12.94 → 8.86 ms |

## Checks

- EditMode and PlayMode tests: Unity's Test Runner, or headless with
  `-runTests -testPlatform EditMode|PlayMode`.
  A PlayMode run reads its settings from an empty folder under
  `Logs/Tests/`, never from the player's own profile, which the editor and
  the built game share (`Settings/Tests/PlayMode/FreshProfileForTestRuns.cs`).
  So a profile saved while playing, such as High at 100% render scale,
  cannot fail a test; every run starts on this machine's first-start defaults.
- Run the hospital benchmark from the Windows player with
  `-net92-benchmark -net92-quality Medium -net92-profile <empty folder> -net92-output <csv>`.
  It loads the hospital from the menu, applies the selected quality, then
  measures five viewpoints with VSync and the FPS limit off, or at a
  limit with `-net92-frame-limit 30` (#36 round 4). The first CSV
  line identifies the GPU, graphics API, output resolution, quality,
  render mode, switches and `limit:`. The last column, `GpuBusyPct`, is
  the share of the measured time the GPU spent drawing (GPU time ÷ wall
  time, `Core/Scripts/GpuLoad.cs`): about 100% without a limit, and at a
  limit the load Task Manager's Processes tab would show for the game.
  `CpuMainMs` and `CpuRenderMs` follow: the processor's average active
  work per frame on Unity's main and render threads, without the time
  spent waiting for the limit, VSync or the other thread. Offscreen mode renders into a texture when the window does not
  render. An unavailable GPU timing or rendering counter is reported as `-1`.
- The smearing check, `-net92-turn-check -net92-quality Low -net92-profile <empty folder> -net92-output <folder>`,
  turns the camera into each of the benchmark's five views and saves the
  frame that arrives while turning and the frame at the same heading after
  standing still; where they differ, the turn smeared the picture
  (`Diagnostics/Scripts/TurnCapture.cs`).
- The view benchmark can switch features off for one run with
  `-net92-without distant-lights,fill-lights,glass,particles,ssr` (every name is
  in `Core/Scripts/RenderFeatureList.cs`; `ssr` is the screen-space
  reflections of Medium and High) and choose the upscaler with
  `-net92-upscaler fsr1|catmull-rom`. The CSV's first line then ends with
  `without: …; upscaler: …`. Since the bake (#79) the fill lights are baked,
  so `fill-lights` no longer changes the frame. `tools/run-benchmarks.bat`
  measures Low, Medium and High, then Low at 30 FPS and Medium at 60 FPS,
  then Medium and High without `ssr` (seven runs, about 11 minutes), and
  ships in the alpha zip. A last row, `Paused`,
  measures the pause menu's frozen frame (every frame, as no camera renders).
- The route benchmark, `-net92-route-benchmark -net92-output <folder>`
  (since #96 also in the release build, which it takes from the menu into
  the hospital itself): walks from the south gate up the stairs to L4 and
  back and writes `route_performance.csv` (per segment),
  `route_frames.csv`, `route_audio.csv` and `route_checks.txt`. The K-7s
  keep patrolling but ignore the walker, so the run measures the walk, not
  combat (Samuel, 2026-11-26). For hitches (#96) each segment also has
  `MaxFrameMs`, `FramesOver33.3Ms` (the 30 FPS target),
  `GcCollections` (garbage collections that finished) and
  `HeapRiseKBPerFrame` (how much the managed heap rose per frame, roughly
  what the game allocated), and each frame in `route_frames.csv` has
  `HeapRiseKB` and `Gc` (1 when a collection finished in that frame).
  `tools/run-benchmarks.bat` runs it on Low as its eighth run.
- In a built player: `-net92-menu-check -net92-profile <empty folder>`
  (menu, settings, saves) and, in a build that starts in the hospital,
  `-net92-input-check -net92-output <file>` (movement, doors, LATCH-07,
  terminal, CCTV, HUD). The input check needs the window to keep focus.

## Linux validation

Run the archive itself with Unity `6000.6.2f1` from a Linux desktop session
with Vulkan support. Set `UNITY_EDITOR` to the Linux Unity executable,
close the editor, and run the following from this directory.

```bash
project="$(realpath NETRunner92_Hospital)"
logs="$project/Logs/Step55-Linux"
mkdir -p "$logs"
"$UNITY_EDITOR" -batchmode -quit -nographics -projectPath "$project" -logFile "$logs/Compile.log"
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$project" \
  -runTests -testPlatform EditMode -testResults "$logs/EditMode.xml" -logFile "$logs/EditMode.log"
"$UNITY_EDITOR" -batchmode -force-vulkan -projectPath "$project" \
  -runTests -testPlatform PlayMode -testResults "$logs/PlayMode.xml" -logFile "$logs/PlayMode.log"
```

The PlayMode suite includes `HospitalChecksTests`. Its detailed report is
`NETRunner92_Hospital/Logs/hospital-checks/playmode_checks.txt`. Use
the full suite's exit status and XML to record the result for this version.

With Linux Build Support installed, also build the two enabled scenes and
run the benchmark with a fresh profile.

```bash
build="$logs/Build/NETRunner92_Hospital.x86_64"
mkdir -p "$(dirname "$build")"
"$UNITY_EDITOR" -batchmode -quit -force-vulkan -projectPath "$project" \
  -buildTarget Linux64 -buildLinux64Player "$build" -logFile "$logs/BuildLinux.log"
"$build" -net92-benchmark -net92-quality Medium -net92-profile "$logs/benchmark-profile" \
  -net92-output "$logs/benchmark.csv" -logFile "$logs/Benchmark.log"
```

## Open points

- The menu music `Menu/Deep Atmospheric Pads.mp3` has no source or licence note yet.
- The input check and the menu acceptance run need a focused Windows
  player. After step 4 they were compiled and read on Linux but not run;
  run them on Windows before a release.
- The input check starts only in a build that starts in the hospital. The
  release build starts in the main menu, where it finds no player (the view
  and, since #96, the route benchmark load the hospital themselves).
- The merge into `main` waits for Samuel's decision on #55 and PR #62.
