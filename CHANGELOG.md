# Changelog

All notable changes to **ShakeCursor** are documented in this file.

## [1.4.2] - 2027-01-01

> **5,854 lines of code** in a single C# file (`ShakeCursor.cs`), compiling to **~135 KB** with zero external DLLs, **0.5 - 1.5 MB idle RAM**, and **0% idle CPU**.

### Added
- **Home Inline Quick-Toggles:** Added working toggle switches directly on Home dashboard cards (**Shake-to-Locate**, **Pointer Motion Blur**, **Cursor Idle Fade**, **Global Hotkeys**, and **Fullscreen Auto-Pause**) so features can be toggled in one click.
- **1-Click Quick Presets:** Added Quick Preset bars for **Shake Detection** (*Subtle*, *Balanced*, *Snappy*, *Large*), **Pointer Motion Blur** (*Subtle*, *Balanced*, *Cinematic*), and **Cursor Idle Fade** (*Quick*, *Balanced*, *Gentle Dim*).
- **Per-Monitor v2 DPI Awareness:** Added `SetProcessDpiAwarenessContext` (`PER_MONITOR_AWARE_V2`) and DPI-scaled layout/scroll metrics so the Settings UI stays razor-sharp at 125%–150%+ Windows scaling.
- **Hide to Tray on Close (`×`):** Added a **Hide to tray on close** toggle in Settings with a one-time close-behavior prompt, replacing the redundant footer **Hide to Tray** button and anchoring **Pause All** cleanly to the right edge.
- **Single-Instance Guard:** Re-launching `ShakeCursor.exe` while already running now brings up the existing Settings window instead of spawning a duplicate tray icon and mouse hook.
- **Native Windows 11 Iconography & Visual Polish:** Upgraded sidebar and Home card icons to **Segoe Fluent Icons** (with automatic `Segoe MDL2 Assets` fallback on Windows 10) inside dead-centered accent-tinted badges, added high-contrast vertical sidebar and card gradients, matched the title bar color (`DWMWA_CAPTION_COLOR`) to Light/Dark/AMOLED themes, and switched hover pointers from legacy WinForms `Cursors.Hand` to the native Windows system hand cursor.
- **Theme-Aware Disabled Dimming:** Inactive/paused tiles dim with darker recessed cards in Dark and Light modes, while **AMOLED** keeps pure-black outline-only cards and fades only the text.

### Changed
- **Shake Detection Defaults (`Balanced`):** Updated default **Minimum Shake Distance** from `80 px` to **`400 px`** and **Shrink-Back Delay** from `0.5 s` to **`0.3 s`** (`Snappy` preset uses `0.1 s`).

### Fixed
- **Faded Cursor Motion Blur Trail:** Fixed a race where moving an idle-faded cursor caused `MotionBlurEngine` to snapshot the still-faded pointer; initialized `WindowsFormsSynchronizationContext` on startup, added a `60 ms` post-restore settle window (`IsFadedOrSettling`), locked `GrabSprite` under `_cursorApiLock`, and invalidated stale sprite caches on restore.
- **Zero-Syscall Mouse Hook Path:** Cached virtual screen dimensions in `MotionBlurEngine` instead of calling `GetSystemMetrics` on every mouse move.
- **Home Label Mnemonic:** Disabled mnemonic parsing on dashboard card titles so `Settings & Theme` renders without an underline.

---

## [1.4.1] - 2026-12-28

> **5,000+ lines of code** maintained in a single C# file (`ShakeCursor.cs`) with zero external DLLs, **0.5 - 1.5 MB idle RAM**, and **0% idle CPU**.

### Fixed
- **Persistent Pause State Across Restarts:** Made `settings.ini` writes atomic (`File.Replace` via temp file) to prevent truncation during fast Windows shutdowns, and bumped version to `1.4.1` so the Windows Startup folder copy auto-updates cleanly.

---

## [1.4.0] - 2026-12-26

> Single C# source file (`ShakeCursor.cs`) with zero external DLLs, **0.5 - 1.5 MB idle RAM**, and **0% idle CPU**.

