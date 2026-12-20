### `CHANGELOG.md`

```markdown
# ShakeCursor

A lightweight, zero-dependency, macOS-style **Shake-to-Locate** cursor utility for Windows written in a single C# file (`.NET Framework 4.x`). Shake your mouse rapidly left and right to temporarily enlarge the pointer across all system cursor states.

> **⚠️ Windows 11 Smart App Control False Flag Notice**
>
> Because `ShakeCursor.exe` is an independent open-source release without a paid commercial code-signing certificate, **Windows 11 Smart App Control** may block downloaded copies of `ShakeCursor.exe` without offering a *"Run anyway"* button.
>
> **How to run it safely without disabling Windows security:**
> Compile `ShakeCursor.cs` locally using Windows' built-in C# compiler (`csc.exe`). Locally compiled binaries are not flagged by Smart App Control:
>
> ```cmd
> C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ /out:ShakeCursor.exe ShakeCursor.cs
> ```
>
> *(Alternatively, if you prefer running the precompiled executable from Releases, you may turn off Smart App Control in Windows Security — note that Microsoft makes turning it back on require a Windows reset.)*

---

## Features (v1.1.1)

- **Single-File & Lightweight:** Compiled binary is ~32.5 KB with no external DLLs, installers, or background runtimes required.
- **Scales All Standard Cursor States:** Enlarges arrow, text I-beam, hand pointer, resize arrows, crosshair, busy/working cursors, and more.
- **Customizable Settings UI:** Open from the system tray (double-click icon or right-click → **Open Settings**) with hover tooltips on every control:
  - **Enlarged Cursor Size** (`32 px` – `128 px`, default `96 px`)
  - **Minimum Shake Distance** (`30 px` – `800 px`, default `80 px`)
  - **Minimum Shake Speed** (`400 px/s` – `2500 px/s`, default `1200 px/s`)
  - **Shake Reversals** (`2` – `8` shakes, default `4`)
  - **Shake Detection Window** (`0.10 s` – `1.50 s`, default `0.55 s`) — widen for `6`–`8` shakes or tighten to prevent false triggers
  - **Shrink-Back Delay** (`0.0 s` – `3.0 s`, default `0.5 s`)
- **Smart 8-Shake Prompt:** When setting **Shake Reversals** to `8` while the detection window is under `1.00 s`, a once-per-session prompt offers to switch the window to the recommended `1.10 s`.
- **Fixed `Test Size` Preview:** Clicking **Test Size** holds the enlarged cursor for a dedicated `1.5 s` preview, independent of your **Shrink-Back Delay**.
- **SnapTrackBar Controls:** Click along any slider track to jump in clean increments, drag smoothly, or use Left/Right arrow keys for fine adjustment.
- **Live System Tray Controls:** Active (green play) / Paused (red pause) status badge icon with **Pause Shake Detection**, **Open Settings**, **Start at Startup**, and **Quit**.
- **Automatic Memory Cleanup:** Disposes UI resources and trims the working set when returning to idle or closing the Settings window.
- **Portable Config Persistence:** Saves preferences automatically to `%APPDATA%\ShakeCursor\settings.ini`.

---

## Build from Source

No Visual Studio or extra SDK is needed — Windows includes the C# 5 compiler (`csc.exe`) with `.NET Framework 4.x`:

1. Download `ShakeCursor.cs` from this repository.
2. Open **Command Prompt (`cmd`)** in the folder containing `ShakeCursor.cs`.
3. Run:
   ```cmd
   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ /out:ShakeCursor.exe ShakeCursor.cs

```

4. Double-click the newly created `ShakeCursor.exe`.

---

## Usage Tips

* **Pause while gaming or drawing:** Right-click the tray icon and select **Pause Shake Detection**, or click **Pause** inside Settings.
* **Hide to Tray vs. Exit:** Click **Hide to Tray** to keep ShakeCursor running in the background; clicking the window's `X` button exits the app completely.
* **Start at Startup:** Toggle via the tray menu to copy `ShakeCursor.exe` into your Windows Startup folder (or cleanly move it back to your Desktop when disabling).

---

## Author

Created by **Aneek** (`Aneek1234`)

Repository: [https://github.com/Aneek1234/ShakeCursor](https://github.com/Aneek1234/ShakeCursor)

```

