# Finale 1.0.0 — final content milestone

This release continues the retained Ascension source. It is the largest content expansion in this project so far. A release name is not a claim that unexecuted Unity playtests have passed.

## Added

- Sixteen authored geometric arenas, giving 44 authored layouts plus the seeded workshop.
- Eight modes, giving 22: Team Freeze, Team Crown, Bank Heist, Overclock, Vampire, Knockout, Team Circuit and Team Zone.
- Fourteen skills, giving 24: Recall, Cloak, Stasis, Rally, Recovery, Hookshot, Sidestep, Rocket Boots, Swap, Magnet, Decoy, Tether, Ward and Nova Burst.
- Ten passive choices; five local saved loadouts; twenty suit colors and twelve headgear choices.
- Bounded radial fields/holograms and synchronized skill/perk status.
- Bounded raw-Deflate protocol 7 packets for larger multiplayer snapshots, with matching Node/C# codecs and decompression limits.
- Long map-visit tracking for more than 32 maps, retaining legacy integer progress and adding final map/mode milestones.
- A Windows build-and-package helper that requires a genuine Unity success marker and player files before creating a Windows ZIP.

## Fixed and refined

- Fixed the prior movement compile error caused by capturing a ref local in a lambda.
- Rescue progress now carries its actual required duration, including the Rescuer perk.
- Team Circuit uses a common start grid, ordered turns, spread waiting positions and clear baton/gate feedback.
- Team rounds can add one balance bot when the roster is odd and capacity permits.
- Team Crown holders have identifying feedback; cloak affects ordinary bot targeting, nameplates and radar while allowing Pulse counterplay.
- Failed skill targeting/blocked returns do not spend energy or cooldown.
- Rocket Boots suppress ordinary energy regeneration while sustained; competitive/trial settings disable optional perks as appropriate.
- Expanded cooldown arrays migrate earlier entries rather than discarding them.

## Verification and build status

The current arena/editor C# source compiles against installed Unity/project assemblies. Pure model tests, real UDP transport tests using Unity adapters, and Node relay tests pass. Full Unity player/editor execution, physics, rendering, navmesh paths, multiplayer playtests and the Windows build must be assessed separately. See VALIDATION.md and BUILD-STATUS.md for the observed outcome; do not assume an EXE exists merely because source compilation passed.
