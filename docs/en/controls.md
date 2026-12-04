# Controls

![Controls page](../screenshots/launcher-controls.png)

The title only understands an Xbox controller. RIZZ AMD either passes a real XInput pad through, or translates the keyboard into the pad the title expects.

## At a glance

| Input | Action |
|---|---|
| <kbd>F2</kbd> or <kbd>~</kbd> | release or grab the mouse (mouse look) |
| <kbd>F3</kbd> | telemetry HUD on / off |

Frame generation and FSR are **startup** settings: set them in the launcher (Display & Frame Gen / AMD & FSR) before pressing Launch. The runtime has no in-game switch for them, and the HUD reports `FG / X2 FG` FPS once frame generation is on.

## Keyboard as a gamepad (no pad connected)

With **PC keyboard & mouse** enabled (Controls page), the runtime translates:

| Keyboard | Xbox pad |
|---|---|
| <kbd>W</kbd><kbd>A</kbd><kbd>S</kbd><kbd>D</kbd> | left stick |
| <kbd>I</kbd><kbd>J</kbd><kbd>K</kbd><kbd>L</kbd> | right stick |
| Arrow keys | D-pad |
| <kbd>Enter</kbd> | A |
| <kbd>Backspace</kbd> | B |
| <kbd>X</kbd> | X |
| <kbd>Y</kbd> | Y |
| <kbd>Q</kbd> / <kbd>E</kbd> | left / right shoulder |
| <kbd>Z</kbd> / <kbd>C</kbd> | left / right trigger |
| <kbd>Esc</kbd> | Menu (Start) |
| <kbd>Tab</kbd> | View (Back) |

Notes:

- The translation is active while the game window has focus.
- Connect a real XInput pad and it takes over; the keyboard translation steps aside.
- The mouse drives the right stick (look). Tune it with `VICTORY_MOUSE_SENS` and `VICTORY_MOUSE_INVERT_Y` on the Controls page.
- **No remapping in this build.** The table above is fixed. `VICTORY_KEYS` / `VICTORY_KEYS_FILE` are diagnostics helpers that inject scripted key presses (`VICTORY_KEYS=30:Enter,35:X` presses Enter at 30 s and X at 35 s) - they are not a key-remap system.

## Gamepad

XInput, standard Xbox layout: A/B/X/Y, LB/RB, LT/RT, both sticks, D-pad, Menu (Start) and View (Back). The title decides what every button does; the runtime passes them through unchanged.

## Mouse

| Setting | Effect |
|---|---|
| `VICTORY_MOUSE_SENS` | look multiplier; unset = engine default |
| `VICTORY_MOUSE_INVERT_Y` | `1` flips vertical look |
| `VICTORY_KBM_PC` | `0` disables the keyboard translation (pad only) |

All three are on the **Controls** page and are saved to `rizz_config.bat`.

## Troubleshooting

- **The camera does not follow the mouse** - press <kbd>F2</kbd> or <kbd>~</kbd> to grab the mouse, and make sure the game window has focus.
- **Keys do nothing** - check that *PC keyboard & mouse* is on and that no pad is connected; a connected pad always wins.
- **Mouse is too fast or too slow** - set sensitivity between 0.5 and 2.0 and compare.
- **The title's own pause menu** - press <kbd>Esc</kbd> (Menu); the runtime unlocks the mouse for the title's menu.
