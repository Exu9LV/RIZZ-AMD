# RIZZ AMD

**RIZZ AMD is an open-source Win64 (PE32+) and Direct3D 12 compatibility runtime with a graphical launcher**, tuned for real-world performance on everyday hardware: 6-core CPUs, 16 GB RAM, and AMD Radeon RDNA2+ graphics. You supply your own target executable and content.

The package ships **two launchers in one executable**: a one-screen `rizz-amd.exe` (console profile, output resolution, FSR, frame generation, shader warm-up, save import, Launch) and the full launcher with every runtime knob, presets and diagnostics, opened with `rizz-amd.exe --classic`.

![RIZZ AMD one-screen launcher](docs/screenshots/launcher-simple.png)

![RIZZ AMD classic launcher (--classic)](docs/screenshots/launcher.png)

## What is in the box

| File | Purpose |
|---|---|
| `rizz-amd.exe` | Launcher — simple one-screen mode by default, full mode with `--classic` |
| `rizz-amd.bat` | Scriptable bootstrap and CLI entry point (the launcher uses it too) |
| `RIZZ_AMD.exe` | Wave 14 / Stage 3.8 runtime with bundled Agility SDK 1.620.2 |
| `warm_shaders.bat` | Pre-compiles the pipelines in use into the shader cache |
| `presets\*.bat` | Main · Native, Main · FG 2x and Safe · 8–12 GB shortcuts |
| `D3D12\`, `fidelityfx\` | Agility SDK runtime and FidelityFX 3.1.6 DLLs |

## Requirements

- Windows 10 or 11, 64-bit.
- An `x86-64-v3` CPU (AVX2).
- AMD Radeon RDNA2 or newer with DirectX 12 Ultimate mesh shaders, 8–16 GB VRAM.
- 16 GB RAM and an SSD.
- **No extra runtime to install:** the launcher targets .NET Framework 4.8, which is part of Windows 10 (1903+) and Windows 11.

## Quick start

1. Extract the entire package into one SSD folder — keep `D3D12\`, `fidelityfx\`, `presets\` and the executables together.
2. Start `rizz-amd.exe`.
3. Click **Browse** and select your unpacked game `.exe` (saved to `config.bat`). On first start the launcher opens **My PC** — press **Apply auto configuration** to tune the runtime for the detected hardware.
4. Pick a preset, adjust anything you like, then press **Launch**.
5. Optional: press **Warm Shaders** once before your first run — the first launch otherwise compiles PSO shaders for 1–3 minutes.

## FSR4 in this runtime

The title's own Xbox FidelityFX DLL (`amd_fidelityfx_upscaler_xbox.dll`) only contains fixed-resolution Quality tables, so FSR4 fails with `received 960x540` or `maxUpscaleSize ... received 1280x720`. The launcher's **Upscaling** mode therefore sets the only combination that works:

```
RIZZ_CONSOLE=series-x
VICTORY_OUTPUT=1920x1080
VICTORY_FSR_PC=1
VICTORY_FSR_4K=quality
VICTORY_FFX_SCALE=0.6667
VICTORY_FIDELITYFX_DIR=<package>\fidelityfx
VICTORY_COMPILER_GUARD=1
```

`VICTORY_FIDELITYFX_DIR` must point at the bundled DX12 FidelityFX DLLs; the Xbox variant in the game folder cannot do full-range upscaling. Without FSR the launcher runs native 1080p/720p and does not touch the upscaler.

If the AMD shader compiler itself fails, **AMD compiler DLL...** installs a chosen `amdxc64.dll` next to the launcher (it is loaded before the system copy) with a timestamped backup.

## The launcher

### One-screen launcher (default)

Starting `rizz-amd.exe` with no arguments opens this window. It contains only what a run needs:

- **Console** — Series S (Lockhart) or Series X (Anaconda), passed to the runtime as `--console`.
- **Output resolution** — 1280x720, 1920x1080, 2560x1440 or 3840x2160 (`VICTORY_OUTPUT`).
- **Upscaling (FidelityFX)** with **FSR scale** — when ticked it sets the only FSR4-compatible profile (Series X, 1920x1080, 0.6667, DX12 FidelityFX folder).
- **Frame generation** — FSR 3.1.6 2x, off by default.
- **Warm shaders** — runs `rizz-amd.bat --warm` in the background (pipeline pre-compile).
- **Import save (ZIP)** — restores the save folder from an archive, with a backup of the current save.
- **AMD compiler DLL...** — installs a chosen `amdxc64.dll` next to the launcher.
- **Save** and **Launch**.

### Classic launcher (`--classic`)

Run `rizz-amd.exe --classic` for the full interface. Every setting the runtime reads is available there and persisted to disk. The screenshots below show this classic interface.

- **My PC** — detects your CPU, GPU, VRAM, RAM, pagefile and Windows build, then **Auto configuration** picks the profile, worker counts and budgets for this exact machine.
- **Game & Launch** — target executable, extra command-line arguments, an engine binary override (`RIZZ_RUNTIME`) for newer fork runtimes, intro skip, optional status overlay (live FG/FPS strip while playing), shader warm-up jobs.
- **Controls** — the keyboard-as-gamepad map, mouse sensitivity and Y inversion, and the runtime hotkeys.
- **Display & Frame Gen** — FSR 3.1.6 frame generation, EMA smoothing, look-ahead, submitted frames, HUD-less capture, tearing / VSync, frame-interval cap, output resolution, render scale, FPS HUD and its corner.
- **AMD & FSR** — FidelityFX upscaler, upscaler mode (the title's own vs FidelityFX), FidelityFX and render scale, FSR 4K mode, output resolution, RDNA shader paths, GPU adapter match and the D3D12 debug layer.
- **Unified Memory** — the Xbox memory map next to your VRAM/RAM/pagefile, a fit verdict, and one-click console profiles (console model, matching budget preset, in-place title memory, copy-window size) plus the zero-copy UMA and renderer-port switches, the 16 GB / 720p / memory-saver plans and the pagefile helper.
- **Rendering Quality** — ambient light terms (scene, air, reflections, shade, ray-traced, settle), scalar splits, texture streaming timings, texture fill and texture budgets.
- **Shaders & Pipelines** — skip hash, pipeline library cache, save interval, worker threads and every wait cap.
- **Memory & VRAM** — residency, segment tightness, staging / window / scratch budgets, idle trims, lists and pools.
- **Threads & CPU** — worker pool sizes, lane/core binding, affinity virtualisation, spinning, join parts, write-combine memory.
- **Upload & Relay** — card steps, relay levels, descriptor ports, indirect batching, file-backed uploads and BAR staging.
- **Advanced** — raw `custom_env.bat` lines, config file shortcuts, reload from disk.
- **Tools** — warm shaders, verify binaries against `SHA256SUMS.txt`, export a sanitized diagnostics report, back up saves, **export/import the save as a ZIP**, configure a 16–32 GB pagefile, open logs or the README.

The sidebar also shows a live hardware preflight (GPU, VRAM, RAM) and warns you when the detected card falls outside the supported range.

![My PC page with auto configuration](docs/screenshots/launcher-system.png)

![Display and frame generation page](docs/screenshots/launcher-display.png)

![AMD and FSR page](docs/screenshots/launcher-amd.png)

Console model (`Series S` / `Series X`) is selectable and is passed to the runtime as `--console`; FSR 4K additionally needs Series X and a 3840×2160 output mode. Vulkan is not a Windows path for this runtime — it renders through Direct3D 12; on Linux the same binary runs through Proton/VKD3D.

### Xbox unified memory on a PC

A console shares one pool between CPU and GPU. A PC does not: the title's memory lives in system RAM and the card reads it over PCIe, so a compatibility layer has to keep copies and refresh them. RIZZ AMD narrows the gap rather than pretending it does not exist:

- the title sees a real console memory model (`--console series-x` = 16 GB, 10 GB fast + 3.5 GB slow + 2.5 GB system; `--console series-s` = 10 GB, 8 GB + 2 GB);
- **Unified Memory** compares that pool with your VRAM, RAM and pagefile and applies the budget preset that actually fits, with a warning when the console pool is larger than your card;
- the zero-copy paths (`VICTORY_INPLACE`, `VICTORY_STAGE3_UMA_SECTION`, `VICTORY_PORT_CONSTANTS`) keep title memory in place instead of copying it, and `VICTORY_WINDOW_KB` controls how finely changes are tracked;
- on an AMD APU the memory really is unified, and these paths matter most; on a discrete card Resizable BAR helps the same way;
- a fixed 32–48 GB SSD pagefile is part of the recipe — a console has no commit limit to hit.

![Unified Memory page](docs/screenshots/launcher-memory.png)

## Presets

| Preset | What it does |
|---|---|
| **Main · Native** | Stage 3.8 defaults for 12–16 GB VRAM, frame generation off, lowest latency. |
| **Main · FG 2x** | Same profile with FSR 3.1.6 HUD-less frame generation 2x and single-frame submission pacing. |
| **Safe · 8–12 GB** | Tight VRAM budgets, `VICTORY_FILE_PHYSICAL=1`, VSync on, frame generation off for 8–12 GB cards. |
| **Balanced** | 1080p output, 0.85 render scale with FidelityFX upscaling, texture cap 2048, longer texture look-ahead and in-place memory - the quality/FPS middle ground for 12 GB cards. |
| **Memory saver** | Caps held texture levels (`VICTORY_HELD_LEVELS=1`), texture/card budgets and in-place size, and turns on lean mapping - smallest RAM/VRAM footprint. |
| **Boost FPS** | Low-FPS rescue: Safe budgets with 80 % segment tightness and 40/65 % texture caps, in-place memory (`VICTORY_INPLACE=3`), 64 KiB copy windows, Series S console model and FidelityFX upscaling at 0.7 render scale. |

Presets are starting points: every value they set can be changed afterwards, and the active preset is highlighted only while all of its values still match.

## Settings files and CLI

| File | Contents |
|---|---|
| `config.bat` | `GAME_DIR` / `GAME_EXE` — the game target, written by the launcher or edited by hand. |
| `rizz_config.bat` | Every launcher setting, generated on save. Re-read on every start. |
| `custom_env.bat` | Optional raw batch lines, sourced last (power users). |

Load order: built-in defaults → `config.bat` → `rizz_config.bat` → `custom_env.bat` → command-line flags.

```bat
REM GUI
rizz-amd.exe

