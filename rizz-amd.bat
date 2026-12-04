@echo off
chcp 65001 >nul
setlocal EnableExtensions DisableDelayedExpansion
title RIZZ AMD

REM ============================================================================
REM  RIZZ AMD - launcher and engine bootstrap (Wave 14 / Stage 3.8)
REM
REM  GUI:  rizz-amd.exe            CLI:  rizz-amd.bat --no-gui [flags]
REM  Help: rizz-amd.bat --help
REM
REM  Load order: built-in defaults -> config.bat (or legacy rizz_config.bat)
REM              -> custom_env.bat -> command-line flags
REM ============================================================================

set "ROOT=%~dp0"
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"

REM Clear inherited engine variables so every run is deterministic.
for /f "delims==" %%V in ('set VICTORY_ 2^>nul') do set "%%V="

set "CLI=0"
if not "%~1"=="" set "CLI=1"
set "SKIP_GUI=0"
set "NO_PAUSE=0"
set "NO_WAIT=0"
set "DO_WARM=0"
set "DUMP_ONLY=0"
set "SHOW_HELP=0"
set "PRESET="
set "CLI_FG="

:parse_cli
if "%~1"=="" goto cli_done
if /I "%~1"=="--no-gui" set "SKIP_GUI=1"
if /I "%~1"=="--fg" set "CLI_FG=1"
if /I "%~1"=="--nofg" set "CLI_FG=0"
if /I "%~1"=="--main" set "PRESET=main"
if /I "%~1"=="--safe" set "PRESET=safe"
if /I "%~1"=="--boost" set "PRESET=boost"
if /I "%~1"=="--warm" set "DO_WARM=1"
if /I "%~1"=="--no-wait" set "NO_WAIT=1"
if /I "%~1"=="--no-pause" set "NO_PAUSE=1"
if /I "%~1"=="--dump" set "DUMP_ONLY=1"
if /I "%~1"=="--help" set "SHOW_HELP=1"
if /I "%~1"=="-h" set "SHOW_HELP=1"
shift
goto parse_cli
:cli_done

if "%SHOW_HELP%"=="1" goto usage

REM No arguments: hand over to the graphical launcher.
if "%CLI%"=="1" goto after_gui
if not exist "%ROOT%\rizz-amd.exe" goto after_gui
start "" "%ROOT%\rizz-amd.exe"
exit /b 0
:after_gui

call :set_defaults
if exist "%ROOT%\config.bat" (
  call "%ROOT%\config.bat"
) else if exist "%ROOT%\rizz_config.bat" (
  call "%ROOT%\rizz_config.bat"
)
if exist "%ROOT%\custom_env.bat" call "%ROOT%\custom_env.bat"
if not defined PRESET goto presets_done
if /I "%PRESET%"=="safe" call :set_safe
if /I "%PRESET%"=="boost" call :set_boost
if /I "%PRESET%"=="main" call :set_main
:presets_done
if defined CLI_FG call :set_fg

if /I not "%RIZZ_CONSOLE%"=="series-x" set "RIZZ_CONSOLE=series-s"
if not defined RIZZ_RUNTIME set "RIZZ_RUNTIME=%ROOT%\RIZZ_AMD.exe"
call :apply_dirs

REM Frame generation requires single-frame submits and look-ahead off.
if "%RIZZ_FRAMEGEN%"=="1" (
    set "VICTORY_FIDELITYFX_FRAMEGEN=1"
    set "VICTORY_FRAMEGEN_HUDLESS=1"
    set "VICTORY_FRAMEGEN_AHEAD=0"
    set "VICTORY_SUBMIT_FRAMES=1"
) else (
    set "VICTORY_FIDELITYFX_FRAMEGEN=0"
)

if "%DUMP_ONLY%"=="1" goto dump
if "%DO_WARM%"=="1" goto warm

