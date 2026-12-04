@echo off
setlocal
REM ============================================================================
REM  PRESET 2: Main - smooth frame generation 2x (FSR 3.1.6 HUDLess + EMA)
REM ============================================================================
for %%I in ("%~dp0..") do set "ROOT=%%~fI"
call "%ROOT%\rizz-amd.bat" --no-gui --main --fg
