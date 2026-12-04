# Troubleshooting

- **Launcher does not open:** start `rizz-amd.bat --no-gui` instead — the CLI path needs no GUI. The launcher only needs .NET Framework 4.8, which ships with Windows 10 (1903+) and Windows 11; if it still fails, check `logs\launcher_error.log`.
- **Out of memory / black screen on 8–12 GB VRAM or 16 GB RAM:** switch to the **Safe · 8–12 GB** preset (or `presets\4_Safe_Mode_8GB_12GB_VRAM.bat`), keep frame generation off, and configure a 32–48 GB SSD pagefile (`pagefile_16gb_ram.ps1`).
- **Why are `VICTORY_FILE_PHYSICAL` and `VICTORY_STAGING_BAR` disabled by default?** Windows 10 WDDM 2.7 and non-ReBAR setups do not expose GPU upload BAR heaps, and file-backed physical sections can stall slower drives. Main defaults to `0` for broad stability; Safe mode turns `VICTORY_FILE_PHYSICAL=1` on when needed.
- **The game executable is not found:** use Browse in the launcher or set `GAME_DIR` / `GAME_EXE` in `config.bat`.
- **Windows Defender false positives:** unsigned open-source binaries commonly trigger ML warnings. Verify every binary against [`SHA256SUMS.txt`](../../SHA256SUMS.txt), use **Tools → Verify binaries**, or build from the GPL sources.
- **Bug reports:** run `collect_logs.bat` (or **Tools → Export diagnostics**). Usernames and the game path are redacted automatically; attach the generated `logs\bug_report_*.txt` to a [GitHub Issue](https://github.com/Exu9LV/RIZZ-AMD/issues).
