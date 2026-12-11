# Windows build status — 2026-12-11

The desktop project produced a Windows player with Unity **6000.6.6f1**. Its build log contains `[Arena] Windows build succeeded`. The portable ZIP matches the SHA-256 in its successful build receipt and has 195 files, including the executable, UnityPlayer.dll, globalgamemanagers and the Arena assembly. The user reports that the installer works.

Installer and portable archive sizes/hashes are committed in release-verification.json without local user paths. Installer/uninstaller source compilation, PowerShell parsing and 16 editor selection/migration checks passed. Full Unity 6000.7 import/build and comprehensive gameplay/multiplayer acceptance tests remain unverified.

Earlier licensing failures applied to the automated editor session. Regular launchers now preserve the successful 6000.6 default; Build-Unity6000.7.cmd selects 6000.7 explicitly. Binary release asset upload requires a GitHub browser sign-in; source and packaging scripts can be committed through the connected service.
