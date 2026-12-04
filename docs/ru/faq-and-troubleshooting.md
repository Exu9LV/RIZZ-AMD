# Решение проблем

- **Лаунчер не открывается:** запустите `rizz-amd.bat --no-gui` — CLI-путь не требует графического интерфейса. Лаунчеру нужен только .NET Framework 4.8, который входит в Windows 10 (1903+) и Windows 11; если он всё равно падает, смотрите `logs\launcher_error.log`.
- **Нехватка памяти / чёрный экран на 8–12 ГБ VRAM или 16 ГБ RAM:** включите пресет **Safe · 8–12 GB** (или `presets\4_Safe_Mode_8GB_12GB_VRAM.bat`), не включайте генерацию кадров и задайте файл подкачки 32–48 ГБ на SSD (`pagefile_16gb_ram.ps1`).
- **Почему `VICTORY_FILE_PHYSICAL` и `VICTORY_STAGING_BAR` выключены по умолчанию?** На Windows 10 WDDM 2.7 и системах без ReBAR куча GPU Upload BAR недоступна, а файловые физические секции могут вызывать задержки на медленных дисках. В Main они отключены ради стабильности; Safe Mode включает `VICTORY_FILE_PHYSICAL=1` при нехватке RAM.
- **Не найден исполняемый файл игры:** нажмите Browse в лаунчере или задайте `GAME_DIR` / `GAME_EXE` в `config.bat`.
- **Ложное срабатывание Windows Defender:** неподписанные open-source бинарники часто вызывают ML-предупреждения. Проверьте файлы по [`SHA256SUMS.txt`](../../SHA256SUMS.txt), нажмите **Tools → Verify binaries** или соберите проект из исходников (GPL).
- **Отчёты об ошибках:** запустите `collect_logs.bat` (или **Tools → Export diagnostics**). Имена пользователей и путь к игре скрываются автоматически; прикрепите `logs\bug_report_*.txt` к [GitHub Issue](https://github.com/Exu9LV/RIZZ-AMD/issues).
