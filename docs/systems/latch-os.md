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
The encoding is for size and compatibility, not confidentiality.
