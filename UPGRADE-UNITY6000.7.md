# Build with Unity 6000.7

Install your Unity 6000.7 editor and **Windows Build Support (Mono)** through Unity Hub. Extract the complete updated repository into a new folder, then double-click **Build-Unity6000.7.cmd**. The normal and NoBurst launchers default to the successful 6000.6 build; pass `-EditorFamily 6000.7` to select 6000.7 explicitly.

The shared launcher detects installed `6000.7.*` alpha, beta, final and patch releases, sorts numeric patch/revision values, and selects a matching editor rather than assuming the old 6000.6 path. It searches standard Hub Editor locations and honors `UNITY_HUB_EDITOR_ROOT`, `UNITY_EXE`, `-EditorRoot` and `-UnityPath`.

For a custom editor installation, run from Command Prompt in the extracted project folder:

```bat
Build-Unity6000.7.cmd -UnityPath "D:\Unity\6000.7.0b2\Editor\Unity.exe"
```

Replace that example path with your actual Unity.exe location. Use `Build-Windows-NoBurst.cmd -EditorFamily 6000.7` with the same path arguments to disable Burst, or `Open-Unity-NoBurst.cmd -EditorFamily 6000.7` to open the visible editor first. After importing, use **Parkour Tag > Arena > Build Windows Game**.

Before starting the selected editor, the launcher backs up ProjectVersion.txt and manifest.json under Logs/editor-upgrade, updates ProjectVersion.txt to the actual installed patch, and aligns direct bundled dependencies with the package.json versions included with that editor. It keeps registry-only package pins and lets Unity regenerate dependency resolution normally. It does not guess a 6000.7 package/version list. The committed ProjectVersion.txt records the original 6000.6 source version until this preparation runs; use the launcher first rather than the old Hub project entry.

The resulting player is **Builds/Windows/ParkourTagArena.exe**, with its required adjacent files. The build helper packages the complete folder under Releases. For another PC to play, transfer the whole Windows ZIP/folder, not just the EXE.

Editor-selection and manifest-migration tests use path/package fixtures. This workstation has only Unity 6000.6.6f1, so actual 6000.7 import, API compatibility, package resolution, player compilation and gameplay remain unverified. If your installed patch reports an error, send the newest Logs/agent/build-*.log. No license activation or system configuration is changed by these helpers.
