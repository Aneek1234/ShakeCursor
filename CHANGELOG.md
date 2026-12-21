# Changelog

All notable changes to **ShakeCursor** are documented in this file.

## [1.2.1] - 2026-12-21

### Added
- **Auto-Pause in Fullscreen Apps:** Added an `AutoPauseFullscreen` toggle (in both Settings and the system tray menu) using `SHQueryUserNotificationState` so shake detection automatically pauses during fullscreen games, videos, and presentations.
- **Automatic Startup Self-Update:** Running a newer `ShakeCursor.exe` outside the Startup folder now detects any older copy in `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`, closes the old process, replaces the file, and relaunches the updated version automatically.

### Fixed
- **Reset Defaults Theme Sync:** Clicking **Reset Defaults** now calls `ApplyTheme()` immediately so the UI switches back to `System` theme without reopening Settings.
- **Live Theme Sync for `AboutForm`:** `AboutForm` now listens for `SystemEvents.UserPreferenceChanged` and updates live when Windows switches between Light and Dark mode.
- **Debounced Config Writes:** Slider drags now use a `350 ms` debounce timer (`_saveTimer`) instead of writing `settings.ini` on every pixel move, flushing immediately on hide/close.
- **Resource Cleanup:** Explicitly disposes `_trayMenu` inside `ShakeCursorContext.Dispose`.
- **VS Code Warning Guard:** Wrapped `#pragma warning disable CA1416` in `#if NET5_0_OR_GREATER` so VS Code stays quiet while C# 5 `csc.exe` compiles cleanly with zero warnings.

---

## [1.2.0] - 2026-12-21

### Added
- **Theme Selector (`System` / `Light` / `Dark`):** Added a Theme dropdown in Settings to follow Windows light/dark mode automatically or lock ShakeCursor to Light or Dark. Persisted via `ThemeMode` in `%APPDATA%\ShakeCursor\settings.ini`.
- **Live Theme Sync:** Settings listens for `SystemEvents.UserPreferenceChanged` and updates the UI (title bar, controls, and buttons) immediately without restarting when set to `System` or when changing the dropdown.
- **GitHub Update Checker:** Added an optional startup auto-update check (`AutoCheckUpdates`) and a manual **Check Now** button in Settings to check GitHub Releases for newer versions.
- **About Dialog:** Added `AboutForm` accessible from Settings and the system tray menu with version info, credits, and a clickable repository link.
- **Crash-Safe Cursor Recovery:** Persists a `CursorsModified` flag in `settings.ini` so default Windows cursors are automatically restored on next launch if the app exits unexpectedly while enlarged.

### Fixed
- **About Dialog Title Bar Theme:** `AboutForm` now uses the resolved theme mode instead of always querying the OS dark mode state.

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