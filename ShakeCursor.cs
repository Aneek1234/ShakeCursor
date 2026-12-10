using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

class ShakeCursor : ApplicationContext
{
    // Size & Animation Configuration
    const int DEFAULT_SIZE = 32;
    const int ENLARGED_SIZE = 96;
    const int ANIM_STEPS = 10;
    const int FRAME_DELAY_MS = 15;
    const int RESET_DELAY_MS = 500;

    // macOS-Tuned Shake Detection Configuration
    const int SHAKE_THRESHOLD = 4;              // Number of wide, fast reversals needed
    const double TIME_WINDOW_SEC = 0.55;        // Max time window for those reversals
    const int MIN_STROKE_PX = 80;               // Minimum distance (px) of a single sweep before reversing
    const double MIN_VELOCITY_PX_PER_SEC = 1200;// Minimum mouse speed (px/sec) to count as a shake

    // Win32 Constants
    const int WH_MOUSE_LL = 14;
    const int WM_MOUSEMOVE = 0x0200;
    const uint SPI_SETCURSORS = 0x0057;
    const uint IMAGE_CURSOR = 2;
    const uint LR_LOADFROMFILE = 0x00000010;

    static readonly Dictionary<string, uint> CursorMap = new Dictionary<string, uint>
    {
        { "Arrow", 32512 },
        { "IBeam", 32513 },
        { "Wait", 32514 },
        { "Crosshair", 32515 },
        { "UpArrow", 32516 },
        { "SizeNWSE", 32642 },
        { "SizeNESW", 32643 },
        { "SizeWE", 32644 },
        { "SizeNS", 32645 },
        { "SizeAll", 32646 },
        { "No", 32648 },
        { "Hand", 32649 },
        { "AppStarting", 32650 },
        { "Help", 32651 }
    };

    static readonly Dictionary<string, string> DefaultFallbacks = new Dictionary<string, string>
    {
        { "Arrow", @"C:\Windows\Cursors\aero_arrow.cur" },
        { "IBeam", @"C:\Windows\Cursors\beam_r.cur" },
        { "Wait", @"C:\Windows\Cursors\aero_busy.ani" },
        { "Crosshair", @"C:\Windows\Cursors\cross_r.cur" },
        { "UpArrow", @"C:\Windows\Cursors\aero_up.cur" },
        { "SizeNWSE", @"C:\Windows\Cursors\aero_nwse.cur" },
        { "SizeNESW", @"C:\Windows\Cursors\aero_nesw.cur" },
        { "SizeWE", @"C:\Windows\Cursors\aero_ew.cur" },
        { "SizeNS", @"C:\Windows\Cursors\aero_ns.cur" },
        { "SizeAll", @"C:\Windows\Cursors\aero_move.cur" },
        { "No", @"C:\Windows\Cursors\aero_unavail.cur" },
        { "Hand", @"C:\Windows\Cursors\aero_link.cur" },
        { "AppStarting", @"C:\Windows\Cursors\aero_working.ani" },
        { "Help", @"C:\Windows\Cursors\aero_helpsel.cur" }
    };

    private Dictionary<uint, string> activeCursors = new Dictionary<uint, string>();
    private int? lastX = null;
    private long lastTick = 0;
    private int lastDir = 0;
    private int currentStrokeDistance = 0;
    private List<long> reversals = new List<long>();
    private int currentSize = DEFAULT_SIZE;
    private int targetSize = DEFAULT_SIZE;
    private System.Threading.Timer resetTimer;
    private readonly object animLock = new object();
    private IntPtr hookId = IntPtr.Zero;
    private LowLevelMouseProc mouseProc;

    public ShakeCursor()
    {
        LoadActiveCursors();
        resetTimer = new System.Threading.Timer(_ => SetTargetSize(DEFAULT_SIZE), null, Timeout.Infinite, Timeout.Infinite);
        mouseProc = HookCallback;
        hookId = SetHook(mouseProc);
        Application.ApplicationExit += (s, e) => Cleanup();
    }

