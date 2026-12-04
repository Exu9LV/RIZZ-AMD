@echo off
setlocal
REM ============================================================================
REM  PRESET 2: Main — Smooth Frame Generation 2x (FSR 3.1.6 HUDLess + EMA)
REM ============================================================================
for %%I in ("%~dp0..") do set "ROOT=%%~fI"
call "%ROOT%\RIZZ-AMD.bat" --no-gui --main --fg
