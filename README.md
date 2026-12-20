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

## Features (v1.2.0)

- **Single-File & Lightweight:** Compiled binary is ~45.5 KB with no external DLLs, installers, or background runtimes required.
- **Scales All Standard Cursor States:** Enlarges arrow, text I-beam, hand pointer, resize arrows, crosshair, busy/working cursors, and more.
- **Theme Support:** Choose between `System`, `Light`, and `Dark` modes right from the Settings window. When set to `System`, the UI updates live whenever your Windows theme changes.
- **GitHub Update Checker:** Optional startup auto-update check and a manual **Check Now** button in Settings (can be disabled to stay completely offline).
- **About Dialog:** Accessible from Settings and the tray menu with version info, credits, and repository link.
- **Crash-Safe Cursor Recovery:** Automatically restores default Windows cursors on next launch if the app exits unexpectedly while enlarged.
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
- **Live System Tray Controls:** Active (green play) / Paused (red pause) status badge icon with **Pause Shake Detection**, **Open Settings**, **Start at Startup**, **About ShakeCursor**, and **Quit**.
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
