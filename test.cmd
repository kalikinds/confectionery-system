@echo off
setlocal
cd /d "%~dp0"

call "scripts\dotnet-env.cmd"
if errorlevel 1 (
    echo [ERROR] .NET SDK 11 not found.
    echo Install .NET SDK 11 or restore the folder "%LOCALAPPDATA%\dotnet11".
    pause
    exit /b 1
)

"%DOTNET_EXE%" test "tests\ConfectionerySystem.Tests\ConfectionerySystem.Tests.csproj" -c Debug --nologo %*
if errorlevel 1 (
    echo.
    echo [ERROR] Tests failed.
    pause
)

endlocal
