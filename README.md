# ShakeCursor

Get **macOS Shake-to-Locate cursor on Windows 11 and Windows 10** with a lightweight, zero-dependency utility built inside a **single C# file** (`.NET Framework 4.x`). Shake your mouse to enlarge the cursor, add smooth **Pointer Motion Blur**, and **auto-hide the mouse cursor when idle** with **Cursor Idle Fade**, all controlled by system-wide global hotkeys and a Fluent Design Settings UI with zero external DLLs.

> **Current Release:** `v1.4.1`
>
> | Single C# File | Codebase | Dependencies | Idle RAM | Idle CPU |
> | :---: | :---: | :---: | :---: | :---: |
> | **`ShakeCursor.cs`** | **5,000+ lines** | **0 DLLs** | **0.5 - 1.5 MB** | **0%** |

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
> *(Alternatively, if you prefer running the precompiled executable from Releases, you may turn off Smart App Control in Windows Security. Note that Microsoft makes turning it back on require a Windows reset.)*

---

## Demo

https://github.com/user-attachments/assets/edb89bdf-37b6-4761-b434-39be4cf3896a

**Amoled Theme Preview (New)**
<img width="922" height="682" alt="image" src="https://github.com/user-attachments/assets/7d044e29-8583-4272-a232-26fdfc50a200" />


---

## Features (v1.4.1)

### Shake Mouse to Enlarge Cursor (macOS Shake-to-Locate for Windows)
- **Scales All Standard Cursor States:** Enlarges arrow, text I-beam, hand pointer, resize arrows, crosshair, busy/working cursors, and more.
- **Master Toggle & Persistent State:** Enable or pause Shake-to-Locate from Settings or the tray; your active/paused state is remembered across restarts.
- **Customizable Sliders** (with hover tooltips):
  - **Enlarged Cursor Size** (`32 px` - `128 px`, default `96 px`)
  - **Minimum Shake Distance** (`30 px` - `800 px`, default `80 px`)
  - **Minimum Shake Speed** (`400 px/s` - `2500 px/s`, default `1200 px/s`)
  - **Shake Reversals** (`2` - `8` shakes, default `4`; mouse wheel steps by `1`)
  - **Shake Detection Window** (`0.10 s` - `1.50 s`, default `0.55 s`)
  - **Shrink-Back Delay** (`0.0 s` - `3.0 s`, default `0.5 s`)
- **Smart 8-Shake Prompt:** Offers to switch the detection window to the recommended `1.10 s` when setting **Shake Reversals** to `8` under `1.00 s`.
- **Fixed `Test Size` Preview:** Holds the enlarged cursor for a dedicated `1.5 s` preview, independent of **Shrink-Back Delay**.
- **Crash-Safe Cursor Recovery:** Persists a `CursorsModified` flag in `settings.ini` so default Windows cursors are automatically restored on next launch if the app exits unexpectedly.

### Pointer Motion Blur *(Experimental)*
- **Standalone Layered Engine:** Draws fading afterimages of your cursor during fast movement using a click-through layered overlay (no `explorer.exe` injection).
- **Enlarged Cursor Sync:** Scales dynamically with the live enlarged cursor size and restores your active enlarged size after fast flicks.
- **Ultra-Low Idle Footprint:** Pre-allocated frame buffers, dirty-rect `UpdateLayeredWindowIndirect` updates, `1x1` overlay shrinking, and automatic working-set trimming.
- **Display-Aware Pacing:** Adapts to real monitor refresh rate (`500 / hz`) and physical pixel density (`PixelsPerCm`), with Windows 11 timer unthrottling when hidden in the tray.
- **Configurable Sliders:** **Trail Opacity** (`50%`), **Trail Length** (`25 ms`), **Minimum Blur Speed** (`20 cm/s`), **Hide the real cursor when moving very fast** (`On`), and **Hide Above Speed** (`0` - `300 cm/s`, default `20 cm/s`; minimum `1 cm/s` recommended).

### Auto-Hide Mouse Cursor When Idle - Cursor Idle Fade *(Experimental)*
- **Smooth Inactivity Fade:** Fades standard system cursors out smoothly after a set idle period and restores them immediately on mouse movement, click, or scroll.
- **Configurable Sliders:** **Idle Timeout** (`1 s` - `60 s`, default `10 s`), **Fade Duration** (`0 ms` - `3000 ms`, default `600 ms`), and **Minimum Opacity** (`0%` - `90%`, default `0%`).
- **Low-Overhead Idle Arming:** Sleeps for the remaining idle window instead of polling continuously, keeping idle CPU at `0%`.

### Global Hotkeys
- **System-Wide Shortcuts:** Toggle **Pause / Resume All**, **Shake-to-Locate**, **Pointer Motion Blur**, or **Cursor Idle Fade** from anywhere without opening the tray.
- **Click-to-Record & Conflict Detection:** Click any shortcut box to record a key combo, press `Esc` to cancel, or click **Clear** to disable. Conflicting shortcuts already reserved by Windows or another app are highlighted in red.

### Fluent Design Settings UI & System
- **Fluent Navigation & Frosted Cards:** Collapsible left navigation rail with smooth slide animations, frosted elevated cards, custom thin themed scrollbars, animated pill toggle switches, custom rounded sliders, and a rounded dropdown menu.
- **Theme & Accent Sync:** Choose between `System`, `Light`, `Dark`, and pure-black **`AMOLED`** modes (with a one-time first-run AMOLED prompt); follows Windows theme changes live and syncs active indicators with your Windows accent colour.
- **4-State System Tray Icon:** Shows a trailed cursor when Pointer Motion Blur is active vs. a standard cursor when off, paired with the green Play / red Pause badge for Shake-to-Locate.
- **Unified Footer Controls:** **Pause All / Resume All** pauses and resumes all features together, while **Reset Defaults** is context-aware per page.
- **Rate-Limit-Free Inline Update Checker:** Uses `HEAD /releases/latest` redirect detection directly from **Home** or **Settings**.
- **Auto-Pause in Fullscreen Apps:** Automatically pauses Shake-to-Locate, Motion Blur, and Idle Fade during fullscreen games, videos, and presentations.
- **Automatic Startup Self-Update:** Running a newer `ShakeCursor.exe` automatically replaces any older copy installed in your Windows Startup folder and relaunches it.
- **Portable Config Persistence:** Saves all preferences to `%APPDATA%\ShakeCursor\settings.ini`.

---

## Known Issues & Roadmap

- **Start Menu / Shell Z-Order:** The real cursor stays visible and Shake-to-Locate enlargement works over the Start menu, Search, and Taskbar, while the Pointer Motion Blur trail pauses over Windows 11 modal shell overlays (Start menu, Notification Center) due to OS z-order bands.
- **Upcoming:** **Desktop Marquee Fade** (under construction).

---

## Build from Source

No Visual Studio or extra SDK is needed. Windows includes the C# 5 compiler (`csc.exe`) with `.NET Framework 4.x`:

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
- **Cursor Idle Fade Inspiration:** `Cursor Idle Fade` by [Nuzza](https://github.com/Nuzza)
- **Desktop Marquee Fade Inspiration:** [Twilight0Sparkle](https://github.com/Twilight0Sparkle)
- **Coded with:** Gemini

---

## License

MIT License - see [LICENSE](LICENSE) for details.
