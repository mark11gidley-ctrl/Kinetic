# Parkour Tag

Multiplayer PvP parkour tag for Unity 6 (URP). Built in milestones; each one compiles and plays.

| Milestone | Status |
|---|---|
| 1. Project setup, input, parkour movement controller, offline test scene | In progress |
| 2. Animation, camera feel, VFX/SFX hooks | — |
| 3. Networking: Lobby, Relay, prediction, reconciliation | — |
| 4. Tag modes, round flow, scoring | — |
| 5. Maps, UI and menus, settings | — |
| 6. Polish, optimisation, tests, Windows build | — |

## First-time setup

1. Open the project in Unity 6 LTS.
2. Run **Parkour Tag ▸ Setup ▸ Run Full Setup**. It creates the `Player` layer, settings assets, the player prefab and `Assets/_Project/Scenes/MovementTest.unity`. Running it again rebuilds the prefab and scene.
3. Open the test scene and press Play.

## Controls (default, rebindable)

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move / look | WASD / mouse | Left stick / right stick |
| Jump (wall jump, pull up) | Space | A / Cross |
| Sprint | Left Shift | Left stick press |
| Crouch / slide / roll / drop | Left Ctrl or C | B / Circle |
| Ability (tag lunge or boost, Milestone 4) | Left mouse or E | Right trigger |
| Respawn (test scene) | R | D-pad down |
| Debug overlay | F3 | Select / View |
| Free cursor | Esc | Start |

## Moves

- **Sprint, then crouch** to slide. Slides keep speed, gain it downhill and lose it uphill. **Jump out of a slide** to slide-hop.
- **Jump next to a wall while running along it** to wall run. **Jump** to wall-jump. Jump between walls to build a chain.
- **Run straight at a wall and jump** to wall climb. At the top you mantle onto it automatically, or grab the ledge if it's too high.
- **Run at a low obstacle** to vault it automatically. **Jump at a chest-high ledge** to mantle onto it.
- **While hanging:** strafe to shimmy, jump to pull up, back + jump to leap away, crouch to drop.
- **Hard landing:** press crouch just before touchdown to roll instead of staggering.

## Layout

```
Assets/_Project/
  Input/            ParkourControls.inputactions
  Scripts/
    Core/           ParkourTag.Core         Input struct, tick settings, shared interfaces
    Input/          ParkourTag.Input        Input System reader, look tuning, rebinding
    Movement/       ParkourTag.Movement     Kinematic motor, FSM states, sensors, jump pads
    CameraSystem/   ParkourTag.CameraSystem First-person camera pivot (Cinemachine follows it)
    Debugging/      ParkourTag.Debugging    State overlay, test-course respawn
    Editor/         ParkourTag.Editor       Project setup and test-course builder
  Tests/
    EditMode/       Movement FSM tests against real colliders
    PlayMode/       ParkourCharacter in the player loop
  Settings/         Generated ScriptableObject tunables (MovementSettings etc.)
```

The movement simulation (`ParkourMotor`) is plain C# running at a fixed tick. All of its state lives in the `MotorState` struct, so Milestone 3 can snapshot it, roll it back and re-simulate it for client prediction.

## Running tests from the command line

```
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults TestResults-EditMode.xml
Unity.exe -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults TestResults-PlayMode.xml
```
