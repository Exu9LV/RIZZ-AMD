# Безопасность, контрольные суммы и сборка из исходников

## Проверка бинарников

Не доверяйте неподписанным бинарникам. Сверяйте каждый исполняемый файл и DLL рантайма с [`SHA256SUMS.txt`](../../SHA256SUMS.txt):

```powershell
Get-FileHash .\RIZZ_AMD.exe, .\rizz-amd.exe -Algorithm SHA256
```

Или нажмите **Verify binaries** в лаунчере (страница Tools). Метаданные релиза (`source_commit`: `4af821b`, Wave 14 / Stage 3.8) записаны в [`WAVE.json`](../../WAVE.json).

## Пересборка лаунчера

Лаунчер — самостоятельное приложение C# WinForms, которое собирается компилятором из состава .NET Framework, поэтому на Windows 10/11 ничего дополнительно устанавливать не нужно:

```bat
tools\build_launcher.bat
```

Команда собирает `tools\launcher\*.cs` в `rizz-amd.exe` и при отсутствии создаёт `tools\launcher\app.ico`. Весь код интерфейса (тема, виджеты, каталог настроек, ввод-вывод конфигурации, окно) лежит в `tools\launcher\`.

Пересоздать только иконку:

```powershell
pwsh -NoProfile -File tools\make_icon.ps1
```

Бинарники рантайма собираются из исходников Wave 14 (`4af821b`) цепочкой MSVC Rust (`cargo xtask agility`, затем `cargo build --release --locked -p victory --bin victory` с `RUSTFLAGS=-C target-cpu=x86-64-v3`).

## Ребрендинг строк рантайма

`tools\rebrand_runtime.ps1` заменяет встроенные строки `RAZDA4A XEN` в `RIZZ_AMD.exe` на `RIZZ AMD`, сохраняя длину в байтах, поэтому указатели и упакованные таблицы строк остаются валидными. Запуск с `-Verify` только проверяет бинарник, ничего не меняя.

## Лицензия

Распространяется по [GPL-3.0-or-later](../../LICENSE). Сторонние DLL рантайма могут иметь отдельные условия лицензии.