if not exist "%RIZZ_RUNTIME%" goto no_runtime
if not exist "%GAME_EXE%" goto no_game
if /I "%GAME_EXE%"=="%RIZZ_RUNTIME%" goto wrong_exe
if /I "%GAME_EXE%"=="%ROOT%\rizz-amd.exe" goto wrong_exe

set "FG_LABEL=OFF (pure native)"
if "%RIZZ_FRAMEGEN%"=="1" set "FG_LABEL=ON (FSR 3.1.6 HUDLess 2x)"

echo ============================================================================
echo  RIZZ AMD  ^|  Wave 14 - Stage 3.8  ^|  profile: %RIZZ_PROFILE%  ^|  console: %RIZZ_CONSOLE%
echo  Frame generation: %FG_LABEL%
echo  Controls: F2 or ~ = mouse look  ^|  F3 = FPS HUD
echo ============================================================================

pushd "%ROOT%"
if "%NO_WAIT%"=="1" (
    start "" /B /ABOVENORMAL "%RIZZ_RUNTIME%" run --console %RIZZ_CONSOLE% "%GAME_EXE%" --execute %RIZZ_EXTRA_ARGS%
) else (
    start "" /WAIT /B /ABOVENORMAL "%RIZZ_RUNTIME%" run --console %RIZZ_CONSOLE% "%GAME_EXE%" --execute %RIZZ_EXTRA_ARGS%
)
popd
if "%NO_PAUSE%"=="0" pause
exit /b 0

:dump
echo # RIZZ AMD resolved environment
echo GAME_DIR=%GAME_DIR%
echo GAME_EXE=%GAME_EXE%
set RIZZ_
set VICTORY_
if "%NO_PAUSE%"=="0" pause
exit /b 0

:warm
call :run_warm
if "%NO_PAUSE%"=="0" pause
exit /b 0

:no_runtime
echo ============================================================================
echo  [!] Runtime not found: "%RIZZ_RUNTIME%"
echo  Re-extract the complete RIZZ AMD release into one folder.
echo ============================================================================
if "%NO_PAUSE%"=="0" pause
exit /b 1

:no_game
echo ============================================================================
echo  [!] Game executable not found: "%GAME_EXE%"
echo  Start rizz-amd.exe and pick your .exe with Browse,
echo  or edit config.bat and set GAME_DIR / GAME_EXE.
echo ============================================================================
if "%NO_PAUSE%"=="0" pause
exit /b 1

:wrong_exe
echo ============================================================================
echo  [!] Do not point the launcher at RIZZ_AMD.exe or rizz-amd.exe.
echo  Select the game executable instead.
echo ============================================================================
if "%NO_PAUSE%"=="0" pause
exit /b 1

:usage
echo.
echo  RIZZ AMD - launcher and engine bootstrap
echo.
echo    rizz-amd.exe                   open the graphical launcher
echo    rizz-amd.bat --no-gui          start the engine with saved settings
echo    rizz-amd.bat --fg / --nofg     force frame generation on / off
echo    rizz-amd.bat --main / --safe   apply the Main or Safe preset
echo    rizz-amd.bat --boost          low-FPS profile: tight VRAM + FSR upscaling
echo    rizz-amd.bat --warm            warm the shader pipelines, then exit
echo    rizz-amd.bat --dump            print the resolved environment and exit
echo    rizz-amd.bat --no-pause        do not wait for a key when finished
echo    rizz-amd.bat --no-wait         do not wait for the game to exit
echo.
echo  Settings:  rizz_config.bat (saved by the launcher)
echo  Game:      config.bat
echo  Extras:    custom_env.bat (raw batch lines, optional)
echo.
exit /b 0

REM ============================================================================
REM  Subroutines
REM ============================================================================

