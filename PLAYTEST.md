# Kinetic acceptance playtests — pending

- Import in Unity 6000.6.6f1; confirm the editor console has no errors and build the Windows player.
- Inspect all 44 arenas and workshop layouts: collision clearance, safe spawns, bot routes, window/vent placement, fog and three lighting themes. Check the new furniture does not trap runners.
- Check every humanoid pose on local/remote runners: forward, reverse, strafe, jump, slide, crouch, wall-run, climb/hang/mantle, roll, freeze, elimination, guard and shove. Verify ground contact and headwear alignment.
- Test first/third person, crouch under low ceilings, wall/corner camera obstruction, split-screen culling, cloak, reduced effects and every new saved preference.
- Verify contact cone/range, line of sight, nearest target, shields, team exclusion, rear hits, timely/late guards, energy exhaustion, guard speed, pause/resume timers and network timeout behavior.
- Confirm competitive presets and trials disable contact combat; regular tags are not blocked by guarding.
- Physics lab: push all prop classes; knock over the domino chain; swing the bag; balance the plank; bounce balls; reset while objects move; pause/resume; leave/re-enter; confirm no XP or online prop replication.
- Play a full match in all 22 modes, then test LAN and relay sessions with two real Unity players. Compare pose, cooldown, guard and knockback behavior on host and guest.
- Profile frame time, draw calls, memory and physics cost on target hardware at 12 runners. Validate audio volume/spatial attenuation, long sessions, map changes and shutdown cleanup.

These checks have not been marked passed by the automated rule/socket suites.
