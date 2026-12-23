@echo off
setlocal
cd /d "%~dp0"
set "DOTNET_ROOT=%LOCALAPPDATA%\BleachRPG\dotnet"
set "PATH=%DOTNET_ROOT%;%PATH%"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "ENGINE=%LOCALAPPDATA%\BleachRPG\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64.exe"
dotnet build game\BleachRpg.csproj --nologo || goto fail
start "" "%ENGINE%" --path "%CD%\game"
exit /b
:fail
pause
exit /b 1