:set_defaults
set "RIZZ_PROFILE=main-native"
set "RIZZ_FRAMEGEN=0"
set "RIZZ_CONSOLE=series-s"
set "RIZZ_RUNTIME="
set "VICTORY_FILL_TITLE=1"
set "VICTORY_TEXTURE_FILL=1"
set "VICTORY_AMBIENT=1.0"
set "VICTORY_AMBIENT_AIR=1.6"
set "VICTORY_AMBIENT_REFLECT=1.1"
set "VICTORY_AMBIENT_SHADE=0.6"
set "VICTORY_TEXTURE_BUDGET_MB=2048"
set "VICTORY_TEXTURE_STORE=0"
set "VICTORY_MAP_LEAN=1"
set "VICTORY_INPLACE_MB=2048"
set "VICTORY_WINDOW_KB=64"
set "RIZZ_EXTRA_ARGS="
set "RIZZ_WARM_JOBS=6"
set "RIZZ_WARM_MODE=used"
set "GAME_DIR="
set "GAME_EXE="

set "VICTORY_FSR_PC=1"
set "VICTORY_SCALAR_SPLITS=0"
set "VICTORY_SHOW_AFTER=1"
set "VICTORY_KEEP_SHOWN=2"
set "VICTORY_TEXTURE_AWAY_MS=10000"
set "VICTORY_TEXTURE_NO_WAIT=1"
set "VICTORY_TEXTURE_LOOK_MS=350"
set "VICTORY_SKIP_PIPELINES=240cb516c1af0bc3"

set "VICTORY_FIDELITYFX_FRAMEGEN=0"
set "VICTORY_FRAMEGEN_AHEAD=1"
set "VICTORY_SUBMIT_FRAMES=2"
set "VICTORY_FRAMEGEN_EMA=1"
set "VICTORY_FRAMEGEN_HUDLESS=1"
set "VICTORY_ALLOW_TEARING=1"
set "VICTORY_VSYNC=0"
set "VICTORY_FRAME_INTERVAL_MS=0"
set "VICTORY_TITLE_FPS=60"

set "VICTORY_FILE_PHYSICAL=0"
set "VICTORY_STAGING_BAR=0"
set "VICTORY_STAGE3_UNPIN_AFFINITY=1"
set "VICTORY_LANE_CORE=1"
set "VICTORY_HEAP_RECHECK=0"
set "VICTORY_WC_NO_BACK=1"
set "VICTORY_WC_KEEP_STORES=1"
set "VICTORY_WC_NO_BACK_MIN_KB=256"
set "VICTORY_JOIN_PARTS=12"
set "VICTORY_THIN=1"
set "VICTORY_THIN_THREADS=5"
set "VICTORY_LAND_THREADS=2"
set "VICTORY_LAND_SKIP=1"
set "VICTORY_WIDE_BACK=1"
set "VICTORY_WIDE_SPIN=0"
set "VICTORY_HELPER_PRIORITY=1"

set "VICTORY_COMPUTE_WAIT_MS=5000"
set "VICTORY_COMPUTE_LATE_WAIT_MS=400"
set "VICTORY_SCREEN_WAIT_MS=500"
set "VICTORY_PIPELINE_WAIT_MS=200"
set "VICTORY_PIPELINE_FIRST_WAIT_MS=12"
set "VICTORY_PIPELINE_FIRST_CS_MS=20"
set "VICTORY_PIPELINE_WORKERS=2"
set "VICTORY_SCREEN_WORKERS=1"
set "VICTORY_LIBRARY=1"
set "VICTORY_LIBRARY_STORE_LATER=1"
set "VICTORY_LIBRARY_SAVE_S=60"
set "VICTORY_PIPELINE_BOOK=1"

set "VICTORY_CARD_STEPS=2"
set "VICTORY_PLACED_ORDER=1"
set "VICTORY_FETCH_CHECK=1"
set "VICTORY_RELAY=2"
set "VICTORY_RELAY_COPY=1"
set "VICTORY_CARD_REHASH_RUNS=1"
set "VICTORY_JOIN_COPIES=1"
set "VICTORY_JOIN_BARRIERS=1"
set "VICTORY_UP_QUEUE=1"
set "VICTORY_INDIRECT_WINDOW=0"
set "VICTORY_INDIRECT_BATCH=1"
set "VICTORY_MAP_THREADS=1"
set "VICTORY_CARD_AWAKE=1"
set "VICTORY_UPLOAD_AHEAD=1"
set "VICTORY_HOLES_ONCE=30"
set "VICTORY_FILE_CACHE=1"
set "VICTORY_CLOSED_PLAN=1"
set "VICTORY_PORT_JOURNAL=1"
set "VICTORY_PORT_GUARD=1"
set "VICTORY_PORT_DESCRIPTORS=1"
set "VICTORY_SWEEP_ASYNC=1"

