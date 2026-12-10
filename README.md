# ShakeCursor

A lightweight, native Windows utility that brings macOS-style **Shake mouse pointer to locate** functionality to Windows—with full support for custom cursor themes, smooth zoom animations, and an ultra-low memory footprint.

## Features
* **Full Custom Cursor Theme Support:** Automatically reads and scales all 14 active Windows cursor states (`Arrow`, `IBeam`, `Hand`, `Wait`, resize arrows, etc.) directly from the registry.
* **Smooth Cubic Ease-Out Animation:** Scales smoothly from `32px` to `96px` over 150 ms and shrinks back after `0.5s` of stillness.
* **macOS-Tuned Shake Detection:** Uses minimum stroke distance (`80 px`), velocity (`1200 px/s`), and reversal (`4` within `0.55s`) thresholds so normal mouse movement never triggers accidental enlargement.
* **Ultra-Light Footprint:** Consumes `<8 MB` RAM (`~5.4–5.8 MB` typical), `0%` idle CPU, and compiles to an `11 KB` standalone `.exe` with zero external dependencies.

## Quick Start (Pre-Built Binary)
1. Download `ShakeCursor.exe` from the [Latest Release](https://github.com/Aneek1234/ShakeCursor/releases/latest).
2. Press `Win + R`, type `shell:startup`, and press **Enter**.
3. Move `ShakeCursor.exe` into the Startup folder and double-click it to run silently in the background.

## Customization & Rebuilding
All sensitivity, size, and timing constants sit at the top of `ShakeCursor.cs`. Refer to [`Manual.pdf`](Manual.pdf) in this repository for exact line numbers and preset recipes.

To recompile after editing `ShakeCursor.cs` using the built-in Windows `.NET Framework` compiler:

```cmd
taskkill /f /im ShakeCursor.exe & C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ /out:"%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\ShakeCursor.exe" "%USERPROFILE%\Desktop\ShakeCursor.cs" & start "" "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\ShakeCursor.exe"
```

## Author
Created by **Aneek Karmakar**
