# LATCH OS • Northline

## Purpose

This note covers the **Alpha Test 9 player** in
[Phase 11](../../Northline/SignalBreach_Phase11/README.md).
Paths below start in its `NETRunner92_Hospital/Assets/NETRunner/` directory.
The root hospital is a different build. Its [[systems/player]] controls still apply there.

## Data and progression

`Core/Scripts/LatchServices` supplies the HUD and tablet with the same three
objectives. The reception terminal grants CCTV, reaching the top floor unlocks
the research objective and a visit to Final Research Lab records the survey.
Research remains open for exploration. Service relay and dispatch requests
are optional. The journal's message flags prevent duplicate transmissions
after loading. They never authorize an operation.

`LatchJournal` holds up to 128 distinct room indices, a waypoint, a stopwatch,
timer, charge, survey state, 32 files and 48 recent events. At capacity, a new
file replaces the oldest unstarred non-note. Protect evidence with a bookmark.
When all entries are protected, free space by deleting a file. The journal
uses elapsed play time. It keeps newest events first and drops the oldest
events first when approaching the 40,000 character payload ceiling.

`Saves/Scripts/HospitalCheckpoint.latchData` is an optional Base64 field
containing a versioned binary journal. It fits within the existing 64 KiB
slot budget for the release's room and door names. Old slots and unreadable
journal data start with a fresh journal. The surrounding version 1 checkpoint
still supplies all permissions and the player's position. Future room schedule
reordering requires migrating the saved indices or changing the journal version.
The payload is encoded to bound its size and keep old slots readable.

## How to use it

Open the Phase 11 project with Unity 6000.6.2f1. Start from MainMenu for
saves. The hospital scene alone has a volatile field notebook.

| Input | Effect |
| --- | --- |
| Q, Enter | Raise and unlock. Aiming at a breachable K-7 still starts Signal Breach. |
| Q, R | Stow or cancel. Returning resumes the last app. |
| E | Original relay tap, including the reach and visibility check at 42% of the clip. |
| 1, arrows, Space | Open authorized CCTV, change channel and take a snapshot. 1 again stows. |
| Up / down or wheel | Step through entries. Left / right page through lists. |
| Enter / left click, Backspace / right click | Select or return. Mouse look remains live outside text entry and the puzzle. |
| Tab, Shift+Tab, Home | Launcher, recent apps and dashboard. |
| F1, End, Insert | Quick settings, notifications and global search. |
| F5–F7 | Custom shortcuts. Select a dock slot under Beállítások to assign an app. |
| Page Up | Toggle the enlarged live panel for reading at a distance. |
| Map | Enter on the floor row switches floors. Left / right zoom. Shift + arrows pan. Enter on a visited room sets the waypoint. |
| Text entry | Enter submits, Esc discards, Backspace deletes. The world continues to run. |

These are defaults. Phase 11 bindings for tablet, stow, use and CCTV take
priority over shell shortcuts outside text entry. The lock is a wake screen,
not an access credential. Stowing suspends presentation. It never grants
or revokes permissions. No scene, model, input action asset or clip needs rebaking.

## Application catalogue

| App | Data and actions |
| --- | --- |
| Központ | Current HUD goal, position, scan target, recent activity and notifications. |
| Feladatok | Reception, stairs, research, service relay and optional survey. Enter follows contextual links. |
| Térkép | Discovered schedule rectangles, player heading, recent walk, objective dot, restricted-room outlines and waypoint. The bearing is direct distance to a tile centre. Blank space is unsurveyed. |
| Szkenner | Reads the current interaction target or K-7, location, elevation, bearing and local signal. A saved reading is visible in network, files and intelligence. |
| Hálózat | Service channel and CCTV status, connections, recorded devices and link history. |
| Beléptetés | Calls a reached landing through a linked relay or operates a door in reach. Both operations ask the original world component. |
| Terminál | Local command interpreter, history and completion. See below. |
| Kamerák | Reception-gated channel grid, live selected feed and a session snapshot per channel. |
| Üzenetek | Local dispatch inbox. Contact Northline online to send a request and receive a survey task. Room attachments open the map. |
| Fájlok | Folders, timestamps, bookmarks, most recent preview and confirmed deletion. |
| Elemzés | Recorded events, messages, notes and scans. Choose Összekapcsolás on one file, then Kapcsolat mentése on a second to record their titles together. |
| Felszerelés | Physical tablet, scanner and earned capabilities. No independent item counts. |
| Diagnosztika | Charge, storage, position sensor, radio recovery and fault history. |
| Környezet | Location, elevation, lift floor and occupancy of the lift service, relay power range. |
| Eszközök | Notes, compass, stopwatch and timer in simulation time. |
| Beállítások | Display, dock, sound, notifications, motion, radio, lock and confirmed reset or power down. |
| Napló | Category filter and contextual event links. Global search includes entries. |

### Terminal

Select the prompt and press Enter. Up / down recall commands. Tab completes
a verb or an `open` target. Try `status`, `net`, `scan`, `cd files`,
`ls`, `cat 1`, `cd ..`, `cd apps`, `open map`, `help` and `clear`.
`door`, `lift` and `link` use the same guarded operations as the apps.
The namespaces are memory-only. There is no host process, shell, socket,
path resolution or file access behind the command interpreter.

## Architecture and extension points

