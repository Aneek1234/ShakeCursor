\# Changelog



All notable changes to \*\*ShakeCursor\*\* will be documented in this file.



\---



\## \[1.1.0] - 2026-12-12



\### Added

\- \*\*Interactive Settings UI:\*\* Added a native Windows Forms Settings window (`ShakeCursor v1.1.0 - Settings`) with real-time sliders for:

&#x20; - \*\*Enlarged Cursor Size\*\* (`32 px` – `128 px`)

&#x20; - \*\*Minimum Shake Distance\*\* (`30 px` – `800 px`)

&#x20; - \*\*Minimum Shake Speed\*\* (`400 px/s` – `2500 px/s`)

&#x20; - \*\*Shake Reversals\*\* (`2` – `8` shakes)

&#x20; - \*\*Shrink-Back Delay\*\* (`0.0 s` – `3.0 s`)

\- \*\*Smart Slider Step-Snapping (`SnapTrackBar`):\*\* Clicking along a slider track snaps cleanly to the nearest step boundary while preserving smooth thumb dragging and `1`-unit keyboard arrow stepping.

\- \*\*Hover Context Tooltips:\*\* Added detailed mouse-hover tooltips across every slider, value readout, and action button explaining how each parameter affects detection.

\- \*\*System Tray Integration:\*\* Added a dynamic tray icon with live Active (green play badge) and Paused (red pause badge) indicators, double-click to open Settings, and a right-click context menu (\*\*Pause/Resume Shake Detection\*\*, \*\*Open Settings\*\*, \*\*Start at Startup\*\*, and \*\*Quit\*\*).

\- \*\*Persistent Configuration:\*\* Automatically saves and loads user preferences in `%APPDATA%\\ShakeCursor\\settings.ini`.

\- \*\*Startup Folder Management:\*\* Added a first-run setup prompt and tray toggle to cleanly install or remove `ShakeCursor.exe` in the Windows Startup folder without registry clutter.

\- \*\*Quick Actions:\*\* Added \*\*Reset Defaults\*\*, \*\*Test Size\*\*, \*\*Pause/Resume\*\*, and \*\*Hide to Tray\*\* controls directly inside the Settings window.



\### Fixed

\- \*\*Cursor Scaling Memory \& Handle Churn:\*\* Eliminated native cursor handle accumulation during animation cycles by reusing loaded cursor paths and trimming the working set back to \~0.6 MB idle RAM upon reset.

\- \*\*0.0 s Shrink-Back Behavior:\*\* Added a `45 ms` movement stillness threshold so setting \*\*Shrink-Back Delay\*\* to `0.0 s` keeps the cursor enlarged while actively moving and shrinks immediately once motion stops.



\### Known Issues

\- \*\*Maximum Shake Reversals (`8` shakes):\*\* Setting \*\*Shake Reversals\*\* to `8` may occasionally fail to trigger because all direction flips must currently occur within a fixed `0.55 s` detection window.

\- \*\*Test Size Preview Hold Duration:\*\* Clicking \*\*Test Size\*\* currently uses the configured \*\*Shrink-Back Delay\*\* duration rather than a fixed demonstration preview timer.



\---



\## \[1.0.0] - 2026-12-10



\### Added

\- Initial release of \*\*ShakeCursor\*\* with low-level Windows mouse hook (`WH\_MOUSE\_LL`) shake detection, cubic ease-out cursor scaling animation, and single-file C# compilation support.

