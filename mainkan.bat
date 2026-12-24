@echo off
rem Jalankan As-Siyadah tanpa membuka editor Godot.
setlocal
set "GODOT="
for /d %%D in ("%LOCALAPPDATA%\Microsoft\WinGet\Packages\GodotEngine.GodotEngine_*") do (
  for %%F in ("%%D\Godot_v*_win64.exe") do set "GODOT=%%F"
)
if not defined GODOT (
  echo Godot belum terpasang. Jalankan: winget install GodotEngine.GodotEngine
  pause
  exit /b 1
)
if not exist "%~dp0.godot" "%GODOT%" --headless --path "%~dp0." --import
start "" "%GODOT%" --path "%~dp0."
