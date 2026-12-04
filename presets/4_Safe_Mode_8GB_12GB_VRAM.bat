@echo off
setlocal
REM ============================================================================
REM  PRESET 3: Safe mode - 8-12 GB VRAM compatibility (FG off, VSync on)
REM ============================================================================
for %%I in ("%~dp0..") do set "ROOT=%%~fI"
call "%ROOT%\rizz-amd.bat" --no-gui --safe --nofg
