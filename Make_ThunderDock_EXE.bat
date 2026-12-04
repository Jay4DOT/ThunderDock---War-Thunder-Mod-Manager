@echo off
setlocal
cd /d "%~dp0"

taskkill /f /im ThunderDock.exe >nul 2>&1

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "%CSC%" (
    echo Could not find Windows built-in C# compiler.
    pause
    exit /b 1
)

set "ICON_FLAG="
if exist "ThunderDock.ico" set "ICON_FLAG=/win32icon:ThunderDock.ico"

echo Building ThunderDock.exe using Windows built-in compiler (no downloads needed)...
"%CSC%" /nologo /target:winexe /optimize+ %ICON_FLAG% /out:"ThunderDock.exe" ^
  /r:System.dll ^
  /r:System.Core.dll ^
  /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll ^
  /r:System.IO.Compression.dll ^
  /r:System.IO.Compression.FileSystem.dll ^
  /r:System.Web.Extensions.dll ^
  "ThunderDock.cs"

if errorlevel 1 (
    echo.
    echo Build failed - please screenshot this error.
    pause
    exit /b 1
)

echo.
echo SUCCESS! ThunderDock.exe created! Launching now...
start "" "%~dp0ThunderDock.exe"