REM headless with saved settings
rizz-amd.bat --no-gui

REM force a preset for one run
rizz-amd.bat --no-gui --safe --nofg
rizz-amd.bat --no-gui --main --fg

REM pre-compile pipelines, then exit
rizz-amd.bat --warm

REM print the fully resolved environment (everything the runtime will see)
rizz-amd.bat --dump
```

`rizz-amd.bat --help` lists every flag. `rizz-amd.exe --reset` rewrites `rizz_config.bat` with the default Main profile while keeping your game target and extra environment.

## Performance (Wave 14)

Native FPS (frame generation off) is always reported separately from FSR 3.1.6 Frame Generation 2x display FPS.

| System | Native FPS | Frame time p50 / p99 | Display FPS (FG 2x) |
|---|---:|---:|---:|
| Ryzen 5 5600, RX 9060 XT 16 GB, 16 GB DDR4 — open world | 17.8–19.9 | 52–56 / 78–92 ms | 35–40 |
| Ryzen 5 5600, RX 9060 XT 16 GB, 16 GB DDR4 — 10k draws | 16.3–17.0 | 58–60 / 83–96 ms | 32–34 |
| Ryzen 7 7800X3D, RX 9060 XT 16 GB | ~31 | — | 62–63 |
| Ryzen 5 5500X3D, RX 7600 8 GB, Safe Mode | 12.7 | 68.9 / 242.3 ms | 24.9 |

Measured at 1080p, ray tracing off, warm shader cache. See [docs/en/performance.md](docs/en/performance.md) for details.

## Troubleshooting

- **Launcher does not start** — run `rizz-amd.bat --no-gui` as a fallback; the CLI path does not need the GUI stack.
- **Game executable not found** — use Browse, or edit `GAME_DIR` / `GAME_EXE` in `config.bat`.
- **Black screen or out of memory on 8–12 GB VRAM** — apply the Safe preset, keep frame generation off, and set a 32–48 GB pagefile (`pagefile_16gb_ram.ps1`).
- **Low FPS (single digits) with VRAM LOCAL above BUDGET in the HUD** — press **Boost FPS**, warm the shaders first, close browsers/launchers, and check that the overlay strip reports FSR as FidelityFX. Budget spill to shared memory is what turns 30 FPS into 4.
- **Windows Defender flags the archive or `.exe`** — unsigned open-source binaries often trigger ML heuristics. Verify hashes against [`SHA256SUMS.txt`](SHA256SUMS.txt) or use **Tools → Verify binaries**.
- **Bug reports** — `collect_logs.bat` (or **Tools → Export diagnostics**) writes a sanitized report to `logs\` with usernames and the game path removed.

More: [Running](docs/en/running.md) · [Performance](docs/en/performance.md) · [Changelog](docs/en/changelog.md) · [Troubleshooting](docs/en/faq-and-troubleshooting.md) · [Security and building](docs/en/security-and-build.md).

## Verify and license

```powershell
Get-FileHash .\RIZZ_AMD.exe, .\rizz-amd.exe -Algorithm SHA256
```

Compare with [`SHA256SUMS.txt`](SHA256SUMS.txt), or press **Verify binaries** in the launcher.

Distributed under [GPL-3.0-or-later](LICENSE). Third-party runtime DLLs may carry separate license terms.
