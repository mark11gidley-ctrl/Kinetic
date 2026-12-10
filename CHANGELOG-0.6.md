# Ascension 0.6.0

Built directly on the retained 0.5 project in an isolated copy. The previous release remains unchanged.

- Eight new authored primitive arenas: Solar Array, Sky Gardens, Floodgate, Orbital Dock, Raceway, Substation, Stack City and Dojo. Total: 28 authored arenas.
- A 29th selectable map type: the seeded Map Workshop, with a deterministic integer generator, four style profiles, 6–25 obstacles, a floor-plan preview, four starter recipes, three local save slots and clipboard JSON export.
- Map seed/count/style synchronized with host settings; clients rebuild on recipe changes even when map ID stays the same.
- Capture the Flag: team scoring, drops, timed returns, own-base requirement and tag respawns.
- Orb Rush: objective orb respawns, five-orb carry cap, banking and loss on tag.
- Shrinking Zone: shrinking safe boundary, exposure and recovery, batched eliminations and last-survivor rules.
- Collision-aware marked cable rides via F/gamepad west, with release input and network indicators.
- Low-gravity discs that alter airborne acceleration while nearby.
- Optional mechanics settings; Competitive preset also disables the additional movement modifiers.
- Three-candidate next-map voting, registered-session guest ballots, retries, tallies and deterministic ties; interactive host retains the party while loading the winning map.
- Session-local 1–7 round series and synchronized per-slot wins. Duplicate match IDs are ignored within a series; reconnect retains a slot; new admission resets that slot's wins.
- Objective goals for bots in new modes, new HUD feedback, preserved old achievements and two new career milestones.
- Wire and relay protocol 6. Older versions are intentionally incompatible.
- Rules, generated layouts and transport tests expanded. No Unity semantic compile, game playtest or executable build has been performed here.

See README.md for use, MULTIPLAYER.md for hosting, VALIDATION.md for exact observed checks, and PLAYTEST.md for pending Unity checks. Ten abilities, previous arenas and modes, solo trials, split-screen and the optional internet relay remain included.
