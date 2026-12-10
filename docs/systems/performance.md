# Performance

## Purpose

What makes the hospital expensive to draw, how to measure it, and the plan
to reach the targets of [#36](https://github.com/AdaM404-dev/NET.runner-92/issues/36), set by Samuel on 2026-11-10
after the first measurements:

- **30 FPS at 1920×1080 on Low on the Windows test machine** (Intel UHD
  Graphics 630, integrated): the minimum hardware we support, and the
  goal of the optimizations.
- **60 FPS at 1920×1080 on Medium on a separate graphics card**: already
  met (RTX 4050 laptop: 119–179 FPS); it must not get worse.

## Status

2026-11-10: measured. Alpha test 1 lagged on the test machine; alpha test
2 added quality levels ([[systems/quality-settings]]); alpha test 3 is the
measurement build, and its results are below ([#38](https://github.com/AdaM404-dev/NET.runner-92/issues/38)).
The test machine has integrated Intel graphics (8–14 FPS); Samuel's laptop
with an RTX 4050 already runs Medium at 119–179 FPS. The first target (60
FPS on Medium on the test machine) was replaced by the two above. The
optimizations come after #31 PR B (decided on #36), which is done.

2026-11-11: round 1 of the optimizations started (Plan below). The
benchmark can now switch single features off (`-net92-without`), the
route walks the whole way again, and the laptop's breakdown is under
Results; the test machine follows with alpha test 4.

2026-11-26: alpha test 5 is the Phase 11 game (`Northline/SignalBreach_Phase11/`),
measured on the test machine ([#69](https://github.com/AdaM404-dev/NET.runner-92/issues/69)).
On Low, four of the five views average 36–43 FPS; the South checkpoint is
at 27.6 FPS. Details under Results and on
[#36](https://github.com/AdaM404-dev/NET.runner-92/issues/36#issuecomment-7185936806).

2026-11-28: alpha test 8 ([#86](https://github.com/AdaM404-dev/NET.runner-92/issues/86))
meets the Low target on the test machine. Every view on Low averages
38.7–59.1 FPS, and the slowest P95 frame is 26.5 ms, under the 33.3 ms of
30 FPS. Details under Results.

2026-11-29: round 4 targets the **GPU load while playing**, which sat near
100% on integrated and dedicated graphics. The load is roughly GPU time per
frame × FPS, and a card below the frame limit is always at 100%. So new
profiles start at 30 FPS on integrated graphics, the benchmark can hold a
limit and report the load, and the player camera skips three unused HDRP
features. On the laptop a limit cuts the card's power from about 50–55 W
to 7–12 W. Details under Results.

2026-11-29, later: round 4 is merged (PR #89). Samuel found the load under
50% at the 60 FPS limit. Round 5 measured each remaining feature at that
limit: screen-space reflections cost about a fifth of the power on Medium
and showed on no floor, so the player camera now draws them on High only.

2026-11-30: occlusion portals in the 108 doorways (#99): a shut door now
hides the room behind it. On the laptop the gain is at the South
checkpoint, the slowest view (+31% on Low), where the shut entrance doors
now hide the ground floor. The indoor views were already well culled.
Details under Results.

2026-11-30: #97 step 1, a Windows build that can run on **Direct3D 12**.
On Direct3D 11 HDRP has no hardware dynamic resolution, so the Windows
players get plain software scaling on Low and Medium instead of STP. The
comparison build (Phase 11 `HospitalWindowsBuilds.MainMenuWithDirect3D12`,
see [[architecture/tooling]]) carries both APIs. `tools/run-api-comparison.bat`
measures the same views on each, with pictures and the smearing check.
Waiting for a run on the test machine; Samuel decides step 2 (switching
Windows to Direct3D 12) on #97 after that.

2026-11-30: #96 step 1, measuring **hitches**. The route benchmark now
starts from the release build and reports long frames and garbage
collections, and `run-benchmarks.bat` runs it as its eighth run. On the
laptop there are no hitches (longest frame 11.6 ms). Each collection costs
a 6–8 ms frame, and the first arrival on L4 costs about a second of 6–12 ms
frames on the processor. Details under Results.

2026-12-10: alpha test 9 on the test machine (run by 2026-12-02). On
Direct3D 11, Low averages 46.9–64.6 FPS and its slowest P95 frame is 21.9
ms (alpha test 8: 38.7–59.1 FPS, 26.5 ms). Medium is up 35–57%, mostly
because screen-space reflections left it. The route on Low has no hitch:
the longest frame is 27.3 ms, and none is over 33.3 ms (#96). Direct3D 12
is 30–41% slower on the UHD 630 but much sharper, because only it has STP.
Low still stays under 33.3 ms on it (#97). Samuel decided the same day:
Windows stays on Direct3D 11, and #96 and #97 are closed with nothing to
change. Details under Results.

## What the scene contains

Counted in `Assets/NETRunner92/Scenes/Hospital_Exploration.unity` on
2026-11-10 (scene YAML and settings files):

| What | Value | Why it matters |
| --- | --- | --- |
| Mesh renderers | 7,270 | each is at least one draw call; draw calls cost CPU time every frame |
| Objects marked static | 0 of 9,706; **since 2026-11-11, 7,040** for occlusion culling only (6,837 occluders, 203 see-through occludees) | baked occlusion culling since round 1 ([[systems/level-hospital]]); still no static batching or baked lighting |
| LOD groups on the hospital | 0 | distant rooms are drawn in full detail; Northline measured about 8 million triangles per frame at the entrance |
| Lights | 268, all real-time: 249 point, 17 spot, 2 directional | only 5 cast shadows; nothing is baked; lights also feed the volumetric fog |
| Reflection probes | 0 | |
| Unity 6 GPU Resident Drawer | off | made for scenes with many renderers |
| Live CCTV cameras | rendered only when due (`SecurityCctv`) | already throttled |
| Frame timing stats | **on since alpha test 3** | builds can report CPU and GPU time per frame |

Northline's own numbers (RTX 3060 Ti, 1080p, before the doors, lift,
K-7s and CCTV were added) are in
[performance report](../../Northline/Documentation/performance_report.md).

## How to measure

The game has two benchmark modes built in, from the Northline project
(`Assets/NETRunner/Diagnostics/Scripts/PerformanceCapture.cs`,
`RoutePerformanceCapture.cs`). They run only when the game is started with
their launch option, then quit.

| Option | Does | Writes |
| --- | --- | --- |
| `-net92-benchmark` | 5 fixed views (south checkpoint, reception, ward, surgery, research); 4.5 s each after a warm-up | one CSV: graphics card, resolution and quality level in the first line, then per view: samples, average FPS, P95 frame ms, P95 GPU ms, draw calls, triangles, GPU load (`GpuBusyPct`), and the processor's average work per frame on the main and render threads (`CpuMainMs`, `CpuRenderMs`) |
| `-net92-turn-check` | the smearing check: in each of the 5 views, turns the camera into the view (60° at 120°/s, 2° a frame at a 60 FPS limit) and saves the frame that arrives while turning, then the frame at the same heading after 2 s standing still. Since 2026-11-29 (`TurnCapture`) | `<view>-turning.png` and `<view>-still.png` in the `-net92-output` folder |
| `-net92-route-benchmark` | walks the whole route from the forecourt to level 4 and back (about 3 minutes). Since #96 (2026-11-30) it also starts from the release build's menu, loading the hospital itself, and reports hitches | a folder with `route_performance.csv` (per segment; since #96 also `MaxFrameMs`, `FramesOver33.3Ms`, `GcCollections` and `HeapRiseKBPerFrame` at the end), `route_frames.csv` (every frame; since #96 also `HeapRiseKB` and `Gc`, 1 when a garbage collection finished in that frame), `route_audio.csv`, `route_checks.txt` |
| `-net92-output <path>` | where to write (a file for the views, a folder for the route) | default: Unity's `persistentDataPath` |
| `-net92-quality Low\|Medium\|High` | quality level for this run only, not saved ([[systems/quality-settings]]) | |
| `-net92-without <names>` | switches rendering features off for this run only, so the run's frame times show what they cost; names separated by commas (below). Since 2026-11-11 | the CSV's first line says which, after `without:` |

The features `-net92-without` can switch off (`RenderFeatureSwitch`, names
in `Core/Scripts/RenderFeatureList.cs`):

| Name | Switches off | So the run shows |
| --- | --- | --- |
| `occlusion-culling` | the camera's use of the baked occlusion data | what occlusion culling saves |
| `volumetric-fog` | the volumetric fog (HDRP frame setting *Volumetrics*), and with it every light shining into it | the fog's whole cost |
| `fog-lights` | the point and spot lights' part of the fog; the fog and the moonlight in it stay | what 266 lights in the fog cost |
| `shadows` | every shadow map | the shadows' cost |
| `ambient-occlusion` | screen-space ambient occlusion | its cost |
| `distant-lights` | point and spot lights more than 25 m from the camera (their fade distance) | what a light fade distance would save |
| `transparent-objects` | everything see-through: glass, rain, dust, steam | their cost |
| `decals` | decals, and the depth pass HDRP draws first for every surface that can receive one; the hospital has no decal projectors | what that depth pass costs |

**On Windows, the easy way:** `run-benchmarks.bat` (source:
`tools/benchmark/run-benchmarks.bat`, shipped in the alpha zips from
alpha test 3). Put it next to `NET.runner-92.exe` and double-click it. It
runs the views on Low, Medium and High, then the views on Low once for
each feature above switched off, then the route on Low, and writes
everything into a `benchmark` folder (`views-low.csv`,
`views-low-without-shadows.csv`, …, `route-low/`), plus `system.txt` with
the processor, graphics card, driver and memory, and nothing that names
the computer or its user. About 15 minutes; do not touch the mouse or
keyboard. (Alpha test 3's version ran only the views and the route on
Medium, about 6 minutes.)

**On Linux:** `tools/benchmark/run-benchmarks.sh [game folder] [output
folder]` runs the same sequence on the Linux build (`bin/unity-build
linux`; defaults `Builds/Linux` and `Builds/Linux/benchmark`), with the
same file names, plus each run's log in `logs/`. Switch the desktop's
screensaver and screen lock off for the run (on Omarchy: stay awake):
the route takes about 4 minutes without a key press, and a screensaver
that takes the screen stalls the game. A stall shows as one long frame in
the results; the route counts at most 0.1 s of each frame towards a leg's
time limit, so a stall is not taken for the walker being stuck (until
2026-11-11 it was: three laptop runs failed that way).

Notes:

- "P95" is the 95th percentile: 95% of frames were faster. It shows
  stutter that an average hides. 16.67 ms is 60 FPS. It is the nearest
  rank: of n frames sorted by time, the ceil(n × 0.95)-th (P99 likewise).
  A column with no measurements shows -1. Both are `SampleStatistics` in
  `Core` since #45.
- The draw-call column has stayed empty in release builds (Northline saw
  the same); triangles and GPU time are recorded.
- `CpuMainMs` and `CpuRenderMs` (since 2026-11-29) are Unity's frame
  timing counters `cpuMainThreadFrameTime` and `cpuRenderThreadFrameTime`,
  averaged per view: active work only, without waiting for the frame
  limit, VSync, Present or the other thread. So they mean the same with
  and without a limit. Triangles count every pass that draws geometry
  (depth, GBuffer, motion vectors, shadows), not only what is on screen.
- The benchmark turns VSync off and does not cap the frame rate.

## Plan (#36)

1. Measurement build, alpha test 3, and the CSVs from the test machine
   and Samuel's Linux laptop. Done.
2. #31 PR B. Done.
3. One PR per lever, each with before and after CSVs:
   - **Round 1 (Samuel, 2026-11-11):** baked occlusion culling (static
     flags on the building geometry), plus the `-net92-without` runs, so
     one run on the test machine shows what each fixed cost costs there.
     Measured on Samuel's laptop now, on the test machine later (alpha
     test 4).
   - Round 2: the fixed costs, chosen by that breakdown: light fade
     distances, fewer lights in the volumetric fog, cheaper shadows.
   - GPU Resident Drawer and GPU occlusion culling (Unity 6), only if baked
     occlusion falls short; it ignores the 34 m detail-layer distance.
   - simpler distant geometry (mesh LOD)
4. Retune the quality levels; alpha test 4.
5. **Round 3, the GPU load in the Phase 11 game (Samuel, 2026-11-26; #36,
   item 5).** The GPU sat near 100% with little VRAM in use on the test
   machine and on a stronger Windows machine: it is busy computing, not
   short of memory. So the round stops computing what nobody sees, then
   stores ("bakes") what doesn't change.
   - Step 1 (`perf/phase11-idle-gpu`): the pause menu shows a frozen frame
     instead of rendering the hospital; the game pauses in the background;
     dynamic resolution only below 100%; motion vectors only for TAA, STP,
     motion blur or ambient occlusion; the `-net92-without` and
     `-net92-upscaler` switches in Phase 11, and a ten-run
     `run-benchmarks.bat` for alpha test 6.
   - Then: light fade per preset, fewer lights in the fog, cached shadows;
     cheaper transparent effects; FSR 1; Adaptive Probe Volumes with the 49
     fill lights baked. Lightmaps get their own decision later.
   - Details and order: #36, "What will change", item 5.
   - **After alpha test 7 (2026-11-26):** Low averages 33–47 FPS. Next
     candidates, waiting for Samuel:
     - the 49 fill lights on Low (+10–15% indoors), switched off on Low or
       baked into light probes;
     - cached shadows on Medium (shadows cost 4–7 ms there);
     - a cheaper glass on Low (1–2 ms, AdaM404's material).
   - **The final optimized release (alpha test 8, Samuel 2026-11-26):**
     - Part A (`perf/phase11-free-cuts`): no colour pyramid (no material
       refracts or distorts; +12–24% on the laptop on every level, pictures
       identical within run-to-run noise); shadow maps only within the shadow
       distance; the pause at the menu's 30 FPS.
     - Part B (`perf/phase11-baked-lighting`): the full bake of the 245
       static lamps into lightmaps and light probes (#79). 23 lamps stay
       live; the fog's GI dimmer is 0.1. On the laptop after Part A: Low
       +4–12%, Medium +16–30%, High +23–47%. Glass unchanged.
     - Merged 2026-11-26 by Samuel (PRs #78, #80, #81). Alpha test 8 is
       built from `main` at `476d8d9`; `run-benchmarks.bat` is down to Low,
       Medium and High, and the release notes ask testers to look for
       lighting faults (leaks, blotches, seams).
     - **Alpha test 8 on the test machine (2026-11-27, #86):** the Low
       target is met in every view, the P95 frame included (Results).
       Whether #36 is done is Samuel's call.
   - **After alpha test 6 (2026-11-26):** step 2 next: the lights out of
     the fog on Medium. Dropped:
     cheaper particles (they cost nothing measurable) and FSR 1 on Low (it
     costs 5–12 ms). Baking the fill lights alone gains little; the glass
     needs a clean re-run. UI-only screens (pause, intro, main menu) no
     longer use a camera at all (`perf/phase11-ui-only-frames`).
   - Step 2 (`perf/phase11-light-fade`, for alpha test 7, Samuel
     2026-11-26): on Medium the point and spot lights leave the fog
     (`FogLights`). New profiles start on Low on integrated graphics, on
     Medium otherwise (`GraphicsHardware`). No light fade: screenshots
     showed it turned the far end of long corridors dark.
6. **Round 4, the GPU load while playing (Samuel, 2026-11-28; #36).** The
   goal is a lower load, not only more FPS. Branch `perf/phase11-gpu-usage`:
   - The view benchmark holds a limit with `-net92-frame-limit <n>` and
     writes `GpuBusyPct` (GPU time ÷ wall time, `Core/Scripts/GpuLoad.cs`);
     `-net92-without ssr` measures screen-space reflections.
     `run-benchmarks.bat` has seven runs for alpha test 9.
   - New profiles and Restore defaults start at 30 FPS on integrated
     graphics, 60 otherwise. Saved profiles keep their limit.
   - The player camera and the CCTV camera skip shadowmask, subsurface
     scattering and transmission: no light is Mixed and no material uses
     them (`SkippedFeaturesTests` guards this). The CCTV camera now really
     culls near detail beyond 24 m; Unity never saved the builder's setting.
   - Screen-space reflections on Medium: Samuel decides after alpha test 9.
     (He decided earlier, after round 5's measurement: item 7.)
   - Not in this round: a lower render scale, forward rendering, mesh LOD
     at the South checkpoint, Direct3D 12.
   - Merged 2026-11-29 (PR #89). Samuel then found the load under 50% at
     the 60 FPS limit, and higher again above it.
7. **Round 5, what each feature costs at the 60 FPS limit (Samuel,
   2026-11-29; #36).** One run per feature on Medium at 60 FPS, measured
   by the card's power, because at a limit the busy percentage stays near a
   third whatever the frame costs. Branch `perf/phase11-medium-without-ssr`:
   - Screen-space reflections only on High (`Core/Scripts/ReflectionRule.cs`,
     applied in `PreferencesRuntime.ApplyToCamera`). No menu switch: on
     Medium they changed nothing visible.
   - Fog stays: its saving is close to the noise, and it is the hospital's
     look. Ambient occlusion was already off on Medium.
   - Merged 2026-11-29 (PR #90).
8. **Next, after alpha test 9 (research, 2026-11-29; comment on #36).**
   Techniques similar games use, checked against our measurements (GPU
   bound, processor 1.3–3.6 ms, the South checkpoint slowest, doors
   dynamic, Windows on Direct3D 11). Each is a proposed decision issue:
   - #99 occlusion portals in the doorways, so shut doors hide the rooms
     behind them;
   - #98 Mesh LOD (Unity 6.2+) for the exterior, South checkpoint first;
   - #97 Windows on Direct3D 12, for STP instead of software scaling;
   - #96 hitches: shader warm-up (PSO tracing) and per-frame allocations,
     only if alpha test 9 shows them;
   - #100 unused HDRP features off in the three quality assets (build
     size, not FPS).
   - **After alpha test 9 (2026-12-10):** #99 shows on the test machine
     too (South checkpoint +21% on Low). #96 found no hitch, so by its own
     rule there is nothing to fix. #97: Direct3D 12 is sharper but 30–41%
     slower, so step 2's condition ("at least as fast and sharper") is not
     met. Samuel decided (2026-12-10): Windows stays on Direct3D 11, and
     hitches need no fix; #96 and #97 are closed as not planned. #98 and
     #100 are still proposed.
   - Not proposed: cheaper fog (already Low quality, 0.25 budget, Gaussian
     denoising; its cost is near the noise), the GPU Resident Drawer and
     GPU occlusion culling of item 3 (they save processor time, which is
     not the limit), mipmap streaming (video memory is not short), light
     priority systems (only 23 real-time lamps are left).

## Results

### Alpha test 9 (Phase 11), Windows test machine (run by 2026-12-02, recorded 2026-12-10)

Intel UHD Graphics 630 (driver 31.0.101.2135), Core i5-10500, 16 GB,
1920×1080 in a window. The release `alpha-test-9`, built from `main` at
`ca7e911`. Since alpha test 8 it has the occlusion portals (#99), the
static meshes on camera motion only (PR #93), screen-space reflections on
High only (PR #90) and the three skipped camera features (PR #89). Samuel
uploaded the eight runs of `run-benchmarks.bat` and the eight of
`run-api-comparison.bat`, CSVs and pictures. They are not in the
repository.

**The five views** (Direct3D 11, no limit):

| View | Low (alpha test 8) | P95 frame on Low (alpha test 8) | Medium (alpha test 8) | High (alpha test 8) | High without SSR |
| --- | --- | --- | --- | --- | --- |
| South checkpoint | 46.9 FPS (38.7) | 21.9 ms (26.5) | 29.4 FPS (21.1) | 11.1 FPS (9.3) | 13.8 FPS |
| Reception | 64.6 FPS (58.9) | 16.1 ms (17.6) | 38.7 FPS (24.6) | 13.1 FPS (11.9) | 17.6 FPS |
| Ward | 58.8 FPS (53.5) | 17.7 ms (19.6) | 35.5 FPS (26.1) | 12.8 FPS (11.5) | 16.1 FPS |
| Surgery | 63.9 FPS (59.1) | 16.2 ms (17.5) | 38.1 FPS (28.3) | 13.6 FPS (12.4) | 17.1 FPS |
| Research | 64.2 FPS (57.2) | 16.2 ms (18.0) | 36.8 FPS (25.8) | 12.2 FPS (10.9) | 16.4 FPS |

- **Against alpha test 8:** Low +8–21%, Medium +35–57%, High +10–19%.
  The South checkpoint gains most on Low and High (+21%, +19%). That is
  the occlusion portals, as on the laptop (+31% on Low there).
- **Medium gains most** because it no longer draws screen-space
  reflections (PR #90). Its run without them matches the normal run
  within 0.1 FPS, so they really are off. The South checkpoint stays just
  under 30 FPS on Medium (29.4); Medium is not a target on this machine.
- **Screen-space reflections cost High 20–26% of its frame here:**
  without them High is +24–34% faster. High stays at 11–14 FPS.
- **Still limited by the GPU:** the P95 GPU time is within 0.6 ms of the
  P95 frame in every view and level. The first processor figures from this machine,
  on Low: main thread 3.8–5.3 ms, render thread 3.9–6.6 ms, at most a
  fifth of the 33.3 ms of 30 FPS.
- **Low at 30 FPS**, the start setting on integrated graphics since PR
  #89: every view holds 30.0 FPS, and the GPU is busy 69–75% of the time
  (97–98% without a limit). The pause at 30 FPS: 4%.
- **Medium at 60 FPS** is the same as Medium without a limit (29.7–38.6
  FPS): this GPU never reaches 60 on Medium.

**The route, for hitches (#96):** run 8, Low, no limit. 641.2 m, 12,098
frames, 185 s of walking, all 12 route checks passed.

| | Test machine | Laptop (2026-11-30) |
| --- | --- | --- |
| Average FPS | 65.4 | 419 |
| P95 / P99 / longest frame | 17.3 / 18.4 / 27.3 ms | 3.34 / 3.96 / 11.57 ms |
| Frames over 33.3 ms (30 FPS) | 0 | 0 |
| Garbage collections that finished | 2 | 13 |
| Managed heap rise | 0.84 KB per frame | 0.87 KB per frame |

- **No hitch.** No frame missed the 30 FPS budget, and the P99 is only
  1.2 ms above the P95, so there is no tail of long frames. 15% of the
  frames are over 16.7 ms, but they are the normal frames of the heavier
  segments (the South forecourt averages 54 FPS), not spikes.
- **The longest frame, 27.3 ms, is on the L4 research approach**, where
  the laptop showed the first-use second. Here it stays inside the 33.3 ms
  frame of the game's 30 FPS limit.
- **The two collections** fall on the L1→L2 stair (its longest frame
  16.5 ms) and the L4→L3 stair (21.5 ms). The heap rises as fast per
  frame as on the laptop; fewer frames mean fewer collections.
- **What it means for #96:** by its own rule ("if nothing shows up, this
  issue is closed as not needed") there is nothing to fix on Direct3D 11.
  The route was not run on Direct3D 12, where #96 expects more first-use
  stutter. Closed as not needed (Samuel, 2026-12-10).

**Direct3D 11 against 12 (#97):** `run-api-comparison.bat`, the same
player on each API, back to back.

| View | Low, D3D11 → D3D12 | P95 frame on Low, D3D12 | Medium, D3D11 → D3D12 | Triangles on Low, D3D11 → D3D12 |
| --- | --- | --- | --- | --- |
| South checkpoint | 47.7 → 33.4 FPS (−30%) | 30.5 ms | 29.6 → 19.1 FPS (−35%) | 0.54 → 0.54 M |
| Reception | 63.6 → 41.4 FPS (−35%) | 25.0 ms | 38.7 → 23.6 FPS (−39%) | 0.17 → 0.24 M |
| Ward | 59.2 → 38.3 FPS (−35%) | 26.7 ms | 35.6 → 22.1 FPS (−38%) | 0.18 → 0.26 M |
| Surgery | 64.6 → 42.0 FPS (−35%) | 24.4 ms | 37.9 → 23.5 FPS (−38%) | 0.13 → 0.16 M |
| Research | 64.7 → 40.5 FPS (−37%) | 25.3 ms | 37.0 → 21.9 FPS (−41%) | 0.01 → 0.01 M |

- **Direct3D 12 is 30–41% slower**, all of it on the GPU (P95 GPU time
  24–30 ms against 16–21 ms on Low). This includes STP, which only runs
  on Direct3D 12; this run cannot tell the API's share from STP's.
- **Low on Direct3D 12 still holds 30 FPS.** Its slowest P95 frame is
  30.5 ms at the South checkpoint, 2.8 ms under the budget. At the 30 FPS
  limit both APIs hold 30.0 FPS, with the GPU busy 63–82% on Direct3D 12
  and 69–74% on Direct3D 11.
- **The extra triangles** in three views are the motion vector pass that
  STP needs, not Direct3D 12 as such. The counts match High on Direct3D 11,
  where ambient occlusion turns motion vectors on, and the laptop's
  Vulkan Low (0.24, 0.25, 0.16 M). Which moving objects that pass draws
  was not checked.
- **Processor:** render thread 3.3–3.8 ms on Direct3D 12 against 4.0–6.6
  ms; main thread 6.2–7.3 ms against 4.2–5.8 ms. Neither is near a limit.
- **The pictures (Low) are much sharper on Direct3D 12.** Small print is
  readable there: "MEDICAL RESEARCH FACILITY · EST. 2087" at the South
  checkpoint, "COLD STORAGE" and "04 / CHECKPOINT A" in Research. On
  Direct3D 11 the same print is a smear and edges are blocky. Edge
  strength (standard deviation of the Laplacian of the grey picture) is
  5.3–5.7× higher on Direct3D 12 in all five views.
- **While turning** (`-net92-turn-check`, mean difference between the
  turning and the still frame, ImageMagick MAE): 0.45–0.55% on Direct3D
  12, with 0.02–0.07% of pixels more than 25% off. That is the laptop's
  Vulkan Low after PR #93 (0.50–0.66% outside Research). No double image; small print gets
  noisy while turning, as on Linux. Direct3D 11 differs by 0.00–0.27%,
  because software scaling keeps no history: it is as blurry turning as
  standing. A turning frame on Direct3D 12 is still clearer than a still
  frame on Direct3D 11. All 20 turn pictures and the South checkpoint
  pair were looked at.
- **What it means for #97 step 2:** its condition is "at least as fast on
  the UHD 630 and looks sharper". Sharper, yes; as fast, no. By that rule
  Windows stays on Direct3D 11, and Samuel decided so (2026-12-10); #97
  is closed. The comparison build and `run-api-comparison.bat` stay for
  later measurements.

**Not reported yet:** the walk through doors (V-18), the preset that
Restore defaults picks, and whether the game stays running after Exit
(#67).

### Occlusion portals in the doorways, Samuel's laptop (2026-11-30, [#99](https://github.com/AdaM404-dev/NET.runner-92/issues/99))

The doors move, so the occlusion bake had left every doorway as a hole, and
the cameras drew the rooms behind shut doors. Each of the 108 doorways now
has an occlusion portal. It is closed while its door is shut and opens the
moment the door is asked to open ([[systems/doors-and-interaction]]).

**Setup.** RTX 4050 laptop, Linux, Vulkan, the view benchmark with no
limit. "Before" is the same code with the scene as it was. Both are
release builds, run back to back with before and after alternating per
level. The game ran at **2560×1440 in a window** on the external monitor,
not at the 1920×1080 fullscreen of earlier laptop rounds. These numbers
compare with each other, not with the tables below. The release player
reports no draw call count (−1).

| View | Triangles | Low | Medium | High |
| --- | --- | --- | --- | --- |
| South checkpoint | 0.97 → 0.54 M | +31.0% (277 → 363 FPS) | +12.1% | +7.6% |
| Reception | 0.25 → 0.24 M | −0.1% | −0.1% | +1.1% |
| Ward | 0.26 → 0.25 M | −3.2% | −1.3% | −0.8% |
| Surgery | 0.16 → 0.16 M | −0.8% | −1.3% | −1.3% |
| Research | 0.05 → 0.01 M | +4.3% | +5.3% | +3.0% |

- **The gain is outdoors, not where #99 expected it.** From the South
  checkpoint the camera looked through the entrance doorways into the
  ground floor. The shut doors now hide it, so the slowest view draws 44%
  fewer triangles. The four indoor views look along corridors. The bake
  already hid what lies behind their side doors, so they change by a few
  thousand triangles, and their FPS changes are within the noise (−3% to
  +1%). Rooms beside a route or the K-7s' paths may gain more; the route
  benchmark was not run.
- **Occlusion culling as a whole** (the same build with
  `-net92-without occlusion-culling`, Low) now cuts the triangles from
  2.61 to 0.54 M at the South checkpoint, and from 0.75 to 0.01 M in
  Research.
- **A bug the first run caught.** In the first "after" run the research
  barrier was missing from the Research view, and the corridor behind it
  showed through. Its six shut leaves stand 12–26 cm behind the frame's
  centre, so from the Research side they were behind their own closed
  portal. Door leaves are now never occlusion-culled
  (`allowOcclusionWhenDynamic` off, 181 leaves). A PlayMode test that
  failed on the first version keeps it so. The numbers above are from
  the fixed build. The first run's South checkpoint gain was the same
  (+35%, +14%, +9%).
- **Screenshots** (Medium, the five views): 0.01–0.09% of the pixels differ
  by more than 10%: rain, dust and the barrier's outline. No room or door
  is missing.

### Hitches on the route, Samuel's laptop (2026-11-30, [#96](https://github.com/AdaM404-dev/NET.runner-92/issues/96))

**Setup.** A Linux release build of `perf/phase11-hitch-measure`, started
like the release: the intro and the menu first, then the route benchmark
loads the hospital itself. Low, no limit, RTX 4050 laptop, Vulkan, 2560×1440
in a window. One run: 640.8 m, 77,479 frames, 185 s of walking, all 12
route checks passed.

| | Value |
| --- | --- |
| Average FPS / median frame | 419 FPS / 2.29 ms |
| P95 / P99 / longest frame | 3.34 / 3.96 / 11.57 ms |
| Frames over 16.7 ms (60 FPS) / over 33.3 ms (30 FPS) | 0 / 0 |
| Garbage collections that finished | 13, one every 14 s |
| Managed heap rise | 0.87 KB per frame, about 360 KB/s; it rose in 16,103 of 77,479 frames |

- **No hitch on this machine.** No frame missed even the 60 FPS budget.
- **Each garbage collection costs one frame of 5.7–7.6 ms**, about 3× the
  median frame. Incremental GC is on, so this is the last step of each
  collection. 13 frames out of 77,479 here. On the test machine's slower
  processor the same work takes longer, but at 30 FPS the frame budget is
  33.3 ms.
- **The first arrival on L4 costs about a second of slow frames**, and they
  are the route's ten longest (6–11.6 ms, 89 frames over 6 ms, at
  t = 72–78 s on the L3→L4 stair). The processor's main thread rises to
  4–9 ms while the GPU stays at 1.6 ms, and the walk back down shows one
  such frame. No script does work on reaching L4 (`StairAccess` only
  records the highest floor). That pattern fits the "first use" cause in
  #96: L4's research area seen for the first time, so its shaders and
  pipeline states are prepared then. Only the Profiler can tell for sure.
- **What it means for the decision (#96 step 2):** on this laptop nothing
  needs fixing. On the test machine the alpha test's eighth run will show
  whether the first-use second on L4 or the collections cross 33.3 ms there.

### Smearing while turning, Samuel's laptop (2026-11-29)

`-net92-turn-check` (`Diagnostics/Scripts/TurnCapture.cs`) on two Linux
players of `main` at `5e23da8` plus the check: *after* as merged (Camera
Motion Only), *before* with the scene's 7,040 static meshes set back to
Force No Motion for this build only. RTX 4050, Vulkan, 1920×1080
fullscreen, two rounds each; the rounds agree within 0.1 points. Figures
are the mean difference between the turning frame and the still frame at
the same heading (ImageMagick MAE, % of full scale), the mean of both
rounds:

| View | Low before | Low after | High before | High after |
| --- | --- | --- | --- | --- |
| South checkpoint | 0.59% | 0.50% | 0.80% | 0.41% |
| Reception | 0.85% | 0.66% | 1.00% | 0.52% |
| Ward | 0.63% | 0.56% | 0.93% | 0.30% |
| Surgery | 0.59% | 0.52% | 0.87% | 0.29% |
| Research | 2.17% | 2.15% | 2.38% | 2.00% |

- **Force No Motion smeared the picture while turning.** It told STP (Low)
  and TAA (High) that the walls did not move on screen, so the history of
  the previous frames landed in the wrong place. In the turning frames
  the Reception sign "NORTHLINE MEDICAL" and the emergency sign show a
  double image and the ceiling lights smear; after the fix they match the
  still frame (pictures looked at, 1:1 crops and difference sheets).
- **High: the difference halves or better** (−48 to −68% outside
  Research); pixels more than 25% off fall from 0.05–0.26% to 0–0.05%.
- **Low: −11 to −22%.** STP renders at 50% and rebuilds detail over
  several frames, so some softness while turning remains; the double
  image of the sign is gone, its small print stays a little noisy.
- **Research** differs by about 2% in both builds: something there changes
  over time regardless of the turn.

### Static meshes: camera motion only, Samuel's laptop (2026-11-29)

The hospital importer gave the 7,040 meshes of the building and grounds the
motion vector mode *Force No Motion*. HDRP draws such renderers a second
time in the object motion vector pass, only to write zero motion, whenever
motion vectors are on: on every level with Vulkan (STP below 100% render
scale), and on High everywhere (ambient occlusion). They now use *Camera
Motion Only* (`World/Editor/HospitalImporter.cs`; the existing scene was
switched by `HospitalMotionVectors.Apply` without a rebuild, and
`MotionVectorModeTests` keeps it so). Alpha test 6 had seen the same
doubling go away when motion vectors were switched off.

RTX 4050 laptop, Linux, Vulkan, 1920×1080 fullscreen, no limit; both
builds carry the processor columns of PR #92, run back to back:

| View | Triangles | Low | Medium | High |
| --- | --- | --- | --- | --- |
| South checkpoint | 1.88 → 0.97 M | +8.3% | +10.2% | +9.7% |
| Reception | 0.37 → 0.25 M | −2.6% | −1.4% | +5.3% |
| Ward | 0.41 → 0.26 M | +3.3% | +1.1% | +6.7% |
| Surgery | 0.26 → 0.16 M | −1.0% | +0.8% | +3.4% |
| Research | 0.10 → 0.05 M | +0.2% | +0.1% | +1.5% |

- **The South checkpoint gains 8–10% on every level**, the view with the
  most geometry; High gains 2–10% everywhere. The other views on Low and
  Medium stay within run-to-run noise (about ±3%).
- **Low at 30 FPS:** the South checkpoint's `GpuBusyPct` falls from 31% to
  21%; the other views and the card's power (6.9 and 7.1 W) stay within
  noise at that load.
- **The processor** does a little less too: main thread −2 to −8% at the
  South checkpoint, render thread up to −14% on High.
- **Pictures** of the five views on Low and High: 0.03–0.43% of pixels
  differ by more than 2% (rain, dust, and thin edges on Low, where STP's
  history now has the walls' real motion). A before/after/difference
  sheet was looked at. The smearing while turning is measured below.
- **On Windows** (Direct3D 11) Low and Medium have no motion vectors, so
  the UHD 630's Low target gains nothing; High does.

### The processor's share, from the round 4 runs (2026-11-29)

Worked out from round 4's CSVs, which had no processor columns yet. In the
laptop's unlimited runs on Low the GPU was idle 16–35% of the time
(`GpuBusyPct` 65–84%), so the processor set the pace and the frame time
is about its work per frame. On Medium and High the GPU was 98–99% busy.

| View (laptop, Low, no limit) | Frame time | `GpuBusyPct` | Triangles |
| --- | --- | --- | --- |
| South checkpoint | 4.1 ms | 65% | 1.88 M |
| Ward | 2.6 ms | 80% | 0.41 M |
| Reception | 2.3 ms | 84% | 0.37 M |
| Surgery | 2.1 ms | 70% | 0.26 M |
| Research | 1.8 ms | 65% | 0.10 M |
| Paused | 0.3 ms | 40% | |

- **The processor is not a limit.** 2–4 ms is 11–25% of a frame at 60 FPS
  and 6–12% at 30 FPS. In alpha test 8 the UHD 630 machine (Core
  i5-10500) was limited by its GPU in every view (frame within 0.4 ms of
  GPU time). So the GPU Resident Drawer and static batching wait.
- **The South checkpoint costs the processor twice as much** as the other
  views, with about five times the geometry in sight.
- **The same views draw twice the triangles whenever motion vectors are
  on.** On the laptop (Vulkan) every level draws 1.88 M at the South
  checkpoint; on the UHD 630 (Direct3D 11) Low and Medium drew 0.94 M and
  High 1.88 M. Motion vectors are on exactly in those runs: for STP below
  100% render scale, which Vulkan has and Direct3D 11 does not, and for
  ambient occlusion on High (`MotionVectorRule`). The hospital importer
  gives its 7,040 static meshes the motion vector mode *Force No Motion*
  (`World/Editor/HospitalImporter.cs`), which HDRP draws in the object
  motion vector pass to write zero motion; *Camera Motion Only* is not
  drawn there. It would also tell STP and TAA that the walls do not move
  while the camera turns, which can smear them. The first part is
  confirmed and fixed: see "Static meshes: camera motion only" above.

The view benchmark writes `CpuMainMs` and `CpuRenderMs` since this check,
so alpha test 9 measures the processor directly. The first run with them
(same laptop, Low, 1920×1080 fullscreen, 2026-11-29) confirms the estimate:

| View | `CpuMainMs` no limit | `CpuRenderMs` no limit | `CpuMainMs` at 30 FPS |
| --- | --- | --- | --- |
| South checkpoint | 3.05 | 0.95 | 3.61 |
| Ward | 1.85 | 0.57 | 2.91 |
| Reception | 1.62 | 0.48 | 2.87 |
| Surgery | 1.51 | 0.46 | 2.72 |
| Research | 1.26 | 0.42 | 2.63 |
| Paused | 0.25 | 0.02 | 1.32 |

At the limit the same work takes a little longer, as the processor lowers
its clock when it has little to do.

### Round 5, Samuel's laptop (2026-11-29)

Linux player of PR #89 at `69eccd1`, the same code as `main` at `e6c3027`. RTX 4050 Laptop GPU, Vulkan,
1920×1080 fullscreen, the view benchmark with `-net92-frame-limit 60`, one
run each. Power and clock are the median of `nvidia-smi` samples above
idle.

| Run | GPU power | GPU clock | `GpuBusyPct` per view |
| --- | --- | --- | --- |
| Medium | 12.8 W | 1020 MHz | 33.4–34.3% |
| Medium without screen-space reflections | **10.4 W (−19%)** | 975 MHz | 31.2–34.3% |
| Medium without volumetric fog | 11.2 W (−12%) | 1005 MHz | 32.3–34.7% |
| Medium without ambient occlusion | 12.7 W | 1028 MHz | 32.4–34.9% |
| High without screen-space reflections | 15.0 W | 1305 MHz | 33.5–35.8% |

- **At a limit the busy percentage does not move.** The driver lowers the
  clock until the card is about a third busy, so the saving shows in the
  power and the clock. Round 4 measured Medium at 60 FPS at 11.7–12.8 W
  across runs, so about 1 W is noise.
- **Screen-space reflections** are the one clear saving. The five views
  with and without them differ in 0.19–0.39% of pixels by more than 2%,
  the same as the rain and dust between any two runs; the amplified
  difference shows only edges and dust, no reflections on the floors.
  Places outside the five views, such as standing water, were not checked.
- **Volumetric fog** is near the noise.
- **Ambient occlusion** is already off on Medium (`QualityPreset.For`), so
  that run measured nothing. Its cost on High is not measured.

### Round 4, Samuel's laptop (2026-11-29)

Linux players of `perf/phase11-gpu-usage`. "Before" is the same code
without the three skipped camera features. RTX 4050 Laptop GPU, Vulkan,
1920×1080 fullscreen. Power is the median of `nvidia-smi` samples above
idle during each run.

| Run | GPU power | GPU clock | `GpuBusyPct` per view |
| --- | --- | --- | --- |
| Low, no limit | 49–52 W | 2625 MHz | 61–84% (240–565 FPS; partly held by the CPU) |
| Medium, no limit | 55 W | 2400 MHz | 89–99% |
| High, no limit | 55 W | 2300 MHz | 99% |
| **Low at 30 FPS** | **6.8 W** | 500–540 MHz | 17–32% |
| **Medium at 60 FPS** | **11.7–12.8 W** | 1000 MHz | 34–35% |

- **The limit is what lowers the load.** Without one, the card runs flat
  out on every level. At the game's limits it draws 75–88% less power.
- **Task Manager's percentage understates that.** At a limit the driver
  lowers the clock to a fifth, so each frame takes longer and the load
  stays at 20–35%, while the power falls from 55 W to 7–12 W.
- **The three skipped features:** nothing measurable on this card. High
  +0.7 to +2.4% FPS. Medium −9 to +9%, which is noise from view to view.
  Low −4 to +1%, partly limited by the CPU. The pictures are identical
  within run-to-run noise: 0.05–0.45% of pixels differ by more than 2%,
  which is rain and dust. The shadowmask buffer is memory traffic, which
  costs most on integrated chips, so alpha test 9 against alpha test 8
  shows what they save on the UHD 630.
- **Screen-space reflections** cost a lot more. Without them:

  | View | Medium | High |
  | --- | --- | --- |
  | South checkpoint | +2.8% | +15.6% |
  | Reception | +12.6% | +19.9% |
  | Ward | +8.9% | +12.7% |
  | Surgery | +9.3% | +17.0% |
  | Research | +13.4% | +27.2% |

### Alpha test 8 (Phase 11), Windows test machine (2026-11-27, [#86](https://github.com/AdaM404-dev/NET.runner-92/issues/86))

Intel UHD Graphics 630 (driver 31.0.101.2135), Direct3D 11, 1920×1080 in a
window; the three runs of `run-benchmarks.bat`. Built from `main` at
`476d8d9`: the free cuts (PR #80) and the lighting bake (PR #81, #79).

| View | Low (alpha test 7) | P95 frame on Low (alpha test 7) | Medium (alpha test 7) | High (alpha test 7) |
| --- | --- | --- | --- | --- |
| South checkpoint | 38.7 FPS (33.4) | 26.5 ms (34.0) | 21.1 FPS (17.1) | 9.3 FPS (6.8) |
| Reception | 58.9 FPS (47.0) | 17.6 ms (24.8) | 24.6 FPS (20.4) | 11.9 FPS (8.1) |
| Ward | 53.5 FPS (40.6) | 19.6 ms (27.8) | 26.1 FPS (18.7) | 11.5 FPS (7.4) |
| Surgery | 59.1 FPS (46.2) | 17.5 ms (25.5) | 28.3 FPS (20.5) | 12.4 FPS (8.2) |
| Research | 57.2 FPS (46.4) | 18.0 ms (24.4) | 25.8 FPS (20.4) | 10.9 FPS (8.2) |

- **The #36 target is met.** Every view on Low averages more than 30 FPS,
  and every P95 frame is under 33.3 ms. The slowest is the South
  checkpoint at 26.5 ms; in alpha test 7 it was the only view over, at
  34.0 ms.
- **Against alpha test 7:** Low +16–32%, Medium +21–40%, High +33–55%.
  The laptop's numbers for the two parts together predicted about
  +19–39%, +30–52% and +38–69%. The UHD 630 gains a little less, in the
  same order.
- **Still limited by the GPU:** the P95 GPU time is within 0.5 ms of the
  P95 frame in every view.
- **Medium averages 21–28 FPS on this machine.** That is not a target
  here: Medium's target is 60 FPS on a separate graphics card.
- **The paused frame** costs 1.5 ms of GPU time, as in alpha test 7. The
  benchmark measures it without a frame cap (about 530 FPS). In the game
  the pause runs at 30 FPS, which is about 4–5% of the GPU.
- **Checks by hand (Samuel, Task Manager → Performance → GPU):** about
  100% while playing, at a higher frame rate than before; about 25–50% in
  the main menu, in the pause and when alt-tabbed, as in alpha test 7.
  That graph adds up the GPU use of every program, the desktop and Task
  Manager included. The game stops entirely while its window is not in
  focus (`runInBackground` off), so the load while alt-tabbed is not the
  game's. The GPU column in Task Manager's Processes tab shows the game's
  own share.
- **Not reported yet:** the preset that Restore defaults picks, the
  lighting walk (#79), and whether the game stays running after Exit
  (#67).

### Alpha test 7 (Phase 11), Windows test machine (2026-11-26, [#77](https://github.com/AdaM404-dev/NET.runner-92/issues/77))

Intel UHD Graphics 630, Direct3D 11, 1920×1080 in a window; the six runs of
`run-benchmarks.bat`, with other programs closed (the runs are consistent).

| View | Low | P95 frame on Low | Medium (alpha test 6) | High |
| --- | --- | --- | --- | --- |
| South checkpoint | 33.4 FPS | 34.0 ms | 17.1 FPS (14.2) | 6.8 FPS |
| Reception | 47.0 FPS | 24.8 ms | 20.4 FPS (17.9) | 8.1 FPS |
| Ward | 40.6 FPS | 27.8 ms | 18.7 FPS (15.5) | 7.4 FPS |
| Surgery | 46.2 FPS | 25.5 ms | 20.5 FPS (17.5) | 8.2 FPS |
| Research | 46.4 FPS | 24.4 ms | 20.4 FPS (17.8) | 8.2 FPS |

- **Medium +14–21%,** from the lights leaving the fog (step 2), as alpha
  test 6 predicted. Low and High didn't change, by design.
- **The paused frame** costs 1.4–1.5 ms of GPU time: about 9% of the GPU
  under the 60 FPS cap.
- **The clean re-runs,** each against the same level in this test:

  | Run | Result |
  | --- | --- |
  | Low without the fill lights | +2% outdoors, +10–15% indoors (−2.3 to −3.2 ms P95 GPU) |
  | Medium without shadows | +9–15% (−4.0 to −6.8 ms) |
  | Low without glass | +3–7% (−0.8 to −2.2 ms); the South checkpoint's P95 frame drops to 32.1 ms |

### Alpha test 6 (Phase 11), Windows test machine (2026-11-26, [#73](https://github.com/AdaM404-dev/NET.runner-92/issues/73))

Intel UHD Graphics 630, Direct3D 11, 1920×1080 in a window; the ten runs of
`Northline/SignalBreach_Phase11/tools/run-benchmarks.bat`.

| View | Low, alpha test 5 | Low | P95 frame on Low | Medium | High |
| --- | --- | --- | --- | --- | --- |
| South checkpoint | 27.6 FPS | 33.0 FPS | 34.4 ms | 14.2 FPS | 6.5 FPS |
| Reception | 40.8 FPS | 45.2 FPS | 25.8 ms | 17.9 FPS | 8.0 FPS |
| Ward | 36.2 FPS | 39.4 FPS | 29.2 ms | 15.5 FPS | 7.2 FPS |
| Surgery | 41.7 FPS | 44.7 FPS | 26.3 ms | 17.5 FPS | 8.1 FPS |
| Research | 42.6 FPS | 44.3 FPS | 25.8 ms | 17.8 FPS | 7.9 FPS |

- **Motion vectors off** (round 3, step 1) gave Low +4–20% and Medium
  +2–9%. High, which keeps TAA and with it the motion vectors, did not
  change. The triangle counts on Low and Medium halved (1.88 → 0.94 M at
  the South checkpoint), because the motion-vector pass drew the scene a
  second time.
- Every view on Low now averages more than 30 FPS. Only the South
  checkpoint's P95 frame (34.4 ms) is still above 33.3 ms.

Each switch against its level's run (mean over the five views; P95 GPU per view):

| Run | FPS | P95 GPU per view |
| --- | --- | --- |
| Low without distant lights (25 m fade) | +5% (+2 to +8) | −0.4 to −2.3 ms; South checkpoint P95 frame 32.4 ms |
| Low without fill lights | +4% (−3 to +11) | −2.3 to +5.0 ms: no clear effect |
| Low without particles | +1% | −0.6 to +0.1 ms: nothing |
| Low with FSR 1 | −23% (−17 to −29) | +4.9 to +11.6 ms |
| Medium without fog lights | +15% (+10 to +19) | −4.7 to −11.9 ms |
| Low without glass | −15% | +3.6 to +28.4 ms: impossible for less work; another load during the run |
| Medium without shadows | ±0% | −4.0 to +31.6 ms: the same |

**The UI-only camera** of the pause, the intro and the main menu: on
Samuel's laptop (RTX 4050, 2560×1440) the frozen pause frame still cost
2.53 ms of P95 GPU time per frame with it, against 3.69 ms for the whole
Research view on Low. That's HDRP's full frame at full resolution for a
camera that draws no objects. Without any camera it is 0.03 ms. On the
UHD 630 this kept the GPU at full load in the pause and the intro.

### Alpha test 5 (Phase 11), Windows test machine (2026-11-26, [#69](https://github.com/AdaM404-dev/NET.runner-92/issues/69))

Intel UHD Graphics 630, Direct3D 11, 1920×1080 in a window, the view
benchmark only (`Northline/SignalBreach_Phase11/tools/run-benchmarks.bat`).
This is the Phase 11 game. Its Low preset uses the same pipeline asset and
the same 50% render scale as the root game's, but switches off shadow maps,
volumetrics, ambient occlusion, bloom and decals on the player camera.

| View | Low, alpha test 4 (root) | Low | P95 frame on Low | Medium | High |
| --- | --- | --- | --- | --- | --- |
| South checkpoint | 13.3 FPS | 27.6 FPS | 41.2 ms | 13.0 FPS | 6.7 FPS |
| Reception | 18.2 FPS | 40.8 FPS | 29.2 ms | 17.0 FPS | 8.0 FPS |
| Ward | 16.1 FPS | 36.2 FPS | 31.3 ms | 14.9 FPS | 7.2 FPS |
| Surgery | 17.4 FPS | 41.7 FPS | 27.5 ms | 17.0 FPS | 8.1 FPS |
| Research | 19.0 FPS | 42.6 FPS | 26.5 ms | 17.4 FPS | 7.9 FPS |

- P95 GPU time on Low fits 23.7 ms plus 6.8 ms per million triangles
  (alpha test 4: 52 ms plus 6.2). The fixed cost fell by about 28 ms.
- The goal of 30 FPS on Low is met indoors. The South checkpoint, outside
  facing the facade, needs about 8 ms more.
- New profiles start on Medium, which runs at 13–17 FPS on this machine.

### Round 1, lever 1: baked occlusion culling, Samuel's laptop (2026-11-11)

Linux build of `perf/occlusion-culling` (the baseline above plus the baked
occlusion data), same laptop and script.

Fixed views, average FPS before → after, and million triangles per frame
before → after:

| View | Low | Medium | High | Triangles |
| --- | --- | --- | --- | --- |
| South checkpoint | 123 → 181 | 117 → 150 | 98 → 113 | 8.1 → 3.3 M |
| Reception | 166 → 268 | 155 → 204 | 117 → 143 | 4.6 → 1.1 M |
| Ward | 138 → 209 | 122 → 167 | 102 → 126 | 6.5 → 1.2 M |
| Surgery | 161 → 245 | 142 → 186 | 114 → 124 | 5.2 → 1.2 M |
| Research | 200 → 296 | 179 → 214 | 133 → 149 | 2.7 → 0.6 M |

The same build with occlusion culling switched off
(`-net92-without occlusion-culling`) draws the old triangle counts again.
Against it, occlusion culling cuts the P95 GPU time on Low by 19–29% per
view (south checkpoint 6.92 → 5.56 ms, ward 7.36 → 5.23 ms) and the P95
frame time by 29–39%: it also saves processor time, as fewer objects are
sent to the graphics card.

The route on Low, with and without occlusion culling back to back: on the
seven segments both runs walked (forecourt to the L2→L3 stair) 225–340
FPS against 126–250, P95 main thread 2.5–4.1 ms against 3.8–6.6 ms, no
frame over 16.7 ms against 13. A whole route with occlusion culling
averaged 294 FPS (P95 frame 4.5 ms, P95 main thread 2.9 ms), counting an
8 s freeze made on purpose to test the stall fix. An earlier full run
showed a main thread of 8–11 ms for 90 s whatever the place, then 3 ms:
other load on the laptop, not the culling.

**What it should mean for the UHD 630** (an estimate, not a measurement):
alpha test 3 fitted Low there as 53 ms plus 5.9 ms per million triangles.
With the new counts that is 72 ms at the south checkpoint and 56–60 ms in
the other views, about 14–18 FPS instead of 10–14. Geometry is now the
smaller part of the frame; the fixed 53 ms is what stands between Low and
30 FPS (33 ms), which is round 2.

The breakdown in this build (`-net92-without`, Low, P95 GPU time):

- The volumetric fog costs 33%, of which the lights in it 29%, as before.
- Shadows 7%; their maps hold 0.3–0.6 M triangles in every view, because
  shadow maps are not occlusion-culled.
- `decals` (new): without it the depth pass that HDRP draws for every
  surface able to receive a decal goes away: 8–33% fewer triangles per
  view (south checkpoint 3.3 → 2.4 M). The GPU time changed within the
  noise here; on the UHD 630 that is roughly 1–5 ms.
- Ambient occlusion, distant lights and see-through objects were within
  the noise, and the runs late in the sequence were slower overall (other
  load on the laptop), so `distant-lights` even came out slower. The test
  machine's run will be the one to rank them.

### Round 1 baseline, Samuel's laptop (2026-11-11)

Linux build of `perf/benchmark-variants` (`main` at `7b788f8` plus the
benchmark changes; nothing optimised yet), RTX 4050 Laptop GPU, Vulkan,
1920×1080 full screen, `tools/benchmark/run-benchmarks.sh`.

Fixed views, average FPS (P95 GPU ms; million triangles per frame):

| View | Low | Medium | High |
| --- | --- | --- | --- |
| South checkpoint | 123 (7.2; 8.1 M) | 117 (9.2; 8.1 M) | 98 (10.6; 8.1 M) |
| Reception | 166 (5.4; 4.6 M) | 155 (6.5; 4.6 M) | 117 (8.9; 4.6 M) |
| Ward | 138 (8.1; 6.5 M) | 122 (8.5; 6.5 M) | 102 (10.2; 6.5 M) |
| Surgery | 161 (6.1; 5.2 M) | 142 (7.3; 5.2 M) | 114 (9.2; 5.2 M) |
| Research | 200 (4.3; 2.7 M) | 179 (5.9; 2.7 M) | 133 (7.7; 2.7 M) |

On Low, P95 GPU ms per view with one feature switched off
(`-net92-without`), and the change against all on:

| Switched off | South checkpoint | Reception | Ward | Surgery | Research | Mean |
| --- | --- | --- | --- | --- | --- | --- |
| nothing (all on) | 7.23 | 5.43 | 8.06 | 6.10 | 4.33 | |
| `occlusion-culling` (no data yet: a repeat) | 6.49 (−0.74) | 5.06 (−0.37) | 7.24 (−0.82) | 5.78 (−0.32) | 4.21 (−0.12) | −7% |
| `volumetric-fog` | 4.90 (−2.33) | 3.94 (−1.49) | 4.30 (−3.76) | 4.23 (−1.87) | 3.32 (−1.01) | −32% |
| `fog-lights` | 5.01 (−2.22) | 4.12 (−1.31) | 4.47 (−3.59) | 4.38 (−1.72) | 3.47 (−0.86) | −29% |
| `distant-lights` | 5.17 (−2.06) | 4.53 (−0.90) | 5.13 (−2.93) | 4.93 (−1.17) | 3.95 (−0.38) | −22% |
| `shadows` | 6.17 (−1.06) | 4.77 (−0.66) | 6.68 (−1.38) | 5.46 (−0.64) | 4.08 (−0.25) | −12% |
| `ambient-occlusion` | 6.49 (−0.74) | 4.99 (−0.44) | 8.18 (+0.12) | 5.79 (−0.31) | 4.13 (−0.20) | −5% |
| `transparent-objects` | 6.30 (−0.93) | 4.96 (−0.47) | 9.69 (+1.63) | 5.72 (−0.38) | 4.12 (−0.21) | −2% |

What the numbers say:

- **This build has no occlusion data yet**, so the `occlusion-culling`
  run repeats the all-on run. Its spread, up to 0.8 ms or about 10%, is
  this laptop's run-to-run noise; smaller differences say nothing.
- **The lights in the fog cost the most.** Without the volumetric fog the
  GPU needs 32% less time, and without only the 266 point and spot lights'
  part of it 29% less: the fog itself is cheap, the lights in it are not.
  Fading lights out beyond 25 m saves 22%, most of it in the fog too.
- **Shadows: 12%.** They account for only 0.5 M of the 8.1 M triangles at
  the south checkpoint, so the triangles are in the camera's own passes.
- Ambient occlusion and see-through objects are within the noise here.
- How these shares carry over to the UHD 630 is not known; its run of the
  same breakdown (alpha test 4) will tell.

Route on Low: the walker climbed to L4 and came back down to the L3→L2
stair (477 m of 641 m, 29,323 frames: 213 FPS on average, P95 frame
7.5 ms, P95 GPU 6.5 ms), where the desktop's screensaver took the screen
and stalled the game long enough to fail the route; see "On Linux" above.
The same build walked the whole route (641.1 m, 12 of 12 route checks)
when started without a window (`-batchmode`), which confirms the stair
fix; frame times from such a run are not measurements.

### Alpha test 3, Windows test machine (2026-11-10, [#38](https://github.com/AdaM404-dev/NET.runner-92/issues/38))

Intel Core i5-10500, **Intel UHD Graphics 630** (integrated, driver
31.0.101.2135), 16 GB, Direct3D 11, 1920×1080.

Fixed views, P95 GPU time in ms (FPS in brackets):

| View | Triangles | Low | Medium | High |
| --- | --- | --- | --- | --- |
| South checkpoint | 8.1 M | 101 (9.8) | 131 (7.7) | 190 (5.3) |
| Reception | 4.6 M | 84 (12.5) | 107 (9.3) | 163 (6.2) |
| Ward | 6.5 M | 94 (10.6) | 123 (8.2) | 177 (5.7) |
| Surgery | 5.3 M | 84 (11.8) | 111 (9.0) | 161 (6.2) |
| Research | 2.6 M | 69 (14.4) | 132 (1.3)* | 154 (6.5) |

\* One frame of about 30 s fell inside the Medium research sample, which
pulls its average down; its P95 is also out of line with Low and High.
Treat that cell as a glitch.

Route on Medium (forecourt to the L2→L3 stair, 716 frames): 10.6 FPS on
average, median frame 92 ms, of which the GPU took 90 ms and the main
thread 11 ms. Every frame was over 16.7 ms.

What the numbers say:

- **The graphics chip is the limit, everywhere.** GPU time equals frame
  time; the CPU's main thread needs 11–17 ms. Draw calls are not the
  problem on this machine.
- **Geometry costs about 6 ms per million triangles** (Low: 53 ms + 5.9 ms
  per million fits all five views within 4 ms; Medium: 76 ms + 6.7 ms per
  million). At the entrance that is about 48 of 101 ms on Low. Occlusion
  culling and LOD target this part.
- **The rest, about 50–75 ms, does not depend on the view**: lighting of
  268 lights, volumetric fog, shadows, ambient occlusion, post effects.
  Fewer pixels help (High → Medium saves about 60 ms) but do not remove it.
- **60 FPS needs a frame six times faster than Low today.** That is not
  reachable on this chip with HDRP and this scene; 30 FPS on Low might
  be, once geometry is culled and the fixed costs are cut.
- The route stopped at the L2→L3 stair: the walker stood about 1 m short
  of the stair's exit waypoint until its time limit ran out. The laptop
  run below stopped the same way at the L1→L2 stair at 180 FPS, so it is
  not the frame rate; something holds the walker at the stair core
  (x = ±32). **Found and fixed on 2026-11-11:** the walker asks a door to
  open 1.4 m ahead and keeps walking. It reaches a hinged leaf about 0.4 s
  later, while the leaf needs 0.53 s to swing, so the swinging leaf shoved
  it about 1.1 m aside, into the corner between the open leaf and the wall
  (frame trace of the L1→L2 stair on the laptop). The route now opens
  doors at once, as the hospital checks always did. A player who walks
  into a door while it swings could be shoved the same way; noted for #44.

### Alpha test 3 build, Samuel's laptop (2026-11-10)

AMD Ryzen 7 7435HS, **NVIDIA GeForce RTX 4050 Laptop GPU** (driver
615.78.08), 32 GB, Linux, Vulkan, 1920×1080 full screen. Same build and
options as the Windows run.

Fixed views, average FPS (P95 GPU time in ms in brackets):

| View | Low | Medium | High |
| --- | --- | --- | --- |
| South checkpoint | 130 (6.4) | 119 (8.3) | 96 (10.7) |
| Reception | 177 (5.1) | 153 (6.6) | 114 (9.2) |
| Ward | 139 (7.0) | 119 (9.0) | 100 (10.1) |
| Surgery | 165 (5.8) | 142 (7.2) | 113 (9.0) |
| Research | 207 (4.3) | 179 (5.7) | 131 (7.7) |

Route on Medium (forecourt to the L1→L2 stair, 5,974 frames): 178 FPS on
average, P95 frame 8.1 ms, P95 main thread 4.8 ms; no frame over 16.7 ms.

- **On a separate graphics card 60 FPS is already met**, on
  every level, with room to spare: the slowest view on High is 96 FPS.
- The same scene is about 13–15 times slower on the UHD 630 (Medium,
  South checkpoint: 8.3 ms against 131 ms of GPU time). The gap between
  the two machines, not the scene alone, is the problem.
