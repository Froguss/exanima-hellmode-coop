@echo off
cd /d "%~dp0" || exit /b 1
start "" "%~dp0Start-Hellmode-Coop.exe" --party-hud join 0
