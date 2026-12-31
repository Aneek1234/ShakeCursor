#if NET5_0_OR_GREATER
#pragma warning disable CA1416
#endif
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ShakeCursor")]
[assembly: AssemblyDescription("Lightweight macOS-style Shake-to-Locate cursor utility for Windows")]
[assembly: AssemblyProduct("ShakeCursor")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Aneek")]
[assembly: AssemblyVersion("1.4.2.0")]
[assembly: AssemblyFileVersion("1.4.2.0")]

namespace ShakeCursor
{
    public static class AppInfo
    {
        public const string Version = "1.4.2";
        public const string RepoUrl = "https://github.com/Aneek1234/ShakeCursor";
        public const string ReleasesPageUrl = "https://github.com/Aneek1234/ShakeCursor/releases/latest";
    }

    public static class ThemeHelper
    {
        private const string PersonalizeKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const int DWMWA_USE_IMMUTABLE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMUTABLE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        private const int DWMWCP_ROUND = 2;
        private const int DWMSBT_TRANSIENTWINDOW = 3; // Acrylic

        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int cxLeftWidth;
            public int cxRightWidth;
            public int cyTopHeight;
            public int cyBottomHeight;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ACCENT_POLICY
        {
            public int AccentState;
            public int AccentFlags;
            public uint GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWCOMPOSITIONATTRIBDATA
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS pMarInset);

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WINDOWCOMPOSITIONATTRIBDATA data);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadCursorW(IntPtr hInstance, IntPtr lpCursorName);

        private static string _iconFontName;
        public static string IconFontName
        {
            get
            {
                if (_iconFontName == null)
                {
                    using (Font f = new Font("Segoe Fluent Icons", 10F))
                        _iconFontName = (f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
                }
                return _iconFontName;
            }
        }

        private static Cursor _systemHandCursor;
        public static Cursor SystemHandCursor
        {
            get
            {
                if (_systemHandCursor == null)
                {
                    IntPtr h = LoadCursorW(IntPtr.Zero, (IntPtr)32649); // Native Windows IDC_HAND
                    _systemHandCursor = h != IntPtr.Zero ? new Cursor(h) : Cursors.Default;
                }
                return _systemHandCursor;
            }
        }

        public static bool ResolveDarkMode(string themeMode)
        {
            if (themeMode == "Dark" || themeMode == "AMOLED") return true;
            if (themeMode == "Light") return false;
            return IsDarkMode();
        }

        public static bool IsAmoledMode(string themeMode)
        {
            return themeMode == "AMOLED";
        }

        public static bool IsDarkMode()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(PersonalizeKeyPath))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val != null) return Convert.ToInt32(val) == 0;
                    }
                }
            }
            catch { }
            return false;
        }

        public static void ApplyWindowBackdrop(IntPtr handle, bool dark)
        {
            ApplyWindowBackdrop(handle, dark, true, false);
        }

        public static void ApplyWindowBackdrop(IntPtr handle, bool dark, bool enableAcrylic, bool amoled = false)
        {
            try
            {
                int useDark = dark ? 1 : 0;
                if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMUTABLE_DARK_MODE, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, DWMWA_USE_IMMUTABLE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
                }
                int corner = DWMWCP_ROUND;
                DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

                // Match title bar caption color to current theme (eliminates grey titlebar in Light mode)
                Color cap = GetBackColor(dark, amoled);
                int capRef = cap.R | (cap.G << 8) | (cap.B << 16);
                DwmSetWindowAttribute(handle, DWMWA_CAPTION_COLOR, ref capRef, sizeof(int));

                if (!enableAcrylic)
                {
                    MARGINS z = new MARGINS { cxLeftWidth = 0, cxRightWidth = 0, cyTopHeight = 0, cyBottomHeight = 0 };
                    DwmExtendFrameIntoClientArea(handle, ref z);
                    return;
                }

                // Keep margins at 0 so GDI ClearType text stays razor-sharp
                MARGINS m = new MARGINS { cxLeftWidth = 0, cxRightWidth = 0, cyTopHeight = 0, cyBottomHeight = 0 };
                DwmExtendFrameIntoClientArea(handle, ref m);

                if (dark)
                {
                    int backdrop = DWMSBT_TRANSIENTWINDOW;
                    DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
                }
            }
            catch { }
        }

        public static Color GetBackColor(bool dark, bool amoled = false)
        {
            if (amoled) return Color.FromArgb(0, 0, 0);
            return dark ? Color.FromArgb(24, 25, 29) : Color.FromArgb(238, 242, 248);
        }

        public static Color GetSidebarColor(bool dark, bool amoled = false)
        {
            if (amoled) return Color.FromArgb(9, 10, 13);
            return dark ? Color.FromArgb(19, 20, 25) : Color.FromArgb(228, 234, 244);
        }

        public static Color GetCardColor(bool dark, bool amoled = false)
        {
            if (amoled) return Color.FromArgb(15, 16, 20);
            return dark ? Color.FromArgb(38, 40, 47) : Color.FromArgb(255, 255, 255);
        }

        public static Color GetCardBorderColor(bool dark, bool amoled = false)
        {
            if (amoled) return Color.FromArgb(42, 45, 54);
            return dark ? Color.FromArgb(62, 65, 75) : Color.FromArgb(206, 213, 226);
        }

        public static Color GetNavHoverColor(bool dark, bool amoled = false)
        {
            if (amoled) return Color.FromArgb(24, 26, 33);
            return dark ? Color.FromArgb(44, 47, 56) : Color.FromArgb(214, 222, 236);
        }

        public static Color GetNavActiveColor(bool dark, bool amoled = false)
        {
            if (amoled) return Color.FromArgb(30, 33, 42);
            return dark ? Color.FromArgb(52, 56, 67) : Color.FromArgb(255, 255, 255);
        }

        public static Color GetTextColor(bool dark)
        {
            return dark ? Color.FromArgb(242, 243, 245) : Color.FromArgb(24, 26, 30);
        }

        public static Color GetSubTextColor(bool dark)
        {
            return dark ? Color.FromArgb(164, 170, 180) : Color.FromArgb(90, 96, 106);
        }

        public static Color GetAccentColor(bool dark)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AccentColor");
                        if (val != null)
                        {
                            uint abgr = unchecked((uint)Convert.ToInt32(val));
                            int r = (int)(abgr & 0xFF);
                            int g = (int)((abgr >> 8) & 0xFF);
                            int b = (int)((abgr >> 16) & 0xFF);
                            Color c = Color.FromArgb(255, r, g, b);
                            return dark ? ControlPaint.Light(c, 0.25f) : c;
                        }
                    }
                }
            }
            catch { }
            return dark ? Color.FromArgb(96, 175, 255) : Color.FromArgb(0, 103, 192);
        }

        public static Color GetButtonBackColor(bool dark, bool amoled = false)
        {
            if (amoled) return Color.FromArgb(22, 23, 27);
            return dark ? Color.FromArgb(50, 52, 58) : Color.FromArgb(255, 255, 255);
        }

        public static Color GetButtonHoverColor(bool dark, bool amoled = false)
        {
            if (amoled) return Color.FromArgb(34, 36, 42);
            return dark ? Color.FromArgb(60, 63, 71) : Color.FromArgb(240, 243, 248);
        }

        public static Color GetButtonBorderColor(bool dark, bool amoled = false)
        {
            if (amoled) return Color.FromArgb(48, 50, 58);
            return dark ? Color.FromArgb(72, 75, 84) : Color.FromArgb(200, 205, 214);
        }

        public static Color LerpColor(Color a, Color b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath CreateRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            if (d <= 0) { path.AddRectangle(rect); return path; }
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public static class FullscreenHelper
    {
        private const int QUNS_BUSY = 2;
        private const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;
        private const int QUNS_PRESENTATION_MODE = 4;

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int pquns);

        public static bool IsFullscreenAppActive()
        {
            try
            {
                int state;
                if (SHQueryUserNotificationState(out state) == 0)
                {
                    return state == QUNS_BUSY ||
                           state == QUNS_RUNNING_D3D_FULL_SCREEN ||
                           state == QUNS_PRESENTATION_MODE;
                }
            }
            catch { }
            return false;
        }
    }

    // Rate-limit-free GitHub release checker (HEAD /releases/latest -> Location redirect)
    public static class UpdateChecker
    {
        public class UpdateResult
        {
            public bool Success;
            public bool UpdateAvailable;
            public string LatestVersion;
            public string ReleaseUrl;
            public string ErrorMessage;
        }

        public static void CheckAsync(Action<UpdateResult> callback)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateResult res = Check();
                if (callback != null) callback(res);
            });
        }

        public static UpdateResult Check()
        {
            UpdateResult res = new UpdateResult();
            res.ReleaseUrl = AppInfo.ReleasesPageUrl;
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(AppInfo.ReleasesPageUrl);
                req.Method = "HEAD";
                req.AllowAutoRedirect = false;
                req.UserAgent = "ShakeCursor/" + AppInfo.Version;
                req.Timeout = 7000;
                req.ReadWriteTimeout = 7000;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    string loc = resp.Headers["Location"];
                    if (string.IsNullOrEmpty(loc))
                    {
                        res.ErrorMessage = "No release redirect found.";
                        return res;
                    }
                    if (!loc.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                        loc = "https://github.com" + loc;

                    res.ReleaseUrl = loc;
                    Match m = Regex.Match(loc, @"/tag/[vV]?(\d+(?:\.\d+){1,3})");
                    if (!m.Success)
                    {
                        res.ErrorMessage = "Could not read release tag.";
                        return res;
                    }

                    string cleanTag = m.Groups[1].Value;
                    res.LatestVersion = cleanTag;

                    Version currentVer;
                    Version latestVer;
                    if (TryParseVersion(AppInfo.Version, out currentVer) &&
                        TryParseVersion(cleanTag, out latestVer))
                    {
                        res.UpdateAvailable = latestVer > currentVer;
                        res.Success = true;
                    }
                    else
                    {
                        res.ErrorMessage = "Could not parse version: " + cleanTag;
                    }
                }
            }
            catch (Exception ex) { res.ErrorMessage = ex.Message; }
            return res;
        }

        private static bool TryParseVersion(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrEmpty(text)) return false;
            Match m = Regex.Match(text, @"^\d+(\.\d+){1,3}");
            if (!m.Success) return false;
            return Version.TryParse(m.Value, out version);
        }
    }

    public class AppConfig
    {
        public int DefaultSize = 32;
        public int EnlargedSize = 96;
        public int MinStrokePx = 400;
        public int MinVelocityPxPerSec = 1200;
        public int ShakeThreshold = 4;
        public int TimeWindowMs = 550;
        public int ResetDelayMs = 300;
        public bool ShakePaused = false;
        public bool AutoCheckUpdates = true;
        public bool AutoPauseFullscreen = true;
        public bool CursorsModified = false;
        public bool HasShownAmoledPromo = false;
        public bool CloseToTray = true;
        public bool HasShownCloseToTrayPrompt = false;
        public string ThemeMode = "System";

        // Pointer Motion Blur defaults
        public bool MotionBlurEnabled = false;
        public int BlurTrailOpacity = 50;
        public int BlurTrailMs = 25;
        public int BlurDrawSpeedCm = 20;
        public bool BlurHideWhenFast = true;
        public int BlurHideSpeedCm = 20;

        // Cursor Idle Fade defaults
        public bool IdleFadeEnabled = false;
        public int IdleFadeTimeoutSec = 10;
        public int IdleFadeDurationMs = 600;
        public int IdleFadeMinOpacity = 0;

        // Global Hotkeys defaults
        public bool GlobalHotkeysEnabled = false;
        public string HkPauseAll = "Ctrl+Alt+P";
        public string HkToggleShake = "Ctrl+Alt+S";
        public string HkToggleBlur = "Ctrl+Alt+B";
        public string HkToggleFade = "Ctrl+Alt+F";

        public const int AnimSteps = 10;
        public const int FrameDelayMs = 15;
        public const int TestPreviewHoldMs = 1500;

        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "ShakeCursor";

        public double TimeWindowSec { get { return TimeWindowMs / 1000.0; } }

        private static string ConfigDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ShakeCursor"); }
        }

        private static string ConfigPath { get { return Path.Combine(ConfigDir, "settings.ini"); } }

        public static string StartupTargetPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "ShakeCursor.exe"); }
        }

        public static string DesktopFallbackPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "ShakeCursor.exe"); }
        }

        public static bool IsRunningFromStartupFolder()
        {
            return string.Equals(Application.ExecutablePath, StartupTargetPath, StringComparison.OrdinalIgnoreCase);
        }

        public static void CleanLegacyRegistryRun()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key != null && key.GetValue(AppName) != null) key.DeleteValue(AppName, false);
                }
            }
            catch { }
        }

        public static bool IsStartupEnabled()
        {
            try
            {
                CleanLegacyRegistryRun();
                return IsRunningFromStartupFolder() && File.Exists(StartupTargetPath);
            }
            catch { return false; }
        }

        public static void DeleteStartupCopyWithRetry()
        {
            string target = StartupTargetPath;
            for (int i = 0; i < 20; i++)
            {
                try { if (!File.Exists(target)) return; File.Delete(target); return; }
                catch { Thread.Sleep(100); }
            }
        }

        public static bool ReplaceStartupCopyWithRetry(string sourcePath)
        {
            string target = StartupTargetPath;
            for (int i = 0; i < 20; i++)
            {
                try { File.Copy(sourcePath, target, true); return true; }
                catch { Thread.Sleep(150); }
            }
            return false;
        }

        public void ResetShakeDefaults()
        {
            DefaultSize = 32;
            EnlargedSize = 96;
            MinStrokePx = 400;
            MinVelocityPxPerSec = 1200;
            ShakeThreshold = 4;
            TimeWindowMs = 550;
            ResetDelayMs = 300;
            ShakePaused = false;
        }

        public void ResetBlurDefaults()
        {
            MotionBlurEnabled = false;
            BlurTrailOpacity = 50;
            BlurTrailMs = 25;
            BlurDrawSpeedCm = 20;
            BlurHideWhenFast = true;
            BlurHideSpeedCm = 20;
        }

        public void ResetFadeDefaults()
        {
            IdleFadeEnabled = false;
            IdleFadeTimeoutSec = 10;
            IdleFadeDurationMs = 600;
            IdleFadeMinOpacity = 0;
        }

        public void ResetHotkeyDefaults()
        {
            GlobalHotkeysEnabled = false;
            HkPauseAll = "Ctrl+Alt+P";
            HkToggleShake = "Ctrl+Alt+S";
            HkToggleBlur = "Ctrl+Alt+B";
            HkToggleFade = "Ctrl+Alt+F";
        }

        public void ResetDefaults()
        {
            ResetShakeDefaults();
            ResetBlurDefaults();
            ResetFadeDefaults();
            ResetHotkeyDefaults();
            AutoCheckUpdates = true;
            AutoPauseFullscreen = true;
            CloseToTray = true;
            ThemeMode = "System";
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(ConfigDir)) Directory.CreateDirectory(ConfigDir);
                string[] lines = new string[]
                {
                    "EnlargedSize=" + EnlargedSize,
                    "MinStrokePx=" + MinStrokePx,
                    "MinVelocityPxPerSec=" + MinVelocityPxPerSec,
                    "ShakeThreshold=" + ShakeThreshold,
                    "TimeWindowMs=" + TimeWindowMs,
                    "ResetDelayMs=" + ResetDelayMs,
                    "ShakePaused=" + (ShakePaused ? "1" : "0"),
                    "AutoCheckUpdates=" + (AutoCheckUpdates ? "1" : "0"),
                    "AutoPauseFullscreen=" + (AutoPauseFullscreen ? "1" : "0"),
                    "CursorsModified=" + (CursorsModified ? "1" : "0"),
                    "HasShownAmoledPromo=" + (HasShownAmoledPromo ? "1" : "0"),
                    "CloseToTray=" + (CloseToTray ? "1" : "0"),
                    "HasShownCloseToTrayPrompt=" + (HasShownCloseToTrayPrompt ? "1" : "0"),
                    "ThemeMode=" + ThemeMode,
                    "MotionBlurEnabled=" + (MotionBlurEnabled ? "1" : "0"),
                    "BlurTrailOpacity=" + BlurTrailOpacity,
                    "BlurTrailMs=" + BlurTrailMs,
                    "BlurDrawSpeedCm=" + BlurDrawSpeedCm,
                    "BlurHideWhenFast=" + (BlurHideWhenFast ? "1" : "0"),
                    "BlurHideSpeedCm=" + BlurHideSpeedCm,
                    "IdleFadeEnabled=" + (IdleFadeEnabled ? "1" : "0"),
                    "IdleFadeTimeoutSec=" + IdleFadeTimeoutSec,
                    "IdleFadeDurationMs=" + IdleFadeDurationMs,
                    "IdleFadeMinOpacity=" + IdleFadeMinOpacity,
                    "GlobalHotkeysEnabled=" + (GlobalHotkeysEnabled ? "1" : "0"),
                    "HkPauseAll=" + (HkPauseAll ?? ""),
                    "HkToggleShake=" + (HkToggleShake ?? ""),
                    "HkToggleBlur=" + (HkToggleBlur ?? ""),
                    "HkToggleFade=" + (HkToggleFade ?? "")
                };
                string tmpPath = ConfigPath + ".tmp";
                File.WriteAllLines(tmpPath, lines);
                if (File.Exists(ConfigPath)) File.Replace(tmpPath, ConfigPath, null);
                else File.Move(tmpPath, ConfigPath);
            }
            catch { }
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(ConfigPath)) return;
                string[] lines = File.ReadAllLines(ConfigPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (key == "ThemeMode")
                    {
                        if (val == "System" || val == "Light" || val == "Dark" || val == "AMOLED") ThemeMode = val;
                        continue;
                    }
                    if (key == "HkPauseAll") { HkPauseAll = val; continue; }
                    if (key == "HkToggleShake") { HkToggleShake = val; continue; }
                    if (key == "HkToggleBlur") { HkToggleBlur = val; continue; }
                    if (key == "HkToggleFade") { HkToggleFade = val; continue; }

                    int parsed;
                    if (!int.TryParse(val, out parsed)) continue;

                    if (key == "EnlargedSize") EnlargedSize = Clamp(parsed, 32, 128);
                    else if (key == "MinStrokePx") MinStrokePx = Clamp(parsed, 30, 800);
                    else if (key == "MinVelocityPxPerSec") MinVelocityPxPerSec = Clamp(parsed, 400, 2500);
                    else if (key == "ShakeThreshold") ShakeThreshold = Clamp(parsed, 2, 8);
                    else if (key == "TimeWindowMs") TimeWindowMs = Clamp(parsed, 100, 1500);
                    else if (key == "ResetDelayMs") ResetDelayMs = Clamp(parsed, 0, 3000);
                    else if (key == "ShakePaused") ShakePaused = parsed != 0;
                    else if (key == "AutoCheckUpdates") AutoCheckUpdates = parsed != 0;
                    else if (key == "AutoPauseFullscreen") AutoPauseFullscreen = parsed != 0;
                    else if (key == "CursorsModified") CursorsModified = parsed != 0;
                    else if (key == "HasShownAmoledPromo") HasShownAmoledPromo = parsed != 0;
                    else if (key == "CloseToTray") CloseToTray = parsed != 0;
                    else if (key == "HasShownCloseToTrayPrompt") HasShownCloseToTrayPrompt = parsed != 0;
                    else if (key == "MotionBlurEnabled") MotionBlurEnabled = parsed != 0;
                    else if (key == "BlurTrailOpacity") BlurTrailOpacity = Clamp(parsed, 1, 100);
                    else if (key == "BlurTrailMs") BlurTrailMs = Clamp(parsed, 10, 150);
                    else if (key == "BlurDrawSpeedCm") BlurDrawSpeedCm = Clamp(parsed, 0, 50);
                    else if (key == "BlurHideWhenFast") BlurHideWhenFast = parsed != 0;
                    else if (key == "BlurHideSpeedCm") BlurHideSpeedCm = Clamp(parsed, 0, 300);
                    else if (key == "IdleFadeEnabled") IdleFadeEnabled = parsed != 0;
                    else if (key == "IdleFadeTimeoutSec") IdleFadeTimeoutSec = Clamp(parsed, 1, 60);
                    else if (key == "IdleFadeDurationMs") IdleFadeDurationMs = Clamp(parsed, 0, 3000);
                    else if (key == "IdleFadeMinOpacity") IdleFadeMinOpacity = Clamp(parsed, 0, 90);
                    else if (key == "GlobalHotkeysEnabled") GlobalHotkeysEnabled = parsed != 0;
                }
            }
            catch { }
        }

        private static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }

    // Custom theme-aware Windows 11 thin scrollbar
    public class FluentScrollBar : Control
    {
        public bool DarkMode = true;
        public bool AmoledMode = false;
        private int _viewport = 100;
        private int _content = 100;
        private int _value = 0;
        private bool _hovered = false;
        private bool _dragging = false;
        private int _dragOffsetY = 0;

        public event EventHandler ScrollChanged;

        public int Value { get { return _value; } }

        public FluentScrollBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint, true);
            Width = 12;
            Cursor = ThemeHelper.SystemHandCursor;
        }

        public void SetMetrics(int viewport, int content, int value)
        {
            _viewport = Math.Max(1, viewport);
            _content = Math.Max(_viewport, content);
            int max = Math.Max(0, _content - _viewport);
            _value = Math.Max(0, Math.Min(max, value));
            Visible = max > 0;
            Invalidate();
        }

        private Rectangle GetThumbRect()
        {
            int max = Math.Max(1, _content - _viewport);
            int pad = 4;
            int trackH = Math.Max(1, Height - pad * 2);
            int thumbH = Math.Max(28, (int)Math.Round((double)_viewport / _content * trackH));
            if (thumbH > trackH) thumbH = trackH;
            int thumbY = pad + (int)Math.Round((double)_value / max * (trackH - thumbH));
            int thumbW = (_hovered || _dragging) ? 7 : 4;
            int thumbX = Width - thumbW - 2;
            return new Rectangle(thumbX, thumbY, thumbW, thumbH);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Rectangle thumb = GetThumbRect();
            if (e.Y >= thumb.Top && e.Y <= thumb.Bottom)
            {
                _dragging = true;
                _dragOffsetY = e.Y - thumb.Top;
                Invalidate();
            }
            else
            {
                JumpToY(e.Y - thumb.Height / 2);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                if ((Control.MouseButtons & MouseButtons.Left) == 0) { _dragging = false; Invalidate(); return; }
                JumpToY(e.Y - _dragOffsetY);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _dragging = false; Invalidate(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); _dragging = false; Invalidate(); }

        private void JumpToY(int desiredTop)
        {
            int max = Math.Max(0, _content - _viewport);
            if (max <= 0) return;
            Rectangle thumb = GetThumbRect();
            int pad = 4;
            int travel = Math.Max(1, (Height - pad * 2) - thumb.Height);
            double ratio = (double)(desiredTop - pad) / travel;
            if (ratio < 0.0) ratio = 0.0;
            if (ratio > 1.0) ratio = 1.0;
            int newVal = (int)Math.Round(ratio * max);
            if (newVal != _value)
            {
                _value = newVal;
                Invalidate();
                if (ScrollChanged != null) ScrollChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(ThemeHelper.GetBackColor(DarkMode, AmoledMode)))
                g.FillRectangle(bg, ClientRectangle);

            if (_content <= _viewport) return;

            if (_hovered || _dragging)
            {
                Rectangle track = new Rectangle(Width - 10, 2, 9, Height - 4);
                Color trackCol = DarkMode ? Color.FromArgb(40, 42, 47) : Color.FromArgb(232, 235, 241);
                using (GraphicsPath tp = ThemeHelper.CreateRoundedRect(track, 4))
                using (SolidBrush tb = new SolidBrush(trackCol))
                    g.FillPath(tb, tp);
            }

            Rectangle thumb = GetThumbRect();
            Color thumbCol = DarkMode
                ? ((_hovered || _dragging) ? Color.FromArgb(152, 158, 170) : Color.FromArgb(112, 118, 130))
                : ((_hovered || _dragging) ? Color.FromArgb(118, 124, 136) : Color.FromArgb(164, 170, 182));

            using (GraphicsPath p = ThemeHelper.CreateRoundedRect(thumb, thumb.Width / 2))
            using (SolidBrush br = new SolidBrush(thumbCol))
                g.FillPath(br, p);
        }
    }

    // Smooth themed scroll container (zero white Win32 scrollbars)
    public class FluentScrollPanel : Panel
    {
        private Panel _viewport;
        private Panel _inner;
        private FluentScrollBar _scrollBar;
        public float DpiScale = 1f;
        private int _scrollY = 0;
        private int _contentHeight = 0;
        private int _topOffset = 0;

        public Panel ContentPanel { get { return _inner; } }
        public bool IsScrollable { get { return _contentHeight > _viewport.ClientSize.Height; } }

        public FluentScrollPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _scrollBar = new FluentScrollBar { Dock = DockStyle.Right, Width = 12, Visible = false };
            _scrollBar.ScrollChanged += delegate
            {
                _scrollY = _scrollBar.Value;
                ApplyScrollPos();
            };

            _viewport = new Panel { Dock = DockStyle.Fill };
            _inner = new Panel { Location = new Point(0, 0), Size = new Size(580, 400) };

            _viewport.Controls.Add(_inner);
            Controls.Add(_viewport);
            Controls.Add(_scrollBar);

            _viewport.Resize += delegate { SyncScrollMetrics(); };
        }

        public void SetSlideOffset(int topOffset)
        {
            _topOffset = topOffset;
            ApplyScrollPos();
        }

        public void SetContentHeight(int height)
        {
            _contentHeight = Math.Max(1, (int)Math.Round(height * DpiScale));
            _inner.Height = Math.Max(_viewport.ClientSize.Height, _contentHeight);
            SyncScrollMetrics();
        }

        public void SyncScrollMetrics()
        {
            if (_viewport == null || _inner == null) return;
            int vw = Math.Max(100, _viewport.ClientSize.Width);
            int vh = Math.Max(100, _viewport.ClientSize.Height);
            _inner.Width = vw - 6;
            _inner.Height = Math.Max(vh, _contentHeight);

            int max = Math.Max(0, _contentHeight - vh);
            if (_scrollY > max) _scrollY = max;
            if (_scrollY < 0) _scrollY = 0;

            _scrollBar.SetMetrics(vh, _contentHeight, _scrollY);
            ApplyScrollPos();
        }

        public void ScrollBy(int deltaY)
        {
            int max = Math.Max(0, _contentHeight - _viewport.ClientSize.Height);
            if (max <= 0) return;
            int next = Math.Max(0, Math.Min(max, _scrollY + deltaY));
            if (next != _scrollY)
            {
                _scrollY = next;
                _scrollBar.SetMetrics(_viewport.ClientSize.Height, _contentHeight, _scrollY);
                ApplyScrollPos();
            }
        }

        public void ResetScroll()
        {
            _scrollY = 0;
            SyncScrollMetrics();
        }

        private void ApplyScrollPos()
        {
            _inner.Top = _topOffset - _scrollY;
        }

        public void ApplyTheme(bool dark, bool amoled = false)
        {
            Color bg = ThemeHelper.GetBackColor(dark, amoled);
            BackColor = bg;
            _viewport.BackColor = bg;
            _inner.BackColor = bg;
            _scrollBar.DarkMode = dark;
            _scrollBar.AmoledMode = amoled;
            _scrollBar.Invalidate();
        }
    }

    // Time-based cubic ease-out Windows 11 Toggle Switch
    public class ToggleSwitch : Control
    {
        private bool _checked = false;
        private bool _hovered = false;
        private bool _darkMode = true;
        private float _animPos = 0f;
        private float _animStartPos = 0f;
        private long _animStartTick = 0;
        private const double AnimDurationMs = 180.0;
        private System.Windows.Forms.Timer _animTimer;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    StartAnim();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public void SetCheckedImmediate(bool value)
        {
            if (_checked == value && _animTimer != null && _animTimer.Enabled) return;
            _checked = value;
            _animPos = value ? 1f : 0f;
            if (_animTimer != null) _animTimer.Stop();
            Invalidate();
        }

        public bool DarkMode
        {
            get { return _darkMode; }
            set { _darkMode = value; Invalidate(); }
        }

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(44, 22);
            Cursor = ThemeHelper.SystemHandCursor;
            BackColor = Color.Transparent;

            _animTimer = new System.Windows.Forms.Timer();
            _animTimer.Interval = 12;
            _animTimer.Tick += OnAnimTick;
        }

        private void StartAnim()
        {
            _animStartPos = _animPos;
            _animStartTick = Stopwatch.GetTimestamp();
            if (_animTimer != null && !_animTimer.Enabled) _animTimer.Start();
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            double elapsedMs = (Stopwatch.GetTimestamp() - _animStartTick) * 1000.0 / Stopwatch.Frequency;
            double t = elapsedMs / AnimDurationMs;
            float target = _checked ? 1f : 0f;
            if (t >= 1.0)
            {
                _animPos = target;
                _animTimer.Stop();
            }
            else
            {
                double ease = 1.0 - Math.Pow(1.0 - t, 3.0);
                _animPos = _animStartPos + (float)((target - _animStartPos) * ease);
            }
            Invalidate();
        }

        protected override void OnClick(EventArgs e) { base.OnClick(e); if (!Enabled) return; Checked = !Checked; }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            int radius = rect.Height / 2;

            Color offFill = _darkMode ? Color.FromArgb(46, 48, 54) : Color.FromArgb(245, 246, 248);
            Color onFill = Enabled
                ? ThemeHelper.GetAccentColor(_darkMode)
                : (_darkMode ? Color.FromArgb(95, 100, 110) : Color.FromArgb(170, 175, 185));
            if (_hovered && Enabled) onFill = ControlPaint.Light(onFill, 0.10f);
            Color fill = ThemeHelper.LerpColor(offFill, onFill, _animPos);

            Color offBorder = _darkMode
                ? (_hovered ? Color.FromArgb(182, 186, 196) : Color.FromArgb(136, 140, 148))
                : (_hovered ? Color.FromArgb(90, 96, 104) : Color.FromArgb(130, 136, 144));
            Color border = ThemeHelper.LerpColor(offBorder, onFill, _animPos);

            using (GraphicsPath path = ThemeHelper.CreateRoundedRect(rect, radius))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, path);
                using (Pen pen = new Pen(border, 1.3f)) g.DrawPath(pen, path);
            }

            float midMotion = 1f - Math.Abs(_animPos - 0.5f) * 2f;
            float knobH = _hovered ? 14f : 12f;
            float knobW = knobH + midMotion * 3.5f;
            float knobY = (Height - knobH) / 2f;
            float minX = 5f;
            float maxX = Width - knobW - 5f;
            float knobX = minX + (maxX - minX) * _animPos;

            Color offKnob = _darkMode ? Color.FromArgb(205, 209, 216) : Color.FromArgb(90, 96, 104);
            Color onKnob = _darkMode ? Color.FromArgb(18, 22, 28) : Color.White;
            Color knobColor = ThemeHelper.LerpColor(offKnob, onKnob, _animPos);

            Rectangle knobRect = new Rectangle((int)Math.Round(knobX), (int)Math.Round(knobY), (int)Math.Round(knobW), (int)Math.Round(knobH));
            using (GraphicsPath kp = ThemeHelper.CreateRoundedRect(knobRect, (int)(knobH / 2f)))
            using (SolidBrush kb = new SolidBrush(knobColor))
                g.FillPath(kb, kp);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); _animTimer = null; }
            base.Dispose(disposing);
        }
    }

    public class FluentButton : Control
    {
        public bool DarkMode = true;
        public bool AmoledMode = false;
        public bool IsAccent = false;
        public Color CustomForeColor = Color.Empty;
        public int CornerRadius = 6;
        private bool _hovered = false;
        private bool _pressed = false;

        public FluentButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            Cursor = ThemeHelper.SystemHandCursor;
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; _pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

            Color fill, border, fg;
            if (IsAccent)
            {
                Color acc = ThemeHelper.GetAccentColor(false);
                fill = _pressed ? ControlPaint.Dark(acc, 0.15f) : (_hovered ? ControlPaint.Light(acc, 0.12f) : acc);
                border = fill;
                fg = Color.White;
            }
            else
            {
                fill = _pressed ? ThemeHelper.GetNavHoverColor(DarkMode, AmoledMode) : (_hovered ? ThemeHelper.GetButtonHoverColor(DarkMode, AmoledMode) : ThemeHelper.GetButtonBackColor(DarkMode, AmoledMode));
                border = ThemeHelper.GetButtonBorderColor(DarkMode, AmoledMode);
                fg = CustomForeColor != Color.Empty ? CustomForeColor : ThemeHelper.GetTextColor(DarkMode);
            }

            if (!Enabled)
            {
                fill = ThemeHelper.GetCardColor(DarkMode);
                fg = ThemeHelper.GetSubTextColor(DarkMode);
            }

            using (GraphicsPath path = ThemeHelper.CreateRoundedRect(rect, CornerRadius))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, path);
                if (!IsAccent)
                {
                    using (Pen pen = new Pen(border, 1f)) g.DrawPath(pen, path);
                }
            }

            TextRenderer.DrawText(g, Text, Font, rect, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    public class FluentNavButton : Control
    {
        public bool DarkMode = true;
        public bool AmoledMode = false;
        public bool IsActive = false;
        public bool Compact = false;
        public string IconGlyph = "";
        public string LabelText = "";
        public Font IconFont = null;
        private bool _hovered = false;

        public FluentNavButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            Cursor = ThemeHelper.SystemHandCursor;
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

            if (_hovered && !IsActive)
            {
                using (GraphicsPath path = ThemeHelper.CreateRoundedRect(rect, 6))
                using (SolidBrush br = new SolidBrush(ThemeHelper.GetNavHoverColor(DarkMode, AmoledMode)))
                    g.FillPath(br, path);
            }

            Color fg = ThemeHelper.GetTextColor(DarkMode);
            Font glyphFont = IconFont ?? Font;
            TextFormatFlags iconFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            if (Compact || Width < 80)
            {
                TextRenderer.DrawText(g, IconGlyph, glyphFont, rect, fg, iconFlags);
            }
            else
            {
                Rectangle iconRect = new Rectangle(12, 0, 24, Height);
                Rectangle textRect = new Rectangle(40, 0, Width - 44, Height);
                TextRenderer.DrawText(g, IconGlyph, glyphFont, iconRect, fg, iconFlags);
                TextRenderer.DrawText(g, LabelText, Font, textRect, fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }
        }
    }

    public class FluentSlider : Control
    {
        public int Minimum = 0;
        public int Maximum = 100;
        public int SnapStep = 1;
        public int WheelStep = 1;
        public bool DarkMode = true;

        private int _value = 0;
        private bool _dragging = false;
        private bool _hovered = false;

        public event EventHandler ValueChanged;

        public int Value
        {
            get { return _value; }
            set
            {
                int v = value;
                if (v < Minimum) v = Minimum;
                if (v > Maximum) v = Maximum;
                if (_value != v)
                {
                    _value = v;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public FluentSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(520, 26);
            Cursor = ThemeHelper.SystemHandCursor;
            BackColor = Color.Transparent;
        }

        private void SetValueFromX(int mouseX, bool snap)
        {
            int pad = 10;
            int trackW = Math.Max(1, Width - pad * 2);
            double ratio = (double)(mouseX - pad) / trackW;
            if (ratio < 0.0) ratio = 0.0;
            if (ratio > 1.0) ratio = 1.0;
            int raw = (int)Math.Round(Minimum + ratio * (Maximum - Minimum));
            if (snap && SnapStep > 1)
            {
                raw = Minimum + ((raw - Minimum + SnapStep / 2) / SnapStep) * SnapStep;
            }
            Value = raw;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled) return;
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                _dragging = true;
                SetValueFromX(e.X, true);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!Enabled) { _dragging = false; return; }
            if (_dragging)
            {
                if ((Control.MouseButtons & MouseButtons.Left) == 0) { _dragging = false; Invalidate(); return; }
                SetValueFromX(e.X, false);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _dragging = false; Invalidate(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); _dragging = false; Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); _dragging = false; Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (!Enabled) return;
            int step = WheelStep > 0 ? WheelStep : 1;
            Value += (e.Delta > 0 ? step : -step);
            HandledMouseEventArgs he = e as HandledMouseEventArgs;
            if (he != null) he.Handled = true;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled) return;
            if (e.KeyCode == Keys.Left) Value -= 1;
            else if (e.KeyCode == Keys.Right) Value += 1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int pad = 10;
            int trackW = Math.Max(1, Width - pad * 2);
            int cy = Height / 2;
            int trackH = 4;
            float ratio = Maximum > Minimum ? (float)(_value - Minimum) / (Maximum - Minimum) : 0f;
            int thumbX = pad + (int)Math.Round(ratio * trackW);

            Color trackBg = DarkMode
                ? (Enabled ? Color.FromArgb(90, 94, 104) : Color.FromArgb(52, 54, 62))
                : (Enabled ? Color.FromArgb(196, 200, 208) : Color.FromArgb(218, 221, 228));
            Color accent = Enabled
                ? ThemeHelper.GetAccentColor(DarkMode)
                : (DarkMode ? Color.FromArgb(98, 102, 112) : Color.FromArgb(164, 170, 180));

            Rectangle fullTrack = new Rectangle(pad, cy - trackH / 2, trackW, trackH);
            using (GraphicsPath tp = ThemeHelper.CreateRoundedRect(fullTrack, 2))
            using (SolidBrush br = new SolidBrush(trackBg))
                g.FillPath(br, tp);

            int fillW = Math.Max(0, thumbX - pad);
            if (fillW > 0)
            {
                Rectangle activeTrack = new Rectangle(pad, cy - trackH / 2, fillW, trackH);
                using (GraphicsPath ap = ThemeHelper.CreateRoundedRect(activeTrack, 2))
                using (SolidBrush br = new SolidBrush(accent))
                    g.FillPath(br, ap);
            }

            int outerR = 9;
            Color outerFill = DarkMode ? Color.FromArgb(64, 66, 74) : Color.White;
            Color outerBorder = DarkMode ? Color.FromArgb(98, 102, 112) : Color.FromArgb(186, 190, 198);
            using (SolidBrush br = new SolidBrush(outerFill))
                g.FillEllipse(br, thumbX - outerR, cy - outerR, outerR * 2, outerR * 2);
            using (Pen pen = new Pen(outerBorder, 1f))
                g.DrawEllipse(pen, thumbX - outerR, cy - outerR, outerR * 2, outerR * 2);

            int innerR = _dragging ? 4 : (_hovered ? 6 : 5);
            using (SolidBrush br = new SolidBrush(accent))
                g.FillEllipse(br, thumbX - innerR, cy - innerR, innerR * 2, innerR * 2);
        }
    }

    public class FluentDropdown : Control
    {
        public bool DarkMode = true;
        public bool AmoledMode = false;
        public string[] Items = new string[0];
        private int _selectedIndex = 0;
        private bool _hovered = false;
        private DropdownPopup _popup = null;

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value >= 0 && value < Items.Length && _selectedIndex != value)
                {
                    _selectedIndex = value;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public string SelectedItem
        {
            get { return (_selectedIndex >= 0 && _selectedIndex < Items.Length) ? Items[_selectedIndex] : ""; }
            set
            {
                for (int i = 0; i < Items.Length; i++)
                {
                    if (Items[i] == value) { _selectedIndex = i; Invalidate(); break; }
                }
            }
        }

        public FluentDropdown()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(136, 30);
            Cursor = ThemeHelper.SystemHandCursor;
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (_popup != null && !_popup.IsDisposed) { _popup.Close(); return; }
            _popup = new DropdownPopup(this);
            _popup.Location = PointToScreen(new Point(0, Height + 4));
            _popup.Show();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

            Color fill = _hovered ? ThemeHelper.GetButtonHoverColor(DarkMode, AmoledMode) : ThemeHelper.GetButtonBackColor(DarkMode, AmoledMode);
            Color border = ThemeHelper.GetButtonBorderColor(DarkMode, AmoledMode);
            Color fg = ThemeHelper.GetTextColor(DarkMode);

            using (GraphicsPath path = ThemeHelper.CreateRoundedRect(rect, 6))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, path);
                using (Pen pen = new Pen(border, 1f)) g.DrawPath(pen, path);
            }

            Rectangle textRect = new Rectangle(10, 0, Width - 30, Height);
            TextRenderer.DrawText(g, SelectedItem, Font, textRect, fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            Rectangle chevRect = new Rectangle(Width - 24, 0, 18, Height);
            TextRenderer.DrawText(g, "\u2304", Font, chevRect, ThemeHelper.GetSubTextColor(DarkMode), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private class DropdownPopup : Form
        {
            private FluentDropdown _owner;
            private int _hoverIdx = -1;
            private const int ItemH = 34;

            public DropdownPopup(FluentDropdown owner)
            {
                _owner = owner;
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                TopMost = true;
                StartPosition = FormStartPosition.Manual;
                DoubleBuffered = true;
                Width = owner.Width;
                Height = owner.Items.Length * ItemH + 8;
                BackColor = ThemeHelper.GetCardColor(owner.DarkMode, owner.AmoledMode);
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                ThemeHelper.ApplyWindowBackdrop(Handle, _owner.DarkMode, false);
            }

            protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Close(); }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int idx = (e.Y - 4) / ItemH;
                if (idx < 0 || idx >= _owner.Items.Length) idx = -1;
                if (idx != _hoverIdx) { _hoverIdx = idx; Invalidate(); }
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                int idx = (e.Y - 4) / ItemH;
                if (idx >= 0 && idx < _owner.Items.Length) _owner.SelectedIndex = idx;
                Close();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool dark = _owner.DarkMode;

                Rectangle outer = new Rectangle(0, 0, Width - 1, Height - 1);
                using (Pen pen = new Pen(ThemeHelper.GetCardBorderColor(dark), 1f))
                    g.DrawRectangle(pen, outer);

                for (int i = 0; i < _owner.Items.Length; i++)
                {
                    Rectangle r = new Rectangle(4, 4 + i * ItemH, Width - 8, ItemH - 2);
                    bool selected = (i == _owner.SelectedIndex);
                    bool hovered = (i == _hoverIdx);

                    if (selected || hovered)
                    {
                        using (GraphicsPath p = ThemeHelper.CreateRoundedRect(r, 5))
                        using (SolidBrush br = new SolidBrush(ThemeHelper.GetNavHoverColor(dark)))
                            g.FillPath(br, p);
                    }
                    if (selected)
                    {
                        Rectangle pill = new Rectangle(r.X + 2, r.Y + 8, 3, r.Height - 16);
                        using (GraphicsPath pp = ThemeHelper.CreateRoundedRect(pill, 2))
                        using (SolidBrush br = new SolidBrush(ThemeHelper.GetAccentColor(dark)))
                            g.FillPath(br, pp);
                    }
                    Rectangle tr = new Rectangle(r.X + 12, r.Y, r.Width - 16, r.Height);
                    TextRenderer.DrawText(g, _owner.Items[i], _owner.Font, tr, ThemeHelper.GetTextColor(dark), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                }
            }
        }
    }

    
    

    public class FluentCard : Panel
    {
        public bool DarkMode = true;
        public bool AmoledMode = false;
        public bool IsClickable = false;
        public bool Dimmed = false;
        public Control IconControl = null;
        public int CornerRadius = 8;
        private bool _hovered = false;

        public FluentCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); if (IsClickable) { _hovered = true; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (IsClickable) { _hovered = false; Invalidate(); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 2);

            Color topFill, botFill, border;
            if (AmoledMode)
            {
                // Pure-black outline-only cards in AMOLED mode (never faded when disabled)
                topFill = Color.FromArgb(0, 0, 0);
                botFill = Color.FromArgb(0, 0, 0);
                border = _hovered ? Color.FromArgb(78, 82, 96) : Color.FromArgb(46, 49, 58);
            }
            else if (Dimmed)
            {
                topFill = DarkMode
                    ? (_hovered ? Color.FromArgb(36, 39, 48) : Color.FromArgb(31, 34, 42))
                    : (_hovered ? Color.FromArgb(234, 239, 248) : Color.FromArgb(229, 235, 245));
                botFill = DarkMode
                    ? (_hovered ? Color.FromArgb(22, 24, 30) : Color.FromArgb(18, 19, 24))
                    : (_hovered ? Color.FromArgb(214, 222, 236) : Color.FromArgb(208, 217, 232));
                border = DarkMode ? Color.FromArgb(44, 48, 58) : Color.FromArgb(190, 200, 216);
            }
            else
            {
                topFill = DarkMode
                    ? (_hovered ? Color.FromArgb(68, 74, 90) : Color.FromArgb(56, 61, 74))
                    : Color.FromArgb(255, 255, 255);
                botFill = DarkMode
                    ? (_hovered ? Color.FromArgb(38, 42, 52) : Color.FromArgb(30, 33, 41))
                    : (_hovered ? Color.FromArgb(220, 231, 248) : Color.FromArgb(230, 238, 250));
                border = DarkMode
                    ? (_hovered ? Color.FromArgb(92, 100, 118) : Color.FromArgb(68, 73, 86))
                    : (_hovered ? Color.FromArgb(164, 180, 208) : Color.FromArgb(196, 207, 224));
            }

            // Soft bottom elevation shadow in Light mode for active cards
            if (!DarkMode && !Dimmed)
            {
                Rectangle shadow = new Rectangle(1, 2, Width - 3, Height - 3);
                using (GraphicsPath sp = ThemeHelper.CreateRoundedRect(shadow, CornerRadius))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(18, 15, 30, 60)))
                    g.FillPath(sb, sp);
            }

            using (GraphicsPath path = ThemeHelper.CreateRoundedRect(rect, CornerRadius))
            {
                using (LinearGradientBrush br = new LinearGradientBrush(rect, topFill, botFill, LinearGradientMode.Vertical))
                    g.FillPath(br, path);
                using (Pen pen = new Pen(border, 1f))
                    g.DrawPath(pen, path);
            }

            // Subtle frosted top-edge highlight on active non-AMOLED cards
            if (!Dimmed && !AmoledMode)
            {
                Color topHighlight = DarkMode ? Color.FromArgb(40, 255, 255, 255) : Color.FromArgb(220, 255, 255, 255);
                using (Pen hi = new Pen(topHighlight, 1f))
                    g.DrawLine(hi, CornerRadius, 1, Width - CornerRadius - 1, 1);
            }

            // Soft rounded icon badge + dead-centered symbol glyph
            if (IconControl != null)
            {
                Rectangle ib = IconControl.Bounds;
                int side = Math.Max(ib.Width, ib.Height) + Math.Max(6, ib.Width / 4);
                int cx = ib.X + ib.Width / 2;
                int cy = ib.Y + ib.Height / 2;
                Rectangle badge = new Rectangle(cx - side / 2, cy - side / 2, side, side);

                Color acc = ThemeHelper.GetAccentColor(DarkMode);
                Color badgeBg = AmoledMode
                    ? Color.FromArgb(0, 0, 0)
                    : (Dimmed
                        ? (DarkMode ? Color.FromArgb(32, 35, 42) : Color.FromArgb(210, 217, 228))
                        : (DarkMode ? Color.FromArgb(34, acc.R, acc.G, acc.B) : Color.FromArgb(26, acc.R, acc.G, acc.B)));
                Color badgeBorder = AmoledMode
                    ? (Dimmed ? Color.FromArgb(42, 45, 54) : Color.FromArgb(68, acc.R, acc.G, acc.B))
                    : (Dimmed
                        ? (DarkMode ? Color.FromArgb(46, 50, 58) : Color.FromArgb(196, 204, 218))
                        : (DarkMode ? Color.FromArgb(60, acc.R, acc.G, acc.B) : Color.FromArgb(52, acc.R, acc.G, acc.B)));

                using (GraphicsPath bp = ThemeHelper.CreateRoundedRect(badge, 7))
                {
                    using (SolidBrush br = new SolidBrush(badgeBg)) g.FillPath(br, bp);
                    using (Pen pen = new Pen(badgeBorder, 1f)) g.DrawPath(pen, bp);
                }

                TextRenderer.DrawText(
                    g,
                    IconControl.Text,
                    IconControl.Font,
                    badge,
                    IconControl.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
        }
    }

    public class PillBadge : Control
    {
        public bool DarkMode = true;
        public PillBadge(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Text = text;
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            Size = new Size(92, 22);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color bg = DarkMode ? Color.FromArgb(62, 42, 20) : Color.FromArgb(255, 238, 215);
            Color border = DarkMode ? Color.FromArgb(145, 88, 28) : Color.FromArgb(240, 165, 70);
            Color fg = DarkMode ? Color.FromArgb(255, 162, 32) : Color.FromArgb(215, 95, 0);
            using (GraphicsPath p = ThemeHelper.CreateRoundedRect(r, 10))
            {
                using (SolidBrush br = new SolidBrush(bg)) g.FillPath(br, p);
                using (Pen pen = new Pen(border, 1f)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, r, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    public class UpdateStatusControl : Control
    {
        public bool DarkMode = true;
        public int State = 0; // 0 = up-to-date, 1 = checking, 2 = update available, 3 = error
        public string Headline = "Up to date";
        public string Subline = "Click Check Updates to verify";
        public string ReleaseUrl = AppInfo.ReleasesPageUrl;

        public UpdateStatusControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(340, 44);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (State == 2 && !string.IsNullOrEmpty(ReleaseUrl))
            {
                try { Process.Start(ReleaseUrl); } catch { }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color circleColor = Color.FromArgb(108, 203, 95);
            string glyph = "\u2713";
            if (State == 1) { circleColor = ThemeHelper.GetAccentColor(DarkMode); glyph = "\u21BB"; }
            else if (State == 2) { circleColor = Color.FromArgb(255, 162, 32); glyph = "\u2B07"; }
            else if (State == 3) { circleColor = Color.FromArgb(232, 86, 86); glyph = "!"; }

            Rectangle circle = new Rectangle(2, 10, 22, 22);
            using (SolidBrush br = new SolidBrush(circleColor))
                g.FillEllipse(br, circle);

            using (Font gf = new Font("Segoe UI Symbol", 9.5F, FontStyle.Bold))
                TextRenderer.DrawText(g, glyph, gf, circle, Color.FromArgb(18, 22, 18), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            using (Font hf = new Font("Segoe UI", 10F, FontStyle.Bold))
                TextRenderer.DrawText(g, Headline, hf, new Rectangle(34, 3, Width - 36, 20), ThemeHelper.GetTextColor(DarkMode), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            using (Font sf = new Font("Segoe UI", 8.3F, FontStyle.Regular))
                TextRenderer.DrawText(g, Subline, sf, new Rectangle(34, 23, Width - 36, 18), ThemeHelper.GetSubTextColor(DarkMode), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }
    }

    // Standalone Pointer Afterimage Motion Blur Engine (v1.3.5: low-RAM, shell-safe, dedicated hider, live resize)
    public class MotionBlurEngine : IDisposable
    {
        private AppConfig _config;
        private readonly object _cursorApiLock;
        private readonly Action _onRestoreCursors;

        private Thread _renderWorker;
        private Thread _hideWorker;
        private volatile bool _stop = false;
        private volatile int _liveCursorSize = 32;
        private volatile int _vscreenW = 0;
        private volatile int _vscreenH = 0;
        private volatile bool _blankActive = false;
        private volatile bool _hideWanted = false;
        private IntPtr _pictureOf = IntPtr.Zero;
        private volatile bool _drawFailed = false;
        private Func<bool> _isFadedCheck = null;
        private volatile bool _spritesDirty = false;

        private const int MAX_SAMPLES = 512;
        private const int MAX_COPIES = 100;
        private const int COPY_BUF = 612;
        private const int MAX_SPRITES = 8;
        private const double COVER_PX = 10.0;
        private const int HOLD_MS = 10;
        private const int SHOW_WINDOW_MS = 12;

        private struct Sample { public int x, y; public long t; }
        private struct CopyItem { public int x, y; public float a; }

        private class Sprite
        {
            public IntPtr Handle;
            public int Id, W, H, Hx, Hy;
            public int[] Px;
        }

        private readonly object _histLock = new object();
        private Sample[] _hist = new Sample[MAX_SAMPLES];
        private int _histN = 0;
        private long _lastHookMoveMs = 0;
        private IntPtr _curHandle = IntPtr.Zero;
        private AutoResetEvent _wakeEvent = new AutoResetEvent(false);
        private AutoResetEvent _hideChanged = new AutoResetEvent(false);

        // Pre-allocated frame buffers (zero per-frame heap allocations)
        private Sample[] _localPts = new Sample[MAX_SAMPLES];
        private CopyItem[] _copies = new CopyItem[COPY_BUF];

        private List<Sprite> _sprites = new List<Sprite>(MAX_SPRITES);
        private Sprite _lastSprite = null;
        private int _nextSpriteId = 0;

        // Resized sprite cache for smooth live scaling (enlarge & shrink)
        private int[] _pic = null;
        private int[] _spanStart = null;
        private int[] _spanEnd = null;
        private int _picId = 0, _picW = 0, _picH = 0;

        private BlurOverlayForm _overlayForm = null;
        private IntPtr _overlayHwnd = IntPtr.Zero;
        private IntPtr _memDc = IntPtr.Zero;
        private IntPtr _dib = IntPtr.Zero;
        private IntPtr _dibOld = IntPtr.Zero;
        private IntPtr _dibBits = IntPtr.Zero;
        private int _canvasW = 0, _canvasH = 0;
        private int[] _scratch = null;
        private bool _shown = false;
        private RECT _winRect;
        private RECT _inked;
        private bool _winPlaced = false;

        // Unmanaged scratch pointers for UpdateLayeredWindowIndirect (allocated once)
        private IntPtr _pDst = IntPtr.Zero;
        private IntPtr _pSrc = IntPtr.Zero;
        private IntPtr _pSize = IntPtr.Zero;
        private IntPtr _pBlend = IntPtr.Zero;
        private IntPtr _pDirty = IntPtr.Zero;

        private RECT _monRect;
        private bool _monMeasured = false;
        private double _pxPerCm = 38.0;
        private int _monCursorSize = 32;
        private int _frameGapMs = 6;
        private long _lastFastMs = 0;

        private static readonly uint[] HideIds = new uint[] {
            32512, 32513, 32515, 32516, 32642, 32643, 32644,
            32645, 32646, 32648, 32649, 32651, 32671, 32672
        };

        private static readonly uint[] StdIds = new uint[] {
            32512, 32513, 32514, 32515, 32516, 32631, 32642, 32643,
            32644, 32645, 32646, 32648, 32649, 32650, 32651, 32671, 32672
        };
        private static readonly string[] StdNames = new string[] {
            "Arrow", "IBeam", "Wait", "Crosshair", "UpArrow", "NWPen", "SizeNWSE", "SizeNESW",
            "SizeWE", "SizeNS", "SizeAll", "No", "Hand", "AppStarting", "Help", "Pin", "Person"
        };

        private StringBuilder _clsBuf = new StringBuilder(64);

        private class BlurOverlayForm : Form
        {
            public BlurOverlayForm()
            {
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                Size = new Size(1, 1);
                Location = new Point(-10000, -10000);
            }
            protected override bool ShowWithoutActivation { get { return true; } }
            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ExStyle |= 0x00080000 | 0x00000020 | 0x00000080 | 0x00000008 | 0x08000000;
                    return cp;
                }
            }
        }

        public bool IsBlankActive { get { return _blankActive; } }

        public MotionBlurEngine(AppConfig config, object cursorApiLock, Action onRestoreCursors)
        {
            _config = config;
            _cursorApiLock = cursorApiLock;
            _onRestoreCursors = onRestoreCursors;

            _pDst = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(POINT)));
            _pSrc = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(POINT)));
            _pSize = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SIZE)));
            _pBlend = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(BLENDFUNCTION)));
            _pDirty = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(RECT)));
            _vscreenW = GetSystemMetrics(78);
            _vscreenH = GetSystemMetrics(79);
        }

        public void SetLiveCursorSize(int size)
        {
            _liveCursorSize = size > 0 ? size : 32;
        }

        public void SetFadedCheck(Func<bool> isFadedCheck)
        {
            _isFadedCheck = isFadedCheck;
        }

        public void InvalidateSprites()
        {
            _spritesDirty = true;
            _wakeEvent.Set();
        }

        public void Wake()
        {
            _vscreenW = GetSystemMetrics(78);
            _vscreenH = GetSystemMetrics(79);
            _wakeEvent.Set();
            _hideChanged.Set();
        }

        public void PushMouseSample(int x, int y)
        {
            if (!_config.MotionBlurEnabled) return;
            long now = NowMs();
            lock (_histLock)
            {
                if (_histN > 0)
                {
                    Sample prev = _hist[_histN - 1];
                    if (prev.x == x && prev.y == y) return;
                    int vw = _vscreenW;
                    int vh = _vscreenH;
                    if (vw > 0 && vh > 0 && (Math.Abs(x - prev.x) * 5 > vw * 2 || Math.Abs(y - prev.y) * 5 > vh * 2))
                    {
                        _histN = 0;
                    }
                }

                if (_histN > 0 && _hist[_histN - 1].t == now)
                {
                    _hist[_histN - 1].x = x;
                    _hist[_histN - 1].y = y;
                }
                else
                {
                    if (_histN == MAX_SAMPLES)
                    {
                        Array.Copy(_hist, 1, _hist, 0, MAX_SAMPLES - 1);
                        _histN--;
                    }
                    _hist[_histN++] = new Sample { x = x, y = y, t = now };
                }
                _lastHookMoveMs = now;
            }
            _wakeEvent.Set();
        }

        public void Start()
        {
            if (_renderWorker != null) return;
            _stop = false;

            // Prevent Windows 11 from throttling timer resolution when Settings is hidden
            try
            {
                PROCESS_POWER_THROTTLING_STATE pt = new PROCESS_POWER_THROTTLING_STATE { Version = 1, ControlMask = 4, StateMask = 0 };
                SetProcessInformation(Process.GetCurrentProcess().Handle, 4, ref pt, (uint)Marshal.SizeOf(pt));
            }
            catch { }

            _hideWorker = new Thread(HideLoop);
            _hideWorker.IsBackground = true;
            _hideWorker.Start();

            _renderWorker = new Thread(RenderLoop);
            _renderWorker.SetApartmentState(ApartmentState.STA);
            _renderWorker.IsBackground = true;
            _renderWorker.Priority = ThreadPriority.AboveNormal;
            _renderWorker.Start();
        }

        public void Stop()
        {
            _stop = true;
            _wakeEvent.Set();
            _hideChanged.Set();
            if (_renderWorker != null) { _renderWorker.Join(1200); _renderWorker = null; }
            if (_hideWorker != null) { _hideWorker.Join(1200); _hideWorker = null; }
            RequestUnblankSync();
        }

        public void Dispose()
        {
            Stop();
            if (_wakeEvent != null) { _wakeEvent.Dispose(); _wakeEvent = null; }
            if (_hideChanged != null) { _hideChanged.Dispose(); _hideChanged = null; }
            if (_pDst != IntPtr.Zero) { Marshal.FreeHGlobal(_pDst); _pDst = IntPtr.Zero; }
            if (_pSrc != IntPtr.Zero) { Marshal.FreeHGlobal(_pSrc); _pSrc = IntPtr.Zero; }
            if (_pSize != IntPtr.Zero) { Marshal.FreeHGlobal(_pSize); _pSize = IntPtr.Zero; }
            if (_pBlend != IntPtr.Zero) { Marshal.FreeHGlobal(_pBlend); _pBlend = IntPtr.Zero; }
            if (_pDirty != IntPtr.Zero) { Marshal.FreeHGlobal(_pDirty); _pDirty = IntPtr.Zero; }
        }

        private static long NowMs()
        {
            return Stopwatch.GetTimestamp() * 1000L / Stopwatch.Frequency;
        }

        private void RequestUnblankSync()
        {
            _hideWanted = false;
            lock (_cursorApiLock)
            {
                if (_blankActive)
                {
                    _blankActive = false;
                    if (_onRestoreCursors != null) _onRestoreCursors();
                    else SystemParametersInfoW(0x0057, 0, IntPtr.Zero, 0);
                }
            }
        }

        // Dedicated hider thread so SPI_SETCURSORS (~20 ms) never stalls frame rendering
        private void HideLoop()
        {
            byte[] andMask = new byte[128];
            byte[] xorMask = new byte[128];
            for (int i = 0; i < 128; i++) andMask[i] = 0xFF;

            while (!_stop)
            {
                bool want = _hideWanted;
                IntPtr cur = _curHandle;

                if (want && !_blankActive && _pictureOf == cur && cur != IntPtr.Zero && !_drawFailed)
                {
                    lock (_cursorApiLock)
                    {
                        if (_hideWanted && !_blankActive && !_stop)
                        {
                            _blankActive = true;
                            _config.CursorsModified = true;
                            for (int i = 0; i < HideIds.Length; i++)
                            {
                                IntPtr c = CreateCursor(IntPtr.Zero, 0, 0, 32, 32, andMask, xorMask);
                                if (c != IntPtr.Zero && !SetSystemCursor(c, HideIds[i])) DestroyCursor(c);
                            }
                        }
                    }
                }
                else if (!want && _blankActive)
                {
                    lock (_cursorApiLock)
                    {
                        if (!_hideWanted && _blankActive)
                        {
                            _blankActive = false;
                            if (_onRestoreCursors != null) _onRestoreCursors();
                            else SystemParametersInfoW(0x0057, 0, IntPtr.Zero, 0);
                        }
                    }
                }

                _hideChanged.WaitOne(250);
            }
            RequestUnblankSync();
        }

        private string GetRootClassName(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return null;
            IntPtr root = GetAncestor(hwnd, 2); // GA_ROOT
            if (root != IntPtr.Zero) hwnd = root;
            _clsBuf.Length = 0;
            int len = GetClassNameW(hwnd, _clsBuf, _clsBuf.Capacity);
            return len > 0 ? _clsBuf.ToString() : null;
        }

        private static bool IsModalShellOverlay(string cls)
        {
            if (string.IsNullOrEmpty(cls)) return false;
            return cls == "Windows.UI.Core.CoreWindow" ||
                   cls == "NotifyIconOverflowWindow" ||
                   cls == "TopLevelWindowForOverflowXamlIsland" ||
                   cls == "XamlExplorerHostIslandWindow" ||
                   cls == "MultitaskingViewFrame" ||
                   cls == "StartMenuSizingFrame" ||
                   cls == "LauncherTipWnd";
        }

        // Only pause when the cursor is over modal shell overlays (Start, Search, Notifications)
        private bool IsOverShellSurface(int x, int y)
        {
            POINT pt = new POINT { x = x, y = y };
            IntPtr hovered = WindowFromPoint(pt);
            if (hovered != IntPtr.Zero && hovered != _overlayHwnd)
            {
                string hvCls = GetRootClassName(hovered);
                if (IsModalShellOverlay(hvCls))
                    return true;
            }
            return false;
        }

        private bool IsForegroundElevated()
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            if (pid == 0) return false;
            // PROCESS_QUERY_INFORMATION (0x0400) fails with ACCESS_DENIED on elevated/protected windows like Task Manager
            IntPtr hProc = OpenProcess(0x0400, false, pid);
            if (hProc == IntPtr.Zero) return true;
            CloseHandle(hProc);
            return false;
        }

        private void PumpOverlayMessages()
        {
            MSG msg;
            while (PeekMessageW(out msg, IntPtr.Zero, 0, 0, 1))
            {
                TranslateMessage(ref msg);
                DispatchMessageW(ref msg);
            }
        }

        private void RenderLoop()
        {
            _overlayForm = new BlurOverlayForm();
            _overlayHwnd = _overlayForm.Handle;
            IntPtr initScreenDc = GetDC(IntPtr.Zero);
            _memDc = CreateCompatibleDC(initScreenDc);
            ReleaseDC(IntPtr.Zero, initScreenDc);

            long lastFrameMs = 0;
            bool trimmed = true;
            bool timerHigh = false;
            long lastMonCheckMs = -10000;
            long lastShellCheckMs = -1000;
            bool overShell = false;
            long lastElevCheckMs = -1000;
            bool fgElevated = false;
            long crossedAt = 0;
            bool fastEnough = false;

            while (!_stop)
            {
                PumpOverlayMessages();

                if (!_config.MotionBlurEnabled || (_config.AutoPauseFullscreen && FullscreenHelper.IsFullscreenAppActive()))
                {
                    if (_shown) HideOverlay();
                    if (_hideWanted) { _hideWanted = false; _hideChanged.Set(); }
                    lock (_histLock) { _histN = 0; }
                    fastEnough = false; crossedAt = 0;
                    if (timerHigh) { timeEndPeriod(1); timerHigh = false; }
                    if (!trimmed) { TrimMemory(); trimmed = true; }
                    _wakeEvent.WaitOne(250);
                    continue;
                }

                long now = NowMs();
                if (now - lastElevCheckMs >= 250)
                {
                    lastElevCheckMs = now;
                    fgElevated = IsForegroundElevated();
                }

                // UIPI blocks WH_MOUSE_LL over elevated windows (Task Manager, Admin Terminal): poll GetCursorPos
                if (fgElevated)
                {
                    POINT pt;
                    if (GetCursorPos(out pt)) PushMouseSample(pt.x, pt.y);
                }

                int trailMs = _config.BlurTrailMs;
                int np = 0;
                long lastMoveMs = 0;

                lock (_histLock)
                {
                    int drop = 0;
                    while (_histN - drop > 1 && now - _hist[drop].t > trailMs) drop++;
                    if (drop > 0)
                    {
                        Array.Copy(_hist, drop, _hist, 0, _histN - drop);
                        _histN -= drop;
                    }
                    np = _histN;
                    if (np > 0) Array.Copy(_hist, 0, _localPts, 0, np);
                    lastMoveMs = _lastHookMoveMs;
                }

                if (np < 2 || now - lastMoveMs > trailMs + 40)
                {
                    if (_shown) HideOverlay();
                    if (_hideWanted) { _hideWanted = false; _hideChanged.Set(); }
                    fastEnough = false; crossedAt = 0;
                    if (timerHigh) { timeEndPeriod(1); timerHigh = false; }
                    if (!trimmed && now - lastMoveMs > 1500)
                    {
                        TrimMemory();
                        trimmed = true;
                    }
                    int idleWait = fgElevated ? (now - lastMoveMs < 1000 ? 4 : (trimmed ? 250 : 60)) : (trimmed ? 500 : 80);
                    _wakeEvent.WaitOne(idleWait);
                    continue;
                }

                Sample last = _localPts[np - 1];

                // Check Windows 11 shell surfaces (Start menu, Search, Taskbar, Notifications)
                if (now - lastShellCheckMs >= 25)
                {
                    lastShellCheckMs = now;
                    overShell = IsOverShellSurface(last.x, last.y);
                }

                if (overShell)
                {
                    if (_shown) HideOverlay();
                    if (_hideWanted) { _hideWanted = false; _hideChanged.Set(); }
                    _wakeEvent.WaitOne(20);
                    continue;
                }

                if (_isFadedCheck != null && _isFadedCheck())
                {
                    if (_shown) HideOverlay();
                    if (_hideWanted) { _hideWanted = false; _hideChanged.Set(); }
                    _spritesDirty = true;
                    _wakeEvent.WaitOne(4);
                    continue;
                }

                if (_spritesDirty)
                {
                    _spritesDirty = false;
                    _sprites.Clear();
                    _lastSprite = null;
                    _picId = 0;
                    _pictureOf = IntPtr.Zero;
                }

                CURSORINFO ci = new CURSORINFO();
                ci.cbSize = Marshal.SizeOf(ci);
                bool showing = GetCursorInfo(ref ci) && (ci.flags & 1) != 0;
                if (!showing)
                {
                    if (_shown) HideOverlay();
                    if (_hideWanted) { _hideWanted = false; _hideChanged.Set(); }
                    _wakeEvent.WaitOne(25);
                    continue;
                }

                if (!_blankActive) _curHandle = ci.hCursor;

                if (!_monMeasured || now - lastMonCheckMs >= 1000 ||
                    last.x < _monRect.Left || last.x >= _monRect.Right || last.y < _monRect.Top || last.y >= _monRect.Bottom)
                {
                    lastMonCheckMs = now;
                    UpdateMonitorMetrics(last.x, last.y);
                }

                long dt = _localPts[np - 1].t - _localPts[0].t;
                int j = np - 1;
                while (j > 0 && now - _localPts[j - 1].t <= SHOW_WINDOW_MS) j--;
                double path = 0, recentPath = 0;
                for (int i = 1; i < np; i++)
                {
                    double dx = _localPts[i].x - _localPts[i - 1].x;
                    double dy = _localPts[i].y - _localPts[i - 1].y;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    path += d;
                    if (i > j) recentPath += d;
                }

                double speed = dt >= 4 ? path * 1000.0 / dt : 0;
                double drawAt = _config.BlurDrawSpeedCm * _pxPerCm * (fastEnough ? 0.5 : 1.0);
                bool wantDraw = (_config.BlurDrawSpeedCm == 0 || (dt >= 4 && speed >= drawAt));
                if (wantDraw == fastEnough || _config.BlurDrawSpeedCm == 0)
                {
                    crossedAt = 0;
                    fastEnough = wantDraw;
                }
                else if (crossedAt == 0) crossedAt = now;
                else if (now - crossedAt >= 16) { crossedAt = 0; fastEnough = wantDraw; }

                bool wasHidden = _hideWanted;
                if (!_config.BlurHideWhenFast || _drawFailed) _hideWanted = false;
                else if (dt >= 8)
                {
                    double hideSpeed = _config.BlurHideSpeedCm * _pxPerCm;
                    long recentDt = now - _localPts[j].t;
                    double recent = recentDt >= 4 ? recentPath * 1000.0 / recentDt : speed;
                    if (speed > hideSpeed) { _hideWanted = true; _lastFastMs = now; }
                    else if (_hideWanted && recent < hideSpeed * 0.5 && now - _lastFastMs > HOLD_MS) _hideWanted = false;
                }
                if (_hideWanted && now - lastMoveMs > HOLD_MS + SHOW_WINDOW_MS) _hideWanted = false;
                if (_hideWanted != wasHidden) _hideChanged.Set();

                bool shouldDraw = fastEnough || _hideWanted;
                if (shouldDraw)
                {
                    if (!timerHigh) { timeBeginPeriod(1); timerHigh = true; }
                    if (now - lastFrameMs >= _frameGapMs)
                    {
                        int targetSize = Math.Max(_monCursorSize, _liveCursorSize);
                        Sprite sp = _blankActive ? _lastSprite : GetSprite(_curHandle, targetSize);
                        if (sp != null)
                        {
                            _lastSprite = sp;
                            if (!_blankActive && _pictureOf != _curHandle)
                            {
                                _pictureOf = _curHandle;
                                _hideChanged.Set();
                            }
                            if (RenderFrame(sp, targetSize, _localPts, np, now, path))
                            {
                                _drawFailed = false;
                                lastFrameMs = now;
                                trimmed = false;
                            }
                            else
                            {
                                _drawFailed = true;
                                if (_hideWanted) { _hideWanted = false; _hideChanged.Set(); }
                            }
                        }
                    }
                    _wakeEvent.WaitOne(_hideWanted ? 2 : _frameGapMs);
                }
                else
                {
                    if (_shown) HideOverlay();
                    _wakeEvent.WaitOne(16);
                }
            }

            if (timerHigh) timeEndPeriod(1);
            HideOverlay();
            TrimMemory();
            if (_memDc != IntPtr.Zero) { DeleteDC(_memDc); _memDc = IntPtr.Zero; }
            if (_overlayForm != null) { _overlayForm.Dispose(); _overlayForm = null; _overlayHwnd = IntPtr.Zero; }
        }

        private void UpdateMonitorMetrics(int x, int y)
        {
            int baseSize = 32;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors"))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("CursorBaseSize");
                        if (val != null)
                        {
                            int s = Convert.ToInt32(val);
                            if (s >= 32 && s <= 256) baseSize = s;
                        }
                    }
                }
            }
            catch { }
            _monCursorSize = baseSize;

            POINT pt = new POINT { x = x, y = y };
            IntPtr hMon = MonitorFromPoint(pt, 2); // MONITOR_DEFAULTTONEAREST
            MONITORINFOEX mi = new MONITORINFOEX();
            mi.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
            if (GetMonitorInfoW(hMon, ref mi))
            {
                _monRect = mi.rcMonitor;
                _monMeasured = true;
                IntPtr dc = CreateDCW("DISPLAY", mi.szDevice, null, IntPtr.Zero);
                if (dc != IntPtr.Zero)
                {
                    int mm = GetDeviceCaps(dc, 4);   // HORZSIZE
                    int px = GetDeviceCaps(dc, 8);   // HORZRES
                    int hz = GetDeviceCaps(dc, 116); // VREFRESH
                    int dpi = GetDeviceCaps(dc, 88); // LOGPIXELSX
                    DeleteDC(dc);

                    if (mm >= 150 && mm <= 2500 && px >= 320) _pxPerCm = px / (mm / 10.0);
                    else _pxPerCm = Math.Max(20.0, dpi / 2.54);

                    int rate = hz > 1 ? hz : 60;
                    _frameGapMs = Math.Max(3, 500 / rate);
                }
            }
        }

        private Sprite GetSprite(IntPtr hCursor, int size)
        {
            int clamped = Math.Min(Math.Max(size, 16), 128);
            if (_isFadedCheck != null && _isFadedCheck()) return null;
            if (_spritesDirty)
            {
                _spritesDirty = false;
                _sprites.Clear();
                _lastSprite = null;
                _picId = 0;
                _pictureOf = IntPtr.Zero;
            }
            for (int i = 0; i < _sprites.Count; i++)
            {
                if (_sprites[i].Handle == hCursor && _sprites[i].W == clamped) return _sprites[i];
            }
            if (_blankActive) return _lastSprite;

            Sprite sp;
            lock (_cursorApiLock)
            {
                if (_isFadedCheck != null && _isFadedCheck()) return null;
                if (_blankActive) return _lastSprite;
                sp = GrabSprite(hCursor, clamped);
            }
            if (_isFadedCheck != null && _isFadedCheck()) return null;
            if (sp != null && _blankActive) return _lastSprite;

            if (sp != null)
            {
                if (_sprites.Count >= MAX_SPRITES) _sprites.Clear();
                _sprites.Add(sp);
            }
            return sp;
        }

        private IntPtr LoadCursorAtSize(IntPtr h, int size)
        {
            for (int i = 0; i < StdIds.Length; i++)
            {
                if (LoadCursorW(IntPtr.Zero, (IntPtr)StdIds[i]) != h) continue;
                IntPtr loaded = IntPtr.Zero;
                try
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors"))
                    {
                        if (key != null)
                        {
                            object val = key.GetValue(StdNames[i]);
                            if (val != null)
                            {
                                string path = Environment.ExpandEnvironmentVariables(val.ToString().Trim());
                                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                                    loaded = LoadImageFile(IntPtr.Zero, path, 2, size, size, 0x00000010);
                            }
                        }
                    }
                }
                catch { }
                if (loaded == IntPtr.Zero) loaded = LoadImageId(IntPtr.Zero, (IntPtr)StdIds[i], 2, size, size, 0);
                if (loaded != IntPtr.Zero) return loaded;
                break;
            }
            return CopyImage(h, 2, size, size, 0);
        }

        private bool GetCursorDimensions(IntPtr h, out int w, out int ht, out int hx, out int hy)
        {
            w = ht = hx = hy = 0;
            ICONINFO ii;
            if (!GetIconInfo(h, out ii)) return false;
            BITMAP_INFO bm = new BITMAP_INFO();
            IntPtr hbm = ii.hbmColor != IntPtr.Zero ? ii.hbmColor : ii.hbmMask;
            bool ok = hbm != IntPtr.Zero && GetObjectW(hbm, Marshal.SizeOf(typeof(BITMAP_INFO)), out bm) > 0;
            if (ok)
            {
                w = bm.bmWidth;
                ht = ii.hbmColor != IntPtr.Zero ? bm.bmHeight : bm.bmHeight / 2;
                hx = ii.xHotspot;
                hy = ii.yHotspot;
            }
            if (ii.hbmColor != IntPtr.Zero) DeleteObject(ii.hbmColor);
            if (ii.hbmMask != IntPtr.Zero) DeleteObject(ii.hbmMask);
            return ok && w > 0 && ht > 0;
        }

        private Sprite GrabSprite(IntPtr hCursor, int size)
        {
            int w, ht, hx, hy;
            if (!GetCursorDimensions(hCursor, out w, out ht, out hx, out hy)) return null;

            IntPtr sized = (w != size) ? LoadCursorAtSize(hCursor, size) : IntPtr.Zero;
            IntPtr useH = hCursor;
            if (sized != IntPtr.Zero)
            {
                int sw, sht, shx, shy;
                if (GetCursorDimensions(sized, out sw, out sht, out shx, out shy))
                {
                    useH = sized; w = sw; ht = sht; hx = shx; hy = shy;
                }
            }

            if (w <= 0 || ht <= 0 || w > 128 || ht > 128)
            {
                if (sized != IntPtr.Zero) DestroyCursor(sized);
                return null;
            }

            int n = w * ht;
            BITMAPINFO bi = new BITMAPINFO();
            bi.bmiHeader.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
            bi.bmiHeader.biWidth = w;
            bi.bmiHeader.biHeight = -ht;
            bi.bmiHeader.biPlanes = 1;
            bi.bmiHeader.biBitCount = 32;
            bi.bmiHeader.biCompression = 0;

            IntPtr bits;
            IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
            IntPtr dib = CreateDIBSection(dc, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero)
            {
                if (dc != IntPtr.Zero) DeleteDC(dc);
                if (sized != IntPtr.Zero) DestroyCursor(sized);
                return null;
            }

            IntPtr old = SelectObject(dc, dib);
            int[] onBlack = new int[n];
            int[] onWhite = new int[n];

            Marshal.Copy(onBlack, 0, bits, n);
            DrawIconEx(dc, 0, 0, useH, w, ht, 0, IntPtr.Zero, 3);
            GdiFlush();
            Marshal.Copy(bits, onBlack, 0, n);

            for (int i = 0; i < n; i++) onWhite[i] = unchecked((int)0xFFFFFFFF);
            Marshal.Copy(onWhite, 0, bits, n);
            DrawIconEx(dc, 0, 0, useH, w, ht, 0, IntPtr.Zero, 3);
            GdiFlush();
            Marshal.Copy(bits, onWhite, 0, n);

            SelectObject(dc, old);
            DeleteObject(dib);
            DeleteDC(dc);
            if (sized != IntPtr.Zero) DestroyCursor(sized);

            int[] px = new int[n];
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                int b = onBlack[i];
                int gB = (b >> 8) & 255;
                int gW = (onWhite[i] >> 8) & 255;
                int a = 255 - (gW - gB);
                if (a < 0) a = 0;
                if (a > 255) a = 255;
                int r = (b >> 16) & 255, g = gB, bl = b & 255;
                if (r > a) r = a;
                if (g > a) g = a;
                if (bl > a) bl = a;
                px[i] = (a << 24) | (r << 16) | (g << 8) | bl;
                if (a != 0) any = true;
            }
            if (!any) return null;

            return new Sprite { Handle = hCursor, Id = ++_nextSpriteId, W = w, H = ht, Hx = hx, Hy = hy, Px = px };
        }

        // Smoothly resizes cursor sprite on the fly (keeps blur synced to live enlarged/shrinking cursor)
        private void EnsureResizedPic(Sprite sp, int w, int h)
        {
            if (_pic != null && _picId == sp.Id && _picW == w && _picH == h) return;

            int n = w * h;
            if (_pic == null || _pic.Length != n) _pic = new int[n];
            if (_spanStart == null || _spanStart.Length != h) _spanStart = new int[h];
            if (_spanEnd == null || _spanEnd.Length != h) _spanEnd = new int[h];
            _picId = sp.Id; _picW = w; _picH = h;

            if (w == sp.W && h == sp.H)
            {
                Array.Copy(sp.Px, _pic, n);
            }
            else if (sp.W > w)
            {
                for (int y = 0; y < h; y++)
                {
                    int y0 = y * sp.H / h;
                    int y1 = (y + 1) * sp.H / h;
                    if (y1 <= y0) y1 = y0 + 1;
                    for (int x = 0; x < w; x++)
                    {
                        int x0 = x * sp.W / w;
                        int x1 = (x + 1) * sp.W / w;
                        if (x1 <= x0) x1 = x0 + 1;
                        int c0 = 0, c1 = 0, c2 = 0, c3 = 0, cnt = 0;
                        for (int yy = y0; yy < y1; yy++)
                        {
                            int row = yy * sp.W;
                            for (int xx = x0; xx < x1; xx++)
                            {
                                uint p = (uint)sp.Px[row + xx];
                                c0 += (int)(p & 255);
                                c1 += (int)((p >> 8) & 255);
                                c2 += (int)((p >> 16) & 255);
                                c3 += (int)((p >> 24) & 255);
                                cnt++;
                            }
                        }
                        _pic[y * w + x] = ((c3 / cnt) << 24) | ((c2 / cnt) << 16) | ((c1 / cnt) << 8) | (c0 / cnt);
                    }
                }
            }
            else
            {
                for (int y = 0; y < h; y++)
                {
                    float fy = (y + 0.5f) * sp.H / h - 0.5f;
                    if (fy < 0f) fy = 0f;
                    int y0 = (int)fy;
                    int y1 = (y0 + 1 < sp.H) ? y0 + 1 : y0;
                    float ay = fy - y0;
                    for (int x = 0; x < w; x++)
                    {
                        float fx = (x + 0.5f) * sp.W / w - 0.5f;
                        if (fx < 0f) fx = 0f;
                        int x0 = (int)fx;
                        int x1 = (x0 + 1 < sp.W) ? x0 + 1 : x0;
                        float ax = fx - x0;

                        float w00 = (1f - ax) * (1f - ay);
                        float w10 = ax * (1f - ay);
                        float w01 = (1f - ax) * ay;
                        float w11 = ax * ay;

                        uint p00 = (uint)sp.Px[y0 * sp.W + x0];
                        uint p10 = (uint)sp.Px[y0 * sp.W + x1];
                        uint p01 = (uint)sp.Px[y1 * sp.W + x0];
                        uint p11 = (uint)sp.Px[y1 * sp.W + x1];

                        int b = (int)((p00 & 255) * w00 + (p10 & 255) * w10 + (p01 & 255) * w01 + (p11 & 255) * w11 + 0.5f);
                        int g = (int)(((p00 >> 8) & 255) * w00 + ((p10 >> 8) & 255) * w10 + ((p01 >> 8) & 255) * w01 + ((p11 >> 8) & 255) * w11 + 0.5f);
                        int r = (int)(((p00 >> 16) & 255) * w00 + ((p10 >> 16) & 255) * w10 + ((p01 >> 16) & 255) * w01 + ((p11 >> 16) & 255) * w11 + 0.5f);
                        int a = (int)(((p00 >> 24) & 255) * w00 + ((p10 >> 24) & 255) * w10 + ((p01 >> 24) & 255) * w01 + ((p11 >> 24) & 255) * w11 + 0.5f);
                        _pic[y * w + x] = (a << 24) | (r << 16) | (g << 8) | b;
                    }
                }
            }

            for (int y = 0; y < h; y++)
            {
                int a = 0, b = w, row = y * w;
                while (a < w && _pic[row + a] == 0) a++;
                while (b > a && _pic[row + b - 1] == 0) b--;
                _spanStart[y] = a;
                _spanEnd[y] = b;
            }
        }

        private void WipeInked()
        {
            if (_scratch == null || _inked.Right <= _inked.Left || _inked.Bottom <= _inked.Top) return;
            int top = Math.Max(0, _inked.Top);
            int bottom = Math.Min(_canvasH, _inked.Bottom);
            int left = Math.Max(0, _inked.Left);
            int width = Math.Min(_canvasW, _inked.Right) - left;
            if (width <= 0) { _inked = new RECT(); return; }
            for (int r = top; r < bottom; r++)
            {
                Array.Clear(_scratch, r * _canvasW + left, width);
            }
            _inked = new RECT();
        }

        private bool PushLayeredUpdate(bool useDirty, RECT dirty)
        {
            POINT dst = new POINT { x = _winRect.Left, y = _winRect.Top };
            POINT src = new POINT { x = 0, y = 0 };
            SIZE size = new SIZE { cx = _winRect.Right - _winRect.Left, cy = _winRect.Bottom - _winRect.Top };
            BLENDFUNCTION bf = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };

            Marshal.StructureToPtr(dst, _pDst, false);
            Marshal.StructureToPtr(src, _pSrc, false);
            Marshal.StructureToPtr(size, _pSize, false);
            Marshal.StructureToPtr(bf, _pBlend, false);
            if (useDirty) Marshal.StructureToPtr(dirty, _pDirty, false);

            IntPtr screenDc = GetDC(IntPtr.Zero);
            UPDATELAYEREDWINDOWINFO ulwi = new UPDATELAYEREDWINDOWINFO
            {
                cbSize = Marshal.SizeOf(typeof(UPDATELAYEREDWINDOWINFO)),
                hdcDst = screenDc,
                pptDst = _pDst,
                psize = _pSize,
                hdcSrc = _memDc,
                pptSrc = _pSrc,
                crKey = 0,
                pblend = _pBlend,
                dwFlags = 2, // ULW_ALPHA
                prcDirty = useDirty ? _pDirty : IntPtr.Zero
            };

            bool ok = UpdateLayeredWindowIndirect(_overlayHwnd, ref ulwi);
            if (!ok)
            {
                ok = UpdateLayeredWindow(_overlayHwnd, screenDc, ref dst, ref size, _memDc, ref src, 0, ref bf, 2);
            }
            ReleaseDC(IntPtr.Zero, screenDc);
            return ok;
        }

        private bool RenderFrame(Sprite sp, int targetSize, Sample[] pts, int np, long now, double totalPath)
        {
            Sample last = pts[np - 1];
            double scale = (double)targetSize / sp.W;
            int sw = targetSize;
            int sh = Math.Max(1, (int)Math.Round(sp.H * scale));
            int hx = (int)Math.Round(sp.Hx * scale);
            int hy = (int)Math.Round(sp.Hy * scale);

            EnsureResizedPic(sp, sw, sh);

            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            for (int i = 0; i < np; i++)
            {
                int lx = pts[i].x - hx, ly = pts[i].y - hy;
                if (lx < minX) minX = lx;
                if (ly < minY) minY = ly;
                if (lx + sw > maxX) maxX = lx + sw;
                if (ly + sh > maxY) maxY = ly + sh;
            }

            int bw = maxX - minX, bh = maxY - minY;
            if (bw <= 0 || bh <= 0) return false;

            double step = totalPath / MAX_COPIES > 1.0 ? totalPath / MAX_COPIES : 1.0;
            double cover = COVER_PX * sw / 32.0;
            double peak = _config.BlurTrailOpacity / 100.0;
            double trail = _config.BlurTrailMs;

            int copyCount = 0;
            for (int i = 1; i < np && copyCount < COPY_BUF; i++)
            {
                Sample a = pts[i - 1], b = pts[i];
                double dx = b.x - a.x, dy = b.y - a.y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 0.5) continue;
                int k = (int)(d / step);
                if (k < 1) k = 1;
                for (int c = 0; c < k && copyCount < COPY_BUF; c++)
                {
                    double t = (double)c / k;
                    double age = (now - (a.t + (b.t - a.t) * t)) / trail;
                    if (age >= 1.0) continue;
                    double life = 1.0 - age * age;
                    double target = peak * life;
                    double overlap = cover / step;
                    double alpha = overlap > 1.0 ? 1.0 - Math.Pow(1.0 - target, 1.0 / overlap) : target;
                    if (alpha * 255.0 < 0.5) continue;
                    _copies[copyCount].x = (int)Math.Round(a.x + dx * t) - hx - minX;
                    _copies[copyCount].y = (int)Math.Round(a.y + dy * t) - hy - minY;
                    _copies[copyCount].a = alpha > 1.0 ? 1.0f : (float)alpha;
                    copyCount++;
                }
            }
            if (copyCount == 0) return false;

            bool needPlace = !_winPlaced || _dib == IntPtr.Zero ||
                             minX < _winRect.Left || minY < _winRect.Top ||
                             maxX > _winRect.Right || maxY > _winRect.Bottom;

            RECT oldInked = _inked;

            if (needPlace)
            {
                int hw = _monMeasured ? (_monRect.Right - _monRect.Left) / 4 : 280;
                int hh = _monMeasured ? (_monRect.Bottom - _monRect.Top) / 4 : 180;
                int wx = Math.Min(minX, last.x - hw);
                int wy = Math.Min(minY, last.y - hh);
                int wr = Math.Max(maxX, last.x + hw);
                int wb = Math.Max(maxY, last.y + hh);

                // Force a 1px size delta on reposition so DWM applies move + image atomically
                if (_winPlaced && (wr - wx) == (_winRect.Right - _winRect.Left) && (wb - wy) == (_winRect.Bottom - _winRect.Top))
                    wr++;

                _winRect = new RECT { Left = wx, Top = wy, Right = wr, Bottom = wb };
                EnsureCanvas(wr - wx, wb - wy);
                if (_dib == IntPtr.Zero) return false;
                _winPlaced = true;
                oldInked = new RECT { Left = 0, Top = 0, Right = wr - wx, Bottom = wb - wy };
            }

            WipeInked();

            int winW = _winRect.Right - _winRect.Left;
            int winH = _winRect.Bottom - _winRect.Top;
            int baseOx = minX - _winRect.Left;
            int baseOy = minY - _winRect.Top;

            for (int i = 0; i < copyCount; i++)
            {
                int a = (int)(_copies[i].a * 255f + 0.5f);
                if (a <= 0) continue;
                int ox = baseOx + _copies[i].x;
                int oy = baseOy + _copies[i].y;
                if (ox < 0 || oy < 0 || ox + sw > winW || oy + sh > winH) continue;
                BlendPic(a, ox, oy);
            }

            _inked = new RECT { Left = baseOx, Top = baseOy, Right = baseOx + bw, Bottom = baseOy + bh };
            RECT dirty = UnionRectLocal(oldInked, _inked);
            dirty.Left = Math.Max(0, dirty.Left);
            dirty.Top = Math.Max(0, dirty.Top);
            dirty.Right = Math.Min(winW, dirty.Right);
            dirty.Bottom = Math.Min(winH, dirty.Bottom);

            if (needPlace)
            {
                Marshal.Copy(_scratch, 0, _dibBits, _canvasW * _canvasH);
            }
            else if (dirty.Bottom > dirty.Top)
            {
                int startIdx = dirty.Top * _canvasW;
                int count = (dirty.Bottom - dirty.Top) * _canvasW;
                IntPtr dstPtr = new IntPtr(_dibBits.ToInt64() + (long)startIdx * 4L);
                Marshal.Copy(_scratch, startIdx, dstPtr, count);
            }
            GdiFlush();

            bool ok = PushLayeredUpdate(!needPlace, dirty);
            if (!ok)
            {
                _winPlaced = false;
                HideOverlay();
                return false;
            }

            if (!_shown)
            {
                SetWindowPos(_overlayHwnd, (IntPtr)(-1), 0, 0, 0, 0, 0x0002 | 0x0001 | 0x0010 | 0x0040);
                _shown = true;
            }
            return true;
        }

        private static RECT UnionRectLocal(RECT a, RECT b)
        {
            if (a.Right <= a.Left || a.Bottom <= a.Top) return b;
            if (b.Right <= b.Left || b.Bottom <= b.Top) return a;
            return new RECT
            {
                Left = Math.Min(a.Left, b.Left),
                Top = Math.Min(a.Top, b.Top),
                Right = Math.Max(a.Right, b.Right),
                Bottom = Math.Max(a.Bottom, b.Bottom)
            };
        }

        private void BlendPic(int alpha, int ox, int oy)
        {
            uint k = (uint)alpha + 1;
            int sw = _picW;
            for (int y = 0; y < _picH; y++)
            {
                int dstRow = (oy + y) * _canvasW + ox;
                int srcRow = y * sw;
                int sx = _spanStart[y], ex = _spanEnd[y];
                for (int x = sx; x < ex; x++)
                {
                    uint s = (uint)_pic[srcRow + x];
                    if (s == 0) continue;
                    s = (((s & 0xFF00FF) * k >> 8) & 0xFF00FF) | (((s >> 8) & 0xFF00FF) * k & 0xFF00FF00);
                    uint inv = 256 - (s >> 24);
                    uint d = (uint)_scratch[dstRow + x];
                    _scratch[dstRow + x] = (int)(s + ((((d & 0xFF00FF) * inv >> 8) & 0xFF00FF) | (((d >> 8) & 0xFF00FF) * inv & 0xFF00FF00)));
                }
            }
        }

        private void EnsureCanvas(int w, int h)
        {
            if (_dib != IntPtr.Zero && w <= _canvasW && h <= _canvasH) return;
            int nw = Math.Max(_canvasW, ((w + 127) / 128) * 128);
            int nh = Math.Max(_canvasH, ((h + 127) / 128) * 128);
            ReleaseCanvas();

            BITMAPINFO bi = new BITMAPINFO();
            bi.bmiHeader.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
            bi.bmiHeader.biWidth = nw;
            bi.bmiHeader.biHeight = -nh;
            bi.bmiHeader.biPlanes = 1;
            bi.bmiHeader.biBitCount = 32;
            bi.bmiHeader.biCompression = 0;

            _dib = CreateDIBSection(_memDc, ref bi, 0, out _dibBits, IntPtr.Zero, 0);
            if (_dib == IntPtr.Zero) return;
            _dibOld = SelectObject(_memDc, _dib);
            _canvasW = nw;
            _canvasH = nh;
            _scratch = new int[nw * nh];
            _inked = new RECT();
        }

        // Shrink hidden layered window to 1x1 so DWM drops its backing surface memory
        private void ShrinkOverlay()
        {
            if (!_winPlaced || _dib == IntPtr.Zero || _shown || _overlayHwnd == IntPtr.Zero) return;
            WipeInked();
            if (_scratch != null && _scratch.Length > 0)
            {
                _scratch[0] = 0;
                Marshal.Copy(_scratch, 0, _dibBits, 1);
                GdiFlush();
            }
            _winRect.Right = _winRect.Left + 1;
            _winRect.Bottom = _winRect.Top + 1;
            if (!PushLayeredUpdate(false, new RECT())) _winPlaced = false;
        }

        private void ReleaseCanvas()
        {
            if (_dib != IntPtr.Zero)
            {
                SelectObject(_memDc, _dibOld);
                DeleteObject(_dib);
                _dib = IntPtr.Zero;
            }
            _canvasW = 0; _canvasH = 0;
            _scratch = null;
            _inked = new RECT();
            _winPlaced = false;
        }

        private void TrimMemory()
        {
            HideOverlay();
            ShrinkOverlay();
            ReleaseCanvas();
            _pic = null; _spanStart = null; _spanEnd = null; _picId = 0;
            if (!_blankActive)
            {
                _sprites.Clear();
                _lastSprite = null;
                _pictureOf = IntPtr.Zero;
            }
            GC.Collect(0, GCCollectionMode.Optimized);
            SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
        }

        private void HideOverlay()
        {
            if (_overlayHwnd != IntPtr.Zero && _shown)
            {
                ShowWindow(_overlayHwnd, 0); // SW_HIDE
                _shown = false;
            }
        }

        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] private struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public POINT pt; }
        [StructLayout(LayoutKind.Sequential)] private struct CURSORINFO { public int cbSize, flags; public IntPtr hCursor; public POINT ptScreenPos; }
        [StructLayout(LayoutKind.Sequential)] private struct ICONINFO { public bool fIcon; public int xHotspot, yHotspot; public IntPtr hbmMask, hbmColor; }
        [StructLayout(LayoutKind.Sequential)] private struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)] private struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }
        [StructLayout(LayoutKind.Sequential)] private struct BITMAPINFO { public BITMAPINFOHEADER bmiHeader; public int bmiColors; }
        [StructLayout(LayoutKind.Sequential)] private struct BITMAP_INFO { public int bmType, bmWidth, bmHeight, bmWidthBytes; public ushort bmPlanes, bmBitsPixel; public IntPtr bmBits; }
        [StructLayout(LayoutKind.Sequential)] private struct PROCESS_POWER_THROTTLING_STATE { public uint Version, ControlMask, StateMask; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct MONITORINFOEX { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice; }
        [StructLayout(LayoutKind.Sequential)] private struct UPDATELAYEREDWINDOWINFO { public int cbSize; public IntPtr hdcDst, pptDst, psize, hdcSrc, pptSrc; public uint crKey; public IntPtr pblend; public uint dwFlags; public IntPtr prcDirty; }

        [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint uPeriod);
        [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint uPeriod);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool PeekMessageW(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);
        [DllImport("user32.dll")] private static extern bool TranslateMessage(ref MSG lpMsg);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr DispatchMessageW(ref MSG lpMsg);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(POINT Point);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool CloseHandle(IntPtr hObject);
        [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassNameW(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int nIndex);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfoW(IntPtr hMonitor, ref MONITORINFOEX lpmi);
        [DllImport("user32.dll")] private static extern bool GetCursorInfo(ref CURSORINFO pci);
        [DllImport("user32.dll")] private static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO piconinfo);
        [DllImport("user32.dll")] private static extern bool DrawIconEx(IntPtr hdc, int xLeft, int yTop, IntPtr hIcon, int cxWidth, int cyHeight, int istepIfAniCur, IntPtr hbrFlickerFreeDraw, int diFlags);
        [DllImport("user32.dll")] private static extern IntPtr CreateCursor(IntPtr hInst, int xHotSpot, int yHotSpot, int nWidth, int nHeight, byte[] pvANDPlane, byte[] pvXORPlane);
        [DllImport("user32.dll")] private static extern bool SetSystemCursor(IntPtr hcur, uint id);
        [DllImport("user32.dll")] private static extern bool DestroyCursor(IntPtr hCursor);
        [DllImport("user32.dll")] private static extern IntPtr CopyImage(IntPtr hImage, uint uType, int cxDesired, int cyDesired, uint fuFlags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadCursorW(IntPtr hInstance, IntPtr lpCursorName);
        [DllImport("user32.dll", EntryPoint = "LoadImageW", CharSet = CharSet.Unicode)] private static extern IntPtr LoadImageFile(IntPtr hInst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);
        [DllImport("user32.dll", EntryPoint = "LoadImageW", CharSet = CharSet.Unicode)] private static extern IntPtr LoadImageId(IntPtr hInst, IntPtr lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);
        [DllImport("user32.dll")] private static extern bool UpdateLayeredWindowIndirect(IntPtr hwnd, ref UPDATELAYEREDWINDOWINFO pULWInfo);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr CreateDCW(string lpszDriver, string lpszDevice, string lpszOutput, IntPtr lpInitData);
        [DllImport("gdi32.dll")] private static extern int GetDeviceCaps(IntPtr hdc, int nIndex);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] private static extern int GetObjectW(IntPtr hgdiobj, int cbBuffer, out BITMAP_INFO lpvObject);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint iUsage, out IntPtr ppvBits, IntPtr hSection, uint dwOffset);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);
        [DllImport("gdi32.dll")] private static extern bool GdiFlush();
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetProcessInformation(IntPtr hProcess, int ProcessInformationClass, ref PROCESS_POWER_THROTTLING_STATE ProcessInformation, uint ProcessInformationSize);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);
    }

    public class FluentHotkeyBox : Control
    {
        public bool DarkMode = true;
        public bool AmoledMode = false;
        public bool HasConflict = false;
        private string _shortcut = "";
        private bool _recording = false;
        private bool _hovered = false;

        public event EventHandler ShortcutChanged;

        public string Shortcut
        {
            get { return _shortcut; }
            set
            {
                string next = value ?? "";
                if (_shortcut != next)
                {
                    _shortcut = next;
                    Invalidate();
                }
            }
        }

        public FluentHotkeyBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.Selectable |
                     ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(148, 30);
            Cursor = ThemeHelper.SystemHandCursor;
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI", 8.8F, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled) return;
            Focus();
            _recording = !_recording;
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            if (_recording) { _recording = false; Invalidate(); }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (_recording) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!_recording) { base.OnKeyDown(e); return; }
            e.Handled = true;
            e.SuppressKeyPress = true;

            Keys code = e.KeyCode;
            if (code == Keys.Escape)
            {
                _recording = false;
                Invalidate();
                return;
            }
            if (code == Keys.Back || code == Keys.Delete)
            {
                _recording = false;
                _shortcut = "";
                Invalidate();
                if (ShortcutChanged != null) ShortcutChanged(this, EventArgs.Empty);
                return;
            }
            if (code == Keys.ControlKey || code == Keys.ShiftKey || code == Keys.Menu || code == Keys.LWin || code == Keys.RWin)
                return;

            bool isFunc = (code >= Keys.F1 && code <= Keys.F12);
            bool hasMod = e.Control || e.Alt || e.Shift;
            if (!hasMod && !isFunc) return;

            StringBuilder sb = new StringBuilder();
            if (e.Control) sb.Append("Ctrl+");
            if (e.Alt) sb.Append("Alt+");
            if (e.Shift) sb.Append("Shift+");
            sb.Append(FormatKeyName(code));

            _recording = false;
            _shortcut = sb.ToString();
            Invalidate();
            if (ShortcutChanged != null) ShortcutChanged(this, EventArgs.Empty);
        }

        private static string FormatKeyName(Keys code)
        {
            if (code >= Keys.D0 && code <= Keys.D9) return ((int)(code - Keys.D0)).ToString(CultureInfo.InvariantCulture);
            return code.ToString();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

            Color fill = _hovered ? ThemeHelper.GetButtonHoverColor(DarkMode, AmoledMode) : ThemeHelper.GetButtonBackColor(DarkMode, AmoledMode);
            Color border = _recording
                ? ThemeHelper.GetAccentColor(DarkMode)
                : (HasConflict ? Color.FromArgb(232, 86, 86) : ThemeHelper.GetButtonBorderColor(DarkMode, AmoledMode));

            using (GraphicsPath path = ThemeHelper.CreateRoundedRect(rect, 6))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, path);
                using (Pen pen = new Pen(border, _recording ? 1.6f : 1f)) g.DrawPath(pen, path);
            }

            string display = _recording ? "Press keys..." : (string.IsNullOrEmpty(_shortcut) ? "Disabled" : _shortcut);
            Color fg = _recording
                ? ThemeHelper.GetAccentColor(DarkMode)
                : (HasConflict
                    ? Color.FromArgb(255, 110, 100)
                    : (string.IsNullOrEmpty(_shortcut) ? ThemeHelper.GetSubTextColor(DarkMode) : ThemeHelper.GetTextColor(DarkMode)));

            TextRenderer.DrawText(g, display, Font, rect, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    // Standalone Cursor Idle Fade Engine (inspired by Nuzza's Cursor Idle Fade Windhawk mod)
    public class IdleFadeEngine : IDisposable
    {
        private enum FadeState { Visible, Fading, Faded }

        private class CursorSnap
        {
            public uint Id;
            public bool Valid;
            public IntPtr Orig;
            public bool Mono;
            public bool MonoBlanked;
            public int W, H, XHot, YHot;
            public int[] Px;
        }

        private static readonly uint[] CursorIds = new uint[]
        {
            32512, 32513, 32515, 32516,
            32642, 32643, 32644, 32645, 32646,
            32648, 32649, 32651, 32631, 32671, 32672
        };

        private static readonly int[] MouseButtons = new int[] { 0x01, 0x02, 0x04, 0x05, 0x06 };

        private AppConfig _config;
        private readonly object _cursorApiLock;
        private readonly Func<bool> _isBusyCheck;
        private readonly Action<bool> _setCursorsModified;
        private readonly SynchronizationContext _uiSync;

        private System.Windows.Forms.Timer _timer;
        private List<CursorSnap> _snaps = new List<CursorSnap>();
        private volatile FadeState _state = FadeState.Visible;
        private long _lastActivityMs = 0;
        private long _lastRestoreMs = 0;
        private long _fadeStartMs = 0;
        private int _lastFactor = -1;
        private POINT _lastPt;
        private volatile bool _restoreQueued = false;

        public Action OnRestored;
        public bool IsFadedOrFading { get { return _state != FadeState.Visible; } }
        public bool IsFadedOrSettling { get { return _state != FadeState.Visible || (NowMs() - Interlocked.Read(ref _lastRestoreMs) < 60); } }

        public IdleFadeEngine(AppConfig config, object cursorApiLock, Func<bool> isBusyCheck, Action<bool> setCursorsModified, SynchronizationContext uiSync)
        {
            _config = config;
            _cursorApiLock = cursorApiLock;
            _isBusyCheck = isBusyCheck;
            _setCursorsModified = setCursorsModified;
            _uiSync = uiSync;

            _lastActivityMs = NowMs();
            GetCursorPos(out _lastPt);

            _timer = new System.Windows.Forms.Timer { Interval = Math.Max(1000, _config.IdleFadeTimeoutSec * 1000) };
            _timer.Tick += OnTick;
            if (_config.IdleFadeEnabled) _timer.Start();
        }

        private void ArmIdleTimer()
        {
            if (_timer == null) return;
            long timeoutMs = (long)_config.IdleFadeTimeoutSec * 1000L;
            long elapsed = NowMs() - _lastActivityMs;
            long remain = timeoutMs - elapsed;
            if (remain < 250) remain = 250;
            if (remain > 60000) remain = 60000;
            _timer.Interval = (int)remain;
            if (!_timer.Enabled) _timer.Start();
        }

        private static long NowMs()
        {
            return Stopwatch.GetTimestamp() * 1000L / Stopwatch.Frequency;
        }

        public void OnSettingsChanged()
        {
            if (!_config.IdleFadeEnabled)
            {
                if (_state != FadeState.Visible) RestoreImmediate();
                if (_timer != null) _timer.Stop();
                return;
            }

            if (_state == FadeState.Faded)
            {
                _lastFactor = -1;
                ApplyOpacity(_config.IdleFadeMinOpacity / 100.0);
            }
            else if (_state == FadeState.Visible)
            {
                _lastActivityMs = NowMs();
                GetCursorPos(out _lastPt);
                ArmIdleTimer();
            }
        }

        // Called from WH_MOUSE_LL on mouse movement, click, or scroll
        public void NotifyActivity()
        {
            _lastActivityMs = NowMs();
            if (_state != FadeState.Visible && !_restoreQueued)
            {
                _restoreQueued = true;
                if (_uiSync != null)
                {
                    _uiSync.Post(delegate
                    {
                        _restoreQueued = false;
                        RestoreImmediate();
                    }, null);
                }
            }
        }

        public void RestoreImmediate()
        {
            _restoreQueued = false;
            _lastActivityMs = NowMs();
            GetCursorPos(out _lastPt);

            if (_state == FadeState.Visible) return;

            lock (_cursorApiLock)
            {
                for (int i = 0; i < _snaps.Count; i++)
                {
                    CursorSnap s = _snaps[i];
                    if (!s.Valid) continue;
                    IntPtr c = s.Orig != IntPtr.Zero ? CopyIcon(s.Orig) : IntPtr.Zero;
                    if (c != IntPtr.Zero && !SetSystemCursor(c, s.Id)) DestroyCursor(c);
                }
                SystemParametersInfoW(0x0057, 0, IntPtr.Zero, 0);
                if (_setCursorsModified != null) _setCursorsModified(false);
                FreeSnaps();
                _lastFactor = -1;
                Interlocked.Exchange(ref _lastRestoreMs, NowMs());
                _state = FadeState.Visible;
            }

            if (_timer != null)
            {
                if (_config.IdleFadeEnabled) ArmIdleTimer();
                else _timer.Stop();
            }
            if (OnRestored != null) OnRestored();
            SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!_config.IdleFadeEnabled)
            {
                if (_state != FadeState.Visible) RestoreImmediate();
                _timer.Stop();
                return;
            }

            bool busy = (_config.AutoPauseFullscreen && FullscreenHelper.IsFullscreenAppActive()) ||
                        (_isBusyCheck != null && _isBusyCheck());

            if (busy)
            {
                if (_state != FadeState.Visible) RestoreImmediate();
                _lastActivityMs = NowMs();
                return;
            }

            bool active;
            if (!PollMouse(out active))
            {
                if (_state != FadeState.Visible) RestoreImmediate();
                _lastActivityMs = NowMs();
                return;
            }

            if (active)
            {
                _lastActivityMs = NowMs();
                if (_state != FadeState.Visible) RestoreImmediate();
                return;
            }

            long now = NowMs();
            if (_state == FadeState.Visible)
            {
                long timeoutMs = (long)_config.IdleFadeTimeoutSec * 1000L;
                if (now - _lastActivityMs >= timeoutMs)
                {
                    StartFade();
                }
                else
                {
                    ArmIdleTimer();
                }
            }
            else if (_state == FadeState.Fading)
            {
                int fadeMs = _config.IdleFadeDurationMs;
                double t = 1.0;
                if (fadeMs > 0)
                {
                    t = (double)(now - _fadeStartMs) / fadeMs;
                    if (t > 1.0) t = 1.0;
                    if (t < 0.0) t = 0.0;
                }
                double eased = t * t * (3.0 - 2.0 * t);
                double minOp = _config.IdleFadeMinOpacity / 100.0;
                ApplyOpacity(1.0 - eased * (1.0 - minOp));

                if (t >= 1.0)
                {
                    _state = FadeState.Faded;
                    _timer.Interval = 500;
                    SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
                }
            }
        }

        private bool PollMouse(out bool active)
        {
            active = false;
            POINT pt;
            if (!GetCursorPos(out pt)) return false;

            bool moved = (pt.x != _lastPt.x || pt.y != _lastPt.y);
            _lastPt = pt;
            if (moved) { active = true; return true; }

            for (int i = 0; i < MouseButtons.Length; i++)
            {
                if ((GetAsyncKeyState(MouseButtons[i]) & 0x8000) != 0)
                {
                    active = true;
                    return true;
                }
            }
            return true;
        }

        private void StartFade()
        {
            lock (_cursorApiLock)
            {
                FreeSnaps();
                bool any = false;
                for (int i = 0; i < CursorIds.Length; i++)
                {
                    CursorSnap s = CaptureCursor(CursorIds[i]);
                    if (s != null && s.Valid)
                    {
                        _snaps.Add(s);
                        any = true;
                    }
                }
                if (!any) return;

                if (_setCursorsModified != null) _setCursorsModified(true);
                _lastFactor = -1;
                _fadeStartMs = NowMs();
                _state = FadeState.Fading;
            }
            _timer.Interval = 15;
            if (_config.IdleFadeDurationMs == 0)
            {
                ApplyOpacity(_config.IdleFadeMinOpacity / 100.0);
                _state = FadeState.Faded;
                _timer.Interval = 50;
            }
        }

        private static BITMAPINFO MakeBitmapInfo(int w, int h)
        {
            BITMAPINFO bi = new BITMAPINFO();
            bi.bmiHeader.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
            bi.bmiHeader.biWidth = w;
            bi.bmiHeader.biHeight = -h;
            bi.bmiHeader.biPlanes = 1;
            bi.bmiHeader.biBitCount = 32;
            bi.bmiHeader.biCompression = 0;
            return bi;
        }

        private static CursorSnap CaptureCursor(uint id)
        {
            IntPtr cur = LoadCursorW(IntPtr.Zero, (IntPtr)id);
            if (cur == IntPtr.Zero) return null;

            ICONINFO ii;
            if (!GetIconInfo(cur, out ii)) return null;

            CursorSnap s = new CursorSnap { Id = id };
            bool ok = false;

            if (ii.hbmColor != IntPtr.Zero && ii.hbmMask != IntPtr.Zero)
            {
                BITMAP_INFO bm;
                if (GetObjectW(ii.hbmColor, Marshal.SizeOf(typeof(BITMAP_INFO)), out bm) > 0 && bm.bmWidth > 0 && bm.bmHeight > 0)
                {
                    int w = bm.bmWidth, h = bm.bmHeight;
                    int[] px = new int[w * h];
                    int[] mask = new int[w * h];

                    IntPtr dc = GetDC(IntPtr.Zero);
                    BITMAPINFO bi1 = MakeBitmapInfo(w, h);
                    BITMAPINFO bi2 = MakeBitmapInfo(w, h);
                    int r1 = GetDIBits(dc, ii.hbmColor, 0, (uint)h, px, ref bi1, 0);
                    int r2 = GetDIBits(dc, ii.hbmMask, 0, (uint)h, mask, ref bi2, 0);
                    ReleaseDC(IntPtr.Zero, dc);

                    if (r1 == h && r2 == h)
                    {
                        bool anyAlpha = false;
                        for (int i = 0; i < px.Length; i++)
                        {
                            if (((uint)px[i] >> 24) != 0) { anyAlpha = true; break; }
                        }
                        if (!anyAlpha)
                        {
                            for (int i = 0; i < px.Length; i++)
                            {
                                if ((mask[i] & 0xFF) == 0) px[i] = unchecked((int)((uint)px[i] | 0xFF000000u));
                                else px[i] = 0;
                            }
                        }
                        s.W = w; s.H = h; s.XHot = ii.xHotspot; s.YHot = ii.yHotspot;
                        s.Px = px;
                        s.Orig = CopyIcon(cur);
                        s.Valid = (s.Orig != IntPtr.Zero);
                        ok = s.Valid;
                    }
                }
            }
            else if (ii.hbmColor == IntPtr.Zero && ii.hbmMask != IntPtr.Zero)
            {
                BITMAP_INFO bm;
                if (GetObjectW(ii.hbmMask, Marshal.SizeOf(typeof(BITMAP_INFO)), out bm) > 0 && bm.bmWidth > 0 && bm.bmHeight >= 2)
                {
                    s.Mono = true;
                    s.W = bm.bmWidth;
                    s.H = bm.bmHeight / 2;
                    s.XHot = ii.xHotspot;
                    s.YHot = ii.yHotspot;
                    s.Orig = CopyIcon(cur);
                    s.Valid = (s.Orig != IntPtr.Zero);
                    ok = s.Valid;
                }
            }

            if (ii.hbmColor != IntPtr.Zero) DeleteObject(ii.hbmColor);
            if (ii.hbmMask != IntPtr.Zero) DeleteObject(ii.hbmMask);
            return ok ? s : null;
        }

        private static IntPtr BuildCursor(CursorSnap s, int factor256)
        {
            BITMAPINFO bi = MakeBitmapInfo(s.W, s.H);
            IntPtr bits;
            IntPtr color = CreateDIBSection(IntPtr.Zero, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (color == IntPtr.Zero || bits == IntPtr.Zero)
            {
                if (color != IntPtr.Zero) DeleteObject(color);
                return IntPtr.Zero;
            }

            int[] dst = new int[s.Px.Length];
            for (int i = 0; i < s.Px.Length; i++)
            {
                uint p = (uint)s.Px[i];
                uint a = (((p >> 24) & 0xFFu) * (uint)factor256) >> 8;
                dst[i] = (a == 0) ? 0 : (int)((a << 24) | (p & 0x00FFFFFFu));
            }
            Marshal.Copy(dst, 0, bits, dst.Length);

            int rowBytes = ((s.W + 15) / 16) * 2;
            byte[] maskBits = new byte[rowBytes * s.H];
            for (int i = 0; i < maskBits.Length; i++) maskBits[i] = 0xFF;
            IntPtr mask = CreateBitmap(s.W, s.H, 1, 1, maskBits);

            IntPtr result = IntPtr.Zero;
            if (mask != IntPtr.Zero)
            {
                ICONINFO ii = new ICONINFO { fIcon = false, xHotspot = s.XHot, yHotspot = s.YHot, hbmMask = mask, hbmColor = color };
                result = CreateIconIndirect(ref ii);
                DeleteObject(mask);
            }
            DeleteObject(color);
            return result;
        }

        private static IntPtr BuildBlankMonoCursor(CursorSnap s)
        {
            int rowBytes = ((s.W + 15) / 16) * 2;
            int half = rowBytes * s.H;
            byte[] bits = new byte[half * 2];
            for (int i = 0; i < half; i++) bits[i] = 0xFF;
            IntPtr mask = CreateBitmap(s.W, s.H * 2, 1, 1, bits);
            if (mask == IntPtr.Zero) return IntPtr.Zero;

            ICONINFO ii = new ICONINFO { fIcon = false, xHotspot = s.XHot, yHotspot = s.YHot, hbmMask = mask, hbmColor = IntPtr.Zero };
            IntPtr result = CreateIconIndirect(ref ii);
            DeleteObject(mask);
            return result;
        }

        private static void InstallCursor(IntPtr c, uint id)
        {
            if (c != IntPtr.Zero && !SetSystemCursor(c, id)) DestroyCursor(c);
        }

        private void ApplyOpacity(double opacity)
        {
            int f = (int)(opacity * 256.0 + 0.5);
            if (f < 0) f = 0;
            if (f > 256) f = 256;
            if (f == _lastFactor) return;
            _lastFactor = f;

            lock (_cursorApiLock)
            {
                if (_state == FadeState.Visible) return;
                for (int i = 0; i < _snaps.Count; i++)
                {
                    CursorSnap s = _snaps[i];
                    if (!s.Valid) continue;

                    if (s.Mono)
                    {
                        bool shouldBlank = (f < 128);
                        if (shouldBlank && !s.MonoBlanked)
                        {
                            InstallCursor(BuildBlankMonoCursor(s), s.Id);
                            s.MonoBlanked = true;
                        }
                        else if (!shouldBlank && s.MonoBlanked && s.Orig != IntPtr.Zero)
                        {
                            InstallCursor(CopyIcon(s.Orig), s.Id);
                            s.MonoBlanked = false;
                        }
                        continue;
                    }
                    InstallCursor(BuildCursor(s, f), s.Id);
                }
            }
        }

        private void FreeSnaps()
        {
            for (int i = 0; i < _snaps.Count; i++)
            {
                if (_snaps[i].Orig != IntPtr.Zero) DestroyCursor(_snaps[i].Orig);
            }
            _snaps.Clear();
        }

        public void Dispose()
        {
            if (_timer != null) { _timer.Stop(); _timer.Dispose(); _timer = null; }
            RestoreImmediate();
        }

        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] private struct ICONINFO { public bool fIcon; public int xHotspot, yHotspot; public IntPtr hbmMask, hbmColor; }
        [StructLayout(LayoutKind.Sequential)] private struct BITMAPINFOHEADER { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant; }
        [StructLayout(LayoutKind.Sequential)] private struct BITMAPINFO { public BITMAPINFOHEADER bmiHeader; public int bmiColors; }
        [StructLayout(LayoutKind.Sequential)] private struct BITMAP_INFO { public int bmType, bmWidth, bmHeight, bmWidthBytes; public ushort bmPlanes, bmBitsPixel; public IntPtr bmBits; }

        [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadCursorW(IntPtr hInstance, IntPtr lpCursorName);
        [DllImport("user32.dll")] private static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO piconinfo);
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr CopyIcon(IntPtr hIcon);
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr CreateIconIndirect(ref ICONINFO piconinfo);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool SetSystemCursor(IntPtr hcur, uint id);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool DestroyCursor(IntPtr hCursor);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] private static extern int GetObjectW(IntPtr hgdiobj, int cbBuffer, out BITMAP_INFO lpvObject);
        [DllImport("gdi32.dll")] private static extern int GetDIBits(IntPtr hdc, IntPtr hbmp, uint uStartScan, uint cScanLines, [Out] int[] lpvBits, ref BITMAPINFO lpbi, uint uUsage);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint iUsage, out IntPtr ppvBits, IntPtr hSection, uint dwOffset);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateBitmap(int nWidth, int nHeight, uint cPlanes, uint cBitsPerPel, byte[] lpvBits);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);
    }

    // System-wide Global Hotkey listener (works even when Settings is hidden in the tray)
    public class GlobalHotkeyManager : NativeWindow, IDisposable
    {
        public const int ID_PAUSE_ALL = 1;
        public const int ID_TOGGLE_SHAKE = 2;
        public const int ID_TOGGLE_BLUR = 3;
        public const int ID_TOGGLE_FADE = 4;

        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_WIN = 0x0008;
        private const uint MOD_NOREPEAT = 0x4000;

        private HashSet<int> _registeredIds = new HashSet<int>();
        private Dictionary<int, bool> _conflicts = new Dictionary<int, bool>();

        public event Action<int> HotkeyPressed;

        public GlobalHotkeyManager()
        {
            CreateHandle(new CreateParams());
        }

        public bool HasConflict(int id)
        {
            bool c;
            return _conflicts.TryGetValue(id, out c) && c;
        }

        public void ApplyConfig(AppConfig config)
        {
            UnregisterAll();
            _conflicts.Clear();
            if (!config.GlobalHotkeysEnabled || Handle == IntPtr.Zero) return;

            TryRegister(ID_PAUSE_ALL, config.HkPauseAll);
            TryRegister(ID_TOGGLE_SHAKE, config.HkToggleShake);
            TryRegister(ID_TOGGLE_BLUR, config.HkToggleBlur);
            TryRegister(ID_TOGGLE_FADE, config.HkToggleFade);
        }

        private void TryRegister(int id, string shortcut)
        {
            if (string.IsNullOrEmpty(shortcut)) return;
            uint mods, vk;
            if (!TryParseShortcut(shortcut, out mods, out vk))
            {
                _conflicts[id] = true;
                return;
            }
            if (RegisterHotKey(Handle, id, mods | MOD_NOREPEAT, vk))
            {
                _registeredIds.Add(id);
                _conflicts[id] = false;
            }
            else
            {
                _conflicts[id] = true;
            }
        }

        public static bool TryParseShortcut(string text, out uint modifiers, out uint vk)
        {
            modifiers = 0;
            vk = 0;
            if (string.IsNullOrEmpty(text)) return false;

            string[] parts = text.Split('+');
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i].Trim();
                if (p.Length == 0) continue;
                if (string.Equals(p, "Ctrl", StringComparison.OrdinalIgnoreCase) || string.Equals(p, "Control", StringComparison.OrdinalIgnoreCase))
                    modifiers |= MOD_CONTROL;
                else if (string.Equals(p, "Alt", StringComparison.OrdinalIgnoreCase))
                    modifiers |= MOD_ALT;
                else if (string.Equals(p, "Shift", StringComparison.OrdinalIgnoreCase))
                    modifiers |= MOD_SHIFT;
                else if (string.Equals(p, "Win", StringComparison.OrdinalIgnoreCase))
                    modifiers |= MOD_WIN;
                else
                {
                    Keys k;
                    if (p.Length == 1 && p[0] >= '0' && p[0] <= '9')
                        k = (Keys)((int)Keys.D0 + (p[0] - '0'));
                    else if (!Enum.TryParse(p, true, out k))
                        return false;
                    vk = (uint)(k & Keys.KeyCode);
                }
            }
            return vk != 0;
        }

        private void UnregisterAll()
        {
            if (Handle != IntPtr.Zero)
            {
                foreach (int id in _registeredIds) UnregisterHotKey(Handle, id);
            }
            _registeredIds.Clear();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (HotkeyPressed != null) HotkeyPressed(id);
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            UnregisterAll();
            if (Handle != IntPtr.Zero) DestroyHandle();
        }

        [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    }

    public class SettingsForm : Form, IMessageFilter
    {
        private AppConfig _config;
        private Action _onPreview;
        private Action _onToggleShakePause;
        private Action _onTogglePauseAll;
        private Action _onConfigChanged;
        private Func<bool> _isShakePausedGetter;
        private Func<bool> _isAllPausedGetter;
        private Func<int, bool> _isHotkeyConflictGetter;

        private ToolTip _toolTip;
        private bool _darkMode;
        private bool _amoledMode;
        private System.Windows.Forms.Timer _saveTimer;
        private bool _hasPendingSave = false;
        private bool _isSyncing = false;
        private float _dpiScale = 1f;
        private bool _navExpanded = true;
        private string _activePage = "Home";

        private System.Windows.Forms.Timer _navAnimTimer;
        private int _navStartW = 228, _navTargetW = 228;
        private long _navStartTick = 0;

        private System.Windows.Forms.Timer _pageAnimTimer;
        private long _pageAnimStartTick = 0;
        private FluentScrollPanel _animatingPage = null;
        private int _navPillStartY = 58, _navPillTargetY = 58, _navPillCurrentY = 58;

        private SidebarPanel _sidebar;
        private FluentNavButton _btnToggleNav;
        private Dictionary<string, FluentNavButton> _navButtons = new Dictionary<string, FluentNavButton>();
        private Panel _contentHost;
        private Panel _centerShell;
        private Dictionary<string, FluentScrollPanel> _pages = new Dictionary<string, FluentScrollPanel>();
        private FluentTitleLabel _lblPageTitle;
        private PillBadge _pageBadge;
        private LinkLabel _lnkRepo;

        private class FluentTitleLabel : Control
        {
            public FluentTitleLabel()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
                Font = new Font("Segoe UI", 18F, FontStyle.Bold);
                Height = 38;
            }
            public override string Text
            {
                get { return base.Text; }
                set { base.Text = value; UpdateWidth(); Invalidate(); }
            }
            public int TextPixelWidth { get; private set; }
            private void UpdateWidth()
            {
                using (Graphics g = CreateGraphics())
                {
                    SizeF sz = g.MeasureString(Text ?? "", Font);
                    TextPixelWidth = (int)Math.Ceiling(sz.Width);
                    Width = Math.Max(120, TextPixelWidth + 8);
                }
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(BackColor);
                TextRenderer.DrawText(g, Text ?? "", Font, new Rectangle(0, 2, Width, Height), ForeColor, TextFormatFlags.Left | TextFormatFlags.Top);
            }
        }

        private UpdateStatusControl _homeUpdateStatus;
        private UpdateStatusControl _settingsUpdateStatus;
        private Label _lblHomeShakeStatus, _lblHomeBlurStatus, _lblHomeFadeStatus, _lblHomeHotkeysStatus, _lblHomeFsStatus;
        private ToggleSwitch _tglHomeShake, _tglHomeBlur, _tglHomeFade, _tglHomeHotkeys, _tglHomeFs;
        private FluentButton _btnHomeCheck, _btnCheckUpdate, _btnReset, _btnPreview, _btnPause;

        private ToggleSwitch _tglShakeEnabled;
        private FluentSlider _trkSize, _trkDistance, _trkVelocity, _trkReversals, _trkWindow, _trkDelay;
        private Label _valSize, _valDistance, _valVelocity, _valReversals, _valWindow, _valDelay;

        private ToggleSwitch _tglBlurEnabled, _tglBlurHideFast;
        private FluentSlider _trkBlurOpacity, _trkBlurTrailMs, _trkBlurDrawSpeed, _trkBlurHideSpeed;
        private Label _valBlurOpacity, _valBlurTrailMs, _valBlurDrawSpeed, _valBlurHideSpeed;

        private ToggleSwitch _tglFadeEnabled;
        private FluentSlider _trkFadeTimeout, _trkFadeDuration, _trkFadeMinOpacity;
        private Label _valFadeTimeout, _valFadeDuration, _valFadeMinOpacity;

        private ToggleSwitch _tglHotkeysEnabled;
        private FluentHotkeyBox _hkPauseAll, _hkToggleShake, _hkToggleBlur, _hkToggleFade;
        private Label _lblHkConflictNote;

        private ToggleSwitch _tglAutoPauseFs, _tglAutoUpdate, _tglCloseToTray;
        private FluentDropdown _cmbTheme;

        private List<FluentCard> _cards = new List<FluentCard>();
        private List<FluentCard> _dashLeftCards = new List<FluentCard>();
        private List<FluentCard> _dashRightCards = new List<FluentCard>();
        private FluentCard _homeShakeCard, _homeBlurCard, _homeFadeCard, _homeHotkeysCard, _homeFsCard;
        private List<FluentCard> _shakeCards = new List<FluentCard>();
        private List<FluentCard> _blurCards = new List<FluentCard>();
        private FluentCard _blurHideSpeedCard;
        private List<FluentCard> _fadeCards = new List<FluentCard>();
        private List<FluentCard> _hotkeyCards = new List<FluentCard>();
        private List<Label> _titleLabels = new List<Label>();
        private List<Label> _valueLabels = new List<Label>();
        private List<Label> _descLabels = new List<Label>();
        private List<FluentSlider> _sliders = new List<FluentSlider>();
        private List<ToggleSwitch> _toggles = new List<ToggleSwitch>();
        private List<FluentButton> _buttons = new List<FluentButton>();
        private List<PillBadge> _badges = new List<PillBadge>();
        private List<FluentHotkeyBox> _hotkeyBoxes = new List<FluentHotkeyBox>();
        private List<LinkLabel> _links = new List<LinkLabel>();

        private static bool _hasShownEightShakePrompt = false;
        private int _aboutClickCount = 0;

        private class SidebarPanel : Panel
        {
            public SidebarPanel()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            }
        }

        public SettingsForm(AppConfig config, Action onPreview, Action onToggleShakePause, Action onTogglePauseAll, Action onConfigChanged, Func<bool> isShakePausedGetter, Func<bool> isAllPausedGetter, Func<int, bool> isHotkeyConflictGetter)
        {
            _config = config;
            _onPreview = onPreview;
            _onToggleShakePause = onToggleShakePause;
            _onTogglePauseAll = onTogglePauseAll;
            _onConfigChanged = onConfigChanged;
            _isShakePausedGetter = isShakePausedGetter;
            _isAllPausedGetter = isAllPausedGetter;
            _isHotkeyConflictGetter = isHotkeyConflictGetter;
            _darkMode = ThemeHelper.ResolveDarkMode(_config.ThemeMode);

            _saveTimer = new System.Windows.Forms.Timer { Interval = 350 };
            _saveTimer.Tick += delegate { FlushPendingSave(); };

            _navAnimTimer = new System.Windows.Forms.Timer { Interval = 12 };
            _navAnimTimer.Tick += OnNavAnimTick;

            _pageAnimTimer = new System.Windows.Forms.Timer { Interval = 12 };
            _pageAnimTimer.Tick += OnPageAnimTick;

            using (Graphics g = CreateGraphics())
            {
                _dpiScale = Math.Max(1f, g.DpiX / 96f);
            }

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            SuspendLayout();

            Text = "ShakeCursor v" + AppInfo.Version + " - Settings";
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(S(800), S(580));
            ClientSize = new Size(920, 650);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            DoubleBuffered = true;

            _toolTip = new ToolTip { InitialDelay = 300, ReshowDelay = 150, AutoPopDelay = 10000, ShowAlways = true };

            BuildLayout();
            ResumeLayout(false);
            PerformAutoScale();

            SyncFromConfig();
            RefreshPauseState();
            ApplyTheme();
            SwitchPage("Home");
            LayoutCenterShell();

            Application.AddMessageFilter(this);
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg == 0x020A && Visible && ActiveForm == this) // WM_MOUSEWHEEL
            {
                Point screenPt = Cursor.Position;
                Control hovered = FindControlAtScreenPoint(this, screenPt);
                if (hovered is FluentSlider) return false; // Preserve 1-step wheel on Shake Reversals & sliders

                FluentScrollPanel activeScroll;
                if (_pages.TryGetValue(_activePage, out activeScroll) && activeScroll.Visible && activeScroll.IsScrollable)
                {
                    Rectangle r = activeScroll.RectangleToScreen(activeScroll.ClientRectangle);
                    if (r.Contains(screenPt))
                    {
                        int delta = (short)((long)m.WParam >> 16);
                        activeScroll.ScrollBy(delta > 0 ? -52 : 52);
                        return true;
                    }
                }
            }
            return false;
        }

        private static Control FindControlAtScreenPoint(Control root, Point screenPt)
        {
            Control curr = root;
            while (curr != null)
            {
                Point local = curr.PointToClient(screenPt);
                Control child = curr.GetChildAtPoint(local, GetChildAtPointSkip.Invisible);
                if (child == null) break;
                curr = child;
            }
            return curr;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemeHelper.ApplyWindowBackdrop(Handle, _darkMode);
        }

        private void BuildLayout()
        {
            _sidebar = new SidebarPanel { Dock = DockStyle.Left, Width = 228 };
            _sidebar.Paint += OnSidebarPaint;
            _sidebar.Resize += delegate
            {
                if (_navButtons.ContainsKey(_activePage))
                {
                    _navPillTargetY = _navButtons[_activePage].Top;
                    if (!_pageAnimTimer.Enabled) _navPillCurrentY = _navPillTargetY;
                    _sidebar.Invalidate();
                }
            };
            Controls.Add(_sidebar);

            Font navIconFont = new Font(ThemeHelper.IconFontName, 11F, FontStyle.Regular);

            _btnToggleNav = new FluentNavButton { IconGlyph = "\uE700", IconFont = navIconFont, LabelText = "", Compact = true, Location = new Point(8, 10), Size = new Size(40, 34) };
            _btnToggleNav.Click += delegate { ToggleNav(); };
            _sidebar.Controls.Add(_btnToggleNav);

            string[] navKeys = new string[] { "Home", "Shake", "Effects", "Fade", "Marquee", "Hotkeys", "Settings" };
            string[] navIcons = new string[] { "\uE80F", "\uE81D", "\uE945", "\uE708", "\uE8B3", "\uE765", "\uE713" };
            string[] navLabels = new string[] { "Home", "Shake Detection", "Pointer Motion Blur", "Cursor Idle Fade", "Desktop Marquee Fade", "Global Hotkeys", "Settings" };
            int ny = 58;
            for (int i = 0; i < navKeys.Length; i++)
            {
                string key = navKeys[i];
                FluentNavButton b = new FluentNavButton
                {
                    IconGlyph = navIcons[i],
                    IconFont = navIconFont,
                    LabelText = navLabels[i],
                    Location = new Point(8, ny),
                    Size = new Size(212, 36)
                };
                b.Click += delegate { SwitchPage(key); };
                _navButtons[key] = b;
                _sidebar.Controls.Add(b);
                ny += 42;
            }

            FluentNavButton btnAboutNav = new FluentNavButton { IconGlyph = "\uE946", IconFont = navIconFont, LabelText = "About", Dock = DockStyle.Bottom, Height = 42 };
            btnAboutNav.Click += delegate
            {
                SwitchPage("About");
                // Secret Easter Egg: Click the About button 10 times to trigger this hidden popup.
                // Hello code inspector! You found the easter egg right here in the source too.
                _aboutClickCount++;
                if (_aboutClickCount >= 10)
                {
                    _aboutClickCount = 0;
                    MessageBox.Show(this,
                        "You have found a easter egg. Nothing else to see here.",
                        "Secret popup",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            };
            _navButtons["About"] = btnAboutNav;
            _sidebar.Controls.Add(btnAboutNav);

            _contentHost = new Panel { Dock = DockStyle.Fill };
            _contentHost.Resize += delegate { LayoutCenterShell(); };
            Controls.Add(_contentHost);
            _contentHost.BringToFront();

            _centerShell = new Panel { Location = new Point(26, 16), Size = new Size(640, 600) };
            _contentHost.Controls.Add(_centerShell);

            Panel header = new Panel { Dock = DockStyle.Top, Height = 48 };
            _centerShell.Controls.Add(header);

            _lblPageTitle = new FluentTitleLabel { Location = new Point(0, 4), Size = new Size(340, 38) };
            header.Controls.Add(_lblPageTitle);

            _pageBadge = new PillBadge("Experimental") { Location = new Point(250, 12), Visible = false };
            header.Controls.Add(_pageBadge);
            _badges.Add(_pageBadge);

            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 48 };
            _centerShell.Controls.Add(footer);

            _btnReset = CreateButton("Reset Defaults", 0, 8, 118, 32, false);
            _btnReset.Click += OnResetClick;
            _toolTip.SetToolTip(_btnReset, "Resets the current page (or all settings on Home/Settings/About).");
            footer.Controls.Add(_btnReset);

            _btnPreview = CreateButton("Test Size", 126, 8, 92, 32, false);
            _btnPreview.Cursor = Cursors.Default; // Prevents WinForms cached ThemeHelper.SystemHandCursor from masking the enlarged system cursor
            _btnPreview.Click += delegate { Cursor.Current = Cursors.Default; if (_onPreview != null) _onPreview(); };
            _toolTip.SetToolTip(_btnPreview, "Preview enlarged cursor size for 1.5 seconds.");
            footer.Controls.Add(_btnPreview);

            _btnPause = CreateButton("Pause All", footer.Width - 116, 8, 116, 32, false);
            _btnPause.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnPause.Click += delegate { if (_onTogglePauseAll != null) _onTogglePauseAll(); RefreshPauseState(); };
            _toolTip.SetToolTip(_btnPause, "Pause or resume Shake-to-Locate, Pointer Motion Blur, and Cursor Idle Fade.");
            footer.Controls.Add(_btnPause);

            

            BuildHomePage();
            BuildShakePage();
            BuildEffectsPage();
            BuildFadePage();
            BuildMarqueePage();
            BuildHotkeysPage();
            BuildSettingsPage();
            BuildAboutPage();
        }

        private int S(int px)
        {
            return (int)Math.Round(px * _dpiScale);
        }

        private void LayoutCenterShell()
        {
            if (_contentHost == null || _centerShell == null) return;
            int availW = _contentHost.ClientSize.Width;
            int availH = _contentHost.ClientSize.Height;
            int maxW = S(860);
            int padX = S(28);
            int shellW = Math.Min(maxW, Math.Max(S(540), availW - padX * 2));
            int shellX = Math.Max(padX, (availW - shellW) / 2);

            _centerShell.Bounds = new Rectangle(shellX, S(16), shellW, Math.Max(S(400), availH - S(32)));

            int cardW = shellW - S(22);
            foreach (FluentCard c in _cards)
            {
                if (_dashLeftCards.Contains(c) || _dashRightCards.Contains(c)) continue;
                c.Width = cardW;
            }

            int gap = S(14);
            int halfW = (cardW - gap) / 2;
            for (int i = 0; i < _dashLeftCards.Count; i++) _dashLeftCards[i].Width = halfW;
            for (int i = 0; i < _dashRightCards.Count; i++)
            {
                _dashRightCards[i].Left = halfW + gap;
                _dashRightCards[i].Width = cardW - halfW - gap;
            }

            foreach (KeyValuePair<string, FluentScrollPanel> kv in _pages) kv.Value.SyncScrollMetrics();
        }

        private FluentButton CreateButton(string text, int x, int y, int w, int h, bool accent)
        {
            FluentButton b = new FluentButton { Text = text, Location = new Point(x, y), Size = new Size(w, h), IsAccent = accent };
            _buttons.Add(b);
            return b;
        }

        private void ToggleNav()
        {
            _navExpanded = !_navExpanded;
            _navStartW = _sidebar.Width;
            _navTargetW = _navExpanded ? S(228) : S(56);
            _navStartTick = Stopwatch.GetTimestamp();
            _navAnimTimer.Start();
        }

        private void OnNavAnimTick(object sender, EventArgs e)
        {
            double elapsedMs = (Stopwatch.GetTimestamp() - _navStartTick) * 1000.0 / Stopwatch.Frequency;
            double t = elapsedMs / 180.0;
            int newW;
            if (t >= 1.0)
            {
                newW = _navTargetW;
                _navAnimTimer.Stop();
            }
            else
            {
                double ease = 1.0 - Math.Pow(1.0 - t, 3.0);
                newW = _navStartW + (int)Math.Round((_navTargetW - _navStartW) * ease);
            }

            _sidebar.Width = newW;
            bool compact = newW < S(100);
            foreach (KeyValuePair<string, FluentNavButton> kv in _navButtons)
            {
                kv.Value.Compact = compact;
                if (kv.Value.Dock == DockStyle.None) kv.Value.Width = Math.Max(S(40), newW - S(16));
                kv.Value.Invalidate();
            }
            _sidebar.Invalidate();
            LayoutCenterShell();
        }

        private FluentScrollPanel CreatePageContainer()
        {
            FluentScrollPanel p = new FluentScrollPanel { Dock = DockStyle.Fill, Visible = false, DpiScale = _dpiScale };
            _centerShell.Controls.Add(p);
            p.BringToFront();
            return p;
        }

        private void SwitchPage(string page)
        {
            _activePage = page;
            foreach (KeyValuePair<string, FluentScrollPanel> kv in _pages) kv.Value.Visible = (kv.Key == page);

            if (page == "Home") _lblPageTitle.Text = "ShakeCursor Settings  v" + AppInfo.Version;
            else if (page == "Shake") _lblPageTitle.Text = "Shake Detection";
            else if (page == "Effects") _lblPageTitle.Text = "Pointer Motion Blur";
            else if (page == "Fade") _lblPageTitle.Text = "Cursor Idle Fade";
            else if (page == "Marquee") _lblPageTitle.Text = "Desktop Marquee Fade";
            else if (page == "Hotkeys") _lblPageTitle.Text = "Global Hotkeys";
            else if (page == "Settings") _lblPageTitle.Text = "Settings";
            else if (page == "About") _lblPageTitle.Text = "About";

            _pageBadge.Visible = (page == "Effects" || page == "Fade");
            if (_pageBadge.Visible) _pageBadge.Location = new Point(_lblPageTitle.Left + _lblPageTitle.TextPixelWidth + 10, 12);

            foreach (KeyValuePair<string, FluentNavButton> kv in _navButtons)
            {
                kv.Value.IsActive = (kv.Key == page);
                kv.Value.Invalidate();
            }

            if (_navButtons.ContainsKey(page))
            {
                _navPillStartY = _navPillCurrentY;
                _navPillTargetY = _navButtons[page].Top;
            }

            if (_pages.ContainsKey(page))
            {
                _animatingPage = _pages[page];
                _animatingPage.SetSlideOffset(16);
                _pageAnimStartTick = Stopwatch.GetTimestamp();
                _pageAnimTimer.Start();
            }
            UpdateHomeSummaries();
        }

        private void OnSidebarPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Subtle vertical faded background + soft right-edge separator
            Rectangle full = _sidebar.ClientRectangle;
            if (full.Width > 0 && full.Height > 0)
            {
                Color topCol = _amoledMode
                    ? Color.FromArgb(32, 36, 48)
                    : (_darkMode ? Color.FromArgb(44, 49, 62) : Color.FromArgb(246, 249, 255));
                Color botCol = _amoledMode
                    ? Color.FromArgb(2, 2, 4)
                    : (_darkMode ? Color.FromArgb(14, 16, 21) : Color.FromArgb(194, 208, 230));
                using (LinearGradientBrush bgBr = new LinearGradientBrush(full, topCol, botCol, LinearGradientMode.Vertical))
                    g.FillRectangle(bgBr, full);

                Color divCol = _amoledMode
                    ? Color.FromArgb(30, 32, 40)
                    : (_darkMode ? Color.FromArgb(44, 47, 56) : Color.FromArgb(196, 206, 222));
                using (Pen divPen = new Pen(divCol, 1f))
                {
                    g.DrawLine(divPen, full.Right - 1, 0, full.Right - 1, full.Bottom);
                    g.DrawLine(divPen, S(12), full.Bottom - S(46), full.Right - S(12), full.Bottom - S(46));
                }
            }

            int w = Math.Max(S(40), _sidebar.Width - S(16));
            int h = (_activePage == "About") ? S(38) : S(36);
            int y = (_activePage == "About") ? _navPillCurrentY + S(2) : _navPillCurrentY;

            Rectangle bgRect = new Rectangle(S(8), y, w, h);
            using (GraphicsPath bp = ThemeHelper.CreateRoundedRect(bgRect, S(6)))
            {
                using (SolidBrush br = new SolidBrush(ThemeHelper.GetNavActiveColor(_darkMode, _amoledMode)))
                    g.FillPath(br, bp);
                if (!_darkMode)
                {
                    using (Pen pen = new Pen(Color.FromArgb(202, 211, 226), 1f))
                        g.DrawPath(pen, bp);
                }
            }

            int pillH = S(16);
            Rectangle pill = new Rectangle(S(10), y + (h - pillH) / 2, Math.Max(3, S(3)), pillH);
            using (GraphicsPath pp = ThemeHelper.CreateRoundedRect(pill, 2))
            using (SolidBrush br = new SolidBrush(ThemeHelper.GetAccentColor(_darkMode)))
                g.FillPath(br, pp);
        }

        private void OnPageAnimTick(object sender, EventArgs e)
        {
            if (_animatingPage == null) { _pageAnimTimer.Stop(); return; }
            double elapsedMs = (Stopwatch.GetTimestamp() - _pageAnimStartTick) * 1000.0 / Stopwatch.Frequency;
            double t = elapsedMs / 180.0;
            if (t >= 1.0)
            {
                _animatingPage.SetSlideOffset(0);
                _navPillCurrentY = _navPillTargetY;
                _sidebar.Invalidate();
                _pageAnimTimer.Stop();
            }
            else
            {
                double ease = 1.0 - Math.Pow(1.0 - t, 3.0);
                int padTop = (int)Math.Round(16.0 * (1.0 - ease));
                _animatingPage.SetSlideOffset(padTop);
                _navPillCurrentY = _navPillStartY + (int)Math.Round((_navPillTargetY - _navPillStartY) * ease);
                _sidebar.Invalidate();
            }
        }

        private void BuildHomePage()
        {
            FluentScrollPanel page = CreatePageContainer();
            _pages["Home"] = page;
            Panel p = page.ContentPanel;

            FluentCard updateCard = AddCard(p, 0, 580, 74);
            _homeUpdateStatus = new UpdateStatusControl { Location = new Point(16, 15), Size = new Size(400, 44) };
            updateCard.Controls.Add(_homeUpdateStatus);

            _btnHomeCheck = CreateButton("Check Updates", 446, 22, 116, 30, false);
            _btnHomeCheck.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnHomeCheck.Click += OnCheckUpdateClick;
            updateCard.Controls.Add(_btnHomeCheck);

            _homeShakeCard = AddDashboardCard(p, "\uE81D", "Shake-to-Locate", "Active", 0, 92, true, true, out _lblHomeShakeStatus, out _tglHomeShake, delegate { SwitchPage("Shake"); });
            _homeBlurCard = AddDashboardCard(p, "\uE945", "Pointer Motion Blur", "Disabled", 296, 92, false, true, out _lblHomeBlurStatus, out _tglHomeBlur, delegate { SwitchPage("Effects"); });
            _homeFadeCard = AddDashboardCard(p, "\uE708", "Cursor Idle Fade", "Disabled", 0, 182, true, true, out _lblHomeFadeStatus, out _tglHomeFade, delegate { SwitchPage("Fade"); });
            _homeHotkeysCard = AddDashboardCard(p, "\uE765", "Global Hotkeys", "Disabled", 296, 182, false, true, out _lblHomeHotkeysStatus, out _tglHomeHotkeys, delegate { SwitchPage("Hotkeys"); });
            _homeFsCard = AddDashboardCard(p, "\uE769", "Fullscreen Auto-Pause", "Enabled", 0, 272, true, true, out _lblHomeFsStatus, out _tglHomeFs, delegate { SwitchPage("Settings"); });
            Label dummy;
            ToggleSwitch dummyToggle;
            AddDashboardCard(p, "\uE713", "Settings & Theme", "Configure", 296, 272, false, false, out dummy, out dummyToggle, delegate { SwitchPage("Settings"); });
            page.SetContentHeight(366);
        }

        private FluentCard AddDashboardCard(Panel parent, string icon, string title, string status, int x, int y, bool isLeft, bool withToggle, out Label statusLabel, out ToggleSwitch toggle, EventHandler onClick)
        {
            toggle = null;
            FluentCard card = new FluentCard { Location = new Point(x, y), Size = new Size(284, 76), IsClickable = true, Cursor = ThemeHelper.SystemHandCursor };
            card.Click += onClick;
            parent.Controls.Add(card);
            _cards.Add(card);
            if (isLeft) _dashLeftCards.Add(card); else _dashRightCards.Add(card);

            Label lblI = new Label { Text = icon, TextAlign = ContentAlignment.MiddleCenter, Font = new Font(ThemeHelper.IconFontName, 12F), Location = new Point(16, 24), Size = new Size(26, 26), Cursor = ThemeHelper.SystemHandCursor };
            lblI.Click += onClick;
            card.Controls.Add(lblI);
            card.IconControl = lblI;
            _titleLabels.Add(lblI);

            int textW = withToggle ? 166 : 196;
            Label lblT = new Label { Text = title, UseMnemonic = false, Font = new Font("Segoe UI", 9.8F, FontStyle.Bold), Location = new Point(48, 16), Size = new Size(textW, 22), Cursor = ThemeHelper.SystemHandCursor };
            lblT.Click += onClick;
            card.Controls.Add(lblT);
            _titleLabels.Add(lblT);

            statusLabel = new Label { Text = status, Font = new Font("Segoe UI", 8.6F), Location = new Point(48, 40), Size = new Size(textW, 18), Cursor = ThemeHelper.SystemHandCursor };
            statusLabel.Click += onClick;
            card.Controls.Add(statusLabel);
            _descLabels.Add(statusLabel);

            if (withToggle)
            {
                toggle = new ToggleSwitch { Location = new Point(224, 27), Anchor = AnchorStyles.Top | AnchorStyles.Right };
                toggle.CheckedChanged += OnToggleChanged;
                card.Controls.Add(toggle);
                _toggles.Add(toggle);
            }
            else
            {
                Label chev = new Label { Text = "\u203A", Font = new Font("Segoe UI", 15F), Location = new Point(252, 20), Size = new Size(22, 30), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = ThemeHelper.SystemHandCursor };
                chev.Click += onClick;
                card.Controls.Add(chev);
                _descLabels.Add(chev);
            }
            return card;
        }

        private int AddPresetCard(Panel parent, string[] names, Action[] actions, int topY, List<FluentCard> groupList)
        {
            FluentCard card = AddCard(parent, topY, 580, 56);
            if (groupList != null) groupList.Add(card);

            Label li = new Label { Text = "\u2605", TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Symbol", 11F), Location = new Point(16, 16), Size = new Size(24, 24) };
            Label lt = new Label { Text = "Quick Presets", Font = new Font("Segoe UI", 9.4F, FontStyle.Bold), Location = new Point(52, 17), Size = new Size(116, 22) };
            card.Controls.Add(li);
            card.IconControl = li;
            card.Controls.Add(lt);
            _titleLabels.Add(li);
            _titleLabels.Add(lt);

            int btnW = names.Length >= 4 ? 88 : 102;
            int gap = 8;
            int rightEdge = 564;
            for (int i = names.Length - 1; i >= 0; i--)
            {
                int bx = rightEdge - btnW;
                Action act = actions[i];
                FluentButton btn = CreateButton(names[i], bx, 13, btnW, 30, false);
                btn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btn.Click += delegate
                {
                    act();
                    _config.Save();
                    if (_onConfigChanged != null) _onConfigChanged();
                    SyncFromConfig();
                };
                card.Controls.Add(btn);
                rightEdge = bx - gap;
            }
            return topY + 66;
        }

        private void BuildShakePage()
        {
            FluentScrollPanel page = CreatePageContainer();
            _pages["Shake"] = page;
            Panel p = page.ContentPanel;

            int y = 0;
            y = AddToggleCard(p, "\u2316", "Enable Shake-to-Locate", "Temporarily enlarge the cursor when shaking your mouse.", "Master switch for ShakeCursor enlargement (synced with tray Pause/Resume).", y, out _tglShakeEnabled);
            int startIdx = _cards.Count;
            y = AddPresetCard(p,
                new string[] { "Subtle", "Balanced", "Snappy", "Large" },
                new Action[]
                {
                    delegate { _config.EnlargedSize = 64; _config.MinStrokePx = 100; _config.MinVelocityPxPerSec = 1400; _config.ShakeThreshold = 4; _config.TimeWindowMs = 550; _config.ResetDelayMs = 400; },
                    delegate { _config.EnlargedSize = 96; _config.MinStrokePx = 400; _config.MinVelocityPxPerSec = 1200; _config.ShakeThreshold = 4; _config.TimeWindowMs = 550; _config.ResetDelayMs = 300; },
                    delegate { _config.EnlargedSize = 96; _config.MinStrokePx = 55; _config.MinVelocityPxPerSec = 900; _config.ShakeThreshold = 3; _config.TimeWindowMs = 450; _config.ResetDelayMs = 100; },
                    delegate { _config.EnlargedSize = 128; _config.MinStrokePx = 50; _config.MinVelocityPxPerSec = 750; _config.ShakeThreshold = 3; _config.TimeWindowMs = 750; _config.ResetDelayMs = 1200; }
                },
                y, null);
            y = AddSliderCard(p, "\u21F2", "Enlarged Cursor Size", "How big the pointer grows when you shake the mouse.", "Target pixel size (32 px to 128 px).", 32, 128, 4, 4, y, out _trkSize, out _valSize);
            y = AddSliderCard(p, "\u2194", "Minimum Shake Distance", "How wide each back-and-forth swipe must be.", "Minimum horizontal travel (30 px to 800 px).", 30, 800, 50, 10, y, out _trkDistance, out _valDistance);
            y = AddSliderCard(p, "\u26A1", "Minimum Shake Speed", "How fast you must flick the mouse.", "Minimum pointer velocity (400 px/s to 2500 px/s).", 400, 2500, 100, 50, y, out _trkVelocity, out _valVelocity);
            y = AddSliderCard(p, "\u21C4", "Shake Reversals", "Direction flips needed before enlargement.", "Number of quick direction reversals (2 to 8). Mouse wheel steps by 1.", 2, 8, 1, 1, y, out _trkReversals, out _valReversals);
            y = AddSliderCard(p, "\u23F1", "Shake Detection Window", "Total time allowed to finish the shake.", "Time window (0.10 s to 1.50 s) to finish reversals.", 100, 1500, 50, 50, y, out _trkWindow, out _valWindow);
            y = AddSliderCard(p, "\u231B", "Shrink-Back Delay", "How long enlarged cursor stays after stopping.", "Hold duration (0.0 s to 3.0 s) before shrinking back.", 0, 3000, 250, 100, y, out _trkDelay, out _valDelay);
            for (int i = startIdx; i < _cards.Count; i++) _shakeCards.Add(_cards[i]);
            page.SetContentHeight(y + 12);
        }

        private void BuildEffectsPage()
        {
            FluentScrollPanel page = CreatePageContainer();
            _pages["Effects"] = page;
            Panel p = page.ContentPanel;

            int y = 0;
            y = AddToggleCard(p, "\u2728", "Enable Pointer Motion Blur", "Draws fading afterimages of your cursor during fast movement.", "Turns on the standalone click-through layered overlay.", y, out _tglBlurEnabled);
            int startIdx = _cards.Count;
            y = AddPresetCard(p,
                new string[] { "Subtle", "Balanced", "Cinematic" },
                new Action[]
                {
                    delegate { _config.BlurTrailOpacity = 30; _config.BlurTrailMs = 18; _config.BlurDrawSpeedCm = 25; _config.BlurHideWhenFast = true; _config.BlurHideSpeedCm = 30; },
                    delegate { _config.BlurTrailOpacity = 50; _config.BlurTrailMs = 25; _config.BlurDrawSpeedCm = 20; _config.BlurHideWhenFast = true; _config.BlurHideSpeedCm = 20; },
                    delegate { _config.BlurTrailOpacity = 75; _config.BlurTrailMs = 55; _config.BlurDrawSpeedCm = 10; _config.BlurHideWhenFast = true; _config.BlurHideSpeedCm = 15; }
                },
                y, null);
            y = AddSliderCard(p, "\u25D0", "Trail Opacity", "Peak opacity of the afterimage trail behind your cursor.", "Trail opacity (1% to 100%). Default: 50%.", 1, 100, 5, 5, y, out _trkBlurOpacity, out _valBlurOpacity);
            y = AddSliderCard(p, "\u23F1", "Trail Length", "How long each afterimage remains visible.", "Trail length in milliseconds (10 ms to 150 ms). Default: 25 ms.", 10, 150, 5, 5, y, out _trkBlurTrailMs, out _valBlurTrailMs);
            y = AddSliderCard(p, "\u26A1", "Minimum Blur Speed", "Hand speed required before the blur trail appears.", "Minimum speed (0 to 50 cm/s). Default: 20 cm/s.", 0, 50, 5, 1, y, out _trkBlurDrawSpeed, out _valBlurDrawSpeed);
            y = AddToggleCard(p, "\u25CC", "Hide the real cursor when moving very fast", "Swaps the real pointer for an invisible cursor during very fast flicks.", "Restores automatically as soon as your hand slows or stops.", y, out _tglBlurHideFast);
            for (int i = startIdx; i < _cards.Count; i++) _blurCards.Add(_cards[i]);
            y = AddSliderCard(p, "\u27A4", "Hide Above Speed", "Speed threshold to hide the real cursor (min 1 cm/s recommended).", "Speed in cm/s (0 to 300). Warning: Using 0 cm/s is not recommended as it will hide the cursor entirely; minimum 1 cm/s needed. Default: 20 cm/s.", 0, 300, 5, 1, y, out _trkBlurHideSpeed, out _valBlurHideSpeed);
            _blurHideSpeedCard = _cards[_cards.Count - 1];
            page.SetContentHeight(y + 12);
        }

        private void BuildFadePage()
        {
            FluentScrollPanel page = CreatePageContainer();
            _pages["Fade"] = page;
            Panel p = page.ContentPanel;

            int y = 0;
            y = AddToggleCard(p, "\u25CC", "Enable Cursor Idle Fade", "Smoothly fades the mouse cursor out when idle and restores it instantly on movement.", "Captures standard system cursors and steps straight alpha down after inactivity.", y, out _tglFadeEnabled);
            int startIdx = _cards.Count;
            y = AddPresetCard(p,
                new string[] { "Quick", "Balanced", "Gentle Dim" },
                new Action[]
                {
                    delegate { _config.IdleFadeTimeoutSec = 3; _config.IdleFadeDurationMs = 350; _config.IdleFadeMinOpacity = 0; },
                    delegate { _config.IdleFadeTimeoutSec = 10; _config.IdleFadeDurationMs = 600; _config.IdleFadeMinOpacity = 0; },
                    delegate { _config.IdleFadeTimeoutSec = 15; _config.IdleFadeDurationMs = 900; _config.IdleFadeMinOpacity = 25; }
                },
                y, null);
            y = AddSliderCard(p, "\u23F1", "Idle Timeout", "Seconds of inactivity before the cursor begins fading out.", "Inactivity delay (1 s to 60 s). Default: 10 s.", 1, 60, 5, 1, y, out _trkFadeTimeout, out _valFadeTimeout);
            y = AddSliderCard(p, "\u231B", "Fade Duration", "How smoothly and slowly the cursor fades out.", "Fade animation duration (0 ms to 3000 ms). 0 ms hides instantly. Default: 600 ms.", 0, 3000, 100, 50, y, out _trkFadeDuration, out _valFadeDuration);
            y = AddSliderCard(p, "\u25D0", "Minimum Opacity", "Resting opacity once fully faded (0% hides completely).", "Target faded opacity (0% to 90%). Default: 0%.", 0, 90, 5, 5, y, out _trkFadeMinOpacity, out _valFadeMinOpacity);
            for (int i = startIdx; i < _cards.Count; i++) _fadeCards.Add(_cards[i]);
            page.SetContentHeight(y + 12);
        }

        private void BuildMarqueePage()
        {
            FluentScrollPanel page = CreatePageContainer();
            _pages["Marquee"] = page;
            Panel p = page.ContentPanel;

            FluentCard notice = AddCard(p, 0, 580, 224);

            Label lblIcon = new Label { Text = "\u26A0", Font = new Font("Segoe UI Symbol", 22F), Location = new Point(22, 20), Size = new Size(40, 38) };
            Label lblHead = new Label { Text = "SITE UNDER CONSTRUCTION - FORMWORK IN PROGRESS", Font = new Font("Segoe UI", 11F, FontStyle.Bold), Location = new Point(68, 22), Size = new Size(490, 26) };
            Label lblSub = new Label { Text = "Status: Excavation & Structural Design Phase (Target: Upcoming Release)", Font = new Font("Segoe UI", 8.8F), Location = new Point(68, 48), Size = new Size(490, 20) };

            Label lblBody = new Label
            {
                Text = "Desktop Marquee Fade (inspired by Twilight0Sparkle) is currently being surveyed.\n\n" +
                       "- Foundation layout and selection-box fade detailing are still on the drafting board.\n" +
                       "- Shuttering, reinforcement checks, and 28-day curing are pending before opening\n" +
                       "  this section to live desktop traffic.\n\n" +
                       "Hard hat required beyond this point. Check back in a future ShakeCursor release!",
                Font = new Font("Segoe UI", 9.1F),
                Location = new Point(24, 84),
                Size = new Size(534, 124)
            };

            notice.Controls.Add(lblIcon);
            notice.Controls.Add(lblHead);
            notice.Controls.Add(lblSub);
            notice.Controls.Add(lblBody);
            _titleLabels.Add(lblIcon);
            _titleLabels.Add(lblHead);
            _descLabels.Add(lblSub);
            _titleLabels.Add(lblBody);
            page.SetContentHeight(244);
        }

        private void BuildHotkeysPage()
        {
            FluentScrollPanel page = CreatePageContainer();
            _pages["Hotkeys"] = page;
            Panel p = page.ContentPanel;

            int y = 0;
            FluentCard warnCard = AddCard(p, y, 580, 74);
            Label wIcon = new Label { Text = "\u26A0", Font = new Font("Segoe UI Symbol", 14F), Location = new Point(16, 22), Size = new Size(28, 28), ForeColor = Color.FromArgb(255, 162, 32) };
            Label wTitle = new Label { Text = "Shortcut Collision Warning", Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Location = new Point(48, 12), Size = new Size(510, 20), ForeColor = Color.FromArgb(255, 162, 32) };
            Label wDesc = new Label { Text = "Global hotkeys override system-wide input and may collide with Windows or app shortcuts if chosen carelessly. Click a shortcut box to record, Esc to cancel, or Clear to disable.", Font = new Font("Segoe UI", 8.2F), Location = new Point(48, 33), Size = new Size(514, 34) };
            warnCard.Controls.Add(wIcon); warnCard.Controls.Add(wTitle); warnCard.Controls.Add(wDesc);
            _descLabels.Add(wDesc);
            y += 84;

            y = AddToggleCard(p, "\u2328", "Enable Global Hotkeys", "Register system-wide shortcuts to pause or toggle features without opening the tray.", "Turn off to unregister all global hotkeys immediately.", y, out _tglHotkeysEnabled);
            int hkStart = _cards.Count;
            y = AddHotkeyCard(p, "\u23EF", "Pause / Resume All", "Toggle Shake-to-Locate, Motion Blur, and Idle Fade together.", y, out _hkPauseAll, delegate { _config.HkPauseAll = _hkPauseAll.Shortcut; OnHotkeyEdited(); });
            y = AddHotkeyCard(p, "\u2316", "Toggle Shake-to-Locate", "Enable or pause Shake-to-Locate cursor enlargement.", y, out _hkToggleShake, delegate { _config.HkToggleShake = _hkToggleShake.Shortcut; OnHotkeyEdited(); });
            y = AddHotkeyCard(p, "\u2728", "Toggle Pointer Motion Blur", "Turn Pointer Motion Blur on or off.", y, out _hkToggleBlur, delegate { _config.HkToggleBlur = _hkToggleBlur.Shortcut; OnHotkeyEdited(); });
            y = AddHotkeyCard(p, "\u25CC", "Toggle Cursor Idle Fade", "Turn Cursor Idle Fade on or off.", y, out _hkToggleFade, delegate { _config.HkToggleFade = _hkToggleFade.Shortcut; OnHotkeyEdited(); });
            for (int i = hkStart; i < _cards.Count; i++) _hotkeyCards.Add(_cards[i]);

            _lblHkConflictNote = new Label { Text = "", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = Color.FromArgb(255, 110, 100), Location = new Point(6, y + 2), Size = new Size(568, 22) };
            p.Controls.Add(_lblHkConflictNote);
            page.SetContentHeight(y + 34);
        }

        private int AddHotkeyCard(Panel parent, string icon, string title, string desc, int topY, out FluentHotkeyBox box, EventHandler onChanged)
        {
            FluentCard card = AddCard(parent, topY, 580, 68);
            Label li = new Label { Text = icon, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Symbol", 12F), Location = new Point(16, 21), Size = new Size(26, 26) };
            Label lt = new Label { Text = title, Font = new Font("Segoe UI", 9.6F, FontStyle.Bold), Location = new Point(52, 13), Size = new Size(290, 20) };
            Label ld = new Label { Text = desc, Font = new Font("Segoe UI", 8.2F), Location = new Point(52, 36), Size = new Size(296, 18) };

            FluentHotkeyBox hk = new FluentHotkeyBox { Location = new Point(358, 19), Size = new Size(140, 30), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            hk.ShortcutChanged += onChanged;
            box = hk;

            FluentButton btnClear = CreateButton("Clear", 506, 19, 58, 30, false);
            btnClear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnClear.Click += delegate { hk.Shortcut = ""; onChanged(hk, EventArgs.Empty); };

            card.Controls.Add(li); card.Controls.Add(lt); card.Controls.Add(ld); card.Controls.Add(hk); card.Controls.Add(btnClear);
            card.IconControl = li;
            _titleLabels.Add(li); _titleLabels.Add(lt); _descLabels.Add(ld); _hotkeyBoxes.Add(hk);
            return topY + 78;
        }

        private void OnHotkeyEdited()
        {
            _config.Save();
            if (_onConfigChanged != null) _onConfigChanged();
            RefreshHotkeyConflicts();
            UpdateHomeSummaries();
        }

        public void RefreshHotkeyConflicts()
        {
            if (_isHotkeyConflictGetter == null || _hkPauseAll == null) return;
            _hkPauseAll.HasConflict = _isHotkeyConflictGetter(GlobalHotkeyManager.ID_PAUSE_ALL); _hkPauseAll.Invalidate();
            _hkToggleShake.HasConflict = _isHotkeyConflictGetter(GlobalHotkeyManager.ID_TOGGLE_SHAKE); _hkToggleShake.Invalidate();
            _hkToggleBlur.HasConflict = _isHotkeyConflictGetter(GlobalHotkeyManager.ID_TOGGLE_BLUR); _hkToggleBlur.Invalidate();
            _hkToggleFade.HasConflict = _isHotkeyConflictGetter(GlobalHotkeyManager.ID_TOGGLE_FADE); _hkToggleFade.Invalidate();

            bool anyConflict = _hkPauseAll.HasConflict || _hkToggleShake.HasConflict || _hkToggleBlur.HasConflict || _hkToggleFade.HasConflict;
            if (_lblHkConflictNote != null)
            {
                _lblHkConflictNote.Text = anyConflict ? "Red boxes indicate shortcuts already reserved by Windows or another app. Pick a different combo." : "";
            }
        }

        private void BuildSettingsPage()
        {
            FluentScrollPanel page = CreatePageContainer();
            _pages["Settings"] = page;
            Panel p = page.ContentPanel;

            int y = 0;
            y = AddToggleCard(p, "\u23F8", "Pause in fullscreen apps", "Automatically ignores shakes and blur in fullscreen games or videos.", "Uses SHQueryUserNotificationState to detect fullscreen apps.", y, out _tglAutoPauseFs);
            y = AddToggleCard(p, "\u21BB", "Auto-check for updates on startup", "Checks GitHub Releases silently on launch.", "Turn off to keep ShakeCursor completely offline.", y, out _tglAutoUpdate);
            y = AddToggleCard(p, "\u2715", "Hide to tray on close", "Clicking × hides to the tray instead of exiting.", "When enabled, closing Settings keeps ShakeCursor running in the system tray.", y, out _tglCloseToTray);

            FluentCard themeCard = AddCard(p, y, 580, 68);
            Label li = new Label { Text = "\u25D1", TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Symbol", 12F), Location = new Point(16, 21), Size = new Size(26, 26) };
            Label lt = new Label { Text = "App Theme", Font = new Font("Segoe UI", 9.6F, FontStyle.Bold), Location = new Point(52, 13), Size = new Size(240, 20) };
            Label ld = new Label { Text = "Follow Windows mode or lock Light, Dark, or pure-black AMOLED.", Font = new Font("Segoe UI", 8.2F), Location = new Point(52, 36), Size = new Size(356, 18) };
            themeCard.Controls.Add(li); themeCard.Controls.Add(lt); themeCard.Controls.Add(ld);
            themeCard.IconControl = li;
            _titleLabels.Add(li); _titleLabels.Add(lt); _descLabels.Add(ld);

            _cmbTheme = new FluentDropdown { Items = new string[] { "System", "Light", "Dark", "AMOLED" }, Location = new Point(428, 19), Size = new Size(134, 30), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _cmbTheme.SelectedIndexChanged += OnThemeChanged;
            themeCard.Controls.Add(_cmbTheme);

            y += 78;
            FluentCard updCard = AddCard(p, y, 580, 74);
            _settingsUpdateStatus = new UpdateStatusControl { Location = new Point(16, 15), Size = new Size(400, 44) };
            updCard.Controls.Add(_settingsUpdateStatus);

            _btnCheckUpdate = CreateButton("Check Now", 446, 22, 116, 30, false);
            _btnCheckUpdate.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnCheckUpdate.Click += OnCheckUpdateClick;
            updCard.Controls.Add(_btnCheckUpdate);
            page.SetContentHeight(y + 88);
        }

        private void BuildAboutPage()
        {
            FluentScrollPanel page = CreatePageContainer();
            _pages["About"] = page;
            Panel p = page.ContentPanel;

            FluentCard card = AddCard(p, 0, 580, 266);
            Label l1 = new Label { Text = "ShakeCursor", Font = new Font("Segoe UI", 15F, FontStyle.Bold), Location = new Point(20, 18), Size = new Size(300, 30) };
            Label l2 = new Label { Text = "Version " + AppInfo.Version + "  •  Built from a single C# source file (.NET Framework 4.x)", Font = new Font("Segoe UI", 9F), Location = new Point(20, 50), Size = new Size(530, 20) };
            Label l3 = new Label { Text = "Idea & Design: Aneek (Aneek1234)  •  Coded with Gemini", Font = new Font("Segoe UI", 9.2F, FontStyle.Bold), Location = new Point(20, 78), Size = new Size(530, 20) };

            _lnkRepo = AddCreditLink(card, "ShakeCursor GitHub: " + AppInfo.RepoUrl, AppInfo.RepoUrl, 108);
            Label lCredits = new Label { Text = "Feature Credits & Inspirations:", Font = new Font("Segoe UI", 9.2F, FontStyle.Bold), Location = new Point(20, 140), Size = new Size(530, 20) };
            AddCreditLink(card, "Pointer Motion Blur inspired by sidlikesgrapess (github.com/sidlikesgrapess/CursorMotionBlur)", "https://github.com/sidlikesgrapess/CursorMotionBlur", 166);
            AddCreditLink(card, "Cursor Idle Fade inspired by Nuzza (github.com/Nuzza)", "https://github.com/Nuzza", 192);
            AddCreditLink(card, "Desktop Marquee Fade inspired by Twilight0Sparkle (github.com/Twilight0Sparkle)", "https://github.com/Twilight0Sparkle", 218);

            card.Controls.Add(l1); card.Controls.Add(l2); card.Controls.Add(l3); card.Controls.Add(lCredits);
            _titleLabels.Add(l1); _descLabels.Add(l2); _titleLabels.Add(l3); _titleLabels.Add(lCredits);
            page.SetContentHeight(284);
        }

        private LinkLabel AddCreditLink(Control parent, string text, string url, int y)
        {
            LinkLabel lnk = new LinkLabel { Text = text, Location = new Point(20, y), Size = new Size(540, 20) };
            lnk.LinkClicked += delegate { try { Process.Start(url); } catch { } };
            parent.Controls.Add(lnk);
            _links.Add(lnk);
            return lnk;
        }

        private FluentCard AddCard(Panel parent, int topY, int width, int height)
        {
            FluentCard card = new FluentCard { Location = new Point(0, topY), Size = new Size(width, height) };
            parent.Controls.Add(card);
            _cards.Add(card);
            return card;
        }

        private int AddToggleCard(Panel parent, string icon, string title, string desc, string tip, int topY, out ToggleSwitch toggle)
        {
            FluentCard card = AddCard(parent, topY, 580, 68);
            Label li = new Label { Text = icon, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Symbol", 12F), Location = new Point(16, 21), Size = new Size(26, 26) };
            Label lt = new Label { Text = title, Font = new Font("Segoe UI", 9.6F, FontStyle.Bold), Location = new Point(52, 13), Size = new Size(436, 20) };
            Label ld = new Label { Text = desc, Font = new Font("Segoe UI", 8.2F), Location = new Point(52, 36), Size = new Size(436, 18) };
            toggle = new ToggleSwitch { Location = new Point(516, 22), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            toggle.CheckedChanged += OnToggleChanged;

            card.Controls.Add(li); card.Controls.Add(lt); card.Controls.Add(ld); card.Controls.Add(toggle);
            card.IconControl = li;
            _toolTip.SetToolTip(card, tip); _toolTip.SetToolTip(lt, tip); _toolTip.SetToolTip(ld, tip); _toolTip.SetToolTip(toggle, tip);

            _titleLabels.Add(li); _titleLabels.Add(lt); _descLabels.Add(ld); _toggles.Add(toggle);
            return topY + 78;
        }

        private int AddSliderCard(Panel parent, string icon, string title, string desc, string tip, int min, int max, int snapStep, int wheelStep, int topY, out FluentSlider slider, out Label valLabel)
        {
            FluentCard card = AddCard(parent, topY, 580, 92);
            Label li = new Label { Text = icon, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Symbol", 12F), Location = new Point(16, 15), Size = new Size(26, 26) };
            Label lt = new Label { Text = title, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Location = new Point(52, 11), Size = new Size(356, 20) };
            Label ld = new Label { Text = desc, Font = new Font("Segoe UI", 8.1F), Location = new Point(52, 32), Size = new Size(396, 16) };
            valLabel = new Label { Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight, Location = new Point(452, 12), Size = new Size(110, 20), Anchor = AnchorStyles.Top | AnchorStyles.Right };

            slider = new FluentSlider { Minimum = min, Maximum = max, SnapStep = snapStep, WheelStep = wheelStep, Location = new Point(44, 56), Size = new Size(520, 26), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            slider.ValueChanged += OnSliderChanged;

            card.Controls.Add(li); card.Controls.Add(lt); card.Controls.Add(ld); card.Controls.Add(valLabel); card.Controls.Add(slider);
            card.IconControl = li;
            _toolTip.SetToolTip(lt, tip); _toolTip.SetToolTip(ld, tip); _toolTip.SetToolTip(valLabel, tip); _toolTip.SetToolTip(slider, tip);

            _titleLabels.Add(li); _titleLabels.Add(lt); _descLabels.Add(ld); _valueLabels.Add(valLabel); _sliders.Add(slider);
            return topY + 102;
        }

        public void SyncFullscreenCheckbox()
        {
            if (_tglAutoPauseFs == null) return;
            _isSyncing = true;
            _tglAutoPauseFs.SetCheckedImmediate(_config.AutoPauseFullscreen);
            if (_tglHomeFs != null) _tglHomeFs.SetCheckedImmediate(_config.AutoPauseFullscreen);
            _isSyncing = false;
            UpdateHomeSummaries();
        }

        private void SyncFromConfig()
        {
            _isSyncing = true;
            bool shakePaused = _isShakePausedGetter != null && _isShakePausedGetter();
            _tglShakeEnabled.SetCheckedImmediate(!shakePaused);
            _trkSize.Value = _config.EnlargedSize;
            _trkDistance.Value = _config.MinStrokePx;
            _trkVelocity.Value = _config.MinVelocityPxPerSec;
            _trkReversals.Value = _config.ShakeThreshold;
            _trkWindow.Value = _config.TimeWindowMs;
            _trkDelay.Value = _config.ResetDelayMs;

            _tglBlurEnabled.SetCheckedImmediate(_config.MotionBlurEnabled);
            _trkBlurOpacity.Value = _config.BlurTrailOpacity;
            _trkBlurTrailMs.Value = _config.BlurTrailMs;
            _trkBlurDrawSpeed.Value = _config.BlurDrawSpeedCm;
            _tglBlurHideFast.SetCheckedImmediate(_config.BlurHideWhenFast);
            _trkBlurHideSpeed.Value = _config.BlurHideSpeedCm;

            _tglFadeEnabled.SetCheckedImmediate(_config.IdleFadeEnabled);
            _trkFadeTimeout.Value = _config.IdleFadeTimeoutSec;
            _trkFadeDuration.Value = _config.IdleFadeDurationMs;
            _trkFadeMinOpacity.Value = _config.IdleFadeMinOpacity;

            _tglHotkeysEnabled.SetCheckedImmediate(_config.GlobalHotkeysEnabled);
            _hkPauseAll.Shortcut = _config.HkPauseAll;
            _hkToggleShake.Shortcut = _config.HkToggleShake;
            _hkToggleBlur.Shortcut = _config.HkToggleBlur;
            _hkToggleFade.Shortcut = _config.HkToggleFade;

            _tglAutoPauseFs.SetCheckedImmediate(_config.AutoPauseFullscreen);
            _tglAutoUpdate.SetCheckedImmediate(_config.AutoCheckUpdates);
            _tglCloseToTray.SetCheckedImmediate(_config.CloseToTray);
            _cmbTheme.SelectedItem = _config.ThemeMode;

            UpdateLabels();
            RefreshHotkeyConflicts();
            UpdateHomeSummaries();
            _isSyncing = false;
        }

        private void UpdateLabels()
        {
            _valSize.Text = _trkSize.Value + " px";
            _valDistance.Text = _trkDistance.Value + " px";
            _valVelocity.Text = _trkVelocity.Value + " px/s";
            _valReversals.Text = _trkReversals.Value + (_trkReversals.Value == 1 ? " shake" : " shakes");
            _valWindow.Text = (_trkWindow.Value / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + " s";
            _valDelay.Text = (_trkDelay.Value / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s";

            _valBlurOpacity.Text = _trkBlurOpacity.Value + "%";
            _valBlurTrailMs.Text = _trkBlurTrailMs.Value + " ms";
            _valBlurDrawSpeed.Text = _trkBlurDrawSpeed.Value + " cm/s";
            _valBlurHideSpeed.Text = _trkBlurHideSpeed.Value + " cm/s";

            _valFadeTimeout.Text = _trkFadeTimeout.Value + " s";
            _valFadeDuration.Text = _trkFadeDuration.Value + " ms";
            _valFadeMinOpacity.Text = _trkFadeMinOpacity.Value + "%";
        }

        private void UpdateHomeSummaries()
        {
            if (_lblHomeShakeStatus == null) return;
            bool shakePaused = _isShakePausedGetter != null && _isShakePausedGetter();
            _lblHomeShakeStatus.Text = shakePaused ? "Paused" : "Enabled  •  " + _config.EnlargedSize + " px";
            _lblHomeBlurStatus.Text = _config.MotionBlurEnabled ? "Enabled  •  " + _config.BlurTrailOpacity + "%" : "Disabled";
            if (_lblHomeFadeStatus != null) _lblHomeFadeStatus.Text = _config.IdleFadeEnabled ? "Enabled  •  " + _config.IdleFadeTimeoutSec + " s" : "Disabled";
            if (_lblHomeHotkeysStatus != null) _lblHomeHotkeysStatus.Text = _config.GlobalHotkeysEnabled ? "Active" : "Disabled";
            _lblHomeFsStatus.Text = _config.AutoPauseFullscreen ? "Enabled" : "Disabled";
        }

        private void ScheduleSave() { _hasPendingSave = true; _saveTimer.Stop(); _saveTimer.Start(); }

        private void FlushPendingSave()
        {
            if (_saveTimer != null) _saveTimer.Stop();
            if (_hasPendingSave) { _hasPendingSave = false; _config.Save(); }
        }

        private void OnToggleChanged(object sender, EventArgs e)
        {
            if (_isSyncing) return;
            if (sender == _tglShakeEnabled || sender == _tglHomeShake)
            {
                bool wantOn = (sender == _tglShakeEnabled) ? _tglShakeEnabled.Checked : _tglHomeShake.Checked;
                bool shakePaused = _isShakePausedGetter != null && _isShakePausedGetter();
                if (wantOn == shakePaused && _onToggleShakePause != null)
                    _onToggleShakePause();
                RefreshPauseState();
                return;
            }

            if (sender == _tglHomeBlur) _config.MotionBlurEnabled = _tglHomeBlur.Checked;
            else if (sender == _tglBlurEnabled) _config.MotionBlurEnabled = _tglBlurEnabled.Checked;
            else if (sender == _tglBlurHideFast) _config.BlurHideWhenFast = _tglBlurHideFast.Checked;
            else if (sender == _tglHomeFade) _config.IdleFadeEnabled = _tglHomeFade.Checked;
            else if (sender == _tglFadeEnabled) _config.IdleFadeEnabled = _tglFadeEnabled.Checked;
            else if (sender == _tglHomeHotkeys) _config.GlobalHotkeysEnabled = _tglHomeHotkeys.Checked;
            else if (sender == _tglHotkeysEnabled) _config.GlobalHotkeysEnabled = _tglHotkeysEnabled.Checked;
            else if (sender == _tglHomeFs) _config.AutoPauseFullscreen = _tglHomeFs.Checked;
            else if (sender == _tglAutoPauseFs) _config.AutoPauseFullscreen = _tglAutoPauseFs.Checked;
            else if (sender == _tglAutoUpdate) _config.AutoCheckUpdates = _tglAutoUpdate.Checked;
            else if (sender == _tglCloseToTray) _config.CloseToTray = _tglCloseToTray.Checked;

            _config.Save();
            if (_onConfigChanged != null) _onConfigChanged();
            RefreshHotkeyConflicts();
            RefreshPauseState();
        }

        private void OnSliderChanged(object sender, EventArgs e)
        {
            if (_isSyncing) return;
            UpdateLabels();

            _config.EnlargedSize = _trkSize.Value;
            _config.MinStrokePx = _trkDistance.Value;
            _config.MinVelocityPxPerSec = _trkVelocity.Value;
            _config.ShakeThreshold = _trkReversals.Value;
            _config.TimeWindowMs = _trkWindow.Value;
            _config.ResetDelayMs = _trkDelay.Value;

            _config.BlurTrailOpacity = _trkBlurOpacity.Value;
            _config.BlurTrailMs = _trkBlurTrailMs.Value;
            _config.BlurDrawSpeedCm = _trkBlurDrawSpeed.Value;
            _config.BlurHideSpeedCm = _trkBlurHideSpeed.Value;

            _config.IdleFadeTimeoutSec = _trkFadeTimeout.Value;
            _config.IdleFadeDurationMs = _trkFadeDuration.Value;
            _config.IdleFadeMinOpacity = _trkFadeMinOpacity.Value;

            ScheduleSave();
            if (_onConfigChanged != null) _onConfigChanged();
            UpdateHomeSummaries();

            if (sender == _trkReversals && _config.ShakeThreshold == 8 && !_hasShownEightShakePrompt && _config.TimeWindowMs < 1000)
            {
                _hasShownEightShakePrompt = true;
                BeginInvoke((MethodInvoker)delegate
                {
                    if (MessageBox.Show(this, "You set Shake Reversals to 8. Switch Shake Detection Window to recommended 1.10 s?", "ShakeCursor - Recommended Window", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    {
                        _isSyncing = true;
                        _config.TimeWindowMs = 1100;
                        _trkWindow.Value = 1100;
                        UpdateLabels();
                        _config.Save();
                        _isSyncing = false;
                    }
                });
            }

            if (sender == _trkBlurHideSpeed && _config.BlurHideSpeedCm == 0)
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    MessageBox.Show(this, "Warning: Using 0 cm/s is not recommended as it will hide the cursor entirely. Minimum 1 cm/s needed.", "ShakeCursor - Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                });
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (_isSyncing) return;
            _config.ThemeMode = _cmbTheme.SelectedItem;
            _config.Save();
            ApplyTheme();
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General || _config.ThemeMode != "System") return;
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke((MethodInvoker)ApplyTheme); } catch { }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!_config.HasShownAmoledPromo)
            {
                _config.HasShownAmoledPromo = true;
                _config.Save();
                if (_config.ThemeMode != "AMOLED")
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (MessageBox.Show(this, "New in ShakeCursor v" + AppInfo.Version + ": Pure-black AMOLED Dark theme!\n\nWould you like to switch to AMOLED Dark mode right now?", "New AMOLED Theme", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        {
                            _isSyncing = true;
                            _config.ThemeMode = "AMOLED";
                            _cmbTheme.SelectedItem = "AMOLED";
                            _config.Save();
                            _isSyncing = false;
                            ApplyTheme();
                        }
                    });
                }
            }
        }

        public void ApplyTheme()
        {
            _darkMode = ThemeHelper.ResolveDarkMode(_config.ThemeMode);
            _amoledMode = ThemeHelper.IsAmoledMode(_config.ThemeMode);
            Color bg = ThemeHelper.GetBackColor(_darkMode, _amoledMode);
            Color side = ThemeHelper.GetSidebarColor(_darkMode, _amoledMode);
            Color fg = ThemeHelper.GetTextColor(_darkMode);
            Color sub = ThemeHelper.GetSubTextColor(_darkMode);
            Color acc = ThemeHelper.GetAccentColor(_darkMode);

            BackColor = bg;
            ForeColor = fg;
            _sidebar.BackColor = side;
            _sidebar.Invalidate();
            _contentHost.BackColor = bg;
            _centerShell.BackColor = bg;
            _lblPageTitle.BackColor = bg;
            _lblPageTitle.ForeColor = fg;
            _lblPageTitle.Invalidate();
            Opacity = 1.0;
            Color linkCol = _darkMode ? Color.FromArgb(72, 206, 255) : Color.FromArgb(0, 118, 194);
            foreach (LinkLabel lnk in _links)
            {
                lnk.LinkColor = linkCol;
                lnk.VisitedLinkColor = linkCol;
                lnk.ActiveLinkColor = ControlPaint.Light(linkCol, 0.25f);
            }

            foreach (KeyValuePair<string, FluentScrollPanel> kv in _pages) kv.Value.ApplyTheme(_darkMode, _amoledMode);

            _btnToggleNav.DarkMode = _darkMode; _btnToggleNav.AmoledMode = _amoledMode; _btnToggleNav.Invalidate();
            foreach (KeyValuePair<string, FluentNavButton> kv in _navButtons) { kv.Value.DarkMode = _darkMode; kv.Value.AmoledMode = _amoledMode; kv.Value.Invalidate(); }
            foreach (FluentCard c in _cards)
            {
                c.DarkMode = _darkMode;
                c.AmoledMode = _amoledMode;
                if (c.IconControl != null && c.IconControl.Visible) c.IconControl.Visible = false;
                c.Invalidate();
            }
            foreach (Label l in _titleLabels) l.ForeColor = fg;
            foreach (Label l in _valueLabels) l.ForeColor = acc;
            foreach (Label l in _descLabels) l.ForeColor = sub;
            foreach (FluentSlider s in _sliders) { s.DarkMode = _darkMode; s.Invalidate(); }
            foreach (ToggleSwitch tg in _toggles) tg.DarkMode = _darkMode;
            foreach (FluentButton b in _buttons) { b.DarkMode = _darkMode; b.AmoledMode = _amoledMode; b.Invalidate(); }
            foreach (PillBadge pb in _badges) { pb.DarkMode = _darkMode; pb.Invalidate(); }
            foreach (FluentHotkeyBox hk in _hotkeyBoxes) { hk.DarkMode = _darkMode; hk.AmoledMode = _amoledMode; hk.Invalidate(); }

            if (_homeUpdateStatus != null) { _homeUpdateStatus.DarkMode = _darkMode; _homeUpdateStatus.Invalidate(); }
            if (_settingsUpdateStatus != null) { _settingsUpdateStatus.DarkMode = _darkMode; _settingsUpdateStatus.Invalidate(); }

            _cmbTheme.DarkMode = _darkMode; _cmbTheme.AmoledMode = _amoledMode; _cmbTheme.Invalidate();
            RefreshPauseState();
            if (IsHandleCreated) ThemeHelper.ApplyWindowBackdrop(Handle, _darkMode, true, _amoledMode);
        }

        public void RefreshPauseState()
        {
            if (_btnPause == null || _isAllPausedGetter == null) return;
            bool allPaused = _isAllPausedGetter();
            bool shakePaused = _isShakePausedGetter != null && _isShakePausedGetter();

            _btnPause.Text = allPaused ? "Resume All" : "Pause All";
            _btnPause.CustomForeColor = allPaused ? (_darkMode ? Color.FromArgb(255, 110, 100) : Color.FromArgb(180, 40, 40)) : Color.Empty;
            _btnPause.Invalidate();

            _isSyncing = true;
            if (_tglShakeEnabled != null) _tglShakeEnabled.SetCheckedImmediate(!shakePaused);
            if (_tglHomeShake != null) _tglHomeShake.SetCheckedImmediate(!shakePaused);
            if (_tglBlurEnabled != null) _tglBlurEnabled.SetCheckedImmediate(_config.MotionBlurEnabled);
            if (_tglHomeBlur != null) _tglHomeBlur.SetCheckedImmediate(_config.MotionBlurEnabled);
            if (_tglFadeEnabled != null) _tglFadeEnabled.SetCheckedImmediate(_config.IdleFadeEnabled);
            if (_tglHomeFade != null) _tglHomeFade.SetCheckedImmediate(_config.IdleFadeEnabled);
            if (_tglHotkeysEnabled != null) _tglHotkeysEnabled.SetCheckedImmediate(_config.GlobalHotkeysEnabled);
            if (_tglHomeHotkeys != null) _tglHomeHotkeys.SetCheckedImmediate(_config.GlobalHotkeysEnabled);
            if (_tglAutoPauseFs != null) _tglAutoPauseFs.SetCheckedImmediate(_config.AutoPauseFullscreen);
            if (_tglHomeFs != null) _tglHomeFs.SetCheckedImmediate(_config.AutoPauseFullscreen);
            _isSyncing = false;

            UpdateFeatureEnabledStates();
            UpdateHomeSummaries();
        }

        private void UpdateFeatureEnabledStates()
        {
            bool shakeOn = !(_isShakePausedGetter != null && _isShakePausedGetter());
            bool blurOn = _config.MotionBlurEnabled;
            bool fadeOn = _config.IdleFadeEnabled;
            bool hkOn = _config.GlobalHotkeysEnabled;
            bool fsOn = _config.AutoPauseFullscreen;

            Color fg = ThemeHelper.GetTextColor(_darkMode);
            Color sub = ThemeHelper.GetSubTextColor(_darkMode);
            Color acc = ThemeHelper.GetAccentColor(_darkMode);
            Color dimFg = _amoledMode
                ? Color.FromArgb(110, 116, 128)
                : (_darkMode ? Color.FromArgb(128, 134, 146) : Color.FromArgb(122, 130, 144));
            Color dimSub = _amoledMode
                ? Color.FromArgb(74, 78, 88)
                : (_darkMode ? Color.FromArgb(92, 97, 108) : Color.FromArgb(146, 154, 168));

            // Dim disabled/paused Home tiles visually while keeping their inline toggles clickable
            SetSingleCardEnabled(_homeShakeCard, shakeOn, true, fg, sub, acc, dimFg, dimSub);
            SetSingleCardEnabled(_homeBlurCard, blurOn, true, fg, sub, acc, dimFg, dimSub);
            SetSingleCardEnabled(_homeFadeCard, fadeOn, true, fg, sub, acc, dimFg, dimSub);
            SetSingleCardEnabled(_homeHotkeysCard, hkOn, true, fg, sub, acc, dimFg, dimSub);
            SetSingleCardEnabled(_homeFsCard, fsOn, true, fg, sub, acc, dimFg, dimSub);

            // Tint active icon badges on non-dimmed cards
            foreach (FluentCard c in _cards)
            {
                if (c.IconControl is Label && !c.Dimmed)
                    c.IconControl.ForeColor = acc;
            }

            SetCardGroupEnabled(_shakeCards, shakeOn, fg, sub, acc, dimFg, dimSub);
            SetCardGroupEnabled(_blurCards, blurOn, fg, sub, acc, dimFg, dimSub);
            SetSingleCardEnabled(_blurHideSpeedCard, blurOn && _config.BlurHideWhenFast, false, fg, sub, acc, dimFg, dimSub);
            SetCardGroupEnabled(_fadeCards, fadeOn, fg, sub, acc, dimFg, dimSub);
            SetCardGroupEnabled(_hotkeyCards, hkOn, fg, sub, acc, dimFg, dimSub);
        }

        private void SetCardGroupEnabled(List<FluentCard> cards, bool enabled, Color fg, Color sub, Color acc, Color dimFg, Color dimSub)
        {
            for (int i = 0; i < cards.Count; i++)
                SetSingleCardEnabled(cards[i], enabled, false, fg, sub, acc, dimFg, dimSub);
        }

        private void SetSingleCardEnabled(FluentCard card, bool enabled, bool keepInteractive, Color fg, Color sub, Color acc, Color dimFg, Color dimSub)
        {
            if (card == null) return;
            card.Dimmed = !enabled;
            foreach (Control ctrl in card.Controls)
            {
                if (ctrl is Label)
                {
                    Label lbl = (Label)ctrl;
                    if (ctrl == card.IconControl) lbl.ForeColor = enabled ? acc : dimSub;
                    else if (_valueLabels.Contains(lbl)) lbl.ForeColor = enabled ? acc : dimFg;
                    else if (_descLabels.Contains(lbl)) lbl.ForeColor = enabled ? sub : dimSub;
                    else lbl.ForeColor = enabled ? fg : dimFg;
                }
                else
                {
                    ctrl.Enabled = keepInteractive ? true : enabled;
                    ctrl.Invalidate();
                }
            }
            card.Invalidate();
        }

        private void SetInlineUpdateStatus(int state, string headline, string subline, string url)
        {
            UpdateStatusControl[] widgets = new UpdateStatusControl[] { _homeUpdateStatus, _settingsUpdateStatus };
            for (int i = 0; i < widgets.Length; i++)
            {
                if (widgets[i] == null) continue;
                widgets[i].State = state;
                widgets[i].Headline = headline;
                widgets[i].Subline = subline;
                widgets[i].ReleaseUrl = url;
                widgets[i].Cursor = state == 2 ? ThemeHelper.SystemHandCursor : Cursors.Default;
                widgets[i].Invalidate();
            }
        }

        private void OnCheckUpdateClick(object sender, EventArgs e)
        {
            FluentButton btn = sender as FluentButton;
            if (btn != null) { btn.Enabled = false; btn.Text = "Checking..."; }
            SetInlineUpdateStatus(1, "Checking for updates...", "Contacting GitHub Releases", AppInfo.ReleasesPageUrl);

            UpdateChecker.CheckAsync(delegate(UpdateChecker.UpdateResult res)
            {
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (btn != null) { btn.Enabled = true; btn.Text = (btn == _btnHomeCheck ? "Check Updates" : "Check Now"); }
                        string ts = DateTime.Now.ToString("dd-MM-yyyy hh:mm:ss tt", CultureInfo.InvariantCulture);

                        if (!res.Success)
                            SetInlineUpdateStatus(3, "Check failed", "Last checked: " + ts, AppInfo.ReleasesPageUrl);
                        else if (res.UpdateAvailable)
                            SetInlineUpdateStatus(2, "Update available (v" + res.LatestVersion + ")", "Click here to open GitHub Releases", res.ReleaseUrl);
                        else
                            SetInlineUpdateStatus(0, "Up to date", "Last checked: " + ts, AppInfo.ReleasesPageUrl);
                    });
                }
                catch { }
            });
        }

        private void OnResetClick(object sender, EventArgs e)
        {
            if (_saveTimer != null) _saveTimer.Stop();
            _hasPendingSave = false;

            if (_activePage == "Shake") _config.ResetShakeDefaults();
            else if (_activePage == "Effects") _config.ResetBlurDefaults();
            else if (_activePage == "Fade") _config.ResetFadeDefaults();
            else if (_activePage == "Hotkeys") _config.ResetHotkeyDefaults();
            else _config.ResetDefaults();

            _config.Save();
            if (_onConfigChanged != null) _onConfigChanged();
            SyncFromConfig();
            ApplyTheme();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                FlushPendingSave();
                Application.RemoveMessageFilter(this);
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
                if (_saveTimer != null) { _saveTimer.Dispose(); _saveTimer = null; }
                if (_navAnimTimer != null) { _navAnimTimer.Dispose(); _navAnimTimer = null; }
                if (_pageAnimTimer != null) { _pageAnimTimer.Dispose(); _pageAnimTimer = null; }
                if (_toolTip != null) { _toolTip.Dispose(); _toolTip = null; }
            }
            base.Dispose(disposing);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                FlushPendingSave();
                bool shouldHide = _config.CloseToTray;

                if (!_config.HasShownCloseToTrayPrompt)
                {
                    DialogResult res = MessageBox.Show(
                        this,
                        "Clicking the Close (×) button can hide ShakeCursor to the system tray so features keep running in the background.\n\n" +
                        "You can change this anytime in Settings.\n\n" +
                        "Yes — Hide to tray (recommended)\n" +
                        "No — Quit ShakeCursor completely\n" +
                        "Cancel — Keep this window open",
                        "ShakeCursor - Close Behavior",
                        MessageBoxButtons.YesNoCancel,
                        MessageBoxIcon.Information);

                    if (res == DialogResult.Cancel)
                    {
                        e.Cancel = true;
                        return;
                    }

                    _config.HasShownCloseToTrayPrompt = true;
                    _config.CloseToTray = (res == DialogResult.Yes);
                    _config.Save();
                    if (_tglCloseToTray != null)
                    {
                        _isSyncing = true;
                        _tglCloseToTray.SetCheckedImmediate(_config.CloseToTray);
                        _isSyncing = false;
                    }
                    shouldHide = _config.CloseToTray;
                }

                if (shouldHide)
                {
                    e.Cancel = true;
                    Hide();
                    SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
                    return;
                }
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            FlushPendingSave();
            base.OnFormClosed(e);
            Application.Exit();
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);
    }

    public class ShakeCursorContext : ApplicationContext
    {
        private AppConfig _config = new AppConfig();
        private SettingsForm _settingsForm;
        private MotionBlurEngine _blurEngine;
        private IdleFadeEngine _idleFadeEngine;
        private GlobalHotkeyManager _hotkeyManager;
        private readonly object _cursorApiLock = new object();

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _menuPause, _menuPauseBlur, _menuPauseFade, _menuAutoPauseFs, _menuStartup;
        private Icon _iconShakeOnBlurOff, _iconShakeOnBlurOn, _iconShakeOffBlurOff, _iconShakeOffBlurOn;

        private bool _isShakePaused = false;
        private bool _wasShakeActiveBeforePauseAll = true;
        private bool _wasBlurActiveBeforePauseAll = false;
        private bool _wasFadeActiveBeforePauseAll = false;
        private SynchronizationContext _uiSyncContext;
        private EventWaitHandle _showSettingsEvent;
        private RegisteredWaitHandle _showSettingsWait;

        private const int WH_MOUSE_LL = 14;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_MOUSEWHEEL = 0x020A;
        private const int WM_XBUTTONDOWN = 0x020B;
        private const uint IMAGE_CURSOR = 2;
        private const uint LR_LOADFROMFILE = 0x00000010;
        private const uint SPI_SETCURSORS = 0x0057;

        private static readonly uint[] CursorIds = new uint[] { 32512, 32513, 32514, 32515, 32516, 32642, 32643, 32644, 32645, 32646, 32648, 32649, 32650, 32651 };
        private static readonly string[] RegNames = new string[] { "Arrow", "IBeam", "Wait", "Crosshair", "UpArrow", "SizeNWSE", "SizeNESW", "SizeWE", "SizeNS", "SizeAll", "No", "Hand", "AppStarting", "Help" };
        private static readonly string[] DefaultFiles = new string[] { "aero_arrow.cur", "beam_r.cur", "aero_busy.ani", "cross_r.cur", "aero_up.cur", "aero_nwse.cur", "aero_nesw.cur", "aero_ew.cur", "aero_ns.cur", "aero_move.cur", "aero_unavail.cur", "aero_link.cur", "aero_working.ani", "aero_helpsel.cur" };

        private Dictionary<uint, string> _cursorPaths = new Dictionary<uint, string>();
        private bool _pathsLoaded = false;

        private IntPtr _hookId = IntPtr.Zero;
        private LowLevelMouseProc _mouseProc;

        private int _lastX = -1, _lastY = -1, _lastDirX = 0, _strokeStartX = -1, _shakeCount = 0;
        private long _strokeStartTick = 0, _windowStartTick = 0, _lastMoveTick = 0, _previewHoldUntilTick = 0;
        private volatile int _currentSize = 32;

        private System.Windows.Forms.Timer _resetTimer, _animTimer;
        private int _animStep = 0, _animStartSize = 32, _animTargetSize = 32;

        public ShakeCursorContext(bool openSettingsOnStart)
        {
            _uiSyncContext = SynchronizationContext.Current;
            if (_uiSyncContext == null)
            {
                _uiSyncContext = new WindowsFormsSynchronizationContext();
                SynchronizationContext.SetSynchronizationContext(_uiSyncContext);
            }
            try
            {
                _showSettingsEvent = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ShakeCursor_ShowSettings_Event");
                _showSettingsWait = ThreadPool.RegisterWaitForSingleObject(_showSettingsEvent, delegate
                {
                    if (_uiSyncContext != null)
                        _uiSyncContext.Post(delegate { ShowSettings(); }, null);
                }, null, -1, false);
            }
            catch { }
            AppConfig.CleanLegacyRegistryRun();
            _config.Load();
            _isShakePaused = _config.ShakePaused;

            if (_config.CursorsModified)
            {
                SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
                _config.CursorsModified = false;
                _config.Save();
            }

            _currentSize = _config.DefaultSize;
            LoadCursorPaths();

            _blurEngine = new MotionBlurEngine(_config, _cursorApiLock, RestoreActiveCursorSizeLocked);
            _blurEngine.SetLiveCursorSize(_currentSize);
            _blurEngine.Start();

            _idleFadeEngine = new IdleFadeEngine(
                _config,
                _cursorApiLock,
                delegate { return _currentSize > _config.DefaultSize || (_blurEngine != null && _blurEngine.IsBlankActive); },
                SetCursorsModifiedFlag,
                _uiSyncContext);

            _blurEngine.SetFadedCheck(delegate { return _idleFadeEngine != null && _idleFadeEngine.IsFadedOrSettling; });
            _idleFadeEngine.OnRestored = delegate { if (_blurEngine != null) _blurEngine.InvalidateSprites(); };

            _hotkeyManager = new GlobalHotkeyManager();
            _hotkeyManager.HotkeyPressed += OnGlobalHotkeyPressed;
            _hotkeyManager.ApplyConfig(_config);

            _mouseProc = HookCallback;
            _hookId = SetHook(_mouseProc);

            _resetTimer = new System.Windows.Forms.Timer { Interval = 50 };
            _resetTimer.Tick += ResetTimer_Tick;

            _animTimer = new System.Windows.Forms.Timer { Interval = AppConfig.FrameDelayMs };
            _animTimer.Tick += AnimTimer_Tick;

            InitTrayIcon();

            if (openSettingsOnStart) ShowSettings();
            if (_config.AutoCheckUpdates) CheckUpdatesSilently();
        }

        // Called by MotionBlurEngine.HideLoop under _cursorApiLock when unblanking
        private void RestoreActiveCursorSizeLocked()
        {
            int size = _currentSize;
            if (size <= _config.DefaultSize)
            {
                SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
                SetCursorsModifiedFlag(false);
                return;
            }

            if (!_pathsLoaded) LoadCursorPaths();
            foreach (KeyValuePair<uint, string> kv in _cursorPaths)
            {
                IntPtr hCur = LoadImageW(IntPtr.Zero, kv.Value, IMAGE_CURSOR, size, size, LR_LOADFROMFILE);
                if (hCur != IntPtr.Zero && !SetSystemCursor(hCur, kv.Key)) DestroyCursor(hCur);
            }
        }

        private void CheckUpdatesSilently()
        {
            UpdateChecker.CheckAsync(delegate(UpdateChecker.UpdateResult res)
            {
                if (!res.Success || !res.UpdateAvailable) return;
                if (_uiSyncContext != null)
                {
                    _uiSyncContext.Post(delegate
                    {
                        if (MessageBox.Show("A new version of ShakeCursor (v" + res.LatestVersion + ") is available!\nOpen GitHub release page?", "ShakeCursor Update Available", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                            try { Process.Start(res.ReleaseUrl); } catch { }
                    }, null);
                }
            });
        }

        private void OnGlobalHotkeyPressed(int id)
        {
            if (id == GlobalHotkeyManager.ID_PAUSE_ALL) TogglePauseAll();
            else if (id == GlobalHotkeyManager.ID_TOGGLE_SHAKE) ToggleShakePause();
            else if (id == GlobalHotkeyManager.ID_TOGGLE_BLUR) ToggleMotionBlur();
            else if (id == GlobalHotkeyManager.ID_TOGGLE_FADE) ToggleIdleFade();
        }

        private void OnSettingsConfigChanged()
        {
            if (_blurEngine != null) _blurEngine.Wake();
            if (_idleFadeEngine != null) _idleFadeEngine.OnSettingsChanged();
            if (_hotkeyManager != null) _hotkeyManager.ApplyConfig(_config);
            UpdateTrayStatus();
        }

        private bool IsHotkeyConflict(int id)
        {
            return _hotkeyManager != null && _hotkeyManager.HasConflict(id);
        }

        private void ToggleMotionBlur()
        {
            _config.MotionBlurEnabled = !_config.MotionBlurEnabled;
            _config.Save();
            if (_blurEngine != null) _blurEngine.Wake();
            UpdateTrayStatus();
            if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.RefreshPauseState();
        }

        private void ToggleIdleFade()
        {
            _config.IdleFadeEnabled = !_config.IdleFadeEnabled;
            _config.Save();
            if (_idleFadeEngine != null) _idleFadeEngine.OnSettingsChanged();
            UpdateTrayStatus();
            if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.RefreshPauseState();
        }

        private void InitTrayIcon()
        {
            _iconShakeOnBlurOff = CreateCursorTrayIcon(false, false);
            _iconShakeOnBlurOn = CreateCursorTrayIcon(false, true);
            _iconShakeOffBlurOff = CreateCursorTrayIcon(true, false);
            _iconShakeOffBlurOn = CreateCursorTrayIcon(true, true);

            _trayMenu = new ContextMenuStrip();
            _trayMenu.Opening += delegate
            {
                _menuPause.Text = _isShakePaused ? "Resume Shake Detection" : "Pause Shake Detection";
                _menuPauseBlur.Text = _config.MotionBlurEnabled ? "Pause Pointer Motion Blur" : "Resume Pointer Motion Blur";
                _menuPauseFade.Text = _config.IdleFadeEnabled ? "Pause Cursor Idle Fade" : "Resume Cursor Idle Fade";
                _menuAutoPauseFs.Checked = _config.AutoPauseFullscreen;
                _menuStartup.Checked = AppConfig.IsStartupEnabled();
            };

            _menuPause = new ToolStripMenuItem("Pause Shake Detection", null, delegate { ToggleShakePause(); });
            _trayMenu.Items.Add(_menuPause);

            _menuPauseBlur = new ToolStripMenuItem("Pause Pointer Motion Blur", null, delegate { ToggleMotionBlur(); });
            _trayMenu.Items.Add(_menuPauseBlur);

            _menuPauseFade = new ToolStripMenuItem("Pause Cursor Idle Fade", null, delegate { ToggleIdleFade(); });
            _trayMenu.Items.Add(_menuPauseFade);

            _menuAutoPauseFs = new ToolStripMenuItem("Auto-Pause in Fullscreen", null, delegate
            {
                _config.AutoPauseFullscreen = !_config.AutoPauseFullscreen;
                _config.Save();
                if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.SyncFullscreenCheckbox();
            });
            _trayMenu.Items.Add(_menuAutoPauseFs);

            ToolStripMenuItem menuSettings = new ToolStripMenuItem("Open Settings", null, delegate { ShowSettings(); });
            menuSettings.Font = new Font(_trayMenu.Font, FontStyle.Bold);
            _trayMenu.Items.Add(menuSettings);

            _menuStartup = new ToolStripMenuItem("Start at Startup", null, OnMenuStartupClick);
            _trayMenu.Items.Add(_menuStartup);

            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(new ToolStripMenuItem("Quit", null, delegate { ExitThread(); }));

            _trayIcon = new NotifyIcon { Icon = _iconShakeOnBlurOff, Text = "ShakeCursor (Active)", ContextMenuStrip = _trayMenu, Visible = true };
            _trayIcon.DoubleClick += delegate { ShowSettings(); };
            UpdateTrayStatus();
        }

        private void UpdateTrayStatus()
        {
            if (_trayIcon == null) return;
            bool blurOn = _config.MotionBlurEnabled;
            if (!_isShakePaused)
                _trayIcon.Icon = blurOn ? _iconShakeOnBlurOn : _iconShakeOnBlurOff;
            else
                _trayIcon.Icon = blurOn ? _iconShakeOffBlurOn : _iconShakeOffBlurOff;

            if (IsAllPaused()) _trayIcon.Text = "ShakeCursor (Paused)";
            else
            {
                List<string> active = new List<string>();
                if (!_isShakePaused) active.Add("Shake");
                if (_config.MotionBlurEnabled) active.Add("Blur");
                if (_config.IdleFadeEnabled) active.Add("Fade");
                _trayIcon.Text = "ShakeCursor (" + string.Join(" + ", active.ToArray()) + ")";
            }
        }

        private static Point[] OffsetPoints(Point[] pts, int dx, int dy)
        {
            Point[] res = new Point[pts.Length];
            for (int i = 0; i < pts.Length; i++) res[i] = new Point(pts[i].X + dx, pts[i].Y + dy);
            return res;
        }

        private static Icon CreateCursorTrayIcon(bool shakePaused, bool blurActive)
        {
            using (Bitmap bmp = new Bitmap(16, 16))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.None;
                g.Clear(Color.Transparent);

                Point[] baseArrow = new Point[] { new Point(1, 1), new Point(1, 13), new Point(4, 10), new Point(6, 14), new Point(8, 13), new Point(6, 9), new Point(10, 9) };

                if (blurActive)
                {
                    // Two offset motion-blur ghost trails behind the main pointer
                    using (SolidBrush g2 = new SolidBrush(Color.FromArgb(95, 110, 200, 255)))
                        g.FillPolygon(g2, baseArrow);
                    using (SolidBrush g1 = new SolidBrush(Color.FromArgb(175, 185, 232, 255)))
                        g.FillPolygon(g1, OffsetPoints(baseArrow, 2, 0));

                    Point[] leadArrow = OffsetPoints(baseArrow, 4, 0);
                    using (SolidBrush brush = new SolidBrush(shakePaused ? Color.FromArgb(185, 192, 200) : Color.White))
                    using (Pen pen = new Pen(Color.FromArgb(18, 20, 24), 1f))
                    {
                        g.FillPolygon(brush, leadArrow);
                        g.DrawPolygon(pen, leadArrow);
                    }
                }
                else
                {
                    using (SolidBrush brush = new SolidBrush(shakePaused ? Color.FromArgb(165, 172, 180) : Color.White))
                    using (Pen pen = new Pen(Color.FromArgb(18, 20, 24), 1f))
                    {
                        g.FillPolygon(brush, baseArrow);
                        g.DrawPolygon(pen, baseArrow);
                    }
                }

                // Bottom-right badge reflects Shake-to-Locate active (green Play) or paused (red Pause)
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(225, 18, 20, 24))) g.FillRectangle(bg, 8, 8, 8, 8);
                if (!shakePaused)
                {
                    using (SolidBrush playBrush = new SolidBrush(Color.FromArgb(46, 213, 115)))
                        g.FillPolygon(playBrush, new Point[] { new Point(10, 9), new Point(10, 15), new Point(15, 12) });
                }
                else
                {
                    using (SolidBrush pauseBrush = new SolidBrush(Color.FromArgb(255, 95, 86)))
                    {
                        g.FillRectangle(pauseBrush, 9, 9, 2, 6);
                        g.FillRectangle(pauseBrush, 13, 9, 2, 6);
                    }
                }
                IntPtr hIcon = bmp.GetHicon();
                Icon cloned = (Icon)Icon.FromHandle(hIcon).Clone();
                DestroyIcon(hIcon);
                return cloned;
            }
        }

        private void OnMenuStartupClick(object sender, EventArgs e)
        {
            if (AppConfig.IsRunningFromStartupFolder())
            {
                if (MessageBox.Show("Remove ShakeCursor from the Windows Startup folder?", "Disable Startup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    try { File.Copy(Application.ExecutablePath, AppConfig.DesktopFallbackPath, true); Process.Start(AppConfig.DesktopFallbackPath, "--cleanup-startup"); ExitThread(); }
                    catch (Exception ex) { MessageBox.Show("Error:\n" + ex.Message); }
                }
                return;
            }
            if (MessageBox.Show("Copy ShakeCursor.exe to the Windows Startup folder?", "Enable Startup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try { File.Copy(Application.ExecutablePath, AppConfig.StartupTargetPath, true); Process.Start(AppConfig.StartupTargetPath); ExitThread(); }
                catch (Exception ex) { MessageBox.Show("Error:\n" + ex.Message); }
            }
        }

        private void SetShakePaused(bool paused)
        {
            _isShakePaused = paused;
            if (_config.ShakePaused != paused)
            {
                _config.ShakePaused = paused;
                _config.Save();
            }
            _shakeCount = 0; _lastDirX = 0; _previewHoldUntilTick = 0;
            if (_isShakePaused)
            {
                _resetTimer.Stop(); _animTimer.Stop();
                ApplyCursorSize(_config.DefaultSize);
            }
            UpdateTrayStatus();
        }

        private void ToggleShakePause()
        {
            SetShakePaused(!_isShakePaused);
            if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.RefreshPauseState();
        }

        private bool IsShakePaused() { return _isShakePaused; }
        private bool IsAllPaused() { return _isShakePaused && !_config.MotionBlurEnabled && !_config.IdleFadeEnabled; }

        private void TogglePauseAll()
        {
            if (!IsAllPaused())
            {
                _wasShakeActiveBeforePauseAll = !_isShakePaused;
                _wasBlurActiveBeforePauseAll = _config.MotionBlurEnabled;
                _wasFadeActiveBeforePauseAll = _config.IdleFadeEnabled;
                SetShakePaused(true);
                _config.MotionBlurEnabled = false;
                _config.IdleFadeEnabled = false;
                _config.Save();
                if (_blurEngine != null) _blurEngine.Wake();
                if (_idleFadeEngine != null) _idleFadeEngine.OnSettingsChanged();
            }
            else
            {
                bool restoreShake = _wasShakeActiveBeforePauseAll || (!_wasBlurActiveBeforePauseAll && !_wasFadeActiveBeforePauseAll);
                SetShakePaused(!restoreShake);
                _config.MotionBlurEnabled = _wasBlurActiveBeforePauseAll;
                _config.IdleFadeEnabled = _wasFadeActiveBeforePauseAll;
                _config.Save();
                if (_blurEngine != null) _blurEngine.Wake();
                if (_idleFadeEngine != null) _idleFadeEngine.OnSettingsChanged();
            }
            UpdateTrayStatus();
            if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.RefreshPauseState();
        }

        private void ShowSettings()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _settingsForm = new SettingsForm(_config, TriggerPreview, ToggleShakePause, TogglePauseAll, OnSettingsConfigChanged, IsShakePaused, IsAllPaused, IsHotkeyConflict);
                if (_iconShakeOnBlurOff != null) _settingsForm.Icon = _iconShakeOnBlurOff;
            }
            _settingsForm.RefreshPauseState();
            _settingsForm.RefreshHotkeyConflicts();
            _settingsForm.Show();
            _settingsForm.WindowState = FormWindowState.Normal;
            _settingsForm.Activate();
        }

        private void SetCursorsModifiedFlag(bool modified)
        {
            if (_config.CursorsModified != modified) { _config.CursorsModified = modified; _config.Save(); }
        }

        private void LoadCursorPaths()
        {
            _cursorPaths.Clear();
            string winCursors = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Cursors");
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors"))
            {
                for (int i = 0; i < CursorIds.Length; i++)
                {
                    string path = null;
                    if (key != null) { object val = key.GetValue(RegNames[i]); if (val != null) path = Environment.ExpandEnvironmentVariables(val.ToString().Trim()); }
                    if (string.IsNullOrEmpty(path) || !File.Exists(path)) { string fb = Path.Combine(winCursors, DefaultFiles[i]); if (File.Exists(fb)) path = fb; }
                    if (!string.IsNullOrEmpty(path) && File.Exists(path)) _cursorPaths[CursorIds[i]] = path;
                }
            }
            _pathsLoaded = true;
        }

        private void ApplyCursorSize(int size)
        {
            if (size == _currentSize) return;
            lock (_cursorApiLock)
            {
                _currentSize = size;
                if (_blurEngine != null) _blurEngine.SetLiveCursorSize(_currentSize);

                // If motion blur is actively hiding the real cursor mid-flick, let HideLoop restore the new size on slow-down
                if (_blurEngine != null && _blurEngine.IsBlankActive) return;

                if (size <= _config.DefaultSize)
                {
                    SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
                    SetCursorsModifiedFlag(false);
                    SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
                    return;
                }
                if (!_pathsLoaded) LoadCursorPaths();
                if (!_config.CursorsModified) SetCursorsModifiedFlag(true);
                foreach (KeyValuePair<uint, string> kv in _cursorPaths)
                {
                    IntPtr hCur = LoadImageW(IntPtr.Zero, kv.Value, IMAGE_CURSOR, size, size, LR_LOADFROMFILE);
                    if (hCur != IntPtr.Zero && !SetSystemCursor(hCur, kv.Key)) DestroyCursor(hCur);
                }
            }
        }

        private void StartScaleAnimation(int targetSize)
        {
            if (_animTargetSize == targetSize && (_animTimer.Enabled || _currentSize == targetSize)) return;
            _animStartSize = _currentSize; _animTargetSize = targetSize; _animStep = 0;
            _animTimer.Start();
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            _animStep++;
            if (_animStep >= AppConfig.AnimSteps) { _animTimer.Stop(); ApplyCursorSize(_animTargetSize); return; }
            double t = (double)_animStep / AppConfig.AnimSteps;
            double ease = 1.0 - Math.Pow(1.0 - t, 3.0);
            ApplyCursorSize((int)Math.Round(_animStartSize + (_animTargetSize - _animStartSize) * ease));
        }

        private void TriggerEnlarge()
        {
            if (_isShakePaused) return;
            if (_config.AutoPauseFullscreen && FullscreenHelper.IsFullscreenAppActive()) { _shakeCount = 0; return; }
            if (_idleFadeEngine != null && _idleFadeEngine.IsFadedOrFading) _idleFadeEngine.RestoreImmediate();
            _previewHoldUntilTick = 0;
            StartScaleAnimation(_config.EnlargedSize);
            _lastMoveTick = Stopwatch.GetTimestamp();
            _resetTimer.Start();
        }

        private void TriggerPreview()
        {
            if (_idleFadeEngine != null && _idleFadeEngine.IsFadedOrFading) _idleFadeEngine.RestoreImmediate();
            long now = Stopwatch.GetTimestamp();
            _previewHoldUntilTick = now + (long)(Stopwatch.Frequency * (AppConfig.TestPreviewHoldMs / 1000.0));
            _lastMoveTick = now;
            StartScaleAnimation(_config.EnlargedSize);
            _resetTimer.Start();
        }

        private void ResetTimer_Tick(object sender, EventArgs e)
        {
            long now = Stopwatch.GetTimestamp();
            if (_previewHoldUntilTick > 0)
            {
                if (now >= _previewHoldUntilTick) { _previewHoldUntilTick = 0; _resetTimer.Stop(); StartScaleAnimation(_config.DefaultSize); }
                return;
            }
            double idleMs = (now - _lastMoveTick) * 1000.0 / Stopwatch.Frequency;
            if (idleMs >= 45.0 + _config.ResetDelayMs) { _resetTimer.Stop(); StartScaleAnimation(_config.DefaultSize); }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (_idleFadeEngine != null &&
                    (msg == WM_MOUSEMOVE || msg == WM_LBUTTONDOWN || msg == WM_RBUTTONDOWN ||
                     msg == WM_MBUTTONDOWN || msg == WM_MOUSEWHEEL || msg == WM_XBUTTONDOWN))
                {
                    _idleFadeEngine.NotifyActivity();
                }
            }
            if (nCode >= 0 && wParam == (IntPtr)WM_MOUSEMOVE)
            {
                MSLLHOOKSTRUCT hs = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                int x = hs.pt.x, y = hs.pt.y;
                if (_blurEngine != null && (_idleFadeEngine == null || !_idleFadeEngine.IsFadedOrSettling))
                    _blurEngine.PushMouseSample(x, y);
                if (_isShakePaused) return CallNextHookEx(_hookId, nCode, wParam, lParam);

                long now = Stopwatch.GetTimestamp();
                if (_lastX != -1)
                {
                    double dt = (now - _lastMoveTick) / (double)Stopwatch.Frequency;
                    int dx = x - _lastX;
                    if (dt > 0.15) { _shakeCount = 0; _lastDirX = 0; _strokeStartX = x; _strokeStartTick = now; }
                    else if (Math.Abs(dx) >= 2)
                    {
                        int dirX = dx > 0 ? 1 : -1;
                        if (_lastDirX == 0) { _lastDirX = dirX; _strokeStartX = _lastX; _strokeStartTick = _lastMoveTick; }
                        else if (dirX != _lastDirX)
                        {
                            int strokeDist = Math.Abs(_lastX - _strokeStartX);
                            double strokeTime = (_lastMoveTick - _strokeStartTick) / (double)Stopwatch.Frequency;
                            double velocity = strokeTime > 0.001 ? strokeDist / strokeTime : 0;
                            if (strokeDist >= _config.MinStrokePx && velocity >= _config.MinVelocityPxPerSec)
                            {
                                double elapsed = (now - _windowStartTick) / (double)Stopwatch.Frequency;
                                if (_shakeCount == 0 || elapsed > _config.TimeWindowSec) { _shakeCount = 1; _windowStartTick = now; }
                                else _shakeCount++;
                                if (_shakeCount >= _config.ShakeThreshold) { _shakeCount = 0; TriggerEnlarge(); }
                            }
                            else _shakeCount = 0;
                            _lastDirX = dirX; _strokeStartX = _lastX; _strokeStartTick = _lastMoveTick;
                        }
                    }
                }
                _lastX = x; _lastY = y; _lastMoveTick = now;
            }
            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        protected override void Dispose(bool disposing)
        {
            if (_showSettingsWait != null) { _showSettingsWait.Unregister(null); _showSettingsWait = null; }
            if (_showSettingsEvent != null) { _showSettingsEvent.Dispose(); _showSettingsEvent = null; }
            if (_hotkeyManager != null) { _hotkeyManager.Dispose(); _hotkeyManager = null; }
            if (_idleFadeEngine != null) { _idleFadeEngine.Dispose(); _idleFadeEngine = null; }
            if (_blurEngine != null) { _blurEngine.Dispose(); _blurEngine = null; }
            if (_resetTimer != null) { _resetTimer.Stop(); _resetTimer.Dispose(); _resetTimer = null; }
            if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); _animTimer = null; }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); _trayIcon = null; }
            if (_trayMenu != null) { _trayMenu.Dispose(); _trayMenu = null; }
            if (_iconShakeOnBlurOff != null) { _iconShakeOnBlurOff.Dispose(); _iconShakeOnBlurOff = null; }
            if (_iconShakeOnBlurOn != null) { _iconShakeOnBlurOn.Dispose(); _iconShakeOnBlurOn = null; }
            if (_iconShakeOffBlurOff != null) { _iconShakeOffBlurOff.Dispose(); _iconShakeOffBlurOff = null; }
            if (_iconShakeOffBlurOn != null) { _iconShakeOffBlurOn.Dispose(); _iconShakeOffBlurOn = null; }
            if (_hookId != IntPtr.Zero) { UnhookWindowsHookEx(_hookId); _hookId = IntPtr.Zero; }
            SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
            SetCursorsModifiedFlag(false);
            base.Dispose(disposing);
        }

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] private struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData, flags, time; public IntPtr dwExtraInfo; }

        private static IntPtr SetHook(LowLevelMouseProc proc)
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
                return SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)] private static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr LoadImageW(IntPtr hInst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool SetSystemCursor(IntPtr hcur, uint id);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool DestroyCursor(IntPtr hCursor);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool DestroyIcon(IntPtr hIcon);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);
    }

    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            try
            {
                if (!SetProcessDpiAwarenessContext(new IntPtr(-4)))
                    SetProcessDPIAware();
            }
            catch
            {
                try { SetProcessDPIAware(); } catch { }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool openSettings = false;
            bool cleanupStartup = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--settings", StringComparison.OrdinalIgnoreCase)) openSettings = true;
                else if (string.Equals(args[i], "--cleanup-startup", StringComparison.OrdinalIgnoreCase)) cleanupStartup = true;
            }

            if (cleanupStartup) AppConfig.DeleteStartupCopyWithRetry();
            else if (TryInstallToStartup()) return;

            bool createdNew;
            using (Mutex singleInstance = new Mutex(true, @"Local\ShakeCursor_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle showEvt = EventWaitHandle.OpenExisting(@"Local\ShakeCursor_ShowSettings_Event"))
                            showEvt.Set();
                    }
                    catch { }
                    return;
                }
                Application.Run(new ShakeCursorContext(openSettings));
            }
        }

        private static bool TryInstallToStartup()
        {
            try
            {
                if (AppConfig.IsRunningFromStartupFolder()) return false;
                string startupPath = AppConfig.StartupTargetPath;

                if (File.Exists(startupPath))
                {
                    Version currentVer, existingVer = null;
                    bool hasCurrent = Version.TryParse(AppInfo.Version, out currentVer);
                    bool hasExisting = false;
                    try
                    {
                        FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(startupPath);
                        string raw = !string.IsNullOrEmpty(fvi.ProductVersion) ? fvi.ProductVersion : fvi.FileVersion;
                        if (!string.IsNullOrEmpty(raw))
                        {
                            Match m = Regex.Match(raw.Trim(), @"^\d+(\.\d+){1,3}");
                            if (m.Success) hasExisting = Version.TryParse(m.Value, out existingVer);
                        }
                    }
                    catch { }

                    if (hasCurrent && (!hasExisting || currentVer > existingVer))
                    {
                        int currentPid = Process.GetCurrentProcess().Id;
                        Process[] procs = Process.GetProcessesByName("ShakeCursor");
                        for (int i = 0; i < procs.Length; i++)
                        {
                            try { if (procs[i].Id != currentPid) { procs[i].Kill(); procs[i].WaitForExit(2000); } }
                            catch { }
                            finally { procs[i].Dispose(); }
                        }
                        if (AppConfig.ReplaceStartupCopyWithRetry(Application.ExecutablePath))
                        {
                            Process.Start(startupPath);
                            return true;
                        }
                    }
                    return false;
                }

                if (MessageBox.Show("Install ShakeCursor into your Windows Startup folder?", "ShakeCursor - First-Time Setup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    File.Copy(Application.ExecutablePath, startupPath, true);
                    Process.Start(startupPath, "--settings");
                    return true;
                }
            }
            catch { }
            return false;
        }
    }
}