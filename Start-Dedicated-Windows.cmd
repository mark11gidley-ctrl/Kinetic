@echo off
cd /d "%~dp0"
if not exist "Builds\Windows\ParkourTagArena.exe" (
  echo Build the Windows game in Unity first. See README.md.
  pause
  exit /b 1
)
"Builds\Windows\ParkourTagArena.exe" -batchmode -nographics -arena-server -arena-port 7777 -arena-code RUNNERS -logFile dedicated-server.log
