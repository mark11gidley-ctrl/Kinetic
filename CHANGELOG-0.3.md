# Expansion 0.3 — mechanics and customization

The project now contains eight original arenas, seven game modes and six selectable active skills. All gameplay systems are available immediately; XP and achievements are cosmetic progress.

## Added

- Hangar 09, Dunes, Iceworks, Labyrinth and Citadel, alongside Skyline, Reactor and Overgrowth.
- Crown possession scoring, two-team tag and Survival elimination.
- Shield, Leap, Blink, Pulse and Grapple loadouts alongside Dash.
- Regenerating stamina, sprint drain, ability costs, a second airborne jump and slide-entry boosts.
- Paired portals, launch pads, slow fields and reduced friction on Iceworks.
- Tag streaks, team scores, score-limit finishes and rotating starting hunters.
- Twelve suit colors, five headgear choices, optional trails and four crosshair choices.
- Player names, role beacons, line-of-sight nameplates and a radar with Pulse reveal.
- Local XP, levels, nine achievements, match totals and separate win/MVP reporting.
- Eight mechanic toggles, speed/gravity modifiers, custom tag range, grace period, fuse and rescue duration.
- Arcade, Turbo, Low Gravity, Competitive and Practice presets.
- Relaxed, Standard and Expert bot settings.
- Horizontal or vertical split-screen, mouse/gamepad tuning, invert Y, auto sprint, reduced effects, amber hunter colors, quality choices and FPS cap.
- Rematches, manual next-map rotation and a bounded session event timeline.
- Network snapshots synchronize skills, stamina, cosmetics, shared rules, team outcomes, pickups, grapples and career counters. Protocol 2 requires matching builds.
- Runtime validation searches for clear, navigable spawn positions before starting each arena.

## Corrected

- Held jump is forwarded to the parkour motor, allowing variable jump height.
- Remote crouch presses are buffered so slide boosts and landing rolls can register.
- Solo pause preserves skill/pickup cooldowns; network menus leave the match running.
- Freeze rescue progress uses one eligible helper per tick and resets when no helper remains nearby with clear line of sight.
- Crown hunters are treated as targets rather than attackers; bots reverse their chase/flee behavior for that mode.
- Team Tag resolves mutual contact without always favoring the lower player ID.
- The build wrapper detects licensing IPC and Burst service failures rather than classifying those logs as successful.

## Verified

63 standalone checks pass for all seven modes, XP/achievement awards, duplicate reward prevention, settings validation and invalid inputs. Runtime/editor C# source compiles against the installed Unity assemblies with zero warnings and zero errors.

Unity startup remains blocked by licensing IPC and Burst compiler service failures in this environment. These checks do not establish that live movement, maps, rendering, LAN or builds have been playtested. No EXE is included.