set "VICTORY_RESIDENCY=1"
set "VICTORY_SEGMENT_TIGHT=92"
set "VICTORY_WAIT_RESIDENT=textures"
set "VICTORY_SCRATCH_SPARE_MB=128"
set "VICTORY_READ_KEEP_MB=32"
set "VICTORY_STAGING_IDLE_MS=1500"
set "VICTORY_WINDOW_IDLE_MS=2500"
set "VICTORY_KEEP_FREED=0"
set "VICTORY_LIST_IDLE_MOST=512"
set "VICTORY_LIST_IDLE_TRIM_S=60"
set "VICTORY_LATE_WAIT_LISTS=256"
set "VICTORY_BURY_LAG=4"
set "VICTORY_SNAPSHOT_POOL=32"

set "VICTORY_SKIP_INTRO=0"
set "VICTORY_KBM_PC=1"
set "VICTORY_PANEL=1"
set "VICTORY_PANEL_POS=top-right"

set "VICTORY_TEXTURE_KEEP_PERCENT="
set "VICTORY_TEXTURE_ROOM_PERCENT="
set "VICTORY_TEXTURE_STAGE_MB="
set "VICTORY_STAGING_MAX_MB="
set "VICTORY_WINDOW_BUDGET_MB="
set "VICTORY_SEND_SPARE_MB="
set "VICTORY_CARD_BUFFERS_MIN_KB="
set "VICTORY_CARD_BUFFERS_MB="
set "VICTORY_CARD_ROOM_FOR_TARGETS_MB="
exit /b 0

:set_main
set "RIZZ_PROFILE=main-native"
set "RIZZ_CONSOLE=series-x"
set "VICTORY_FRAMEGEN_AHEAD=1"
set "VICTORY_SUBMIT_FRAMES=2"
set "VICTORY_ALLOW_TEARING=1"
set "VICTORY_VSYNC=0"
set "VICTORY_THIN_THREADS=5"
set "VICTORY_FILE_PHYSICAL=0"
set "VICTORY_STAGING_BAR=0"
set "VICTORY_SEGMENT_TIGHT=92"
set "VICTORY_STAGING_IDLE_MS=1500"
set "VICTORY_WINDOW_IDLE_MS=2500"
set "VICTORY_SCRATCH_SPARE_MB=128"
set "VICTORY_READ_KEEP_MB=32"
set "VICTORY_LIST_IDLE_MOST=512"
set "VICTORY_LIST_IDLE_TRIM_S=60"
set "VICTORY_LATE_WAIT_LISTS=256"
set "VICTORY_SNAPSHOT_POOL=32"
set "VICTORY_TEXTURE_KEEP_PERCENT="
set "VICTORY_TEXTURE_ROOM_PERCENT="
set "VICTORY_TEXTURE_STAGE_MB="
set "VICTORY_STAGING_MAX_MB="
set "VICTORY_WINDOW_BUDGET_MB="
set "VICTORY_SEND_SPARE_MB="
set "VICTORY_CARD_BUFFERS_MIN_KB="
set "VICTORY_CARD_BUFFERS_MB="
set "VICTORY_CARD_ROOM_FOR_TARGETS_MB="
exit /b 0

