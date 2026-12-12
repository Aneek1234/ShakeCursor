\# ShakeCursor



\*\*ShakeCursor\*\* is a lightweight, single-file Windows utility that brings macOS-style \*\*Shake-to-Locate\*\* cursor enlargement to Windows 10 and Windows 11. Give your mouse a quick back-and-forth shake and the pointer smoothly scales up so you can spot it immediately across large or multi-monitor screens—with zero background bloat (\~0.6 MB idle RAM) and zero external dependencies.



\---



\## Features



\- \*\*Smooth Shake-to-Locate Scaling:\*\* Detects rapid back-and-forth mouse shakes via a low-level Windows mouse hook (`WH\_MOUSE\_LL`) and smoothly enlarges all 14 system cursors using cubic ease-out animation.

\- \*\*Interactive Settings Window:\*\* Fine-tune detection and appearance in real time:

&#x20; - \*\*Enlarged Cursor Size:\*\* `32 px` – `128 px` (default: `96 px`)

&#x20; - \*\*Minimum Shake Distance:\*\* `30 px` – `800 px` (default: `80 px`)

&#x20; - \*\*Minimum Shake Speed:\*\* `400 px/s` – `2500 px/s` (default: `1200 px/s`)

&#x20; - \*\*Shake Reversals:\*\* `2` – `8` shakes (default: `4 shakes`)

&#x20; - \*\*Shrink-Back Delay:\*\* `0.0 s` – `3.0 s` (default: `0.5 s`)

\- \*\*Precision Sliders (`SnapTrackBar`):\*\* Click along a slider track to jump to clean step boundaries, drag smoothly for continuous adjustment, or use the `Left` / `Right` keyboard arrows for `1`-unit precision.

\- \*\*Built-in Hover Tooltips:\*\* Hover over any slider, readout, or button in Settings for an instant explanation of how it works.

\- \*\*System Tray Controls:\*\* Live Active (green play badge) and Paused (red pause badge) tray icon with double-click to open Settings and right-click options for \*\*Pause/Resume\*\*, \*\*Open Settings\*\*, \*\*Start at Startup\*\*, and \*\*Quit\*\*.

\- \*\*Portable \& Dependency-Free:\*\* Runs directly on Windows 10/11 using the built-in .NET Framework 4.x—no installer or extra runtime required. Settings persist automatically in `%APPDATA%\\ShakeCursor\\settings.ini`.



\---



\## Quick Start (Download \& Run)



1\. Go to the \*\*\[Releases](https://github.com/Aneek1234/ShakeCursor/releases)\*\* page and download \*\*`ShakeCursor.exe`\*\* from the latest release.

2\. Double-click \*\*`ShakeCursor.exe`\*\*.

&#x20;  > \*\*Note on Windows SmartScreen:\*\* Because `ShakeCursor.exe` is an independent open-source binary without a commercial code-signing certificate, Windows Defender SmartScreen may show a \*"Windows protected your PC"\* prompt on first launch. Click \*\*More info → Run anyway\*\* to start the app.

3\. On first launch, choose \*\*Yes\*\* if you want ShakeCursor to copy itself into your Windows \*\*Startup\*\* folder and open Settings automatically, or \*\*No\*\* to run it portably from the current folder.

4\. Double-click the \*\*ShakeCursor\*\* icon in your system tray anytime to open \*\*Settings\*\*, or right-click it to pause, toggle Startup, or quit.



\---



\## Build from Source



ShakeCursor is written in a single C# source file (`ShakeCursor.cs`) and compiles directly with the built-in Windows .NET Framework C# compiler (`csc.exe`)—no Visual Studio or NuGet packages needed:



```cmd

C:\\Windows\\Microsoft.NET\\Framework64\\v4.0.30319\\csc.exe /target:winexe /optimize+ /out:ShakeCursor.exe ShakeCursor.cs

