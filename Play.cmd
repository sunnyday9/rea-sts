@echo off
powershell.exe -NoProfile -File "%~dp0scripts\run.ps1" -SkipBuild
if errorlevel 1 pause
