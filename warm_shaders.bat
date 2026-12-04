@echo off
REM ============================================================================
REM  RIZZ AMD - warm the shader pipeline cache before playing.
REM  Thin wrapper around: rizz-amd.bat --no-gui --warm
REM ============================================================================
chcp 65001 >nul
call "%~dp0rizz-amd.bat" --no-gui --warm %*
