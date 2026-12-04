# Запуск

1. Распакуйте весь архив в папку на быстром SSD — держите `D3D12\`, `fidelityfx\`, `presets\`, исполняемые файлы и лаунчер вместе.
2. Запустите `rizz-amd.exe`. При первом запуске открывается **My PC** — нажмите **Apply auto configuration**, чтобы настроить рантайм под ваше железо (ядра CPU, VRAM, RAM, файл подкачки). Затем нажмите **Browse** и выберите распакованный `.exe` игры (или задайте `GAME_DIR` / `GAME_EXE` в `config.bat`).
3. Выберите пресет справа в заголовке, поправьте что нужно на остальных страницах и нажмите **Launch**.
4. По желанию один раз нажмите **Warm Shaders** перед первым запуском.

Лаунчер пишет всё в `rizz_config.bat` рядом с исполняемыми файлами; в реестр ничего не сохраняется.

## Файлы настроек

| Файл | Кто пишет | Назначение |
|---|---|---|
| `config.bat` | лаунчер / вы | `GAME_DIR` и `GAME_EXE` |
| `rizz_config.bat` | лаунчер | все настройки (читаются при старте) |
| `custom_env.bat` | лаунчер / вы | необязательные строки `set`, читаются последними |

Порядок: встроенные значения → `config.bat` → `rizz_config.bat` → `custom_env.bat` → флаги CLI.

## CLI

```bat
rizz-amd.bat --no-gui            REM сохранённые настройки, без диалога
rizz-amd.bat --main --nofg       REM пресет Main, чистый нативный режим
rizz-amd.bat --main --fg         REM пресет Main, генерация кадров 2x
rizz-amd.bat --safe --nofg       REM пресет Safe для 8-12 ГБ VRAM
rizz-amd.bat --warm              REM прогреть пайплайны и выйти
rizz-amd.bat --dump              REM показать итоговое окружение
rizz-amd.bat --no-pause          REM не ждать нажатия клавиши
rizz-amd.bat --no-wait           REM не ждать выхода из игры
```

`rizz-amd.bat --help` выводит тот же список.

## Профили и пресеты

- `presets\1_Main_Native_Zero_Latency.bat` — профиль Main, чистый нативный рендер (`FG=0`, `VICTORY_FILE_PHYSICAL=0`, `VICTORY_STAGING_BAR=0`).
- `presets\2_Main_FrameGen_2x_Smooth.bat` — профиль Main с HUD-less генерацией кадров FSR 3.1.6 2x (`SUBMIT_FRAMES=1`, EMA-сглаживание).
- `presets\4_Safe_Mode_8GB_12GB_VRAM.bat` — безопасный режим для 8–12 ГБ VRAM / 16 ГБ RAM (`VICTORY_FILE_PHYSICAL=1`, сниженные бюджеты текстур и VRAM).

Для систем с 16 ГБ RAM рекомендуется файл подкачки 32–48 ГБ на SSD (`pagefile_16gb_ram.ps1`, также доступен через **Tools → 16 GB pagefile helper**).