:set_safe
set "RIZZ_PROFILE=safe"
set "RIZZ_CONSOLE=series-s"
set "VICTORY_ALLOW_TEARING=0"
set "VICTORY_VSYNC=1"
set "VICTORY_SUBMIT_FRAMES=1"
set "VICTORY_THIN_THREADS=4"
set "VICTORY_FILE_PHYSICAL=1"
set "VICTORY_STAGING_BAR=0"
set "VICTORY_SEGMENT_TIGHT=85"
set "VICTORY_TEXTURE_KEEP_PERCENT=54"
set "VICTORY_TEXTURE_ROOM_PERCENT=74"
set "VICTORY_TEXTURE_STAGE_MB=64"
set "VICTORY_STAGING_MAX_MB=96"
set "VICTORY_STAGING_IDLE_MS=1000"
set "VICTORY_WINDOW_BUDGET_MB=96"
set "VICTORY_WINDOW_IDLE_MS=2000"
set "VICTORY_SEND_SPARE_MB=24"
set "VICTORY_SCRATCH_SPARE_MB=32"
set "VICTORY_READ_KEEP_MB=16"
set "VICTORY_CARD_BUFFERS_MIN_KB=128"
set "VICTORY_CARD_BUFFERS_MB=768"
set "VICTORY_CARD_ROOM_FOR_TARGETS_MB=1536"
set "VICTORY_LIST_IDLE_MOST=128"
set "VICTORY_LIST_IDLE_TRIM_S=30"
set "VICTORY_LATE_WAIT_LISTS=128"
set "VICTORY_SNAPSHOT_POOL=24"
exit /b 0

:set_boost
call :set_safe
set "RIZZ_PROFILE=boost"
set "VICTORY_ALLOW_TEARING=1"
set "VICTORY_VSYNC=0"
set "VICTORY_SEGMENT_TIGHT=80"
set "VICTORY_TEXTURE_KEEP_PERCENT=40"
set "VICTORY_TEXTURE_ROOM_PERCENT=65"
set "VICTORY_RENDER_SCALE=0.7"
set "VICTORY_UPSCALER=7"
set "VICTORY_INPLACE=3"
set "VICTORY_WINDOW_KB=64"
exit /b 0

:set_fg
set "RIZZ_FRAMEGEN=%CLI_FG%"
if "%CLI_FG%"=="1" if "%RIZZ_PROFILE%"=="main-native" set "RIZZ_PROFILE=main-fg"
if "%CLI_FG%"=="0" if "%RIZZ_PROFILE%"=="main-fg" set "RIZZ_PROFILE=main-native"
exit /b 0

:apply_dirs
if not exist "%ROOT%\cache" mkdir "%ROOT%\cache" >nul 2>&1
if not exist "%ROOT%\data" mkdir "%ROOT%\data" >nul 2>&1
if not exist "%ROOT%\logs" mkdir "%ROOT%\logs" >nul 2>&1
set "VICTORY_GAME_DIR=%GAME_DIR%"
set "VICTORY_CACHE_DIR=%ROOT%\cache"
set "VICTORY_DATA_DIR=%ROOT%\data"
set "VICTORY_FIDELITYFX_DIR=%ROOT%\fidelityfx"
set "VICTORY_LOG=warn,victory_gpu::host=info,victory_gpu::pipeline=info"
set "VICTORY_LOG_FILE=%ROOT%\logs\last_run.log"
exit /b 0

:run_warm
if not exist "%RIZZ_RUNTIME%" (
    echo [!] Runtime not found: "%RIZZ_RUNTIME%"
    exit /b 1
)
echo ============================================================================
echo  Shader warm-up - RIZZ AMD (%RIZZ_WARM_MODE% pipelines, %RIZZ_WARM_JOBS% jobs)
echo  Make sure the game is not running.
echo ============================================================================
pushd "%ROOT%"
if /I "%RIZZ_WARM_MODE%"=="all" (
    "%RIZZ_RUNTIME%" warm --jobs %RIZZ_WARM_JOBS%
) else (
    "%RIZZ_RUNTIME%" warm --used --jobs %RIZZ_WARM_JOBS%
)
popd
exit /b 0
