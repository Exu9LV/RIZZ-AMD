@echo off
REM ============================================================================
REM  Builds rizz-amd.exe (the RIZZ AMD launcher) with the .NET Framework C# compiler.
REM  Requires Windows 10/11 with .NET Framework 4.8 (included in Windows).
REM  Usage: tools\build_launcher.bat
REM ============================================================================
setlocal
set "TOOLS=%~dp0"
set "ROOT=%TOOLS%.."
pushd "%ROOT%"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] csc.exe not found. Install .NET Framework 4.8.
    popd
    exit /b 1
)

if not exist "tools\launcher\app.ico" (
    echo [info] app.ico missing - generating it...
    powershell -NoProfile -ExecutionPolicy Bypass -File "tools\make_icon.ps1" || goto :fail
)

"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 ^
  /win32icon:"tools\launcher\app.ico" ^
  /out:"rizz-amd.exe" ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
  "tools\launcher\Program.cs" ^
  "tools\launcher\Theme.cs" ^
  "tools\launcher\Widgets.cs" ^
  "tools\launcher\Catalog.cs" ^
  "tools\launcher\AutoConfig.cs" ^
  "tools\launcher\UnifiedMemory.cs" ^
  "tools\launcher\OverlayForm.cs" ^
  "tools\launcher\SaveArchive.cs" ^
  "tools\launcher\FolderBrowserForm.cs" ^
  "tools\launcher\ConfigStore.cs" ^
  "tools\launcher\Hardware.cs" ^
  "tools\launcher\MainForm.cs" ^
  "tools\launcher\AssemblyInfo.cs"
if errorlevel 1 goto :fail

echo [OK] Built rizz-amd.exe
popd
exit /b 0

:fail
echo [ERROR] Launcher build failed.
popd
exit /b 1