### Added
- **Cursor Idle Fade (Experimental):** Smoothly fades the cursor out after inactivity and restores it instantly on mouse movement, click, or scroll. Includes a dedicated left-rail section with **Idle Timeout** (`1 - 60 s`), **Fade Duration** (`0 - 3000 ms`), and **Minimum Opacity** (`0 - 90%`), plus a tray menu toggle.
- **Global Hotkeys:** Added a dedicated **Global Hotkeys** section to toggle **Pause / Resume All**, **Shake-to-Locate**, **Pointer Motion Blur**, and **Cursor Idle Fade** system-wide without opening the tray, complete with click-to-record boxes, conflict detection, and a Windows shortcut collision warning.
- **4-State System Tray Icon:** Displays a trailed cursor when Pointer Motion Blur is active vs. a standard cursor when off, paired with the green Play / red Pause badge for Shake-to-Locate.
- **Desktop Marquee Fade Section:** Added a left-rail roadmap placeholder for the upcoming Desktop Marquee Fade feature.
- **Expanded About Credits:** Added clickable GitHub links in the About page crediting `sidlikesgrapess`, `Nuzza`, and `Twilight0Sparkle`.

### Fixed
- **Persistent Pause State:** Saves and restores the Shake-to-Locate pause state (`ShakePaused`) across restarts.
- **Toggle Switch Animations:** Fixed toggle switches skipping their smooth slide animation when clicked in Settings.
- **Idle CPU & RAM Optimization:** Armed `IdleFadeEngine` for the remaining inactivity window instead of fixed-interval polling and backed off idle polling over elevated windows to maintain **0% idle CPU** and **0.5 - 1.5 MB idle RAM**.

---

## [1.3.6] - 2026-12-25

> Still **< 100 KB (~99.5 KB)** in a single C# file (`ShakeCursor.cs`) with **~0.7 MB idle RAM** and **0% idle CPU**.

### Added
- **AMOLED Dark Theme:** Added pure-black `#000000` **AMOLED** mode as a 4th theme option alongside `System`, `Light`, and `Dark` in **Settings → App Theme**.
- **First-Run AMOLED Popup:** Displays a one-time prompt on launch letting users switch to the new **AMOLED** theme immediately with a single click.

### Changed
- **Hide Above Speed Range (`0–300 cm/s`):** Lowered the minimum **Hide Above Speed** threshold from `20 cm/s` to `0 cm/s` (with `1 cm/s` mouse-wheel steps) and added a warning whenever set to `0 cm/s`.

---

## [1.3.5] - 2026-12-23

> **4,099 lines of code in a single C# file (`ShakeCursor.cs`)** — packing both **Shake-to-Locate** and **Pointer Motion Blur** together with a complete **Fluent Design Settings UI**, zero external dependencies, and **~0.5 MB idle RAM**.

### Fixed
- **Pointer Motion Blur RAM Cutdown (~13–15 MB → ~0.5 MB idle):** Replaced per-frame `List<CopyItem>` allocations with pre-allocated `CopyItem[612]` and `Sample[512]` buffers, added partial `inked`-rect canvas wipes and dirty-row `Marshal.Copy`, switched to `UpdateLayeredWindowIndirect` dirty-rect updates, and added `1×1` overlay shrinking + canvas/sprite release + working-set trim after 1.5 s idle.
- **Enlarged Cursor + Motion Blur Desync & 32 px Reset:** Moved cursor blanking/restoring to a dedicated `HideLoop` thread with a `pictureOf` handshake and shared `_cursorApiLock`, added live sprite resizing so the blur trail scales with the enlarged cursor, and wired unblanking to restore the active enlarged cursor size instead of resetting to `32 px`.
- **Start Menu / Shell Cursor Vanishing, Minimize, Taskbar & Task Manager Fixes:** Pauses blur only over modal Windows 11 shell overlays (`Start`, `Search`, `Notification Center`) so the real cursor never vanishes, keeps motion blur active over the **Taskbar** and after minimizing Settings, and adds a lightweight `GetCursorPos` fallback poll so motion blur continues working over elevated windows like **Task Manager**.
- **Custom Fluent Scrollbar:** Replaced the generic white WinForms scrollbar with a thin, theme-aware custom `FluentScrollPanel` / `FluentScrollBar` in both Dark and Light modes while preserving 1-step mouse-wheel scrolling on sliders.
- **UI Polish & Contrast:** Refined Dark mode to a `#18191C` canvas with frosted elevated cards and sharp fonts, strengthened Light mode sidebar contrast, and updated the About page GitHub link to a readable cyan colour.

