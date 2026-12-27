<p align="center">
  <img src="assets/logo.png" alt="ResSnap logo" width="128">
</p>

<h1 align="center">ResSnap</h1>

<p align="center">
  Switch between two screen settings (resolution and Hz) with a keyboard shortcut.
  <br>
  <a href="README.md">Français</a> · <strong>English</strong>
</p>

---

Made by **Razzia**.

**ResSnap** is a small community Windows tool that switches from one screen setting to another with a keyboard shortcut (for example 1920 × 1080 @ 400 Hz ↔ 1440 × 1080 @ 360 Hz).

## Features

- Two profiles: **A** (current screen resolution and refresh rate) and **B** (chosen screen, resolution and refresh rate).
- Global keyboard shortcut (default `F8`), editable, works in games and in the background.
- Linked applications: bind an `.exe` on the PC (list of open applications or disk browse) to a resolution. When that program starts, ResSnap applies it; when it closes, the previous resolution comes back quickly.
- Refresh rate choice: the resolution window of an `.exe` lists the refresh rates available for the chosen resolution on the monitor, in addition to custom values.
- Custom resolutions: type your own width, height and refresh rate, for profile B or for an `.exe`.
- Interface in 9 languages: French, English, Spanish, German, Portuguese, Italian, Russian, Chinese and Japanese. Pick the language at the top of the window.
- **Help** button at the top of the window: explains every section (profiles, hotkey, applications, safety) in the chosen language.
- Automatic return to A after N seconds if B is not confirmed (`Esc` / `Enter`), and return to the base resolution when ResSnap closes.
- Start Menu shortcut: type `ResSnap` in Windows search to open the app.
- Automatic detection of monitors and of the modes they really support.
- Dark interface, notification area icon, minimize to the hidden icons.
- Start with Windows (can be turned off).
- Settings saved in `%APPDATA%\ResSnap\settings.ini`.

## Usage

1. Download `ResSnap.exe` from the **Releases** page.
2. Run it. Windows may show a SmartScreen warning because the exe is not signed: click **More info** then **Run anyway**.
3. Pick profile B (screen, resolution, refresh rate) and change the shortcut if you want.
4. To make a program apply a resolution when it starts, click **Add an .exe**, choose the program from the list of open applications (or **Browse**), then pick its resolution and refresh rate. **Edit** changes the resolution, **Remove** deletes the rule.
5. Press the shortcut: the screen switches to B. Confirm to keep B, or let the timer bring A back.

No installation, no driver, no network connection. The app only writes its own settings, the Windows startup key, a Start Menu shortcut and the App Paths entry.

## Anti-cheat

ResSnap uses only public Windows functions: changing the resolution (`ChangeDisplaySettingsEx`), a global hotkey (`RegisterHotKey`) and reading the keyboard while a key is being captured. It does not write into games, does not read their memory, injects nothing and sends no input.

## Build

The code is C# 5 (WinForms, .NET Framework 4) with no external dependency. It builds with the `csc.exe` that ships with Windows:

```bash
bash tools/build.sh
```

The result is `dist/ResSnap.exe`.

## Project layout

| File | Role |
|---|---|
| `src/Program.cs` | Entry point and exe info |
| `src/Native.cs` | Windows calls (monitors, modes, hotkey, keyboard, registry) |
| `src/Lang.cs` | Interface translations |
| `src/Settings.cs` | Settings storage and start with Windows |
| `src/MainForm.cs` | Window, controls, notification icon |
| `src/MainForm.Logic.cs` | A ↔ B logic, confirmation, shortcut |
| `src/Controls.cs`, `src/FlatCombo.cs` | Theme and hand-drawn controls |
| `src/Overlay.cs` | Confirmation window |
| `src/AppDialog.cs` | Resolution dialog (presets, Hz list and custom values) |
| `src/AppPickerDialog.cs` | Application picker (open applications or browse) |
| `src/HelpDialog.cs` | Help window |
| `src/app.manifest` | DPI declaration |
| `tools/` | Build script and icon generator |

## License

MIT — see [LICENSE](LICENSE).
