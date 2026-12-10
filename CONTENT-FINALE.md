# Finale content and controls

## Content totals

- 44 authored primitive-geometry arenas plus the seeded Map Workshop at stable map ID 28.
- 22 modes, 24 active skills, ten passive perk choices, twenty suit colors and twelve headgear choices.
- Five saved local loadouts, three saved local map recipes, party series, next-map voting and solo trials.
- Existing LAN, split-screen, optional self-hosted internet relay and dedicated-host source remain.

## New arenas

Neon Boulevard, Crystal Cavern, Forgotten Ruins, Turbine Hall, Research Wing, Hydro Station, Clocktower, Redwood, Spaceport, Smelter, Overpass, Sanctuary, Storage Grid, Rooftop Market, Prism Lab and Grand Arena.

These use original generated primitive geometry and shared runtime materials. They are distinct layouts, not imported finished environment art. NavMesh, route clearance and balance still require Unity playtesting.

## New modes

| Mode | Rules |
| --- | --- |
| Team Freeze | Freeze opponents; an unfrozen teammate can rescue a frozen teammate with proximity and line of sight. Freezing the opposing team wins. A timeout uses team score. |
| Team Crown | Only the crown holder earns possession points. An opponent tags the holder to steal it. Team totals decide the result. |
| Bank Heist | Carry objective orbs to your own team's base. Tags remove carried orbs and trigger a three-second respawn. Deposits score for the team. |
| Overclock | Classic tag with 20% faster ground movement and ten extra energy per second. The hunter also rotates to the next slot every twenty seconds. |
| Vampire | Free-for-all tags steal up to ten target points and fifteen energy. A tag also gives the attacker two points. Both runners receive tag grace. |
| Knockout | Free-for-all tags eliminate runners. Last survivor wins; remaining survivors win at the time limit. Custom score limits can also end a round. |
| Team Circuit | One active teammate races eight ordered gates, then the next teammate takes a turn. Gate points belong to the team. Contact tagging is disabled. |
| Team Zone | Tags and accumulated outside-zone exposure eliminate players. Last active team wins; a timeout uses team score. Eliminated teammates still share a team victory. |

Classic Tag, Infection, Freeze Tag, Hot Potato, Crown, Team Tag, Survival, Bounty, Juggernaut, Rotating Hill, Checkpoint Rush, Capture the Flag, Orb Rush and Shrinking Zone remain. Time trials are separate.

Team modes fill one spare bot slot when an odd roster can be balanced within the player cap. Roster capacity or a custom cap can still leave uneven teams. Series credit winning team members individually. No ranked account system is added.

## Skills

Every skill is available immediately. E/left mouse/right trigger activates the chosen skill. Standard activation cost is 25 energy when stamina constrains casting; energy caps can reduce recovery benefits. Base cooldowns below can be changed by match rules and Engineer. Failed Hookshot, blocked Recall/Sidestep and a Swap/Tether without a valid target spend no energy or cooldown.

| Skill | Base cooldown | Effect |
| --- | --- | --- |
| Dash | 6s | Forward momentum burst. |
| Shield | 12s | Three seconds of incoming-tag protection. |
| Leap | 8s | Upward launch. |
| Blink | 10s | Forward capsule-swept teleport up to seven metres. |
| Pulse | 10s | Seven seconds of radar reveal, including cloaked runners. |
| Grapple | 8s | Aim at a surface and pull toward it; activate again to release. |
| Overdrive | 14s | Five seconds of haste. |
| Recharge | 16s | Restore up to 55 energy before activation cost. |
| Stomp | 10s | Nearby line-of-sight knockback. |
| Air Brake | 5s | Reduce horizontal velocity and limit downward speed. |
| Recall | 1s to return; then 12s | First use marks a ten-second anchor. Second use returns if the destination capsule is clear and within arena bounds. Both successful uses spend energy. |
| Cloak | 16s | Five seconds of hidden suit/nameplate/ordinary radar presence. Tags break cloak. Pulse reveals it on radar; it does not grant invulnerability. |
| Stasis | 12s | Five-second radial field reducing other eligible runners' ground speed to 65%. Team allies are excluded. |
| Rally | 14s | Restore up to 30 energy and grant 1.5-second tag shields to nearby visible teammates. In free-for-all it affects only the caster. |
| Recovery | 18s | Refill energy before activation cost, clear Tether slow and resist slowing for three seconds. |
| Hookshot | 9s | Aim at a surface within forty metres and launch toward it using normal motor collisions. |
| Sidestep | 7s | Capsule-swept sideways blink up to four metres; movement input chooses left, otherwise right. |
| Rocket Boots | 16s | Upward launch plus three seconds of Jump-held lift. Sustaining lift drains ten energy per second and suppresses ordinary regeneration while held. Overclock's mode-wide energy bonus still applies. |
| Swap | 18s | Exchange clear positions with a nearby visible opposing runner, within twelve metres. Both gain brief tag protection. |
| Magnet | 12s | Seven seconds of extended pickup/orb collection range, requiring line of sight. Carry caps remain. |
| Decoy | 14s | Seven-second hologram that can divert hunting bots. It has no collision or score state and is not another player. |
| Tether | 12s | Slow a nearby visible opponent's ground movement for four seconds. |
| Ward | 16s | Five-second radius that shields the caster and nearby teammates while inside. In free-for-all it protects only the caster. |
| Nova Burst | 20s | Combined forward/upward launch, a short shield and maximum FLOW. |

At most eight deployed Stasis/Ward/Decoy effects exist globally; a new deployment removes the oldest when full. Effects, status timers and selected perks synchronize with the host. Fields use radial distance; Rally, targeting and Magnet specifically use line of sight. Physics, balance and visuals remain pending in-engine verification.

## Passive perks

| Perk | Effect |
| --- | --- |
| Balanced | Standard stats. |
| Sprinter | 20% lower sprint drain. |
| Acrobat | 25% lower double-jump cost. |
| Engineer | 15% shorter active-skill cooldowns. |
| Rescuer | 25% shorter freeze-rescue hold. |
| Scavenger | 30% longer haste/shield pickup duration. |
| Tank | Extra 0.5 seconds of immunity after being tagged, with 5% lower movement speed. |
| Airwalker | 8% less downward acceleration while airborne. |
| Slinger | 20% stronger grapple pull. |
| Coolant | 25% faster ordinary energy regeneration. |

Perks can be disabled in Rules. The Competitive preset disables optional modifiers and perks. Standard time trials force Balanced and a fixed ruleset, and use separate Finale record keys. Existing career/profile fields and old records are retained; this does not migrate between operating-system accounts or PlayerPrefs scopes.

## Controls and saved loadouts

WASD/mouse move and look; Space jump; Shift sprint; Ctrl/C slide; E or left mouse skill; Q air dash; F cable mount/release; Tab scores; Esc menu; R restart trial.

Player 2 uses gamepad sticks, south jump, east crouch, left-stick press sprint, right trigger skill, right shoulder air dash and west cable interaction. Player 1 controls menus. Local Player 2 shares the selected skill/perk/headgear and gets a neighboring suit color.

Choose a perk, suit, headgear, trail and skill in LOADOUT. Five save/load pairs store these selections; APPLY & SAVE LOADOUT applies them to the lobby and persists the profile. Input/display settings and player name are not overwritten by a loadout slot. All content is unlocked without purchases.
