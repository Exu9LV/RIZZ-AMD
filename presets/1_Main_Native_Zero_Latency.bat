@echo off
setlocal
REM ============================================================================
REM  PRESET 1: Main - pure native (zero latency, Stage 3.8 recommended)
REM ============================================================================
for %%I in ("%~dp0..") do set "ROOT=%%~fI"
call "%ROOT%\rizz-amd.bat" --no-gui --main --nofg