* `HospitalRun.Start` binds `Menu/Scripts/HospitalSurvey` from existing
  serialized references even when playing the scene directly. It implements
  `Player/Scripts/ILatchSite`. Extend that contract for new world sensors.
  The menu bridges Player and World, preserving the assembly dependency direction.
* `LatchViewmodel` owns the physical state machine. It hands Ready input to
  `LatchWorkspace`, hides the desktop during special clips, and disposes
  generated audio and images at scene teardown. `FirstPersonController`
  suppresses movement and mouse look while a text editor owns input.
* `LatchWorkspace` owns navigation, per-app focus, back stack, modal editor,
  recent apps, sound, notifications and background sampling. Journal events
  invalidate the view. Room and signal sampling runs at most four times a
  second. The tablet sleeps without a visible panel. No second UI framework.
* Add a renderer in `LatchWorkspace.Apps` or `.Library` and an `App` entry in
  `RegisterApps` with a stable key, translated name, symbol code, description
  and renderer. Use `Add` for actions and `LinkTo` for navigation. The same
  registry supplies search, launcher, dock, recents and terminal. Add a path to
  `LatchGlyph` for a new symbol. Keep new progression rules in Core with tests.
* For new narrative transmissions, add a distinct completion bit in
  `LatchServices` and issue the message when its world condition becomes true.
  Only store already discovered text in the journal. Future authored media,
  contact rosters, people and quest items need game data and providers.
* `LatchOptions` writes `latch-07.json` through the game's atomic profile
  writer. Charge and discoveries belong to a slot. Profile changes apply
  immediately. Local contrast and reduced motion respect the global overrides.
  Device volume is multiplied by master and effects volume.

## Design and device limits

The UI Toolkit panel remains 640 × 324, with a persistent status strip,
four 40-pixel rows or six launcher tiles per page, 21/24-pixel list text,
a contextual inspector and two shortcut lines. A dark slate surface carries
off-white text, mint focus and amber actions. The launcher uses vector symbols.
The optional HUD magnifier samples the same texture. Reduced motion removes
the app fade. Boot, relay feedback and Signal Breach still use their original
timings. Power down locks and stows the device.

The telemetry channel is a Northline simulation. A linked relay covers 48 m,
the authorized campus channel covers 74 m from the centre in plan, and
association takes 1.2 seconds. Losing both signals drops the link. CCTV
retains its independent local permission and the original single camera at
up to 15 fps. A player snapshot is a 288 × 144 GPU copy. Only the latest
one per channel is kept until the scene closes. No CCTV recording is written
to disk. A lit display spends 1% in 45 seconds. Sleep recovers 1% in 24
seconds and a nearby active relay charges faster. Below 15% the screen dims.
A 5% reserve keeps mission tools usable.

## Performance checks

A standalone check using Unity's Mono runtime on Windows warmed the core
rules for 3,600 frames, then ran 600,000 advances at 1/60 s and 40,000
telemetry ticks at 0.25 s with all floors and both grants active.
Skipping the interpolation of previously issued lift messages reduced
managed allocations from 7,680,000 bytes to zero in that loop. A synthetic
journal with 108 room ids, 32 files and 48 events used 32,640 encoded
characters. All 1,440 truncated variants sampled at 17-byte intervals
loaded an empty notebook. This check excludes UI, disk, physics and frame
rendering. Recheck frame pacing on the integrated GPU before shipping.

## Test record • 2026-12-11

Windows, Unity 6000.6.2f1, Direct3D 11, RTX 3060 Ti. The editor ran
with a test profile under Logs. The initial import stopped on a license
error. After a refresh, an interim compile caught missing integration hooks.
They were connected before the successful runs.

| Run | Result | Coverage |
| --- | --- | --- |
| Full EditMode | 439/439 | Rules, persistence, older checkpoint JSON, slot isolation |
| Full PlayMode | 141/141 | Includes all 95 hospital checks, the 17 launcher entries, stow and wake, map discovery, notes, timer, search, CCTV permissions, snapshots and terminal commands |
| LATCH filter after the last optimization | 42/42 EditMode and 14/14 PlayMode | Includes two additional cases for offline dispatch and writing brightness to the test profile |

The last two tests and the allocation fix were verified with the filtered
suites. The full suites predate that final change. Reproduce in the Phase 11
Test Runner. Run `LatchWorkspaceTests` to write the 22 review images under
`Logs/Latch/`. The 1920 × 1080 hospital view and native tablet textures were
inspected. Review found truncated camera names, a clipped lock footer, an
overlong objective label and an off-screen spawn marker. The updated images
show the corrected screens. Page Up provides a larger reading view.

## Known limits and next checks

* Input tests inject a keyboard through the Input System and call the
  viewmodel input owner. Test unusual bindings, focus changes and mouse feel
  in a foreground Windows build. Linux/Vulkan and player FPS remain unverified.
* The app UI is Hungarian like Phase 11. Room names follow the English room
  schedule. The route trail, thumbnails, recent pages and command history
  last for the scene. The map provides a bearing, not collision-aware routing.
* Access and terminal share one door and lift adapter. Full hospital checks
  cover world behaviour. A separate end-to-end pass with a connected relay
  should verify the new remote lift operation from each floor.
* The release has no general quest database, loot inventory, voice inbox or
  media archive. Dispatch is scripted text. Bookmarks, paired evidence and
  attachments reference local notes, titles and surveyed places. This branch
  adds no cast, audio/video library, medical records or facility-wide power
  controls. Extend the site adapter and journal as those systems arrive.
