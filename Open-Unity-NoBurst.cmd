@echo off
set "ARENA_UNITY=C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe"
if not exist "%ARENA_UNITY%" (
  echo Unity 6000.6.6f1 was not found at the default path.
  echo Open this project through Unity Hub instead.
  pause
  exit /b 1
)
start "" "%ARENA_UNITY%" -projectPath "%~dp0." --burst-disable-compilation
