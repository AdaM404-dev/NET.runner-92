# Journal

Newest entry first. One entry per session: what was built, what was learned,
what was confusing. The authoritative record of changes is the work log in
`agent.md`; this is the human-readable story.

## 2026-11-30 — Three optimizations without new art: portals, Direct3D 12, hitches

- Samuel accepted a plan for the three next steps from the research that
  need no art: occlusion portals in the doorways (#99), a Direct3D 12
  comparison build (#97 step 1) and measuring hitches (#96 step 1). Each
  got its own branch and pull request (#102, #103, #104). All three are in
  review.
- Portals: each of the 108 doorways has an `OcclusionPortal`, closed while
  its door is shut. The gain came where nobody expected it: at the outdoor
  South checkpoint, where the shut entrance doors now hide the ground floor
  (0.97 → 0.54 M triangles, Low +31%). The four indoor views barely moved.
  The laptop ran at 2560×1440 in a window, so these runs compare only with
  each other.
- Learned: a closed portal also hides its own door's leaves when they stand
  outside the portal's box. The research barrier's leaves sit 12–26 cm
  behind the doorway, and the barrier vanished in the first benchmark. The
  screenshots caught it; the numbers alone looked like a plain gain. Door
  leaves are now never occlusion-culled.
- Learned: a script can only open or close a portal. Its size is set in
  the editor (through `SerializedObject`), and it must exist when the
  occlusion bake runs.
- Direct3D 12: one Windows player carries both APIs, and `-force-d3d12`
  picks 12. It builds on Linux. The build log names only "dx11", because
  Direct3D 11 and 12 share compiled shaders. Whether it really runs on 12
  shows only on the test machine, whose CSVs name the API.
- Hitches: the route benchmark now runs from the release build (it loads the
  hospital itself) and writes the longest frame, the frames over 33.3 ms
  and the garbage collections. On the laptop no frame went over even
  16.7 ms. Each collection costs one 5.7–7.6 ms frame, and the first
  arrival on L4 costs about a second of slower processor frames, which fits
  shaders being prepared on first sight (not confirmed).
- Confusing: the benchmark script empties its output folder when it starts,
  so the first portal run's files were gone after the re-run. Its numbers
  survived only because they had been printed.
- Still open: Samuel walks through doors (V-18), the test machine runs both
  batch files (V-19), and those numbers decide step 2 of #96 and #97.

## 2026-11-29 — Round 5, smearing, and what to try next

- Merged PRs #90–#95: screen-space reflections only on High (round 5:
  −19% GPU power on Medium at 60 FPS, nothing visible), a fresh profile
  for PlayMode tests, processor columns in the view benchmark, the
  hospital's static meshes on camera motion only (the South checkpoint
  drew its triangles twice), and the smearing check (`-net92-turn-check`)
  that showed the old setting smeared while turning and the fix removes it.
- Learned: the processor is not the limit (1.3–3.6 ms a frame on the
  laptop); Force No Motion in HDRP still draws the renderer in the motion
  vector pass.
- Merged branches are now deleted on GitHub and locally (`AGENTS.md`
  section 4); only `main` is left.
- Research on what similar games do: five proposed decisions, #96–#100.
  Occlusion portals in the doorways (#99) looks like the best next code
  step; alpha test 9 comes first.

## 2026-11-26 — The GPU at 100%: from alpha test 5 to the baked hospital

- Alpha tests 5 to 8 went out in one day for the Windows test machine
  (Intel UHD 630), each built from `main` and measured with
  `run-benchmarks.bat`. On Low the slowest view went from 27.6 to 33.4 FPS
  by alpha test 7. Alpha test 8 is the final optimized release, and its
  numbers are still to come.
- Learned: an HDRP camera that draws nothing (culling mask 0) still runs
  HDRP's whole frame at full resolution. The pause menu, the intro and the
  main menu each had one, which is why the GPU stayed busy there. With no
  camera at all, HDRP hands the UI to the engine. The paused frame went
  from 2.53 ms to 0.03 ms of GPU time.
- Learned: fading distant lights out looked cheap in numbers, but the
  screenshots showed the far end of long corridors going dark. Samuel
  chose no fade. Looking at the pictures before and after caught what the
  benchmark could not.
- The free cuts: HDRP built a blurred copy of each frame for refraction,
  which no material uses (+12–24% on the laptop, same picture). Shadow maps
  now stop at the shadow distance, and the pause runs at the menu's 30 FPS.
- The lighting bake (#79): 245 lamps that never change are baked into
  lightmaps and probe volumes, and 23 that pulse, are scripted or move stay
  live. The builder now adds lightmap UVs to the meshes it writes and bakes
  at the end of every hospital build, in about 1.5 minutes on the GPU.
- Learned from the bake:
  - Unity's GPU lightmapper on Linux needs an OpenCL driver (`opencl-nvidia`).
  - `LightingData.asset` is binary despite its `.asset` extension, so it goes
    to Git LFS.
  - Baked probes also light the volumetric fog. The first bake filled
    Reception with a grey haze until the fog's GI dimmer went down to 0.1.
- A bug the bake brought out: all four "one per floor" failing lamps were
  on the ground floor, and two of them were the same lamp.

## 2026-11-11 — One rule file for every agent

- `AGENTS.md` is now the one set of rules for every AI agent: Claude Code
  loads it through `CLAUDE.md`, and AdaM404's Codex reads it directly. It
  holds the workflow, who owns what, the code structure and a summary of
  the coding standard, so code written by either agent follows the same
  rules.
- New rule: before the first change of a task, and before every commit,
  push and pull request, an agent fetches and checks that `main`, or its
  branch, is up to date with `origin/main`. A branch whose pull request is
  already merged is not reused.

## 2026-11-10 — Feature folders, benchmarks, and the K-7 on the coding standard

- The hospital code moved into feature folders with one assembly each
  (#31 PR B, #39), and its 95 checks run as an NUnit test. Usable things
  now share one interface, `IInteractable`; doors can be locked, and five
  door tests check them (#10, #40).
- Learned: one C# class split over several files (`partial`) cannot span
  assemblies, so the scene builders share one editor assembly until #44
  splits them.
- Alpha test 3 measured the built game (#38). The Windows test machine's
  integrated graphics (Intel UHD 630) run the hospital at 8–14 FPS, held
  back entirely by the graphics chip; Samuel's laptop runs Medium at
  119–179 FPS. The target is now 30 FPS on Low on that machine, and 60 on
  Medium with a separate graphics card (#36). The walking benchmark gets
  stuck at a stair on both machines; still to fix.
- AdaM404 chose to delete the NEXUS character (#46, PR #48).
- The coding standard now goes one feature at a time (#41–#45). The K-7
  went first (#41, PR #49): its patrol and walk rules are plain C# in
  `Core` with tests, and the robots move exactly as before.
- Learned: to show that a rewrite changes nothing, run the old and the new
  code side by side and compare every frame. It caught two things the tests
  missed. Turning with angles instead of quaternions can go the other way
  round on an exact half turn. And adding a number up frame by frame rounds
  differently from multiplying once.
- Learned: the hospital checks' K-7 picture has always been smeared,
  because it is taken right after the robot is moved. Look at the old
  pictures before blaming new code.
- Next: Samuel reviews #49; then #42 (Atmosphere) or #36 (the stair stop,
  then the first optimisation).

## 2026-11-10 — The hospital becomes the main map, on HDRP

- Samuel decided the Northline hospital (AdaM404's PR #30) is the main map
  and the game uses HDRP (#31). The separate hospital project was moved
  into the root project; the warehouse, the main-menu prototype,
  `NexusPlayer` and `NexusDoor` were deleted. #30 was merged unchanged
  first, so the restructuring shows up as reviewable moves.
- Learned: on Linux, HDRP needs Vulkan. With automatic graphics APIs the
  editor started on OpenGL and HDRP drew nothing, which made 8 of the
  hospital's 95 checks fail (all CCTV renders); with Vulkan all 95 pass.
  Player Settings now pin Vulkan for Linux.
- Learned: a folder's own `.gitattributes` only applies inside that folder.
  Moving the hospital out of `Northline/` would have dropped the LFS rule
  for its `MeshData.bytes`; the rule moved to the root file.
- Learned: the hospital's editor scripts wrote to `../Renders` and
  `../Builds`, relative to the old project folder; from the root that
  pointed outside the repository. They now write into `Northline/`.
- Next: #31 PR B, the hospital code into feature folders with assemblies
  and NUnit tests.

## 2026-11-09 — Art moved into Git LFS

- The whole history was rewritten so that art files are stored in Git LFS
  (#17, option A). The Git history went from 338 MB to about 1 MB; the 221
  art files (424 MB over all versions) are in LFS. Every file on `main` is
  unchanged.
- Everyone clones again: Samuel's copy is now `~/Projects/NET.runner-92`.
  AdaM404 commits his new art from his fresh clone.
- Learned: the GitHub ZIP download and clones without `git lfs install` get
  pointer files, not art; GitHub keeps old pull-request refs, so the size it
  shows may stay high even though new clones are small.

## 2026-11-09 — Claude writes all code from now on

- Samuel changed the work split: no more YOU WRITE or PAIR tasks; Claude
  writes all code, Samuel decides and reviews, AdaM404 does the art. Steps
  5 to 7 (#10–#12) are now tagged `CLAUDE`.
- One coding standard for every script: [[architecture/coding-standards]].
  The existing code now follows it: no public fields (Inspector values are
  `[SerializeField] private`, or `internal` where the menu's own builder and
  tests set them), members in a fixed order, the menu's namespace renamed
  from `NetRunner.MenuPrototype` to `NetRunner.MainMenu`, and `Core`
  compiled without engine references so it cannot reach scene objects.
  Behaviour unchanged; all 15 tests pass.
- Next: moving the art into Git LFS (#17, option A, agreed by both), once
  AdaM404 has pushed everything.

## 2026-10-11 — First code in Core: the door's easing curve

- Samuel started the Step 4 follow-up in Rider; Claude finished it on the
  same pull request (#25). The door's slow-start, slow-end formula is now
  `Easing.SmoothStep01` in `Core`, with four EditMode tests.
- What tripped us up, all differences from Java and JavaScript:
  - Unity compiles C# 9, so the one-line `namespace X;` form (C# 10)
    does not compile; use `namespace X { … }`.
  - A method has to live inside a class.
  - `using` names a namespace (`using NetRunner.Core;`), not a file.
  - A local variable takes a type (`float eased = …`), not an access
    modifier like `private`.
- Learned: Unity compiles assemblies in order and stops at the first one
  that fails, so an error in `Core` hides the errors in `World` and the
  tests until it is fixed. Rider creates the `.meta` file for a new script
  itself; commit it with the script.

## 2026-10-04 — Foundation steps 1 to 4

- Steps 1 to 3 (PRs #23 and #24): named layers and `LayerMask` fields,
  template leftovers removed, company name `NET.runner`, PC only, the
  warehouse as a prefab and a gameplay scene of our own.
- Step 4 (#9), as PAIR: the code moved into feature folders under
  `Assets/NETRunner/` (`Core`, `World`, `Player`), like the main menu, with
  one assembly definition and namespace each. Samuel picked feature folders
  over the issue's original `Assets/Scripts/Core…` layout. See
  [[architecture/overview]].
- First tests for the gameplay code: the gravity and jump maths moved into
  `VerticalMotion` in `Core` with six EditMode tests; three PlayMode tests
  walk, run and jump the player in the gameplay scene and open a door. They
  replace the old command-line auto-test.
- Learned: moving a script through the editor keeps its GUID, so every scene
  and prefab still finds it. An assembly definition cannot use code from
  Unity's default assembly, so scripts that arrive with art need their own
  assembly definition before our code can call them (the K7 robot). PlayMode
  tests in the open editor only ran in the asynchronous form
  (`--async_tests true`, then `test_status`).
- Next: Samuel's follow-up for Step 4 (move the door's easing formula into
  `Core` with a test), then Step 5 (#10), which Samuel writes.

## 2026-10-03 — Documentation audit of October 2

- Checked the October 2 main-branch history (Europe/Budapest): PR #20
  merged the existing issue workflow, PR #21 corrected warehouse doors,
  and PR #22 added the independent main menu.
- Door/warehouse system notes and art handoff already documented the
  closed-door revision. Added the missing menu system note and links,
  refreshed architecture/project map, and corrected stale README/status text.
- Recorded AdaM404's first-person/full-body direction from issue comments
  #13 and #14, preserving the distinction between direction and implemented
  behavior. No gameplay or Unity settings changed; Unity tests were not rerun.

## 2026-10-02 — Warehouse revision and standalone terminal

- PR #21 closes all 119 warehouse doors and adds editable warehouse art
  under `ArtSource/Warehouse_NearFuture`; 71 previously open leaves were
  corrected. Its recorded validation passed 594 Unity assertions; see
  [[systems/doors-and-interaction]] and `systems/level-warehouse` (deleted in #31).
- PR #22 adds a standalone surveillance menu with boot, four feeds,
  environmental events, session settings and simulated transfer/return.
  Its recorded validation passed two PlayMode tests; see `systems/main-menu` (deleted in #31).
- PR #20 merged the issue workflow authored on October 1. Decisions and
  next steps remain in GitHub Issues rather than a second docs backlog.

## 2026-10-01 — Decisions move to GitHub issues

- Samuel asked for one place where every next step is written with why it
  is needed and what will change, and chose GitHub Issues for it.
- Created labels for status, missing agreement, who builds and size, the
  Foundation milestone, and 15 issues: the pinned Roadmap (#5), the seven
  foundation steps (#6 to #12), six open decisions (#13 to #18) and the old
  decision 0001 (#19, closed). Issue #6, renaming the layers, is the full
  example of the format.
- Seven issues are assigned to AdaM404, because questions written into pull
  request descriptions were merged without answers three times.
- Added an issue form, a pull request template and `bin/decisions`;
  [[decisions/README]] explains the system.

## 2026-09-30 — Understanding what exists

- Stepped back before writing new code: none of the existing player, camera
  or door code was written by Samuel, so it had to be understood first.
- Inspected the open editor read-only and checked behaviour in Play mode
  with scripted calls (walking, jumping, view switch, doors, interaction
  reach, lower detail levels).
- Surprises: the player exists three times; layers 8 and 9 are used but
  unnamed; 71 of 113 doors are exported standing open, so E closes them while
  the screen says "Access granted"; E only reaches 0.3 m in third person; the
  built game would start in an empty scene; only the most detailed character
  model animates.
- Wrote the learning path ([[guide/01-unity-in-this-project]],
  [[guide/02-guided-tour]]), the [[architecture/project-map]], seven system
  notes, a floor plan, and the ordered list of changes in
  [[architecture/before-new-scripts]].
- Next: Samuel does the tour and writes down what was unclear; the team
  answers decisions D1–D6.

## 2026-09-30 — Workflow setup

- Read the repository for the first time: a complete Unity 6000.6.2f1 URP
  project with the NEXUS character, a warehouse environment, two scripts and
  an agent handoff file.
- Decided to keep knowledge in `docs/` inside the repo and view it with
  Obsidian (decision 0001, now [issue #19](https://github.com/AdaM404-dev/NET.runner-92/issues/19)).
- Added `CLAUDE.md`, this `docs/` vault, and headless `bin/unity-*` scripts.
- Fixed pointers to the repository's old name in `README.md` and `agent.md`.
