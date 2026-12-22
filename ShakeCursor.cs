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
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ShakeCursor")]
[assembly: AssemblyDescription("Lightweight macOS-style Shake-to-Locate cursor utility for Windows")]
[assembly: AssemblyProduct("ShakeCursor")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Aneek")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]

namespace ShakeCursor
{
    public static class AppInfo
    {
        public const string Version = "1.3.0";
        public const string RepoUrl = "https://github.com/Aneek1234/ShakeCursor";
        public const string LatestReleaseApiUrl = "https://api.github.com/repos/Aneek1234/ShakeCursor/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/Aneek1234/ShakeCursor/releases/latest";
    }

    public static class ThemeHelper
    {
        private const string PersonalizeKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const int DWMWA_USE_IMMUTABLE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMUTABLE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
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

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS pMarInset);

        public static bool ResolveDarkMode(string themeMode)
        {
            if (themeMode == "Dark") return true;
            if (themeMode == "Light") return false;
            return IsDarkMode();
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

        public static void ApplyWindowBackdrop(IntPtr handle, bool dark, bool extendFrame)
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

                int backdrop = DWMSBT_TRANSIENTWINDOW;
                DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));

                // Keep margins at 0 so GDI ClearType text stays crisp (no alpha pass-through/bolding)
                MARGINS m = new MARGINS { cxLeftWidth = 0, cxRightWidth = 0, cyTopHeight = 0, cyBottomHeight = 0 };
                DwmExtendFrameIntoClientArea(handle, ref m);
            }
            catch { }
        }

        public static Color GetBackColor(bool dark)
        {
            return dark ? Color.FromArgb(18, 19, 23) : Color.FromArgb(243, 244, 247);
        }

        public static Color GetSidebarColor(bool dark)
        {
            return dark ? Color.FromArgb(13, 14, 17) : Color.FromArgb(224, 228, 235);
        }

        public static Color GetCardColor(bool dark)
        {
            return dark ? Color.FromArgb(28, 30, 35) : Color.FromArgb(255, 255, 255);
        }

        public static Color GetCardBorderColor(bool dark)
        {
            return dark ? Color.FromArgb(46, 49, 57) : Color.FromArgb(212, 216, 224);
        }

        public static Color GetNavHoverColor(bool dark)
        {
            return dark ? Color.FromArgb(34, 36, 43) : Color.FromArgb(214, 219, 228);
        }

        public static Color GetNavActiveColor(bool dark)
        {
            return dark ? Color.FromArgb(42, 45, 54) : Color.FromArgb(202, 208, 219);
        }

        public static Color GetTextColor(bool dark)
        {
            return dark ? Color.FromArgb(242, 243, 245) : Color.FromArgb(24, 26, 30);
        }

        public static Color GetSubTextColor(bool dark)
        {
            return dark ? Color.FromArgb(158, 164, 174) : Color.FromArgb(90, 96, 106);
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

        public static Color GetButtonBackColor(bool dark)
        {
            return dark ? Color.FromArgb(44, 46, 53) : Color.FromArgb(255, 255, 255);
        }

        public static Color GetButtonHoverColor(bool dark)
        {
            return dark ? Color.FromArgb(56, 59, 68) : Color.FromArgb(242, 244, 248);
        }

        public static Color GetButtonBorderColor(bool dark)
        {
            return dark ? Color.FromArgb(70, 73, 82) : Color.FromArgb(202, 206, 214);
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
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(AppInfo.LatestReleaseApiUrl);
                req.Method = "GET";
                req.UserAgent = "ShakeCursor/" + AppInfo.Version;
                req.Accept = "application/vnd.github+json";
                req.Timeout = 6000;
                req.ReadWriteTimeout = 6000;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream))
                {
                    string json = reader.ReadToEnd();
                    Match tagMatch = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                    Match urlMatch = Regex.Match(json, "\"html_url\"\\s*:\\s*\"([^\"]+)\"");

                    if (tagMatch.Success)
                    {
                        string rawTag = tagMatch.Groups[1].Value.Trim();
                        string cleanTag = rawTag.TrimStart('v', 'V');
                        res.LatestVersion = cleanTag;
                        if (urlMatch.Success) res.ReleaseUrl = urlMatch.Groups[1].Value;

                        Version currentVer;
                        Version latestVer;
                        if (TryParseVersion(AppInfo.Version, out currentVer) &&
                            TryParseVersion(cleanTag, out latestVer))
                        {
                            res.UpdateAvailable = latestVer > currentVer;
                            res.Success = true;
                        }
                        else res.ErrorMessage = "Could not parse version tag: " + rawTag;
                    }
                    else res.ErrorMessage = "Could not find release tag in GitHub response.";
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
        public int MinStrokePx = 80;
        public int MinVelocityPxPerSec = 1200;
        public int ShakeThreshold = 4;
        public int TimeWindowMs = 550;
        public int ResetDelayMs = 500;
        public bool AutoCheckUpdates = true;
        public bool AutoPauseFullscreen = true;
        public bool CursorsModified = false;
        public string ThemeMode = "System";

        // Pointer Motion Blur (v1.3.0 defaults)
        public bool MotionBlurEnabled = false;
        public int BlurTrailOpacity = 50;
        public int BlurTrailMs = 25;
        public int BlurDrawSpeedCm = 20;
        public bool BlurHideWhenFast = true;
        public int BlurHideSpeedCm = 20;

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
            MinStrokePx = 80;
            MinVelocityPxPerSec = 1200;
            ShakeThreshold = 4;
            TimeWindowMs = 550;
            ResetDelayMs = 500;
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

        public void ResetDefaults()
        {
            ResetShakeDefaults();
            ResetBlurDefaults();
            AutoCheckUpdates = true;
            AutoPauseFullscreen = true;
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
                    "AutoCheckUpdates=" + (AutoCheckUpdates ? "1" : "0"),
                    "AutoPauseFullscreen=" + (AutoPauseFullscreen ? "1" : "0"),
                    "CursorsModified=" + (CursorsModified ? "1" : "0"),
                    "ThemeMode=" + ThemeMode,
                    "MotionBlurEnabled=" + (MotionBlurEnabled ? "1" : "0"),
                    "BlurTrailOpacity=" + BlurTrailOpacity,
                    "BlurTrailMs=" + BlurTrailMs,
                    "BlurDrawSpeedCm=" + BlurDrawSpeedCm,
                    "BlurHideWhenFast=" + (BlurHideWhenFast ? "1" : "0"),
                    "BlurHideSpeedCm=" + BlurHideSpeedCm
                };
                File.WriteAllLines(ConfigPath, lines);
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
                        if (val == "System" || val == "Light" || val == "Dark") ThemeMode = val;
                        continue;
                    }

                    int parsed;
                    if (!int.TryParse(val, out parsed)) continue;

                    if (key == "EnlargedSize") EnlargedSize = Clamp(parsed, 32, 128);
                    else if (key == "MinStrokePx") MinStrokePx = Clamp(parsed, 30, 800);
                    else if (key == "MinVelocityPxPerSec") MinVelocityPxPerSec = Clamp(parsed, 400, 2500);
                    else if (key == "ShakeThreshold") ShakeThreshold = Clamp(parsed, 2, 8);
                    else if (key == "TimeWindowMs") TimeWindowMs = Clamp(parsed, 100, 1500);
                    else if (key == "ResetDelayMs") ResetDelayMs = Clamp(parsed, 0, 3000);
                    else if (key == "AutoCheckUpdates") AutoCheckUpdates = parsed != 0;
                    else if (key == "AutoPauseFullscreen") AutoPauseFullscreen = parsed != 0;
                    else if (key == "CursorsModified") CursorsModified = parsed != 0;
                    else if (key == "MotionBlurEnabled") MotionBlurEnabled = parsed != 0;
                    else if (key == "BlurTrailOpacity") BlurTrailOpacity = Clamp(parsed, 1, 100);
                    else if (key == "BlurTrailMs") BlurTrailMs = Clamp(parsed, 10, 150);
                    else if (key == "BlurDrawSpeedCm") BlurDrawSpeedCm = Clamp(parsed, 0, 50);
                    else if (key == "BlurHideWhenFast") BlurHideWhenFast = parsed != 0;
                    else if (key == "BlurHideSpeedCm") BlurHideSpeedCm = Clamp(parsed, 20, 300);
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
            Cursor = Cursors.Hand;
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

        protected override void OnClick(EventArgs e) { base.OnClick(e); Checked = !Checked; }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            int radius = rect.Height / 2;

            Color offFill = _darkMode ? Color.FromArgb(44, 46, 52) : Color.FromArgb(245, 246, 248);
            Color onFill = ThemeHelper.GetAccentColor(_darkMode);
            if (_hovered) onFill = ControlPaint.Light(onFill, 0.10f);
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

            // Subtle horizontal stretch while gliding mid-animation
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
            Cursor = Cursors.Hand;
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
                fill = _pressed ? Color.FromArgb(0, 84, 160) : (_hovered ? Color.FromArgb(20, 120, 210) : Color.FromArgb(0, 103, 192));
                border = fill;
                fg = Color.White;
            }
            else
            {
                fill = _pressed ? ThemeHelper.GetNavHoverColor(DarkMode) : (_hovered ? ThemeHelper.GetButtonHoverColor(DarkMode) : ThemeHelper.GetButtonBackColor(DarkMode));
                border = ThemeHelper.GetButtonBorderColor(DarkMode);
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
        public bool IsActive = false;
        public bool Compact = false;
        public string IconGlyph = "";
        public string LabelText = "";
        private bool _hovered = false;

        public FluentNavButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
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
                using (SolidBrush br = new SolidBrush(ThemeHelper.GetNavHoverColor(DarkMode)))
                    g.FillPath(br, path);
            }

            Color fg = ThemeHelper.GetTextColor(DarkMode);
            if (Compact || Width < 80)
            {
                TextRenderer.DrawText(g, IconGlyph, Font, rect, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            else
            {
                Rectangle iconRect = new Rectangle(12, 0, 24, Height);
                Rectangle textRect = new Rectangle(40, 0, Width - 44, Height);
                TextRenderer.DrawText(g, IconGlyph, Font, iconRect, fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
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
            Cursor = Cursors.Hand;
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

            Color trackBg = DarkMode ? Color.FromArgb(88, 92, 102) : Color.FromArgb(196, 200, 208);
            Color accent = ThemeHelper.GetAccentColor(DarkMode);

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
            Color outerFill = DarkMode ? Color.FromArgb(62, 64, 72) : Color.White;
            Color outerBorder = DarkMode ? Color.FromArgb(95, 98, 108) : Color.FromArgb(186, 190, 198);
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
            Cursor = Cursors.Hand;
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

            Color fill = _hovered ? ThemeHelper.GetButtonHoverColor(DarkMode) : ThemeHelper.GetButtonBackColor(DarkMode);
            Color border = ThemeHelper.GetButtonBorderColor(DarkMode);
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
                BackColor = ThemeHelper.GetCardColor(owner.DarkMode);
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
        public bool IsClickable = false;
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
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = _hovered ? ThemeHelper.GetNavHoverColor(DarkMode) : ThemeHelper.GetCardColor(DarkMode);
            Color border = ThemeHelper.GetCardBorderColor(DarkMode);

            using (GraphicsPath path = ThemeHelper.CreateRoundedRect(rect, CornerRadius))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, path);
                using (Pen pen = new Pen(border, 1f)) g.DrawPath(pen, path);
            }
        }
    }

    // Bright orange "Experimental" pill badge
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

    // Inline Fluent Update Status Widget (green check + Up to date + Last checked timestamp)
    public class UpdateStatusControl : Control
    {
        public bool DarkMode = true;
        public int State = 0; // 0 = ready/up-to-date, 1 = checking, 2 = update available, 3 = error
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

            Color circleColor = Color.FromArgb(108, 203, 95); // green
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

    // Standalone Pointer Afterimage Motion Blur engine (supports live enlarged cursor size & pumps messages)
    public class MotionBlurEngine : IDisposable
    {
        private AppConfig _config;
        private Thread _worker;
        private volatile bool _stop = false;
        private volatile bool _paused = false;
        private volatile int _liveCursorSize = 32;

        private const int MAX_SAMPLES = 512;
        private const int MAX_COPIES = 90;
        private const double COVER_PX = 10.0;
        private const int HOLD_MS = 10;
        private const int SHOW_WINDOW_MS = 12;

        private struct Sample { public int x, y; public long t; }
        private struct CopyItem { public int x, y; public float a; }

        private class Sprite
        {
            public IntPtr Handle;
            public int W, H, Hx, Hy;
            public int[] Px;
            public int[] SpanStart;
            public int[] SpanEnd;
        }

        private readonly object _histLock = new object();
        private Sample[] _hist = new Sample[MAX_SAMPLES];
        private int _histN = 0;
        private long _lastHookMoveMs = 0;
        private AutoResetEvent _wakeEvent = new AutoResetEvent(false);

        private List<Sprite> _sprites = new List<Sprite>();
        private Sprite _lastSprite = null;

        private BlurOverlayForm _overlayForm = null;
        private IntPtr _overlayHwnd = IntPtr.Zero;
        private IntPtr _memDc = IntPtr.Zero;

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
        private IntPtr _dib = IntPtr.Zero;
        private IntPtr _dibOld = IntPtr.Zero;
        private IntPtr _dibBits = IntPtr.Zero;
        private int _canvasW = 0, _canvasH = 0;
        private int[] _scratch = null;
        private bool _shown = false;
        private RECT _winRect;
        private bool _winPlaced = false;

        private bool _blankActive = false;
        private long _lastFastMs = 0;
        private bool _hideWanted = false;
        private double _pxPerCm = 38.0;
        private int _baseCursorSize = 32;
        private int _frameGapMs = 6;

        private static readonly uint[] HideIds = new uint[] {
            32512, 32513, 32515, 32516, 32642, 32643, 32644,
            32645, 32646, 32648, 32649, 32651, 32671, 32672
        };

        private WndProcDelegate _wndProc;
        private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
        private const string OverlayClassName = "ShakeCursorMotionBlurOverlay";

        public MotionBlurEngine(AppConfig config)
        {
            _config = config;
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            if (paused) RestoreIfBlank();
            _wakeEvent.Set();
        }

        public void SetLiveCursorSize(int size)
        {
            _liveCursorSize = size > 0 ? size : 32;
        }

        public void PushMouseSample(int x, int y)
        {
            if (!_config.MotionBlurEnabled || _paused) return;
            long now = NowMs();
            lock (_histLock)
            {
                if (_histN > 0 && _hist[_histN - 1].x == x && _hist[_histN - 1].y == y) return;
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
            if (_worker != null) return;
            _stop = false;
            _worker = new Thread(RunLoop);
            _worker.SetApartmentState(ApartmentState.STA);
            _worker.IsBackground = true;
            _worker.Priority = ThreadPriority.AboveNormal;
            _worker.Start();
        }

        public void Stop()
        {
            _stop = true;
            _wakeEvent.Set();
            if (_worker != null)
            {
                _worker.Join(1000);
                _worker = null;
            }
            RestoreIfBlank();
        }

        public void Dispose()
        {
            Stop();
            if (_wakeEvent != null) { _wakeEvent.Dispose(); _wakeEvent = null; }
        }

        private void RestoreIfBlank()
        {
            if (_blankActive)
            {
                SystemParametersInfoW(0x0057, 0, IntPtr.Zero, 0);
                _blankActive = false;
                _config.CursorsModified = false;
                _config.Save();
            }
        }

        private static long NowMs()
        {
            return Stopwatch.GetTimestamp() * 1000L / Stopwatch.Frequency;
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

        private void RunLoop()
        {
            _overlayForm = new BlurOverlayForm();
            _overlayHwnd = _overlayForm.Handle;
            IntPtr initScreenDc = GetDC(IntPtr.Zero);
            _memDc = CreateCompatibleDC(initScreenDc);
            ReleaseDC(IntPtr.Zero, initScreenDc);

            Sample[] localPts = new Sample[MAX_SAMPLES];
            long lastFrameMs = 0;
            bool trimmed = true;
            bool timerHigh = false;
            long lastMonCheckMs = -10000;
            long drawFastSince = -1;
            bool fastEnough = false;

            while (!_stop)
            {
                PumpOverlayMessages();

                if (!_config.MotionBlurEnabled || _paused || (_config.AutoPauseFullscreen && FullscreenHelper.IsFullscreenAppActive()))
                {
                    if (_shown) HideOverlay();
                    RestoreIfBlank();
                    lock (_histLock) { _histN = 0; }
                    if (timerHigh) { timeEndPeriod(1); timerHigh = false; }
                    if (!trimmed) { ReleaseCanvas(); trimmed = true; }
                    _wakeEvent.WaitOne(200);
                    continue;
                }

                long now = NowMs();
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
                    if (np > 0) Array.Copy(_hist, 0, localPts, 0, np);
                    lastMoveMs = _lastHookMoveMs;
                }

                if (np < 2 || now - lastMoveMs > trailMs + 40)
                {
                    if (_shown) HideOverlay();
                    RestoreIfBlank();
                    fastEnough = false;
                    drawFastSince = -1;
                    if (timerHigh) { timeEndPeriod(1); timerHigh = false; }
                    if (!trimmed && now - lastMoveMs > 1500)
                    {
                        ReleaseCanvas();
                        trimmed = true;
                    }
                    _wakeEvent.WaitOne(trimmed ? 500 : 100);
                    continue;
                }

                CURSORINFO ci = new CURSORINFO();
                ci.cbSize = Marshal.SizeOf(ci);
                bool showing = GetCursorInfo(ref ci) && (ci.flags & 1) != 0;
                if (!showing)
                {
                    if (_shown) HideOverlay();
                    RestoreIfBlank();
                    _wakeEvent.WaitOne(30);
                    continue;
                }

                if (now - lastMonCheckMs >= 1000)
                {
                    lastMonCheckMs = now;
                    UpdateMonitorMetrics();
                }

                long dt = localPts[np - 1].t - localPts[0].t;
                int j = np - 1;
                while (j > 0 && now - localPts[j - 1].t <= SHOW_WINDOW_MS) j--;
                double path = 0, recentPath = 0;
                for (int i = 1; i < np; i++)
                {
                    double dx = localPts[i].x - localPts[i - 1].x;
                    double dy = localPts[i].y - localPts[i - 1].y;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    path += d;
                    if (i > j) recentPath += d;
                }

                double speed = dt >= 4 ? path * 1000.0 / dt : 0;
                double drawAt = _config.BlurDrawSpeedCm * _pxPerCm * (fastEnough ? 0.5 : 1.0);
                bool wantDraw = (_config.BlurDrawSpeedCm == 0 || (dt >= 4 && speed >= drawAt));
                if (wantDraw == fastEnough || _config.BlurDrawSpeedCm == 0)
                {
                    drawFastSince = -1;
                    fastEnough = wantDraw;
                }
                else if (drawFastSince < 0) drawFastSince = now;
                else if (now - drawFastSince >= 14) { drawFastSince = -1; fastEnough = wantDraw; }

                if (!_config.BlurHideWhenFast) _hideWanted = false;
                else if (dt >= 8)
                {
                    double hideSpeed = _config.BlurHideSpeedCm * _pxPerCm;
                    long recentDt = now - localPts[j].t;
                    double recent = recentDt >= 4 ? recentPath * 1000.0 / recentDt : speed;
                    if (speed > hideSpeed) { _hideWanted = true; _lastFastMs = now; }
                    else if (_hideWanted && recent < hideSpeed * 0.5 && now - _lastFastMs > HOLD_MS) _hideWanted = false;
                }
                if (_hideWanted && now - lastMoveMs > HOLD_MS + SHOW_WINDOW_MS) _hideWanted = false;

                if (_hideWanted && !_blankActive && _lastSprite != null) ApplyBlankCursors();
                else if (!_hideWanted && _blankActive) RestoreIfBlank();

                bool shouldDraw = fastEnough || _hideWanted;
                if (shouldDraw)
                {
                    if (!timerHigh) { timeBeginPeriod(1); timerHigh = true; }
                    if (now - lastFrameMs >= _frameGapMs)
                    {
                        int targetSize = Math.Max(_baseCursorSize, _liveCursorSize);
                        Sprite sp = _blankActive ? _lastSprite : GetSprite(ci.hCursor, targetSize);
                        if (sp != null)
                        {
                            _lastSprite = sp;
                            if (RenderFrame(sp, localPts, np, now, path))
                            {
                                lastFrameMs = now;
                                trimmed = false;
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
            RestoreIfBlank();
            ReleaseCanvas();
            if (_memDc != IntPtr.Zero) { DeleteDC(_memDc); _memDc = IntPtr.Zero; }
            if (_overlayForm != null) { _overlayForm.Dispose(); _overlayForm = null; _overlayHwnd = IntPtr.Zero; }
        }

        private void ApplyBlankCursors()
        {
            byte[] andMask = new byte[128];
            byte[] xorMask = new byte[128];
            for (int i = 0; i < 128; i++) andMask[i] = 0xFF;

            _blankActive = true;
            _config.CursorsModified = true;
            _config.Save();
            for (int i = 0; i < HideIds.Length; i++)
            {
                IntPtr c = CreateCursor(IntPtr.Zero, 0, 0, 32, 32, andMask, xorMask);
                if (c != IntPtr.Zero && !SetSystemCursor(c, HideIds[i])) DestroyCursor(c);
            }
        }

        private void UpdateMonitorMetrics()
        {
            int size = 32;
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
                            if (s >= 32 && s <= 256) size = s;
                        }
                    }
                }
            }
            catch { }
            _baseCursorSize = size;
            _frameGapMs = 6;
            _pxPerCm = 38.0;
        }

        private Sprite GetSprite(IntPtr hCursor, int size)
        {
            int clamped = Math.Min(Math.Max(size, 16), 128);
            for (int i = 0; i < _sprites.Count; i++)
            {
                if (_sprites[i].Handle == hCursor && _sprites[i].W == clamped) return _sprites[i];
            }
            Sprite sp = GrabSprite(hCursor, clamped);
            if (sp != null)
            {
                if (_sprites.Count >= 24) _sprites.Clear();
                _sprites.Add(sp);
            }
            return sp;
        }

        private Sprite GrabSprite(IntPtr hCursor, int size)
        {
            ICONINFO ii = new ICONINFO();
            if (!GetIconInfo(hCursor, out ii)) return null;
            if (ii.hbmColor != IntPtr.Zero) DeleteObject(ii.hbmColor);
            if (ii.hbmMask != IntPtr.Zero) DeleteObject(ii.hbmMask);

            int w = size, h = size, n = w * h;

            BITMAPINFO bi = new BITMAPINFO();
            bi.bmiHeader.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
            bi.bmiHeader.biWidth = w;
            bi.bmiHeader.biHeight = -h;
            bi.bmiHeader.biPlanes = 1;
            bi.bmiHeader.biBitCount = 32;
            bi.bmiHeader.biCompression = 0;

            IntPtr bits;
            IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
            IntPtr dib = CreateDIBSection(dc, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero) { if (dc != IntPtr.Zero) DeleteDC(dc); return null; }

            IntPtr old = SelectObject(dc, dib);
            int[] onBlack = new int[n];
            int[] onWhite = new int[n];

            Marshal.Copy(onBlack, 0, bits, n);
            DrawIconEx(dc, 0, 0, hCursor, w, h, 0, IntPtr.Zero, 3);
            Marshal.Copy(bits, onBlack, 0, n);

            for (int i = 0; i < n; i++) onWhite[i] = unchecked((int)0xFFFFFFFF);
            Marshal.Copy(onWhite, 0, bits, n);
            DrawIconEx(dc, 0, 0, hCursor, w, h, 0, IntPtr.Zero, 3);
            Marshal.Copy(bits, onWhite, 0, n);

            SelectObject(dc, old);
            DeleteObject(dib);
            DeleteDC(dc);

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

            int[] start = new int[h], end = new int[h];
            for (int y = 0; y < h; y++)
            {
                int a = 0, b = w, row = y * w;
                while (a < w && px[row + a] == 0) a++;
                while (b > a && px[row + b - 1] == 0) b--;
                start[y] = a; end[y] = b;
            }

            return new Sprite { Handle = hCursor, W = w, H = h, Hx = ii.xHotspot, Hy = ii.yHotspot, Px = px, SpanStart = start, SpanEnd = end };
        }

        private bool RenderFrame(Sprite sp, Sample[] pts, int np, long now, double totalPath)
        {
            Sample last = pts[np - 1];
            int sw = sp.W, sh = sp.H, hx = sp.Hx, hy = sp.Hy;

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

            List<CopyItem> copies = new List<CopyItem>(96);
            for (int i = 1; i < np && copies.Count < 200; i++)
            {
                Sample a = pts[i - 1], b = pts[i];
                double dx = b.x - a.x, dy = b.y - a.y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 0.5) continue;
                int k = (int)(d / step);
                if (k < 1) k = 1;
                for (int c = 0; c < k && copies.Count < 200; c++)
                {
                    double t = (double)c / k;
                    double age = (now - (a.t + (b.t - a.t) * t)) / trail;
                    if (age >= 1.0) continue;
                    double life = 1.0 - age * age;
                    double target = peak * life;
                    double overlap = cover / step;
                    double alpha = overlap > 1.0 ? 1.0 - Math.Pow(1.0 - target, 1.0 / overlap) : target;
                    if (alpha * 255.0 < 0.5) continue;
                    copies.Add(new CopyItem
                    {
                        x = (int)Math.Round(a.x + dx * t) - hx - minX,
                        y = (int)Math.Round(a.y + dy * t) - hy - minY,
                        a = alpha > 1.0 ? 1.0f : (float)alpha
                    });
                }
            }
            if (copies.Count == 0) return false;

            bool needPlace = !_winPlaced || _dib == IntPtr.Zero ||
                             minX < _winRect.Left || minY < _winRect.Top ||
                             maxX > _winRect.Right || maxY > _winRect.Bottom;

            if (needPlace)
            {
                int pad = 160;
                int wx = Math.Min(minX, last.x - pad);
                int wy = Math.Min(minY, last.y - pad);
                int wr = Math.Max(maxX, last.x + pad);
                int wb = Math.Max(maxY, last.y + pad);
                _winRect = new RECT { Left = wx, Top = wy, Right = wr, Bottom = wb };
                EnsureCanvas(wr - wx, wb - wy);
                if (_dib == IntPtr.Zero) return false;
                _winPlaced = true;
            }

            int winW = _winRect.Right - _winRect.Left;
            int winH = _winRect.Bottom - _winRect.Top;
            Array.Clear(_scratch, 0, _canvasW * _canvasH);

            int baseOx = minX - _winRect.Left;
            int baseOy = minY - _winRect.Top;

            for (int i = 0; i < copies.Count; i++)
            {
                int a = (int)(copies[i].a * 255f + 0.5f);
                if (a <= 0) continue;
                int ox = baseOx + copies[i].x;
                int oy = baseOy + copies[i].y;
                if (ox < 0 || oy < 0 || ox + sw > winW || oy + sh > winH) continue;
                BlendSprite(sp, a, ox, oy);
            }

            Marshal.Copy(_scratch, 0, _dibBits, _canvasW * _canvasH);
            GdiFlush();

            POINT dst = new POINT { x = _winRect.Left, y = _winRect.Top };
            POINT src = new POINT { x = 0, y = 0 };
            SIZE size = new SIZE { cx = winW, cy = winH };
            BLENDFUNCTION bf = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };

            IntPtr screenDc = GetDC(IntPtr.Zero);
            bool ok = UpdateLayeredWindow(_overlayHwnd, screenDc, ref dst, ref size, _memDc, ref src, 0, ref bf, 2);
            ReleaseDC(IntPtr.Zero, screenDc);
            if (!ok)
            {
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

        private void BlendSprite(Sprite sp, int alpha, int ox, int oy)
        {
            uint k = (uint)alpha + 1;
            int sw = sp.W;
            for (int y = 0; y < sp.H; y++)
            {
                int dstRow = (oy + y) * _canvasW + ox;
                int srcRow = y * sw;
                int sx = sp.SpanStart[y], ex = sp.SpanEnd[y];
                for (int x = sx; x < ex; x++)
                {
                    uint s = (uint)sp.Px[srcRow + x];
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
        }

        private void ReleaseCanvas()
        {
            HideOverlay();
            if (_dib != IntPtr.Zero)
            {
                SelectObject(_memDc, _dibOld);
                DeleteObject(_dib);
                _dib = IntPtr.Zero;
            }
            _canvasW = 0; _canvasH = 0;
            _scratch = null;
            _winPlaced = false;
        }

        private void HideOverlay()
        {
            if (_overlayHwnd != IntPtr.Zero && _shown)
            {
                ShowWindow(_overlayHwnd, 0); // SW_HIDE synchronous
                _shown = false;
            }
        }

        private static IntPtr DefaultWndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            return DefWindowProcW(hWnd, msg, wParam, lParam);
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
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct WNDCLASS { public uint style; public IntPtr lpfnWndProc; public int cbClsExtra, cbWndExtra; public IntPtr hInstance, hIcon, hCursor, hbrBackground; public string lpszMenuName, lpszClassName; }

        [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint uPeriod);
        [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint uPeriod);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool PeekMessageW(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);
        [DllImport("user32.dll")] private static extern bool TranslateMessage(ref MSG lpMsg);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr DispatchMessageW(ref MSG lpMsg);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("user32.dll")] private static extern bool GetCursorInfo(ref CURSORINFO pci);
        [DllImport("user32.dll")] private static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO piconinfo);
        [DllImport("user32.dll")] private static extern bool DrawIconEx(IntPtr hdc, int xLeft, int yTop, IntPtr hIcon, int cxWidth, int cyHeight, int istepIfAniCur, IntPtr hbrFlickerFreeDraw, int diFlags);
        [DllImport("user32.dll")] private static extern IntPtr CreateCursor(IntPtr hInst, int xHotSpot, int yHotSpot, int nWidth, int nHeight, byte[] pvANDPlane, byte[] pvXORPlane);
        [DllImport("user32.dll")] private static extern bool SetSystemCursor(IntPtr hcur, uint id);
        [DllImport("user32.dll")] private static extern bool DestroyCursor(IntPtr hCursor);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern ushort RegisterClassW(ref WNDCLASS lpWndClass);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool UnregisterClassW(string lpClassName, IntPtr hInstance);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr CreateWindowExW(uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle, int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);
        [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint iUsage, out IntPtr ppvBits, IntPtr hSection, uint dwOffset);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);
        [DllImport("gdi32.dll")] private static extern bool GdiFlush();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string lpModuleName);
    }

    public class SettingsForm : Form
    {
        private AppConfig _config;
        private Action _onPreview;
        private Action _onTogglePause;
        private Func<bool> _isPausedGetter;

        private ToolTip _toolTip;
        private bool _darkMode;
        private System.Windows.Forms.Timer _saveTimer;
        private bool _hasPendingSave = false;
        private bool _isSyncing = false;
        private bool _navExpanded = true;
        private string _activePage = "Home";

        // Smooth animations (sidebar collapse & page slide-in)
        private System.Windows.Forms.Timer _navAnimTimer;
        private int _navStartW = 216, _navTargetW = 216;
        private long _navStartTick = 0;

        private System.Windows.Forms.Timer _pageAnimTimer;
        private long _pageAnimStartTick = 0;
        private Panel _animatingPage = null;
        private int _navPillStartY = 58, _navPillTargetY = 58, _navPillCurrentY = 58;

        private SidebarPanel _sidebar;

        private class SidebarPanel : Panel
        {
            public SidebarPanel()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            }
        }
        private FluentNavButton _btnToggleNav;
        private Dictionary<string, FluentNavButton> _navButtons = new Dictionary<string, FluentNavButton>();
        private Panel _contentHost;
        private Panel _centerShell;
        private Dictionary<string, Panel> _pages = new Dictionary<string, Panel>();
        private Label _lblPageTitle;
        private PillBadge _pageBadge;

        private UpdateStatusControl _homeUpdateStatus;
        private UpdateStatusControl _settingsUpdateStatus;
        private Label _lblHomeShakeStatus, _lblHomeBlurStatus, _lblHomeFsStatus;
        private FluentButton _btnHomeCheck, _btnCheckUpdate, _btnReset, _btnPreview, _btnPause, _btnHide;

        private ToggleSwitch _tglShakeEnabled;
        private FluentSlider _trkSize, _trkDistance, _trkVelocity, _trkReversals, _trkWindow, _trkDelay;
        private Label _valSize, _valDistance, _valVelocity, _valReversals, _valWindow, _valDelay;

        private ToggleSwitch _tglBlurEnabled, _tglBlurHideFast;
        private FluentSlider _trkBlurOpacity, _trkBlurTrailMs, _trkBlurDrawSpeed, _trkBlurHideSpeed;
        private Label _valBlurOpacity, _valBlurTrailMs, _valBlurDrawSpeed, _valBlurHideSpeed;

        private ToggleSwitch _tglAutoPauseFs, _tglAutoUpdate;
        private FluentDropdown _cmbTheme;

        private List<FluentCard> _cards = new List<FluentCard>();
        private List<FluentCard> _dashLeftCards = new List<FluentCard>();
        private List<FluentCard> _dashRightCards = new List<FluentCard>();
        private List<Label> _titleLabels = new List<Label>();
        private List<Label> _valueLabels = new List<Label>();
        private List<Label> _descLabels = new List<Label>();
        private List<FluentSlider> _sliders = new List<FluentSlider>();
        private List<ToggleSwitch> _toggles = new List<ToggleSwitch>();
        private List<FluentButton> _buttons = new List<FluentButton>();
        private List<PillBadge> _badges = new List<PillBadge>();

        private static bool _hasShownEightShakePrompt = false;

        public SettingsForm(AppConfig config, Action onPreview, Action onTogglePause, Func<bool> isPausedGetter)
        {
            _config = config;
            _onPreview = onPreview;
            _onTogglePause = onTogglePause;
            _isPausedGetter = isPausedGetter;
            _darkMode = ThemeHelper.ResolveDarkMode(_config.ThemeMode);

            _saveTimer = new System.Windows.Forms.Timer { Interval = 350 };
            _saveTimer.Tick += delegate { FlushPendingSave(); };

            _navAnimTimer = new System.Windows.Forms.Timer { Interval = 12 };
            _navAnimTimer.Tick += OnNavAnimTick;

            _pageAnimTimer = new System.Windows.Forms.Timer { Interval = 12 };
            _pageAnimTimer.Tick += OnPageAnimTick;

            Text = "ShakeCursor v" + AppInfo.Version + " - Settings";
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(800, 580);
            ClientSize = new Size(920, 650);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            DoubleBuffered = true;

            _toolTip = new ToolTip { InitialDelay = 300, ReshowDelay = 150, AutoPopDelay = 10000, ShowAlways = true };

            BuildLayout();
            SyncFromConfig();
            RefreshPauseState();
            ApplyTheme();
            SwitchPage("Home");
            LayoutCenterShell();

            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemeHelper.ApplyWindowBackdrop(Handle, _darkMode, _darkMode);
        }

        private void BuildLayout()
        {
            _sidebar = new SidebarPanel { Dock = DockStyle.Left, Width = 216 };
            _sidebar.Paint += OnSidebarPaint;
            Controls.Add(_sidebar);

            _btnToggleNav = new FluentNavButton { IconGlyph = "\u2630", LabelText = "", Compact = true, Location = new Point(8, 10), Size = new Size(40, 34) };
            _btnToggleNav.Click += delegate { ToggleNav(); };
            _sidebar.Controls.Add(_btnToggleNav);

            string[] navKeys = new string[] { "Home", "Shake", "Effects", "Settings" };
            string[] navIcons = new string[] { "\u2302", "\u2316", "\u2728", "\u2699" };
            string[] navLabels = new string[] { "Home", "Shake Detection", "Pointer Motion Blur", "Settings" };
            int ny = 58;
            for (int i = 0; i < navKeys.Length; i++)
            {
                string key = navKeys[i];
                FluentNavButton b = new FluentNavButton
                {
                    IconGlyph = navIcons[i],
                    LabelText = navLabels[i],
                    Location = new Point(8, ny),
                    Size = new Size(200, 36)
                };
                b.Click += delegate { SwitchPage(key); };
                _navButtons[key] = b;
                _sidebar.Controls.Add(b);
                ny += 42;
            }

            FluentNavButton btnAboutNav = new FluentNavButton { IconGlyph = "\u24D8", LabelText = "About", Dock = DockStyle.Bottom, Height = 42 };
            btnAboutNav.Click += delegate { SwitchPage("About"); };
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

            _lblPageTitle = new Label { Font = new Font("Segoe UI", 18F, FontStyle.Bold), Location = new Point(0, 4), AutoSize = true };
            header.Controls.Add(_lblPageTitle);

            _pageBadge = new PillBadge("Experimental") { Location = new Point(250, 12), Visible = false };
            header.Controls.Add(_pageBadge);
            _badges.Add(_pageBadge);

            Panel footer = new Panel { Dock = DockStyle.Bottom, Height = 48 };
            _centerShell.Controls.Add(footer);

            _btnReset = CreateButton("Reset Defaults", 0, 8, 118, 32, false);
            _btnReset.Click += OnResetClick;
            footer.Controls.Add(_btnReset);

            _btnPreview = CreateButton("Test Size", 126, 8, 92, 32, false);
            _btnPreview.Click += delegate { if (_onPreview != null) _onPreview(); };
            footer.Controls.Add(_btnPreview);

            _btnPause = CreateButton("Pause", 226, 8, 92, 32, false);
            _btnPause.Click += delegate { if (_onTogglePause != null) _onTogglePause(); RefreshPauseState(); };
            footer.Controls.Add(_btnPause);

            _btnHide = CreateButton("Hide to Tray", footer.Width - 124, 8, 124, 32, true);
            _btnHide.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnHide.Click += delegate { FlushPendingSave(); Hide(); };
            footer.Controls.Add(_btnHide);

            BuildHomePage();
            BuildShakePage();
            BuildEffectsPage();
            BuildSettingsPage();
            BuildAboutPage();
        }

        private void LayoutCenterShell()
        {
            if (_contentHost == null || _centerShell == null) return;
            int availW = _contentHost.ClientSize.Width;
            int availH = _contentHost.ClientSize.Height;
            int maxW = 860;
            int padX = 28;
            int shellW = Math.Min(maxW, Math.Max(540, availW - padX * 2));
            int shellX = Math.Max(padX, (availW - shellW) / 2);

            _centerShell.Bounds = new Rectangle(shellX, 16, shellW, Math.Max(400, availH - 32));

            int cardW = shellW - 22;
            foreach (FluentCard c in _cards)
            {
                if (_dashLeftCards.Contains(c) || _dashRightCards.Contains(c)) continue;
                c.Width = cardW;
            }

            int halfW = (cardW - 14) / 2;
            for (int i = 0; i < _dashLeftCards.Count; i++) _dashLeftCards[i].Width = halfW;
            for (int i = 0; i < _dashRightCards.Count; i++)
            {
                _dashRightCards[i].Left = halfW + 14;
                _dashRightCards[i].Width = cardW - halfW - 14;
            }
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
            _navTargetW = _navExpanded ? 216 : 56;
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
            bool compact = newW < 100;
            foreach (KeyValuePair<string, FluentNavButton> kv in _navButtons)
            {
                kv.Value.Compact = compact;
                if (kv.Value.Dock == DockStyle.None) kv.Value.Width = Math.Max(40, newW - 16);
                kv.Value.Invalidate();
            }
            LayoutCenterShell();
        }

        private Panel CreatePageContainer()
        {
            Panel p = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Visible = false };
            _centerShell.Controls.Add(p);
            p.BringToFront();
            return p;
        }

        private void SwitchPage(string page)
        {
            _activePage = page;
            foreach (KeyValuePair<string, Panel> kv in _pages) kv.Value.Visible = (kv.Key == page);

            if (page == "Home") _lblPageTitle.Text = "ShakeCursor Settings  v" + AppInfo.Version;
            else if (page == "Shake") _lblPageTitle.Text = "Shake Detection";
            else if (page == "Effects") _lblPageTitle.Text = "Pointer Motion Blur";
            else if (page == "Settings") _lblPageTitle.Text = "Settings";
            else if (page == "About") _lblPageTitle.Text = "About";

            _pageBadge.Visible = (page == "Effects");
            if (_pageBadge.Visible) _pageBadge.Location = new Point(_lblPageTitle.Right + 12, 12);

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
                _animatingPage.Padding = new Padding(0, 16, 0, 0);
                _pageAnimStartTick = Stopwatch.GetTimestamp();
                _pageAnimTimer.Start();
            }
            UpdateHomeSummaries();
        }

        private void OnSidebarPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = Math.Max(40, _sidebar.Width - 16);
            Rectangle bgRect = new Rectangle(8, _navPillCurrentY, w, 36);
            using (GraphicsPath bp = ThemeHelper.CreateRoundedRect(bgRect, 6))
            using (SolidBrush br = new SolidBrush(ThemeHelper.GetNavActiveColor(_darkMode)))
                g.FillPath(br, bp);

            Rectangle pill = new Rectangle(10, _navPillCurrentY + 10, 3, 16);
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
                _animatingPage.Padding = new Padding(0);
                _navPillCurrentY = _navPillTargetY;
                _sidebar.Invalidate();
                _pageAnimTimer.Stop();
            }
            else
            {
                double ease = 1.0 - Math.Pow(1.0 - t, 3.0);
                int padTop = (int)Math.Round(16.0 * (1.0 - ease));
                _animatingPage.Padding = new Padding(0, padTop, 0, 0);
                _navPillCurrentY = _navPillStartY + (int)Math.Round((_navPillTargetY - _navPillStartY) * ease);
                _sidebar.Invalidate();
            }
        }

        private void BuildHomePage()
        {
            Panel p = CreatePageContainer();
            _pages["Home"] = p;

            FluentCard updateCard = AddCard(p, 0, 580, 74);
            _homeUpdateStatus = new UpdateStatusControl { Location = new Point(16, 15), Size = new Size(400, 44) };
            updateCard.Controls.Add(_homeUpdateStatus);

            _btnHomeCheck = CreateButton("Check Updates", 446, 22, 116, 30, false);
            _btnHomeCheck.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnHomeCheck.Click += OnCheckUpdateClick;
            updateCard.Controls.Add(_btnHomeCheck);

            AddDashboardCard(p, "\u2316", "Shake-to-Locate", "Active", 0, 92, true, out _lblHomeShakeStatus, delegate { SwitchPage("Shake"); });
            AddDashboardCard(p, "\u2728", "Pointer Motion Blur", "Disabled", 296, 92, false, out _lblHomeBlurStatus, delegate { SwitchPage("Effects"); });
            AddDashboardCard(p, "\u23F8", "Fullscreen Auto-Pause", "Enabled", 0, 182, true, out _lblHomeFsStatus, delegate { SwitchPage("Settings"); });
            Label dummy;
            AddDashboardCard(p, "\u2699", "Settings & Theme", "Configure", 296, 182, false, out dummy, delegate { SwitchPage("Settings"); });
        }

        private void AddDashboardCard(Panel parent, string icon, string title, string status, int x, int y, bool isLeft, out Label statusLabel, EventHandler onClick)
        {
            FluentCard card = new FluentCard { Location = new Point(x, y), Size = new Size(284, 76), IsClickable = true, Cursor = Cursors.Hand };
            card.Click += onClick;
            parent.Controls.Add(card);
            _cards.Add(card);
            if (isLeft) _dashLeftCards.Add(card); else _dashRightCards.Add(card);

            Label lblI = new Label { Text = icon, Font = new Font("Segoe UI Symbol", 13F), Location = new Point(14, 22), Size = new Size(28, 28), Cursor = Cursors.Hand };
            lblI.Click += onClick;
            card.Controls.Add(lblI);
            _titleLabels.Add(lblI);

            Label lblT = new Label { Text = title, Font = new Font("Segoe UI", 9.8F, FontStyle.Bold), Location = new Point(48, 16), Size = new Size(196, 22), Cursor = Cursors.Hand };
            lblT.Click += onClick;
            card.Controls.Add(lblT);
            _titleLabels.Add(lblT);

            statusLabel = new Label { Text = status, Font = new Font("Segoe UI", 8.6F), Location = new Point(48, 40), Size = new Size(196, 18), Cursor = Cursors.Hand };
            statusLabel.Click += onClick;
            card.Controls.Add(statusLabel);
            _descLabels.Add(statusLabel);

            Label chev = new Label { Text = "\u203A", Font = new Font("Segoe UI", 15F), Location = new Point(252, 20), Size = new Size(22, 30), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = Cursors.Hand };
            chev.Click += onClick;
            card.Controls.Add(chev);
            _descLabels.Add(chev);
        }

        private void BuildShakePage()
        {
            Panel p = CreatePageContainer();
            _pages["Shake"] = p;

            int y = 0;
            y = AddToggleCard(p, "\u2316", "Enable Shake-to-Locate", "Temporarily enlarge the cursor when shaking your mouse.", "Master switch for ShakeCursor enlargement (synced with tray Pause/Resume).", y, out _tglShakeEnabled);
            y = AddSliderCard(p, "\u21F2", "Enlarged Cursor Size", "How big the pointer grows when you shake the mouse.", "Target pixel size (32 px to 128 px).", 32, 128, 4, 4, y, out _trkSize, out _valSize);
            y = AddSliderCard(p, "\u2194", "Minimum Shake Distance", "How wide each back-and-forth swipe must be.", "Minimum horizontal travel (30 px to 800 px).", 30, 800, 50, 10, y, out _trkDistance, out _valDistance);
            y = AddSliderCard(p, "\u26A1", "Minimum Shake Speed", "How fast you must flick the mouse.", "Minimum pointer velocity (400 px/s to 2500 px/s).", 400, 2500, 100, 50, y, out _trkVelocity, out _valVelocity);
            y = AddSliderCard(p, "\u21C4", "Shake Reversals", "Direction flips needed before enlargement.", "Number of quick direction reversals (2 to 8). Mouse wheel steps by 1.", 2, 8, 1, 1, y, out _trkReversals, out _valReversals);
            y = AddSliderCard(p, "\u23F1", "Shake Detection Window", "Total time allowed to finish the shake.", "Time window (0.10 s to 1.50 s) to finish reversals.", 100, 1500, 50, 50, y, out _trkWindow, out _valWindow);
            y = AddSliderCard(p, "\u231B", "Shrink-Back Delay", "How long enlarged cursor stays after stopping.", "Hold duration (0.0 s to 3.0 s) before shrinking back.", 0, 3000, 250, 100, y, out _trkDelay, out _valDelay);
        }

        private void BuildEffectsPage()
        {
            Panel p = CreatePageContainer();
            _pages["Effects"] = p;

            int y = 0;
            y = AddToggleCard(p, "\u2728", "Enable Pointer Motion Blur", "Draws fading afterimages of your cursor during fast movement.", "Turns on the standalone click-through layered overlay.", y, out _tglBlurEnabled);
            y = AddSliderCard(p, "\u25D0", "Trail Opacity", "Peak opacity of the afterimage trail behind your cursor.", "Trail opacity (1% to 100%). Default: 50%.", 1, 100, 5, 5, y, out _trkBlurOpacity, out _valBlurOpacity);
            y = AddSliderCard(p, "\u23F1", "Trail Length", "How long each afterimage remains visible.", "Trail length in milliseconds (10 ms to 150 ms). Default: 25 ms.", 10, 150, 5, 5, y, out _trkBlurTrailMs, out _valBlurTrailMs);
            y = AddSliderCard(p, "\u26A1", "Minimum Blur Speed", "Hand speed required before the blur trail appears.", "Minimum speed (0 to 50 cm/s). Default: 20 cm/s.", 0, 50, 5, 1, y, out _trkBlurDrawSpeed, out _valBlurDrawSpeed);
            y = AddToggleCard(p, "\u25CC", "Hide the real cursor when moving very fast", "Swaps the real pointer for an invisible cursor during very fast flicks.", "Restores automatically as soon as your hand slows or stops.", y, out _tglBlurHideFast);
            y = AddSliderCard(p, "\u27A4", "Hide Above Speed", "Speed threshold to hide the real cursor.", "Speed in cm/s (20 to 300). Default: 20 cm/s.", 20, 300, 10, 5, y, out _trkBlurHideSpeed, out _valBlurHideSpeed);
        }

        private void BuildSettingsPage()
        {
            Panel p = CreatePageContainer();
            _pages["Settings"] = p;

            int y = 0;
            y = AddToggleCard(p, "\u23F8", "Pause in fullscreen apps", "Automatically ignores shakes and blur in fullscreen games or videos.", "Uses SHQueryUserNotificationState to detect fullscreen apps.", y, out _tglAutoPauseFs);
            y = AddToggleCard(p, "\u21BB", "Auto-check for updates on startup", "Checks GitHub Releases silently on launch.", "Turn off to keep ShakeCursor completely offline.", y, out _tglAutoUpdate);

            FluentCard themeCard = AddCard(p, y, 580, 68);
            Label li = new Label { Text = "\u25D1", Font = new Font("Segoe UI Symbol", 12F), Location = new Point(16, 20), Size = new Size(26, 26) };
            Label lt = new Label { Text = "App Theme", Font = new Font("Segoe UI", 9.6F, FontStyle.Bold), Location = new Point(48, 13), Size = new Size(240, 20) };
            Label ld = new Label { Text = "Follow Windows mode automatically or lock Light / Dark.", Font = new Font("Segoe UI", 8.2F), Location = new Point(48, 36), Size = new Size(360, 18) };
            themeCard.Controls.Add(li); themeCard.Controls.Add(lt); themeCard.Controls.Add(ld);
            _titleLabels.Add(li); _titleLabels.Add(lt); _descLabels.Add(ld);

            _cmbTheme = new FluentDropdown { Items = new string[] { "System", "Light", "Dark" }, Location = new Point(428, 19), Size = new Size(134, 30), Anchor = AnchorStyles.Top | AnchorStyles.Right };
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
        }

        private void BuildAboutPage()
        {
            Panel p = CreatePageContainer();
            _pages["About"] = p;

            FluentCard card = AddCard(p, 0, 580, 168);
            Label l1 = new Label { Text = "ShakeCursor", Font = new Font("Segoe UI", 15F, FontStyle.Bold), Location = new Point(20, 18), Size = new Size(300, 30) };
            Label l2 = new Label { Text = "Version " + AppInfo.Version + "  •  Single-file C# (.NET Framework 4.x)", Font = new Font("Segoe UI", 9F), Location = new Point(20, 50), Size = new Size(460, 20) };
            Label l3 = new Label { Text = "Idea & Design: Aneek (Aneek1234)\nPointer Motion Blur inspired by sidlikesgrapess\nCoded with Gemini", Font = new Font("Segoe UI", 9.2F), Location = new Point(20, 78), Size = new Size(510, 54) };
            LinkLabel lnk = new LinkLabel { Text = AppInfo.RepoUrl, Location = new Point(20, 136), Size = new Size(380, 20) };
            lnk.LinkClicked += delegate { try { Process.Start(AppInfo.RepoUrl); } catch { } };

            card.Controls.Add(l1); card.Controls.Add(l2); card.Controls.Add(l3); card.Controls.Add(lnk);
            _titleLabels.Add(l1); _descLabels.Add(l2); _titleLabels.Add(l3);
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
            Label li = new Label { Text = icon, Font = new Font("Segoe UI Symbol", 12F), Location = new Point(16, 20), Size = new Size(26, 26) };
            Label lt = new Label { Text = title, Font = new Font("Segoe UI", 9.6F, FontStyle.Bold), Location = new Point(48, 13), Size = new Size(440, 20) };
            Label ld = new Label { Text = desc, Font = new Font("Segoe UI", 8.2F), Location = new Point(48, 36), Size = new Size(440, 18) };
            toggle = new ToggleSwitch { Location = new Point(516, 22), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            toggle.CheckedChanged += OnToggleChanged;

            card.Controls.Add(li); card.Controls.Add(lt); card.Controls.Add(ld); card.Controls.Add(toggle);
            _toolTip.SetToolTip(card, tip); _toolTip.SetToolTip(lt, tip); _toolTip.SetToolTip(ld, tip); _toolTip.SetToolTip(toggle, tip);

            _titleLabels.Add(li); _titleLabels.Add(lt); _descLabels.Add(ld); _toggles.Add(toggle);
            return topY + 78;
        }

        private int AddSliderCard(Panel parent, string icon, string title, string desc, string tip, int min, int max, int snapStep, int wheelStep, int topY, out FluentSlider slider, out Label valLabel)
        {
            FluentCard card = AddCard(parent, topY, 580, 92);
            Label li = new Label { Text = icon, Font = new Font("Segoe UI Symbol", 12F), Location = new Point(16, 14), Size = new Size(26, 26) };
            Label lt = new Label { Text = title, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Location = new Point(48, 11), Size = new Size(360, 20) };
            Label ld = new Label { Text = desc, Font = new Font("Segoe UI", 8.1F), Location = new Point(48, 32), Size = new Size(400, 16) };
            valLabel = new Label { Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight, Location = new Point(452, 12), Size = new Size(110, 20), Anchor = AnchorStyles.Top | AnchorStyles.Right };

            slider = new FluentSlider { Minimum = min, Maximum = max, SnapStep = snapStep, WheelStep = wheelStep, Location = new Point(40, 56), Size = new Size(524, 26), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            slider.ValueChanged += OnSliderChanged;

            card.Controls.Add(li); card.Controls.Add(lt); card.Controls.Add(ld); card.Controls.Add(valLabel); card.Controls.Add(slider);
            _toolTip.SetToolTip(lt, tip); _toolTip.SetToolTip(ld, tip); _toolTip.SetToolTip(valLabel, tip); _toolTip.SetToolTip(slider, tip);

            _titleLabels.Add(li); _titleLabels.Add(lt); _descLabels.Add(ld); _valueLabels.Add(valLabel); _sliders.Add(slider);
            return topY + 102;
        }

        public void SyncFullscreenCheckbox()
        {
            if (_tglAutoPauseFs == null) return;
            _isSyncing = true;
            _tglAutoPauseFs.SetCheckedImmediate(_config.AutoPauseFullscreen);
            _isSyncing = false;
            UpdateHomeSummaries();
        }

        private void SyncFromConfig()
        {
            _isSyncing = true;
            bool paused = _isPausedGetter != null && _isPausedGetter();
            _tglShakeEnabled.SetCheckedImmediate(!paused);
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

            _tglAutoPauseFs.SetCheckedImmediate(_config.AutoPauseFullscreen);
            _tglAutoUpdate.SetCheckedImmediate(_config.AutoCheckUpdates);
            _cmbTheme.SelectedItem = _config.ThemeMode;

            UpdateLabels();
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
        }

        private void UpdateHomeSummaries()
        {
            if (_lblHomeShakeStatus == null) return;
            bool paused = _isPausedGetter != null && _isPausedGetter();
            _lblHomeShakeStatus.Text = paused ? "Paused" : "Enabled  •  " + _config.EnlargedSize + " px";
            _lblHomeBlurStatus.Text = _config.MotionBlurEnabled ? "Enabled  •  " + _config.BlurTrailOpacity + "%" : "Disabled";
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
            if (sender == _tglShakeEnabled)
            {
                bool paused = _isPausedGetter != null && _isPausedGetter();
                if (_tglShakeEnabled.Checked == paused && _onTogglePause != null)
                    _onTogglePause();
                RefreshPauseState();
                return;
            }
            _config.MotionBlurEnabled = _tglBlurEnabled.Checked;
            _config.BlurHideWhenFast = _tglBlurHideFast.Checked;
            _config.AutoPauseFullscreen = _tglAutoPauseFs.Checked;
            _config.AutoCheckUpdates = _tglAutoUpdate.Checked;
            _config.Save();
            UpdateHomeSummaries();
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
            ScheduleSave();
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

        public void ApplyTheme()
        {
            _darkMode = ThemeHelper.ResolveDarkMode(_config.ThemeMode);
            Color bg = ThemeHelper.GetBackColor(_darkMode);
            Color side = ThemeHelper.GetSidebarColor(_darkMode);
            Color fg = ThemeHelper.GetTextColor(_darkMode);
            Color sub = ThemeHelper.GetSubTextColor(_darkMode);
            Color acc = ThemeHelper.GetAccentColor(_darkMode);

            BackColor = bg;
            ForeColor = fg;
            _sidebar.BackColor = side;
            _contentHost.BackColor = bg;
            _centerShell.BackColor = bg;
            _lblPageTitle.ForeColor = fg;

            _btnToggleNav.DarkMode = _darkMode; _btnToggleNav.Invalidate();
            foreach (KeyValuePair<string, FluentNavButton> kv in _navButtons) { kv.Value.DarkMode = _darkMode; kv.Value.Invalidate(); }
            foreach (FluentCard c in _cards) { c.DarkMode = _darkMode; c.Invalidate(); }
            foreach (Label l in _titleLabels) l.ForeColor = fg;
            foreach (Label l in _valueLabels) l.ForeColor = acc;
            foreach (Label l in _descLabels) l.ForeColor = sub;
            foreach (FluentSlider s in _sliders) { s.DarkMode = _darkMode; s.Invalidate(); }
            foreach (ToggleSwitch tg in _toggles) tg.DarkMode = _darkMode;
            foreach (FluentButton b in _buttons) { b.DarkMode = _darkMode; b.Invalidate(); }
            foreach (PillBadge pb in _badges) { pb.DarkMode = _darkMode; pb.Invalidate(); }

            if (_homeUpdateStatus != null) { _homeUpdateStatus.DarkMode = _darkMode; _homeUpdateStatus.Invalidate(); }
            if (_settingsUpdateStatus != null) { _settingsUpdateStatus.DarkMode = _darkMode; _settingsUpdateStatus.Invalidate(); }

            _cmbTheme.DarkMode = _darkMode; _cmbTheme.Invalidate();
            RefreshPauseState();
            if (IsHandleCreated) ThemeHelper.ApplyWindowBackdrop(Handle, _darkMode, _darkMode);
        }

        public void RefreshPauseState()
        {
            if (_btnPause == null || _isPausedGetter == null) return;
            bool paused = _isPausedGetter();
            _btnPause.Text = paused ? "Resume" : "Pause";
            _btnPause.CustomForeColor = paused ? (_darkMode ? Color.FromArgb(255, 110, 100) : Color.FromArgb(180, 40, 40)) : Color.Empty;
            _btnPause.Invalidate();

            if (_tglShakeEnabled != null)
            {
                _isSyncing = true;
                _tglShakeEnabled.SetCheckedImmediate(!paused);
                _isSyncing = false;
            }
            UpdateHomeSummaries();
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
                widgets[i].Cursor = state == 2 ? Cursors.Hand : Cursors.Default;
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
            else _config.ResetDefaults();

            _config.Save();
            SyncFromConfig();
            ApplyTheme();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                FlushPendingSave();
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
                if (_saveTimer != null) { _saveTimer.Dispose(); _saveTimer = null; }
                if (_navAnimTimer != null) { _navAnimTimer.Dispose(); _navAnimTimer = null; }
                if (_pageAnimTimer != null) { _pageAnimTimer.Dispose(); _pageAnimTimer = null; }
                if (_toolTip != null) { _toolTip.Dispose(); _toolTip = null; }
            }
            base.Dispose(disposing);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            FlushPendingSave();
            base.OnFormClosed(e);
            Application.Exit();
        }
    }

    public class ShakeCursorContext : ApplicationContext
    {
        private AppConfig _config = new AppConfig();
        private SettingsForm _settingsForm;
        private MotionBlurEngine _blurEngine;

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _menuPause, _menuPauseBlur, _menuAutoPauseFs, _menuStartup;
        private Icon _activeIcon, _pausedIcon;

        private bool _isPaused = false;
        private SynchronizationContext _uiSyncContext;

        private const int WH_MOUSE_LL = 14;
        private const int WM_MOUSEMOVE = 0x0200;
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
        private int _currentSize = 32;

        private System.Windows.Forms.Timer _resetTimer, _animTimer;
        private int _animStep = 0, _animStartSize = 32, _animTargetSize = 32;

        public ShakeCursorContext(bool openSettingsOnStart)
        {
            _uiSyncContext = SynchronizationContext.Current;
            AppConfig.CleanLegacyRegistryRun();
            _config.Load();

            if (_config.CursorsModified)
            {
                SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
                _config.CursorsModified = false;
                _config.Save();
            }

            _currentSize = _config.DefaultSize;
            LoadCursorPaths();

            _blurEngine = new MotionBlurEngine(_config);
            _blurEngine.SetLiveCursorSize(_currentSize);
            _blurEngine.Start();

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

        private void InitTrayIcon()
        {
            _activeIcon = CreateCursorTrayIcon(false);
            _pausedIcon = CreateCursorTrayIcon(true);

            _trayMenu = new ContextMenuStrip();
            _trayMenu.Opening += delegate
            {
                _menuPause.Text = _isPaused ? "Resume Shake Detection" : "Pause Shake Detection";
                _menuPauseBlur.Text = _config.MotionBlurEnabled ? "Pause Pointer Motion Blur" : "Resume Pointer Motion Blur";
                _menuAutoPauseFs.Checked = _config.AutoPauseFullscreen;
                _menuStartup.Checked = AppConfig.IsStartupEnabled();
            };

            _menuPause = new ToolStripMenuItem("Pause Shake Detection", null, delegate { TogglePause(); });
            _trayMenu.Items.Add(_menuPause);

            _menuPauseBlur = new ToolStripMenuItem("Pause Pointer Motion Blur", null, delegate
            {
                _config.MotionBlurEnabled = !_config.MotionBlurEnabled;
                _config.Save();
                if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.RefreshPauseState();
            });
            _trayMenu.Items.Add(_menuPauseBlur);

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

            _trayIcon = new NotifyIcon { Icon = _activeIcon, Text = "ShakeCursor (Active)", ContextMenuStrip = _trayMenu, Visible = true };
            _trayIcon.DoubleClick += delegate { ShowSettings(); };
        }

        private static Icon CreateCursorTrayIcon(bool paused)
        {
            using (Bitmap bmp = new Bitmap(16, 16))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.None;
                g.Clear(Color.Transparent);
                Point[] arrow = new Point[] { new Point(1, 1), new Point(1, 13), new Point(4, 10), new Point(6, 14), new Point(8, 13), new Point(6, 9), new Point(10, 9) };
                using (SolidBrush brush = new SolidBrush(paused ? Color.FromArgb(165, 172, 180) : Color.White))
                using (Pen pen = new Pen(Color.FromArgb(18, 20, 24), 1f))
                {
                    g.FillPolygon(brush, arrow); g.DrawPolygon(pen, arrow);
                }
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(220, 18, 20, 24))) g.FillRectangle(bg, 8, 8, 8, 8);
                if (!paused)
                {
                    using (SolidBrush playBrush = new SolidBrush(Color.FromArgb(46, 213, 115)))
                        g.FillPolygon(playBrush, new Point[] { new Point(10, 9), new Point(10, 15), new Point(15, 12) });
                }
                else
                {
                    using (SolidBrush pauseBrush = new SolidBrush(Color.FromArgb(255, 95, 86)))
                    {
                        g.FillRectangle(pauseBrush, 9, 9, 2, 6); g.FillRectangle(pauseBrush, 13, 9, 2, 6);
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

        private void TogglePause()
        {
            _isPaused = !_isPaused;
            _shakeCount = 0; _lastDirX = 0; _previewHoldUntilTick = 0;

            if (_isPaused)
            {
                _resetTimer.Stop(); _animTimer.Stop();
                ApplyCursorSize(_config.DefaultSize);
                _trayIcon.Icon = _pausedIcon; _trayIcon.Text = "ShakeCursor (Paused)";
            }
            else
            {
                _trayIcon.Icon = _activeIcon; _trayIcon.Text = "ShakeCursor (Active)";
            }
            if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.RefreshPauseState();
        }

        private bool IsPaused() { return _isPaused; }

        private void ShowSettings()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _settingsForm = new SettingsForm(_config, TriggerPreview, TogglePause, IsPaused);
                if (_activeIcon != null) _settingsForm.Icon = _activeIcon;
            }
            _settingsForm.RefreshPauseState();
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
            if (size <= _config.DefaultSize)
            {
                SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
                _currentSize = _config.DefaultSize;
                if (_blurEngine != null) _blurEngine.SetLiveCursorSize(_currentSize);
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
            _currentSize = size;
            if (_blurEngine != null) _blurEngine.SetLiveCursorSize(_currentSize);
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
            if (_isPaused) return;
            if (_config.AutoPauseFullscreen && FullscreenHelper.IsFullscreenAppActive()) { _shakeCount = 0; return; }
            _previewHoldUntilTick = 0;
            StartScaleAnimation(_config.EnlargedSize);
            _lastMoveTick = Stopwatch.GetTimestamp();
            _resetTimer.Start();
        }

        private void TriggerPreview()
        {
            if (_isPaused) return;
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
            if (nCode >= 0 && wParam == (IntPtr)WM_MOUSEMOVE)
            {
                MSLLHOOKSTRUCT hs = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                int x = hs.pt.x, y = hs.pt.y;
                if (_blurEngine != null) _blurEngine.PushMouseSample(x, y);
                if (_isPaused) return CallNextHookEx(_hookId, nCode, wParam, lParam);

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
            if (_blurEngine != null) { _blurEngine.Dispose(); _blurEngine = null; }
            if (_resetTimer != null) { _resetTimer.Stop(); _resetTimer.Dispose(); _resetTimer = null; }
            if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); _animTimer = null; }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); _trayIcon = null; }
            if (_trayMenu != null) { _trayMenu.Dispose(); _trayMenu = null; }
            if (_activeIcon != null) { _activeIcon.Dispose(); _activeIcon = null; }
            if (_pausedIcon != null) { _pausedIcon.Dispose(); _pausedIcon = null; }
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
        [STAThread]
        static void Main(string[] args)
        {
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

            Application.Run(new ShakeCursorContext(openSettings));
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