    private void LoadActiveCursors()
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors"))
        {
            foreach (var kvp in CursorMap)
            {
                string path = "";
                if (key != null)
                {
                    object val = key.GetValue(kvp.Key);
                    if (val != null)
                    {
                        string expanded = Environment.ExpandEnvironmentVariables(val.ToString());
                        if (File.Exists(expanded)) path = expanded;
                    }
                }
                if (string.IsNullOrEmpty(path) && DefaultFallbacks.ContainsKey(kvp.Key))
                {
                    string fb = DefaultFallbacks[kvp.Key];
                    if (File.Exists(fb)) path = fb;
                }
                if (!string.IsNullOrEmpty(path))
                {
                    activeCursors[kvp.Value] = path;
                }
            }
        }
    }

    private void ApplyCursorSize(int size)
    {
        if (size <= DEFAULT_SIZE)
        {
            SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
            currentSize = DEFAULT_SIZE;
            return;
        }

        foreach (var kvp in activeCursors)
        {
            IntPtr hCursor = LoadImageW(IntPtr.Zero, kvp.Value, IMAGE_CURSOR, size, size, LR_LOADFROMFILE);
            if (hCursor != IntPtr.Zero)
            {
                SetSystemCursor(hCursor, kvp.Key);
            }
        }
        currentSize = size;
    }

    private void AnimateTo(int target)
    {
        int startSize = currentSize;
        if (startSize == target) return;

        for (int step = 1; step <= ANIM_STEPS; step++)
        {
            lock (animLock)
            {
                if (targetSize != target) return;

                double t = (double)step / ANIM_STEPS;
                double easedT = 1.0 - Math.Pow(1.0 - t, 3);
                int nextSize = (int)Math.Round(startSize + (target - startSize) * easedT);

                if (nextSize != currentSize)
                {
                    ApplyCursorSize(nextSize);
                }
            }
            Thread.Sleep(FRAME_DELAY_MS);
        }
    }

    private void SetTargetSize(int target)
    {
        lock (animLock)
        {
            if (targetSize == target) return;
            targetSize = target;
        }
        Thread t = new Thread(() => AnimateTo(target)) { IsBackground = true };
        t.Start();
    }

    private void ScheduleReset()
    {
        resetTimer.Change(RESET_DELAY_MS, Timeout.Infinite);
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)WM_MOUSEMOVE)
        {
            int x = Marshal.ReadInt32(lParam);
            long now = Stopwatch.GetTimestamp();

            if (lastX.HasValue)
            {
                int dx = x - lastX.Value;
                double dt = (double)(now - lastTick) / Stopwatch.Frequency;
                lastX = x;
                lastTick = now;

                if (dx != 0 && dt > 0)
                {
                    int currentDir = dx > 0 ? 1 : -1;
                    double velocity = Math.Abs(dx) / dt;

                    // Reset stroke tracking if user paused briefly (> 150ms)
                    if (dt > 0.15)
                    {
                        currentStrokeDistance = 0;
                        lastDir = currentDir;
                    }

                    if (currentDir == lastDir)
                    {
                        // Accumulate continuous travel in the same direction
                        currentStrokeDistance += Math.Abs(dx);
                    }
                    else
                    {
                        // Direction reversed: only count if the completed sweep was wide AND fast enough
                        if (currentStrokeDistance >= MIN_STROKE_PX && velocity >= MIN_VELOCITY_PX_PER_SEC)
                        {
                            reversals.Add(now);
                        }
                        currentStrokeDistance = Math.Abs(dx);
                        lastDir = currentDir;
                    }

                    long windowTicks = (long)(TIME_WINDOW_SEC * Stopwatch.Frequency);
                    reversals.RemoveAll(t => now - t > windowTicks);

                    if (reversals.Count >= SHAKE_THRESHOLD)
                    {
                        SetTargetSize(ENLARGED_SIZE);
                        ScheduleReset();
                    }
                    else if (targetSize > DEFAULT_SIZE)
                    {
                        ScheduleReset();
                    }
                }
            }
            else
            {
                lastX = x;
                lastTick = now;
            }
        }
        return CallNextHookEx(hookId, nCode, wParam, lParam);
    }

    private void Cleanup()
    {
        if (hookId != IntPtr.Zero) UnhookWindowsHookEx(hookId);
        SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
    }

    private static IntPtr SetHook(LowLevelMouseProc proc)
    {
        using (Process curProcess = Process.GetCurrentProcess())
        using (ProcessModule curModule = curProcess.MainModule)
        {
            return SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
        }
    }

    delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
    static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr LoadImageW(IntPtr hInst, string name, uint type, int cx, int cy, uint fuLoad);

    [DllImport("user32.dll")]
    static extern bool SetSystemCursor(IntPtr hcur, uint id);

    [DllImport("user32.dll")]
    static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

    [STAThread]
    static void Main()
    {
        Application.Run(new ShakeCursor());
    }
}