### Changed
- **Unified Footer Pause Button:** Renamed to **Pause All / Resume All** to pause and resume both Shake-to-Locate and Pointer Motion Blur together (remembering prior states and syncing toggles/tray icon live).
- **Display-Aware Motion Blur Pacing:** Uses real monitor refresh rate (`500 / hz`) and physical `PixelsPerCm` via `GetDeviceCaps`, filters >40% teleport jumps, adds 16 ms speed-crossing debounce, and enables `PROCESS_POWER_THROTTLING_IGNORE_TIMER_RESOLUTION` on Windows 11.
- **Rate-Limit-Free Update Checker:** Switched `UpdateChecker` to `HEAD /releases/latest` redirect inspection to avoid GitHub REST API rate limits.

---

## [1.3.0] - 2026-12-22

### Added
- **Fluent Design Settings UI:** Collapsible left navigation rail with smooth slide animations, Windows 11-style animated pill toggle switches, custom rounded sliders, rounded dropdown menu, and a centered responsive layout.
- **Pointer Motion Blur (Experimental):** Optional fading afterimage trail fed directly from the low-level mouse hook (`WH_MOUSE_LL`), using a standalone click-through layered overlay window (`BlurOverlayForm`). Defaults: **50%** Trail Opacity, **25 ms** Trail Length, **20 cm/s** Minimum Blur Speed, **20 cm/s** Hide Above Speed, and **Hide the real cursor when moving very fast** enabled.
- **Master Toggle for Shake-to-Locate:** Added an **Enable Shake-to-Locate** switch at the top of **Shake Detection** (synced with tray Pause/Resume).
- **Decoupled Tray Controls:** Added **Pause Pointer Motion Blur** alongside **Pause Shake Detection** in the system tray menu.
- **Context-Aware Reset Defaults:** Resets only Shake Detection on the Shake Detection page, only Pointer Motion Blur on the Pointer Motion Blur page, and all settings on Home / Settings / About.
- **Inline Update Status:** Check for updates directly on Home and Settings with an inline status indicator (`Up to date` + last-checked timestamp, or clickable `Update available`) without popup dialogs.
- **Windows Accent Colour Sync:** Active navigation indicator and UI accents now follow your Windows accent colour automatically.
- **Bright Orange "Experimental" Badge:** Highlighted the **Pointer Motion Blur** page header with an orange pill badge.

### Changed
- Renamed the **System** navigation tab and page to **Settings**.
- **Shake Reversals** slider mouse-wheel increment changed from `3` steps to **`1` step** per scroll tick.
- Deferred the 8-shake recommended window prompt via `BeginInvoke` and cleared slider drag capture on `MouseCaptureChanged`/`LostFocus` to prevent the slider from sticking on hover.
- Updated `MotionBlurEngine` to pump messages on an STA thread (`BlurOverlayForm`), bind `_memDc` to the screen DC, and call `GdiFlush()` before `UpdateLayeredWindow` to fix the opaque black box rendering bug.

### Known Issues (Targeted for v1.3.5)
- **Start menu z-order:** With Pointer Motion Blur enabled, the overlay sits behind Windows 11 shell surfaces (Start, Search, Notification Center) and can briefly hide the cursor when moving into them.
- **Enlarged cursor + Motion Blur desync:** Moving while enlarged may show a small-cursor trail and briefly flash a big-cursor trail (~1 s) during shrink-back depending on the hovered cursor state (e.g., Arrow vs. I-Beam).
- **Big cursor restore after fast flick:** Restoring from blanking calls `SPI_SETCURSORS`, which resets the cursor to `32 px` instead of restoring the active enlarged size.
- **High RAM with Pointer Motion Blur:** Memory usage rises to ~13–15 MB while Pointer Motion Blur is active.
- **UI polish:** Right-side scrollbar uses the default white theme, Dark mode surface tint is slightly heavy, and the Light mode sidebar needs slightly darker contrast.
- **Footer Pause/Resume button:** Currently only pauses Shake Detection.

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