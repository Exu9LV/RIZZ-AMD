# Security, checksums and building from source

## Verify binaries

Never trust unsigned binaries blindly. Verify every executable and runtime DLL against [`SHA256SUMS.txt`](../../SHA256SUMS.txt):

```powershell
Get-FileHash .\RIZZ_AMD.exe, .\rizz-amd.exe -Algorithm SHA256
```

Or press **Verify binaries** in the launcher (Tools page). Release metadata (`source_commit`: `4af821b`, Wave 14 / Stage 3.8) is recorded in [`WAVE.json`](../../WAVE.json).

## Rebuilding the launcher

The launcher is a self-contained C# WinForms application built with the C# compiler that ships with the .NET Framework, so no SDK installation is required on Windows 10/11:

```bat
tools\build_launcher.bat
```

That compiles `tools\launcher\*.cs` into `rizz-amd.exe` and regenerates `tools\launcher\app.ico` if it is missing. All UI code (theme, widgets, catalog, config I/O, window) lives in `tools\launcher\`.

To regenerate the icon only:

```powershell
pwsh -NoProfile -File tools\make_icon.ps1
```

The runtime binaries are produced from the Wave 14 (`4af821b`) source tree with the MSVC Rust toolchain (`cargo xtask agility`, then `cargo build --release --locked -p victory --bin victory` with `RUSTFLAGS=-C target-cpu=x86-64-v3`).

## Rebranding the runtime strings

`tools\rebrand_runtime.ps1` rewrites the embedded `RAZDA4A XEN` product strings in `RIZZ_AMD.exe` to `RIZZ AMD` using byte-length-preserving replacements, so pointers and packed string tables stay valid. Run it with `-Verify` to check a binary without changing it.

## License

Distributed under [GPL-3.0-or-later](../../LICENSE). Third-party runtime DLLs may carry separate license terms.