---

### `CHANGELOG.md`

```markdown
# Changelog

All notable changes to **ShakeCursor** are documented in this file.

## [1.2.0]

### Added
- **Theme selector (`System` / `Light` / `Dark`):** Added a Theme dropdown in Settings to follow Windows light/dark mode automatically or lock ShakeCursor to Light or Dark. Persisted via `ThemeMode` in the config file.
- **Live theme sync:** Settings now listens for `SystemEvents.UserPreferenceChanged` and updates the UI (including title bar, controls, and buttons) immediately without restarting when set to `System` or when changing the dropdown.

### Fixed
- **About dialog title bar theme:** `AboutForm` now uses the resolved theme mode instead of always querying the OS dark mode state.

---

## [1.1.1] - 2026-12-19

### Added
- **Configurable Shake Detection Window Slider:** Added a new slider (`0.10 s` – `1.50 s`, default `0.55 s`, step `0.05 s`) persisted as `TimeWindowMs` in `%APPDATA%\ShakeCursor\settings.ini` so users can widen the window for `6`–`8` shakes or tighten it to avoid accidental triggers.
- **Once-Per-Session 8-Shake Prompt:** When setting **Shake Reversals** to `8` while the detection window is below `1.00 s`, ShakeCursor now shows a one-time-per-session prompt offering to apply the recommended `1.10 s` window.
- **Documentation Note for Smart App Control:** Added a prominent notice at the top of `README.md` explaining the Windows 11 Smart App Control false flag on unsigned downloaded executables and providing the one-line local `csc.exe` build command.

### Fixed
- **Executable Version Metadata (`0.0.0.0` → `1.1.1.0`):** Added assembly attributes (`AssemblyTitle`, `AssemblyDescription`, `AssemblyProduct`, `AssemblyCopyright`, `AssemblyVersion`, and `AssemblyFileVersion`) so Windows Explorer hover tooltips and **Properties → Details** display `1.1.1.0` accurately.
- **Fixed `Test Size` Preview Timer:** Decoupled the **Test Size** preview button from **Shrink-Back Delay** using a dedicated `1.5 s` hold timer so previews remain visible even when **Shrink-Back Delay** is set to `0.0 s`.
- **Settings Window Version & Tooltips:** Updated window title to `ShakeCursor v1.1.1 - Settings`, resized layout to fit the sixth slider cleanly, and updated button tooltips.

---

## [1.1.0] - 2026-12-12

### Added
- On-demand WinForms Settings UI with `SnapTrackBar` sliders, hover tooltips, **Reset Defaults**, **Test Size**, **Pause/Resume**, and **Hide to Tray**.
- Live Active/Paused system tray icon and context menu controls.
- Portable `%APPDATA%\ShakeCursor\settings.ini` configuration persistence.
- Startup folder installation/removal management and legacy registry cleanup.
- Memory and handle cleanup (`Dispose`, `DestroyIcon`, and working-set trimming).

### Known Issues (Resolved in v1.1.1)
- Executable version metadata displayed `0.0.0.0` in Explorer hover tooltips and Properties.
- Setting **Shake Reversals** to `8` could time out under the fixed `0.55 s` detection window.
- **Test Size** preview duration was tied to **Shrink-Back Delay**.

---

## [1.0.0] - 2026-12-10

### Added
- Initial zero-dependency single-file C# 5 (`.NET Framework 4.x`) Shake-to-Locate utility.
- Low-level mouse hook (`WH_MOUSE_LL`) and smooth cursor enlargement across standard Windows cursor states using `SetSystemCursor`.

```
