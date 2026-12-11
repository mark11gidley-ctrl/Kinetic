@echo off
cd /d "%~dp0"
call "%~dp0Build-Windows.cmd" -EditorFamily 6000.7 %*
