# ShakeCursor

A lightweight, zero-dependency, macOS-style **Shake-to-Locate** and **Pointer Motion Blur** utility for Windows—built in **4,130 lines of code inside a single C# file** (`.NET Framework 4.x`). Two full cursor features plus a complete Fluent Design Settings UI, all compiled from one self-contained source file with zero external DLLs.

> **Current Release:** `v1.3.5`
>
> | Single File | Codebase | Binary Size | Idle RAM | Idle CPU |
> | :---: | :---: | :---: | :---: | :---: |
> | **`ShakeCursor.cs`** | **4,100+ lines** | **< 100 KB** (~96.5 KB) | **~0.7 MB** | **0%** |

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

## Demo

https://github.com/user-attachments/assets/edb89bdf-37b6-4761-b434-39be4cf3896a

---

## Features (v1.3.5)

### Shake-to-Locate
- **Scales All Standard Cursor States:** Enlarges arrow, text I-beam, hand pointer, resize arrows, crosshair, busy/working cursors, and more.
- **Master Toggle:** Enable or disable Shake-to-Locate directly from the top of **Shake Detection** (synced with the tray Pause/Resume state).
- **Customizable Sliders** (with hover tooltips):
  - **Enlarged Cursor Size** (`32 px` – `128 px`, default `96 px`)
  - **Minimum Shake Distance** (`30 px` – `800 px`, default `80 px`)
  - **Minimum Shake Speed** (`400 px/s` – `2500 px/s`, default `1200 px/s`)
  - **Shake Reversals** (`2` – `8` shakes, default `4`; mouse wheel steps by `1`)
  - **Shake Detection Window** (`0.10 s` – `1.50 s`, default `0.55 s`) — widen for `6`–`8` shakes or tighten to prevent false triggers
  - **Shrink-Back Delay** (`0.0 s` – `3.0 s`, default `0.5 s`)
- **Smart 8-Shake Prompt:** When setting **Shake Reversals** to `8` while the detection window is under `1.00 s`, a once-per-session prompt offers to switch the window to the recommended `1.10 s`.
- **Fixed `Test Size` Preview:** Clicking **Test Size** holds the enlarged cursor for a dedicated `1.5 s` preview, independent of your **Shrink-Back Delay**.
- **Crash-Safe Cursor Recovery:** Persists a `CursorsModified` flag in `settings.ini` so default Windows cursors are automatically restored on next launch if the app exits unexpectedly while enlarged.

### Pointer Motion Blur *(Experimental)*
- **Standalone Layered Engine:** Draws fading afterimages of your cursor during fast movement using a click-through layered overlay (no `explorer.exe` injection).
- **Enlarged Cursor Sync:** Motion blur scales dynamically with the live enlarged cursor size and restores your active enlarged size after fast flicks instead of snapping back to `32 px`.
- **Ultra-Low Idle Footprint (~0.5 MB):** Uses pre-allocated frame buffers, dirty-rect `UpdateLayeredWindowIndirect` updates, `1×1` overlay shrinking, and automatic working-set trimming after 1.5 s idle.
- **Display-Aware Pacing:** Adapts to real monitor refresh rate (`500 / hz`) and physical pixel density (`PixelsPerCm`), with Windows 11 timer unthrottling when hidden in the tray.
- **Configurable Defaults:** **Trail Opacity** (`50%`), **Trail Length** (`25 ms`), **Minimum Blur Speed** (`20 cm/s`), **Hide the real cursor when moving very fast** (`On`), and **Hide Above Speed** (`20 cm/s`).

### Fluent Design Settings UI & System
- **Fluent Navigation & Frosted Cards:** Collapsible left navigation rail with smooth slide animations, frosted elevated cards on a crisp `#18191C` dark canvas, blurred title bar, custom thin themed scrollbars, animated pill toggle switches, custom rounded sliders, and a rounded dropdown menu.
- **Theme & Accent Sync:** Choose between `System`, `Light`, and `Dark` modes right from **Settings**; follows Windows theme changes live and syncs active indicators with your Windows accent colour.
- **Unified Footer Controls:** **Pause All / Resume All** pauses and resumes both Shake-to-Locate and Pointer Motion Blur together, while **Reset Defaults** is context-aware per page.
- **Rate-Limit-Free Inline Update Checker:** Uses `HEAD /releases/latest` redirect detection directly from **Home** or **Settings** (`Up to date` + timestamp, or clickable `Update available`).
- **Auto-Pause in Fullscreen Apps:** Toggle in Settings or the tray menu to automatically ignore shakes and blur during fullscreen games, videos, and presentations.
- **Automatic Startup Self-Update:** Running a newer `ShakeCursor.exe` automatically replaces any older copy installed in your Windows Startup folder and relaunches it.
- **Live System Tray Controls:** Active (green play) / Paused (red pause) status badge icon with **Pause Shake Detection**, **Pause Pointer Motion Blur**, **Auto-Pause in Fullscreen**, **Open Settings**, **Start at Startup**, and **Quit**.
- **Portable Config Persistence:** Saves preferences automatically to `%APPDATA%\ShakeCursor\settings.ini`.

---

## Resolved in `v1.3.5` *(from `v1.3.0`)*

- **High RAM with Pointer Motion Blur (~13–15 MB → ~0.5 MB idle):** Cut idle memory down with pre-allocated frame buffers, dirty-rect `UpdateLayeredWindowIndirect` updates, `1×1` overlay shrinking, and working-set trimming.
- **Enlarged cursor + Motion Blur desync:** Motion blur now scales dynamically with the live enlarged cursor size without flashing during shrink-back.
- **Big cursor restore after fast flick:** Restoring from blanking now restores the active enlarged cursor size instead of resetting to `32 px`.
- **Start menu cursor vanishing:** The real pointer is no longer hidden behind Windows 11 shell surfaces (Start, Search, Notification Center, Taskbar).
- **UI polish:** Replaced the white WinForms scrollbar with a custom themed Fluent scrollbar, refined Dark mode to a `#18191C` canvas with frosted cards, improved Light mode sidebar contrast, and updated the About link to cyan.
- **Footer Pause/Resume button:** Upgraded to **Pause All / Resume All** to control both Shake-to-Locate and Pointer Motion Blur together.

---

## Known Issues & Roadmap

- **Start Menu / Shell Z-Order:** The real cursor stays visible and Shake-to-Locate enlargement works over the Start menu, Search, and Taskbar, while the Pointer Motion Blur trail pauses over Windows 11 shell overlays (e.g., Start menu, Notification Center) due to OS z-order bands.
- **Upcoming:** AMOLED Dark theme option, smooth cursor fade-in/fade-out on shrink-back (`v1.4.0`), and an optional global toggle hotkey.

---

## Build from Source

No Visual Studio or extra SDK is needed — Windows includes the C# 5 compiler (`csc.exe`) with `.NET Framework 4.x`:

1. Download `ShakeCursor.cs` from this repository.
2. Open **Command Prompt (`cmd`)** in the folder containing `ShakeCursor.cs`.
3. Run:
   ```cmd
   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ /out:ShakeCursor.exe ShakeCursor.cs
   ```

---

## Credits

- **Idea & Design:** Aneek ([Aneek1234](https://github.com/Aneek1234))
- **Pointer Motion Blur Inspiration:** `Pointer Afterimage Motion Blur` by [sidlikesgrapess](https://github.com/sidlikesgrapess/CursorMotionBlur)
- **Coded with:** Gemini

---

## License

MIT License — see [LICENSE](LICENSE) for details.
