# Technical changelog

## Launcher 2.0 — RIZZ AMD rebrand

- **New launcher `rizz-amd.exe`** replaces the old WPF launcher: nine pages exposing every runtime knob (display, quality, pipelines, memory, threads, upload, advanced), live hardware preflight, and a custom-painted dark UI with no external runtime requirement (.NET Framework 4.8, built into Windows).
- **My PC page** — reads CPU cores/threads, GPU, VRAM, RAM, free virtual memory, pagefile and Windows build, then one-click **Auto configuration** picks the profile, worker counts, warm-up jobs and segment tightness for that machine (personal toggles and the game path are preserved).
- **Overlay position** — the status strip now sits at the top of the window (Top left by default) instead of floating under the HUD; Game & Launch offers Top left / Top centre / Under the HUD, and the live FG/FPS line refreshes every second.
- **Live FG readout** — the status overlay now reads the game window title every second and shows native FPS, generated FG FPS and frame time (`FG ON 2x · 11 → 22 FPS · 93 ms`); it still falls back to the configured mode before the game window exists.
- **Resolution on the Display page** — output resolution (1080p / 1440p / 720p / 1664x936 / 4K or the title's own) and render scale are now also available on Display & Frame Gen.
- **Checked VIctory-Hydra (Stage 18)** — its RAM/VRAM split (`VICTORY_VRAM_ONLY_MIRRORS`, `VICTORY_VRAM_DISCARD_TEXTURES`, `VICTORY_TITLE_MEMORY_REAL`, `VICTORY_STREAM_POOL_MB`, `VICTORY_EXP_SECTION_MB`, 20 GB stream cache) is engine code and does not exist in this Wave 14 binary. The only switch both builds share, `VICTORY_CARD_CPU_HEAP`, is now exposed on Memory & VRAM and enabled by the Max FPS and Memory saver plans. Hydra targets NVIDIA RTX; on AMD pair **Engine binary** with an AMD fork instead.
- **Shadow blackness** — the launcher's ambient stand-in defaults were too low (`VICTORY_AMBIENT=0.75`), which turned shaded areas pure black. Defaults are now ambient 1.0, air 1.6, reflections 1.1 and the new `VICTORY_AMBIENT_SHADE=0.6`; all stay adjustable on Rendering Quality.
- **Legacy settings file retired** — `rizz_config.bat` from launcher 2.0 used to load after `config.bat` and silently override newer settings. `rizz-amd.bat` now prefers `config.bat` and only falls back to the legacy file when it is missing; the old file was renamed to `rizz_config.bat.bak`.
- **Memory-saving defaults** — every launch now sets `VICTORY_TEXTURE_BUDGET_MB=2048`, `VICTORY_TEXTURE_STORE=0`, `VICTORY_MAP_LEAN=1`, `VICTORY_INPLACE_MB=2048` and `VICTORY_WINDOW_KB=64` in the `rizz-amd.bat` defaults, so VRAM and RAM drop even when nobody touches the UI. Each stays overridable on Unified Memory and Rendering Quality. `VICTORY_HELD_LEVELS=1` remains a one-click Memory saver option because it softens distant textures.
- **Memory saver** — Unified Memory gained a third profile that caps the texture levels held (`VICTORY_HELD_LEVELS=1`), texture and card budgets, in-place size and window size, and turns on lean mapping (`VICTORY_MAP_LEAN=1`); aimed at the multi-gigabyte shared-memory footprint that fills 24 GB of RAM.
- **Fork-tuned defaults** — `VICTORY_FILL_TITLE=1` is now set by default: the RX 580 fork measured `VICTORY_RELAY=2 VICTORY_CARD_STEPS=2 VICTORY_FILL_TITLE=1` as its clean set (no stretched NPC meshes, ~175 ms at 1080p). The toggle lives on Upload & Relay.
- **Bring your own engine** — Game & Launch → Engine binary (`RIZZ_RUNTIME`) points `rizz-amd.bat` at a different runtime exe, for example a newer fork build; empty means `RIZZ_AMD.exe`, and a missing path is reported instead of launching nothing.
- **Fork switches that need a newer engine** — `VICTORY_MESH_SLOT_MB`, `VICTORY_TITLE_HIGHEST`, `VICTORY_SKIP_MOVIES`, `VICTORY_AUDIO` and the shader skip lists used by the RX 580 / ReVIctory forks are engine features that do not exist in this Wave 14 build; pair Engine binary with such a build to get them.
- **Resolution presets** — Display & Frame Gen gained 1080p native / 1440p + FSR 0.85 / 4K + FSR 0.5 buttons; output resolution and render scale remain independent settings.
- **Max FPS (no stutter) profile** — a My PC button that sets 1080p output, 0.7 render scale with FidelityFX, tight budgets, in-place memory, 64 KiB windows, texture cap 2048 and fill/store on, keeping frame generation off for the steadiest frame times.
- **Black texture patches** — the Balanced preset now enables `VICTORY_TEXTURE_FILL=1` and `VICTORY_TEXTURE_STORE=1`, which fills first-use texture pages instead of leaving them empty.
- **Copy paths instead of opening Explorer** — the folder buttons (save, logs, launch, README) put the path on the clipboard and show it in a dialog, because explorer.exe can fail to start (0xc0000142) or refuse access in some environments. Import and export report their result in a dialog.
- **Balanced preset** — 1080p output, 0.85 render scale with FidelityFX upscaling, texture size cap 2048, longer texture look-ahead (1000 ms), keep-shown 3, away timeout 20 s and in-place memory: the quality/FPS middle ground for 12 GB cards.
- **Save import location fix** — a save-only archive (for example `0009000000000001.zip`) is now written to `data\<title id>\saves\`, where the title actually reads it, instead of the `data\` root; full `data\` exports still restore the whole tree. Tools also gained **Copy save path**.
- **Save import fixes** — archives that keep everything under a leading `data/` folder are now unwrapped instead of landing in `data\data\`, Windows backslash entries are normalised, and the result is reported in a dialog and in `logs\launcher.log`; importing or exporting while the game runs now says so in a dialog.
- **Save export/import as ZIP** — Tools now packs `data\` into `saves-backup\rizz-save-<date>.zip` and restores any such archive, backing up the current save first; unsafe archive paths are refused and the game must be closed.
- **Lighting controls** — ambient shade, ray-traced ambient and ambient settle exposed on Rendering Quality, next to the existing scene/air/reflection multipliers; `VICTORY_TEXTURE_FILL` added as an Auto/On/Off switch for first-use textures (garbled UI text).
- **Status overlay refined** — compact one-line badge under the HUD that appears only when frame generation or scaling is active.
- **Controls page** — the keyboard-as-gamepad map, mouse sensitivity (`VICTORY_MOUSE_SENS`), Y inversion (`VICTORY_MOUSE_INVERT_Y`) and the runtime hotkeys, plus `docs/controls.md` (EN/RU). This build has no key-remapping system; the map is fixed.
- **Low-memory plans** — one-click **16 GB** and **720p** plans on the Unified Memory page: tight budgets, Series S memory model, in-place memory and FidelityFX upscaling at 0.7 / 0.5 render scale.
- **Frame generation is a startup setting** — the runtime has no in-game switch; the HUD reports `FG / X2 FG` FPS once it is on, and the status overlay shows the configured mode.
- **Boost FPS preset** — low-FPS rescue: Safe budgets tightened further (`VICTORY_SEGMENT_TIGHT=80`, texture keep/room 40/65 %), in-place title memory, 64 KiB copy windows, Series S console model and FidelityFX upscaling at a 0.7 render scale. Also available as `rizz-amd.bat --boost`.
- **Status overlay** — a small click-through strip shows the configured frame-generation and FSR mode while the game runs and closes with it (Game & Launch → Status overlay). The engine HUD already reports `FG / X2 FG` FPS when frame generation is on.
- **Launch guard** — a second press on Launch no longer starts a second game instance.
- **Unified Memory page** — the Xbox memory map (Series X: 16 GB = 10 GB fast + 3.5 GB slow + 2.5 GB system; Series S: 10 GB = 8 GB + 2 GB) next to the PC's VRAM, RAM and pagefile, a fit verdict, and one-click console profiles that set the console model, the matching budget preset, `VICTORY_INPLACE=3` and `VICTORY_WINDOW_KB`. The zero-copy UMA section switches and renderer port 1 are exposed as Auto/On/Off.
- **Presets carry a console model** — Main targets Series X, Safe targets Series S, and the launcher starts from the console model the detected PC can back.
- **AMD & FSR page** — FidelityFX upscaler on/off, upscaler mode (the title's own `6` vs FidelityFX `7`), FidelityFX and render scale (0.5–1.0), FSR 4K mode, output-resolution override, RDNA shader-path toggles, GPU adapter match and the D3D12 debug layer. The console model is selectable and passed as `--console series-s|series-x` (Series X is required for FSR 4K).
- **Presets**: Main · Native, Main · FG 2x and Safe · 8–12 GB. The active preset is highlighted only while its values still match.
- **Settings pipeline**: `config.bat` (game target), `rizz_config.bat` (all settings, written on save), `custom_env.bat` (raw extras, sourced last).
- **CLI**: `--no-gui`, `--fg` / `--nofg`, `--main` / `--safe`, `--warm`, `--dump`, `--no-pause`, `--no-wait`, `--help`; `rizz-amd.exe --reset` restores defaults.
- **Tools**: shader warm-up with configurable workers, SHA-256 verification against `SHA256SUMS.txt`, sanitized diagnostics export, save backup, 16–32 GB pagefile helper.
- **Warm-up fixes**: one console per click (double-click guard), and the engine call is now correct — "All pipelines" runs `warm --jobs N` (there is no `--all` flag), "Used pipelines" keeps `--used`.
- **HUD credit** now points to `GITHUB.COM/EXU9LV/RIZZ-AMD`.
- **Rebrand**: `RIZZ_XEN.exe` → `RIZZ_AMD.exe`, `RIZZ XEN.bat` → `rizz-amd.bat`, and every embedded `RAZDA4A XEN` string in the runtime replaced with `RIZZ AMD`.

## Wave 14 (Stage 3.8 — stable main)

Selected as the stable `main` release because it predates the post-Wave 14 descriptor/mesh regression (`9712f03`) while delivering peak Stage 3.8 native frame rates and memory stability.

- **`ro_tex_epoch` SRV invariance & 256-slot `FreshTable` bitmask:** read-only world textures are no longer invalidated on RTV/DSV/UAV changes; duplicate `early_textures` pass removed (`-93.5%` `early_t`).
- **`SharedShadowPool` & 16 GB RAM pool protection:** deferred buffer reuse via `victory-bury` and protection against periodic `UPLOAD_POOL` resets (`-542x` WDDM kernel allocations, `-3.7 GB` RAM working set).
- **Thread affinity virtualization (`VICTORY_STAGE3_UNPIN_AFFINITY=1`) & 6-core balance:** balanced worker scheduling (`THIN_THREADS=5`, `LAND_THREADS=2`, `WIDE_SPIN=0`, `LANE_CORE=1`).
- **Coherency & zero-hitch PSO pacing:** `VICTORY_WC_KEEP_STORES=1`, `VICTORY_WC_NO_BACK_MIN_KB=256`, `VICTORY_JOIN_PARTS=12`, FrameGen EMA smoothing (`VICTORY_FRAMEGEN_EMA=1`), and bounded first-wait cold PSO handling.
- **Safe default launch script (`rizz-amd.bat`):** Main profile defaults to `VICTORY_FILE_PHYSICAL=0` and `VICTORY_STAGING_BAR=0` for broader Windows 10/11 and non-ReBAR compatibility; Safe mode enables `VICTORY_FILE_PHYSICAL=1` and tighter VRAM budgets.
- **Includes Wave 11–13 foundations:** portable `x86-64-v3` binary, raw-twin foliage/prop geometry fix, RIZZ AMD launcher, optional intro skip, live shader compilation banner, bundled Agility SDK `1.620.2`, and 8 GB VRAM Safe mode.

### Wave 14 hotfix (Windows 10 Agility SDK)

- **Fixed immediate startup crash on Windows 10 (`hr=0x80070057` / `0xc0000005`):** rebuilt `RIZZ_AMD.exe` from the same Wave 14 (`4af821b`) source with `D3D12\D3D12Core.dll` present at build time so PE exports `D3D12SDKVersion=620` and `D3D12SDKPath=".\D3D12\"` are embedded and Windows 10 loads the bundled Agility SDK `1.620.2` instead of the in-box SM 6.5 runtime.
