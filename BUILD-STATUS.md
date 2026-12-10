# Windows build status

No Windows EXE or player data is included in this source release. Recent editor attempts in this automated session timed out while connecting to the Unity Licensing Client; a Burst-disabled attempt did not resolve licensing. This is an environment startup blocker, not a successful player build.

Use the normal editor menu on a working activated Unity 6000.7.x installation, or the desktop build launchers documented in ALTERNATIVE-BUILD.md. The helper verifies current-run build completion, the executable signature, UnityPlayer.dll, globalgamemanagers and the Arena assembly before packaging Releases/ParkourTagArena-v1.1.0-Kinetic-Windows.zip. No older output is treated as a new build.

The revised builders target installed 6000.7 editors; 14 helper tests passed on 2026-12-10. Actual 6000.7 import and Windows player building are unverified because this workstation has only 6000.6.6f1.
