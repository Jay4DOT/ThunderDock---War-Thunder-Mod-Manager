@echo off
setlocal
cd /d "%~dp0"

echo Checking for .NET 8 SDK...
set "HAS_SDK8=0"
for /f "tokens=1" %%v in ('dotnet --list-sdks 2^>nul') do (
    echo %%v | findstr /b "8." >nul 2>&1
    if not errorlevel 1 set "HAS_SDK8=1"
)

if "%HAS_SDK8%"=="1" goto :build_now

echo.
echo .NET 8 SDK is not installed on this PC yet.
echo.
echo You have two easy options:
echo   1. Install the free .NET 8 SDK now using Windows winget
echo   2. Or push this folder to GitHub so GitHub Actions builds ThunderDock.exe automatically
echo.
set "INSTALL_NOW="
set /p INSTALL_NOW="Install Microsoft .NET 8 SDK automatically now? [Y/N]: "
if /i "%INSTALL_NOW%"=="Y" goto :install_sdk

echo Opening Microsoft .NET 8 SDK download page...
start "" "https://dotnet.microsoft.com/download/dotnet/8.0"
pause
exit /b 1

:install_sdk
where winget >nul 2>&1
if errorlevel 1 goto :no_winget
echo Installing Microsoft.DotNet.SDK.8...
winget install --id Microsoft.DotNet.SDK.8 --exact --accept-source-agreements --accept-package-agreements
echo.
echo Installation finished! Close this window and double-click Build_DotNet8.bat again to build ThunderDock.exe.
pause
exit /b 0

:no_winget
echo winget not found. Opening Microsoft .NET 8 SDK download page...
start "" "https://dotnet.microsoft.com/download/dotnet/8.0"
pause
exit /b 1

:build_now
echo Publishing self-contained single-file ThunderDock.exe...
dotnet publish ThunderDock.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish

if not "%errorlevel%"=="0" goto :build_failed
if not exist "%~dp0publish\ThunderDock.exe" goto :build_failed

echo Generating SHA256SUMS.txt...
powershell -NoProfile -Command "$h = (Get-FileHash -Algorithm SHA256 '%~dp0publish\ThunderDock.exe').Hash.ToLower(); Set-Content -Path '%~dp0publish\SHA256SUMS.txt' -Value ($h + '  ThunderDock.exe') -Encoding ASCII"

echo.
echo SUCCESS! Built publish\ThunderDock.exe and publish\SHA256SUMS.txt
echo Upload BOTH ThunderDock.exe and SHA256SUMS.txt to your GitHub Release.
explorer.exe /select,"%~dp0publish\ThunderDock.exe"
pause
exit /b 0

:build_failed
echo.
echo Build failed! See the error message above.
pause
exit /b 1
