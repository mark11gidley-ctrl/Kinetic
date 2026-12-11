# Windows installer

The locally built **Kinetic-1.1.0-Windows-Setup.exe** was reported working by the user on 2026-12-11. The build log records **Unity 6000.6.6f1** and `[Arena] Windows build succeeded`. The portable archive matches its build receipt and contains the required Unity player files. See `release-verification.json` for exact sizes and SHA-256 hashes. This does not establish Unity 6000.7 native compatibility or exhaustive gameplay testing.

The installer source is `Tools/Installer/Setup.cs`. Run **Make-Installer.cmd** to build the player and package it. Windows' .NET Framework C# compiler is used; an external installer SDK is not required. To package an already built complete player folder:

```bat
Make-Installer.cmd -SkipPlayerBuild
```

To select Unity 6000.7 explicitly when building the player and installer:

```bat
Make-Installer.cmd -EditorFamily 6000.7
```

The normal build/open launchers default to the verified 6000.6 family. **Build-Unity6000.7.cmd** explicitly selects 6000.7. `-EditorFamily`, `-UnityPath`, and `-EditorRoot` can select the desired installed editor. Package preparation backs up the source configuration before migration.

Setup installs for the current Windows user under `%LOCALAPPDATA%/Programs/Kinetic`, adds Start-menu shortcuts and an uninstall entry, and optionally creates a desktop shortcut. It includes the complete Unity player so Unity is not required to play. Existing install folders/registrations are refused rather than overwritten. Uninstall preserves player-added or changed files and keeps saves in the user profile.

The supplied installer is unsigned. Its SHA-256 is recorded for integrity comparison; a matching hash is not a code-signing certificate. Binary packages are published separately as release assets, not stored in source history. The Windows assets are available from [v1.1.0](https://github.com/mark11gidley-ctrl/Kinetic/releases/tag/v1.1.0). The repository ZIP contains source and build scripts only.

`Tools/test-installer.ps1` and `Tools/test-uninstall.ps1` are optional, explicit desktop QA scripts. They run installers and modify test shortcuts/registration; they are not run automatically when the source is checked out or built. Compile-only installer checks do not perform an installation.
