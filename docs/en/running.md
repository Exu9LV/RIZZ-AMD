# Running

1. Extract the full archive into a fast SSD folder — keep `D3D12\`, `fidelityfx\`, `presets\`, the executables and the launcher together.
2. Start `rizz-amd.exe`. On first run it opens **My PC** — press **Apply auto configuration** to tune the runtime for your hardware (CPU cores, VRAM, RAM, pagefile). Then click **Browse** and select your unpacked game `.exe` (or set `GAME_DIR` / `GAME_EXE` in `config.bat`).
3. Pick a preset on the right of the header, adjust anything you like on the other pages, then press **Launch**.
4. Optional: press **Warm Shaders** once before your first run.

The launcher writes everything to `rizz_config.bat` next to the executables; nothing is stored in the registry.

## Settings files

| File | Written by | Purpose |
|---|---|---|
| `config.bat` | launcher / you | `GAME_DIR` and `GAME_EXE` |
| `rizz_config.bat` | launcher | every launcher setting (re-read on start) |
| `custom_env.bat` | launcher / you | optional raw `set` lines, sourced last |

Precedence: built-in defaults → `config.bat` → `rizz_config.bat` → `custom_env.bat` → CLI flags.

## CLI

```bat
rizz-amd.bat --no-gui            REM saved settings, no dialog
rizz-amd.bat --main --nofg       REM Main preset, pure native
rizz-amd.bat --main --fg         REM Main preset, frame generation 2x
rizz-amd.bat --safe --nofg       REM Safe preset for 8-12 GB VRAM
rizz-amd.bat --warm              REM warm pipelines, then exit
rizz-amd.bat --dump              REM print the resolved environment
rizz-amd.bat --no-pause          REM do not wait for a key
rizz-amd.bat --no-wait           REM do not wait for the game to exit
```

`rizz-amd.bat --help` prints the same list.

## Profiles and presets

- `presets\1_Main_Native_Zero_Latency.bat` — Main profile, pure native (`FG=0`, `VICTORY_FILE_PHYSICAL=0`, `VICTORY_STAGING_BAR=0`).
- `presets\2_Main_FrameGen_2x_Smooth.bat` — Main profile with FSR 3.1.6 HUD-less Frame Generation 2x (`SUBMIT_FRAMES=1`, EMA pacing).
- `presets\4_Safe_Mode_8GB_12GB_VRAM.bat` — Safe mode for 8–12 GB VRAM / tight 16 GB RAM (`VICTORY_FILE_PHYSICAL=1`, tighter texture and VRAM budgets).

On 16 GB RAM systems a 32–48 GB SSD pagefile is recommended (`pagefile_16gb_ram.ps1`, also reachable from **Tools → 16 GB pagefile helper**).
