@echo off
rem Finds .NET SDK 11 and sets DOTNET_EXE, DOTNET_ROOT and PATH for the current window.
rem Search order: %LOCALAPPDATA%\dotnet11, then an SDK 11 installation available in PATH.

set "DOTNET_EXE="

if exist "%LOCALAPPDATA%\dotnet11\dotnet.exe" set "DOTNET_EXE=%LOCALAPPDATA%\dotnet11\dotnet.exe"

if not defined DOTNET_EXE (
    for /f "delims=" %%i in ('where dotnet 2^>nul') do (
        if not defined DOTNET_EXE (
            "%%i" --list-sdks 2>nul | findstr /r /c:"^11\." >nul && set "DOTNET_EXE=%%i"
        )
    )
)

if not defined DOTNET_EXE exit /b 1

for %%d in ("%DOTNET_EXE%") do set "DOTNET_ROOT=%%~dpd"
if "%DOTNET_ROOT:~-1%"=="\" set "DOTNET_ROOT=%DOTNET_ROOT:~0,-1%"
set "PATH=%DOTNET_ROOT%;%PATH%"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "DOTNET_NOLOGO=1"
exit /b 0
