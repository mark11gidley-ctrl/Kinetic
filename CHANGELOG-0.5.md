# Overdrive 0.5.0

This release is rebuilt from the supplied 0.3 source and carries forward the earlier Velocity feature set. The previous 0.4 ZIP was not available in the current workspace. No separate 0.4 source file is required to open 0.5.

## Multiplayer and hosting

- Optional self-hosted Node UDP relay for sessions across different networks.
- Direct hostname/IPv4 connections with optional port suffixes.
- Generated room codes and a shared ONLINE lobby.
- Guest admission replaces unreserved bots before growing the roster; 12-runner total cap.
- Guest ready checks and synchronized ready indicators.
- Host-driven party rematches/map rotation keep peers connected.
- Same-process reconnect tokens reclaim reserved guest slots, including during a running round.
- Timeout takeover, explicit guest leave, and connection diagnostics.
- Round-trip ping and sent/received byte counters.
- Relay room/guest capacity, stale registration expiry, endpoint checks, protocol guards, bounded packets and endpoint message rate limits.
- Dedicated game-host CLI and Linux server build command; Windows headless launch template.
- Protocol 5 replaces older incompatible protocol versions.

## Content

- Twenty total arenas. Added Foundry, Zen Garden, Terminal, Velocity Circuit, Quarry, Shipyard, Observatory, Aqueduct, Night Bazaar, Data Center, Canyon and Training Complex.
- Eleven match modes: original seven plus Bounty, Juggernaut, Rotating Hill and Checkpoint Rush.
- Ten skills: original six plus Overdrive, Recharge, Stomp and Air Brake.
- Eight headgear choices, including horns, earpods and a fin visor.
- Three lighting themes.
- Local achievements for all twelve/twenty maps and all eleven modes, preserving original milestone achievements.

## Mechanics and quality of life

- Once-per-airtime Q/RB air dash with an energy cost.
- FLOW momentum meter and an optional speed bonus.
- Recharge stations and ground speed lanes.
- Three-second respawns in Bounty/Juggernaut, immunity on respawn and line-of-sight knockback.
- Rotating uncontested hill scoring and per-player ordered race gates.
- Restored 1–3 lap time trials, local records, split deltas, pause/restart, recovery penalties and medals.
- More complete telemetry: energy bar, FLOW, objective distance, rescue progress, immunity and respawn timer.
- Freeze bots hold rescue range; expert bots lead moving targets; replanning clears stale navigation paths.
- Lobby roster controls stay disabled while connected.
- Invalid saved numeric values are repaired for key match/energy/network settings.

## Validation

See VALIDATION.md for current observed results. Pure rule/transport tests and local relay exchanges pass. Unity runtime playtesting and executable builds have not been completed in this environment.
