# ShakeCursor

A lightweight, zero-dependency, macOS-style **Shake-to-Locate** cursor utility for Windows written in a single C# file (`.NET Framework 4.x`). Shake your mouse rapidly left and right to temporarily enlarge the pointer across all system cursor states[cite: 21].

> **Current Release:** `v1.3.0` (~79.5 KB single-file binary)

> **⚠️ Windows 11 Smart App Control False Flag Notice**
>
> Because `ShakeCursor.exe` is an independent open-source release without a paid commercial code-signing certificate, **Windows 11 Smart App Control** may block downloaded copies of `ShakeCursor.exe` without offering a *"Run anyway"* button[cite: 21].
>
> **How to run it safely without disabling Windows security:**
> Compile `ShakeCursor.cs` locally using Windows' built-in C# compiler (`csc.exe`). Locally compiled binaries are not flagged by Smart App Control:
>
> ```cmd
> C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ /out:ShakeCursor.exe ShakeCursor.cs
> ```
>
> *(Alternatively, if you prefer running the precompiled executable from Releases, you may turn off Smart App Control in Windows Security — note that Microsoft makes turning it back on require a Windows reset.)*[cite: 21]

---

## Features (v1.3.0)

### Shake-to-Locate
- **Scales All Standard Cursor States:** Enlarges arrow, text I-beam, hand pointer, resize arrows, crosshair, busy/working cursors, and more[cite: 21].
- **Master Toggle:** Enable or disable Shake-to-Locate directly from the top of **Shake Detection** (synced with the tray Pause/Resume state).
- **Customizable Sliders** (with hover tooltips):
  - **Enlarged Cursor Size** (`32 px` – `128 px`, default `96 px`)
  - **Minimum Shake Distance** (`30 px` – `800 px`, default `80 px`)
  - **Minimum Shake Speed** (`400 px/s` – `2500 px/s`, default `1200 px/s`)
  - **Shake Reversals** (`2` – `8` shakes, default `4`; mouse wheel steps by `1`)
  - **Shake Detection Window** (`0.10 s` – `1.50 s`, default `0.55 s`) — widen for `6`–`8` shakes or tighten to prevent false triggers
  - **Shrink-Back Delay** (`0.0 s` – `3.0 s`, default `0.5 s`)[cite: 21]
- **Smart 8-Shake Prompt:** When setting **Shake Reversals** to `8` while the detection window is under `1.00 s`, a once-per-session prompt offers to switch the window to the recommended `1.10 s`[cite: 21].
- **Fixed `Test Size` Preview:** Clicking **Test Size** holds the enlarged cursor for a dedicated `1.5 s` preview, independent of your **Shrink-Back Delay**[cite: 21].
- **Crash-Safe Cursor Recovery:** Persists a `CursorsModified` flag in `settings.ini` so default Windows cursors are automatically restored on next launch if the app exits unexpectedly while enlarged[cite: 22].

### Pointer Motion Blur *(Experimental)*
- Draws fading afterimages of your cursor during fast movement using a standalone click-through layered overlay (no `explorer.exe` injection).
- Configurable defaults: **Trail Opacity** (`50%`), **Trail Length** (`25 ms`), **Minimum Blur Speed** (`20 cm/s`), **Hide the real cursor when moving very fast** (`On`), and **Hide Above Speed** (`20 cm/s`).

### Fluent Design Settings UI & System
- **Fluent Navigation & Controls:** Collapsible left navigation rail with smooth slide animations, Windows 11-style animated pill toggle switches, custom rounded sliders, rounded dropdown menu, and a centered responsive layout.
- **Theme & Accent Sync:** Choose between `System`, `Light`, and `Dark` modes right from **Settings**; follows Windows theme changes live and syncs active indicators with your Windows accent colour.
- **Context-Aware Reset Defaults:** Resets only the active page on **Shake Detection** / **Pointer Motion Blur**, or all settings on **Home** / **Settings** / **About**.
- **Inline Update Checker:** Check GitHub Releases directly from **Home** or **Settings** (`Up to date` + timestamp, or clickable `Update available`) without popup dialogs.
- **Auto-Pause in Fullscreen Apps:** Toggle in Settings or the tray menu to automatically ignore shakes and blur during fullscreen games, videos, and presentations.
- **Automatic Startup Self-Update:** Running a newer `ShakeCursor.exe` automatically replaces any older copy installed in your Windows Startup folder and relaunches it.
- **Live System Tray Controls:** Active (green play) / Paused (red pause) status badge icon with **Pause Shake Detection**, **Pause Pointer Motion Blur**, **Auto-Pause in Fullscreen**, **Open Settings**, **Start at Startup**, and **Quit**.
- **Portable Config Persistence:** Saves preferences automatically to `%APPDATA%\ShakeCursor\settings.ini`[cite: 21].

---

## Known Issues (Targeted for `v1.3.5`)

- **Start menu z-order:** With Pointer Motion Blur enabled, the overlay sits behind Windows 11 shell surfaces (Start, Search, Notification Center) and can briefly hide the cursor when moving into them.
- **Enlarged cursor + Motion Blur desync:** Moving while enlarged can show a small-cursor blur trail and briefly flash a big-cursor trail (~1 s) during shrink-back depending on the hovered cursor state (normal pointer vs. text I-Beam).
- **Big cursor restore after fast flick:** Restoring from blanking calls `SPI_SETCURSORS`, which resets the cursor to `32 px` instead of restoring the active enlarged size.
- **High RAM with Pointer Motion Blur:** Memory usage rises to ~13–15 MB while Pointer Motion Blur is active.
- **UI polish:** Right-side scrollbar uses the default white theme, Dark mode surface tint is slightly heavy, and the Light mode sidebar needs slightly darker contrast.
- **Footer Pause/Resume button:** Currently only pauses Shake Detection.

---

## Build from Source

No Visual Studio or extra SDK is needed — Windows includes the C# 5 compiler (`csc.exe`) with `.NET Framework 4.x`:

1. Download `ShakeCursor.cs` from this repository.
2. Open **Command Prompt (`cmd`)** in the folder containing `ShakeCursor.cs`.
3. Run:
   ```cmd
   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ /out:ShakeCursor.exe ShakeCursor.cs
   ```[cite: 21]

---

## Credits

- **Idea & Design:** Aneek ([Aneek1234](https://github.com/Aneek1234))
- **Pointer Motion Blur Inspiration:** `Pointer Afterimage Motion Blur` by [sidlikesgrapess](https://github.com/sidlikesgrapess/CursorMotionBlur)
- **Coded with:** Gemini

---

## License

MIT License — see [LICENSE](LICENSE) for details.