@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Tools\open-arena.ps1" -DisableBurst %*
if errorlevel 1 pause
