# Alternative Windows build paths

These paths use the same Finale source and require a working, legitimately activated Unity editor. They do not change licensing files or system settings.

## Run on your Windows desktop

Extract this whole folder, then double-click `Build-Windows-NoBurst.cmd` in File Explorer. This runs the build in your desktop session with Unity's supported `--burst-disable-compilation` option. It verifies the player output and packages the complete game folder into `Releases/ParkourTagArena-v1.1.0-Kinetic-Windows.zip` only after a successful build. A successful desktop build has not yet been observed; this may still encounter the same licensing issue.

## Use the editor interface

Close any previous editor instance using this project. Double-click `Open-Unity-NoBurst.cmd`, or add this folder in Unity Hub and open it there. After importing, select **Parkour Tag > Arena > Build Windows Game**. The actual player output is `Builds/Windows/ParkourTagArena.exe`; keep the adjacent DLLs and data folder with it. This route avoids batch mode and displays any editor dialogs. It still needs valid activation. Do not open the same project simultaneously in batch mode.

## Build on another computer

Transfer this complete source folder to another Windows computer with Unity 6000.7.x, Windows Build Support (Mono), and valid activation. Use either route above. Unity Build Automation is another hosted option, but requires your own Unity account/project and repository connection; no hosted account was configured or charged here.

No EXE is included in this source package. Native gameplay and multiplayer playtesting remain required after the first successful build.

References:
- https://docs.unity.cn/Packages/com.unity.burst@1.8/manual/getting-started.html
- https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview

The revised launchers select the installed 6000.7 patch and synchronize its bundled packages; see UPGRADE-UNITY6000.7.md.
