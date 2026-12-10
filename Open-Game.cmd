@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Tools\open-arena.ps1" %*
if errorlevel 1 pause
