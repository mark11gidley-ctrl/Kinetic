# Kinetic 1.1.0

This source update adds articulated athletes, environmental detail, contact combat and an offline rigidbody playground to the existing 44 arenas, workshop, 22 modes, 24 skills and ten perks.

## Bodies and movement

- Distinct helmeted heads, face shields, torsos, pelvises, upper/lower arms, gloves, thighs, shins and boots replace the single rendered capsule.
- Procedural arm/leg swing follows speed, forward/backward movement and strafing.
- Crouch, slide, airborne, wall-run, climb, ledge-hang, mantle, roll, stagger, guarding, shoving and eliminated poses respond to motor/game state.
- A two-segment limb solver and bounded foot-height raycasts adapt the feet to nearby ground. This is an approximate procedural rig, not motion capture or Unity Mecanim retargeting.
- Landing compression uses a damped spring; body lean and helmet look pitch add movement feedback.
- Hats follow the animated head. Cloak hides the complete rig and accessories.
- The motor's capsule still determines collision and tags. Rendered limbs do not introduce per-limb hitboxes, active ragdolls or full-body physics simulation.

## Maps and realism

- Original procedural concrete/stone and brushed-metal surface textures, varied roughness and material response.
- Roof/building windows and parapets; grilles on selected equipment; safety rail detail on suitable bridges.
- Timber benches, planters and foliage in nature maps; service cabinets and conduits elsewhere. Selected solid props are added before navigation is baked.
- Theme-dependent surrounding city, tree or rock scenery outside the playable boundary.
- Night/day/sunset directional-light colors, angles, intensities, ambient sky/ground and fog settings.
- Stone, metal and soil footstep clips are synthesized locally, selected using surface markers or equipment names, and played through spatial audio sources.
- Environment detail uses a maximum of 700 added primitives per map. Decorative windows/rails have no gameplay collider; furniture marked solid does. This is a step toward more believable environments, not photorealistic finished art. Target-device performance is unmeasured.

## Contact combat

Enable **Contact combat** in Rules. Standard presets leave it off; the physics playground enables it. Combat does not add health, weapons, injury effects or additional score rules.

| Action | Keyboard/mouse | Player 2 gamepad |
| --- | --- | --- |
| Shove | Right mouse | Left shoulder |
| Directional guard | Hold G | Hold left trigger |
| Existing skill | E / left mouse | Right trigger |
| Existing air dash | Q | Right shoulder |

Shoves require a target within 2.2 m, inside a forward cone, with clear line of sight. One target is selected, teammates are excluded in team modes, shields stop shoves, and frozen/eliminated runners are excluded. Successful contact pushes the target and briefly suppresses new movement input. It does not grant tag immunity.

A frontal guard absorbs most knockback. Its first 0.18 seconds can counter a shove, knocking the attacker back and interrupting input for 0.35 seconds. All guards are resolved before attacks each tick. Rear shoves bypass a guard. Repeated guard starts have a 0.7-second recovery.

Shoves recover for 0.85 seconds. With stamina enabled they cost 18 energy; starting a guard costs 8, holding it costs 12 per second, and normal stamina regeneration pauses while guarding. Guard movement is reduced and sprint is suppressed. Disabling stamina removes these energy costs. Contact combat is disabled in time trials. The host resolves contacts, not the guest.

## Cameras and accessibility

V switches first/third person. Settings save third-person distance (1.5–6 m), camera feedback, ground-adaptive feet and footstep audio independently. Reduced Effects suppresses camera bob/roll and body sway. Third-person camera distance is shortened by a sphere cast against the environment. Both local views share the saved camera preference.

## Physics playground

Open **Help / Playbook**, then **Start offline physics playground**. It starts a 15-minute practice session above the Training map, with tags and career rewards disabled. A stationary bot serves as a contact target.

The deck contains nine stackable crates, twelve dominoes, four rolling barrels, four bouncing balls, a hinged training bag, a hinged balance plank and an experiment ramp. Walk into rigidbodies to push them or shove nearby props. R resets objects. Pause suspends prop motion and restores stored velocities on resume. Leaving the session removes the lab. It is deliberately offline; rigidbody props are not replicated to multiplayer peers.

## Multiplayer and builds

Kinetic requires matching game and relay protocol **8** and the **PTK8** compressed-packet header. Finale 1.0 clients/relays cannot join these rooms. Snapshots add motor stance, ground/crouch flags, guard state, shove pose and shove cooldown. Existing profiles, career records and loadouts remain under their previous save keys.

No Windows player is included. Build helpers support both the normal and Burst-disabled routes; a valid working Unity 6000.7.x installation with Windows Build Support is required. Compilation against installed Unity reference assemblies passed, while full editor import, visual inspection and player playtesting remain pending because the editor's licensing IPC startup is blocked in this automated session.

Editor-launcher update (2026-12-10): automatic 6000.7 patch detection, bundled package preparation and custom editor paths are implemented. Native 6000.7 import and gameplay remain unverified.
