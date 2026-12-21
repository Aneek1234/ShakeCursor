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
[assembly: AssemblyVersion("1.2.1.0")]
[assembly: AssemblyFileVersion("1.2.1.0")]

namespace ShakeCursor
{
    public static class AppInfo
    {
        public const string Version = "1.2.1";
        public const string RepoUrl = "https://github.com/Aneek1234/ShakeCursor";
        public const string LatestReleaseApiUrl = "https://api.github.com/repos/Aneek1234/ShakeCursor/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/Aneek1234/ShakeCursor/releases/latest";
    }

    public static class ThemeHelper
    {
        private const string PersonalizeKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const int DWMWA_USE_IMMUTABLE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMUTABLE_DARK_MODE_BEFORE_20H1 = 19;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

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
                        if (val != null)
                        {
                            return Convert.ToInt32(val) == 0;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public static void ApplyTitleBarTheme(IntPtr handle, bool dark)
        {
            try
            {
                int useDark = dark ? 1 : 0;
                if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMUTABLE_DARK_MODE, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, DWMWA_USE_IMMUTABLE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
                }
            }
            catch { }
        }

        public static Color GetBackColor(bool dark)
        {
            return dark ? Color.FromArgb(32, 32, 32) : Color.FromArgb(248, 249, 250);
        }

        public static Color GetTextColor(bool dark)
        {
            return dark ? Color.FromArgb(240, 240, 240) : Color.FromArgb(30, 34, 38);
        }

        public static Color GetSubTextColor(bool dark)
        {
            return dark ? Color.FromArgb(170, 176, 184) : Color.FromArgb(95, 102, 110);
        }

        public static Color GetAccentColor(bool dark)
        {
            return dark ? Color.FromArgb(96, 175, 255) : Color.FromArgb(0, 103, 192);
        }

        public static Color GetDividerColor(bool dark)
        {
            return dark ? Color.FromArgb(62, 62, 66) : Color.FromArgb(220, 224, 228);
        }

        public static Color GetButtonBackColor(bool dark)
        {
            return dark ? Color.FromArgb(48, 48, 52) : Color.FromArgb(255, 255, 255);
        }

        public static Color GetButtonBorderColor(bool dark)
        {
            return dark ? Color.FromArgb(80, 80, 86) : Color.FromArgb(204, 208, 212);
        }

        public static void StyleButton(Button btn, bool dark, bool isAccent)
        {
            if (isAccent)
            {
                btn.BackColor = Color.FromArgb(0, 103, 192);
                btn.ForeColor = Color.White;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 0;
                return;
            }

            if (dark)
            {
                btn.BackColor = GetButtonBackColor(true);
                btn.ForeColor = GetTextColor(true);
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = GetButtonBorderColor(true);
            }
            else
            {
                btn.BackColor = SystemColors.Control;
                btn.ForeColor = GetTextColor(false);
                btn.FlatStyle = FlatStyle.Standard;
                btn.UseVisualStyleBackColor = true;
            }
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
                if (callback != null)
                {
                    callback(res);
                }
            });
        }

        public static UpdateResult Check()
        {
            UpdateResult res = new UpdateResult();
            res.ReleaseUrl = AppInfo.ReleasesPageUrl;
            try
            {
                // TLS 1.2 (3072) is required by GitHub API on .NET 4.x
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

                        if (urlMatch.Success)
                        {
                            res.ReleaseUrl = urlMatch.Groups[1].Value;
                        }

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
                            res.ErrorMessage = "Could not parse version tag: " + rawTag;
                        }
                    }
                    else
                    {
                        res.ErrorMessage = "Could not find release tag in GitHub response.";
                    }
                }
            }
            catch (Exception ex)
            {
                res.ErrorMessage = ex.Message;
            }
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
        public int TimeWindowMs = 550;      // 100 - 1500 ms (0.10 s - 1.50 s)
        public int ResetDelayMs = 500;
        public bool AutoCheckUpdates = true;
        public bool AutoPauseFullscreen = true;
        public bool CursorsModified = false;
        public string ThemeMode = "System";

        public const int AnimSteps = 10;
        public const int FrameDelayMs = 15;
        public const int TestPreviewHoldMs = 1500;

        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "ShakeCursor";

        public double TimeWindowSec
        {
            get { return TimeWindowMs / 1000.0; }
        }

        private static string ConfigDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ShakeCursor"); }
        }

        private static string ConfigPath
        {
            get { return Path.Combine(ConfigDir, "settings.ini"); }
        }

        public static string StartupTargetPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                    "ShakeCursor.exe");
            }
        }

        public static string DesktopFallbackPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "ShakeCursor.exe");
            }
        }

        public static bool IsRunningFromStartupFolder()
        {
            return string.Equals(
                Application.ExecutablePath,
                StartupTargetPath,
                StringComparison.OrdinalIgnoreCase);
        }

        public static void CleanLegacyRegistryRun()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key != null && key.GetValue(AppName) != null)
                        key.DeleteValue(AppName, false);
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
            catch
            {
                return false;
            }
        }

        public static void DeleteStartupCopyWithRetry()
        {
            string target = StartupTargetPath;
            for (int i = 0; i < 20; i++)
            {
                try
                {
                    if (!File.Exists(target)) return;
                    File.Delete(target);
                    return;
                }
                catch
                {
                    Thread.Sleep(100);
                }
            }
        }

        public static bool ReplaceStartupCopyWithRetry(string sourcePath)
        {
            string target = StartupTargetPath;
            for (int i = 0; i < 20; i++)
            {
                try
                {
                    File.Copy(sourcePath, target, true);
                    return true;
                }
                catch
                {
                    Thread.Sleep(150);
                }
            }
            return false;
        }

        public void ResetDefaults()
        {
            DefaultSize = 32;
            EnlargedSize = 96;
            MinStrokePx = 80;
            MinVelocityPxPerSec = 1200;
            ShakeThreshold = 4;
            TimeWindowMs = 550;
            ResetDelayMs = 500;
            AutoCheckUpdates = true;
            AutoPauseFullscreen = true;
            ThemeMode = "System";
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(ConfigDir))
                    Directory.CreateDirectory(ConfigDir);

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
                    "ThemeMode=" + ThemeMode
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
                        if (val == "System" || val == "Light" || val == "Dark")
                            ThemeMode = val;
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

    public class AboutForm : Form
    {
        private AppConfig _config;
        private bool _darkMode;
        private Label _lblTitle;
        private Label _lblVersion;
        private Panel _divider;
        private Label _lblCredits;
        private LinkLabel _lnkRepo;
        private Button _btnClose;

        public AboutForm(AppConfig config)
        {
            _config = config;
            _darkMode = ThemeHelper.ResolveDarkMode(_config.ThemeMode);

            Text = "About ShakeCursor";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(370, 210);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            _lblTitle = new Label();
            _lblTitle.Text = "ShakeCursor";
            _lblTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            _lblTitle.Location = new Point(20, 18);
            _lblTitle.Size = new Size(330, 28);
            Controls.Add(_lblTitle);

            _lblVersion = new Label();
            _lblVersion.Text = "Version " + AppInfo.Version + "  •  Single-file C# (.NET Framework 4.x)";
            _lblVersion.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            _lblVersion.Location = new Point(20, 48);
            _lblVersion.Size = new Size(330, 20);
            Controls.Add(_lblVersion);

            _divider = new Panel();
            _divider.Location = new Point(20, 76);
            _divider.Size = new Size(330, 1);
            Controls.Add(_divider);

            _lblCredits = new Label();
            _lblCredits.Text = "Idea & Design: Aneek (Aneek1234)\nCoded with Gemini";
            _lblCredits.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            _lblCredits.Location = new Point(20, 90);
            _lblCredits.Size = new Size(330, 40);
            Controls.Add(_lblCredits);

            _lnkRepo = new LinkLabel();
            _lnkRepo.Text = AppInfo.RepoUrl;
            _lnkRepo.Location = new Point(20, 134);
            _lnkRepo.Size = new Size(330, 20);
            _lnkRepo.LinkClicked += delegate
            {
                try { Process.Start(AppInfo.RepoUrl); } catch { }
            };
            Controls.Add(_lnkRepo);

            _btnClose = new Button();
            _btnClose.Text = "Close";
            _btnClose.Size = new Size(88, 30);
            _btnClose.Location = new Point(262, 166);
            _btnClose.Click += delegate { Close(); };
            Controls.Add(_btnClose);

            ApplyTheme();
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General || _config.ThemeMode != "System") return;
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((MethodInvoker)ApplyTheme);
            }
            catch { }
        }

        private void ApplyTheme()
        {
            _darkMode = ThemeHelper.ResolveDarkMode(_config.ThemeMode);
            BackColor = ThemeHelper.GetBackColor(_darkMode);
            ForeColor = ThemeHelper.GetTextColor(_darkMode);

            _lblTitle.ForeColor = ThemeHelper.GetTextColor(_darkMode);
            _lblVersion.ForeColor = ThemeHelper.GetSubTextColor(_darkMode);
            _divider.BackColor = ThemeHelper.GetDividerColor(_darkMode);
            _lblCredits.ForeColor = ThemeHelper.GetTextColor(_darkMode);

            Color accent = ThemeHelper.GetAccentColor(_darkMode);
            _lnkRepo.LinkColor = accent;
            _lnkRepo.ActiveLinkColor = accent;
            _lnkRepo.VisitedLinkColor = accent;

            ThemeHelper.StyleButton(_btnClose, _darkMode, true);
            if (IsHandleCreated)
            {
                ThemeHelper.ApplyTitleBarTheme(Handle, _darkMode);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemeHelper.ApplyTitleBarTheme(Handle, _darkMode);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            }
            base.Dispose(disposing);
        }
    }

    public class SnapTrackBar : TrackBar
    {
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONDBLCLK = 0x0203;
        private const int TBM_GETTHUMBRECT = 0x0419;
        private const int TBM_GETCHANNELRECT = 0x041A;

        public int SnapStep = 1;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref RECT lParam);

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_LBUTTONDBLCLK)
            {
                int lParam = m.LParam.ToInt32();
                int clickX = (short)(lParam & 0xFFFF);
                int clickY = (short)((lParam >> 16) & 0xFFFF);

                RECT thumbRect = new RECT();
                SendMessage(Handle, TBM_GETTHUMBRECT, IntPtr.Zero, ref thumbRect);

                if (clickX >= thumbRect.Left && clickX <= thumbRect.Right &&
                    clickY >= thumbRect.Top && clickY <= thumbRect.Bottom)
                {
                    base.WndProc(ref m);
                    return;
                }

                RECT channelRect = new RECT();
                SendMessage(Handle, TBM_GETCHANNELRECT, IntPtr.Zero, ref channelRect);

                if (clickX >= channelRect.Left - 8 && clickX <= channelRect.Right + 8)
                {
                    Focus();
                    int step = SnapStep > 0 ? SnapStep : TickFrequency;
                    if (step <= 0) step = 1;

                    int nextValue = Value;
                    if (clickX > thumbRect.Right)
                    {
                        int remainder = Value % step;
                        int delta = remainder == 0 ? step : (step - remainder);
                        nextValue = Math.Min(Maximum, Value + delta);
                    }
                    else if (clickX < thumbRect.Left)
                    {
                        int remainder = Value % step;
                        int delta = remainder == 0 ? step : remainder;
                        nextValue = Math.Max(Minimum, Value - delta);
                    }

                    if (nextValue != Value)
                    {
                        Value = nextValue;
                        OnScroll(EventArgs.Empty);
                    }
                    return;
                }
            }

            base.WndProc(ref m);
        }
    }

    public class SettingsForm : Form
    {
        private AppConfig _config;
        private Action _onPreview;
        private Action _onTogglePause;
        private Action _onAbout;
        private Func<bool> _isPausedGetter;

        private ToolTip _toolTip;
        private bool _darkMode;
        private System.Windows.Forms.Timer _saveTimer;
        private bool _hasPendingSave = false;

        private SnapTrackBar _trkSize;
        private Label _valSize;

        private SnapTrackBar _trkDistance;
        private Label _valDistance;

        private SnapTrackBar _trkVelocity;
        private Label _valVelocity;

        private SnapTrackBar _trkReversals;
        private Label _valReversals;

        private SnapTrackBar _trkWindow;
        private Label _valWindow;

        private SnapTrackBar _trkDelay;
        private Label _valDelay;

        private CheckBox _chkAutoUpdate;
        private CheckBox _chkAutoPauseFullscreen;
        private Button _btnCheckUpdate;
        private Button _btnAbout;
        private Button _btnPause;
        private ComboBox _cmbTheme;
        private Panel _divider;
        private Button _btnReset;
        private Button _btnPreview;
        private Button _btnHide;
        private List<Label> _titleLabels = new List<Label>();
        private List<Label> _valueLabels = new List<Label>();
        private List<Label> _descLabels = new List<Label>();
        private List<SnapTrackBar> _trackers = new List<SnapTrackBar>();
        private bool _isSyncing = false;

        // Once per app/Windows session prompt flag
        private static bool _hasShownEightShakePrompt = false;

        public SettingsForm(AppConfig config, Action onPreview, Action onTogglePause, Func<bool> isPausedGetter, Action onAbout)
        {
            _config = config;
            _onPreview = onPreview;
            _onTogglePause = onTogglePause;
            _isPausedGetter = isPausedGetter;
            _onAbout = onAbout;

            _darkMode = ThemeHelper.ResolveDarkMode(_config.ThemeMode);

            _saveTimer = new System.Windows.Forms.Timer();
            _saveTimer.Interval = 350;
            _saveTimer.Tick += OnSaveTimerTick;

            Text = "ShakeCursor v" + AppInfo.Version + " - Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(460, 684);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            BackColor = ThemeHelper.GetBackColor(_darkMode);
            ForeColor = ThemeHelper.GetTextColor(_darkMode);

            _toolTip = new ToolTip();
            _toolTip.InitialDelay = 350;
            _toolTip.ReshowDelay = 150;
            _toolTip.AutoPopDelay = 10000;
            _toolTip.ShowAlways = true;

            int y = 16;

            y = AddSliderRow(
                "Enlarged Cursor Size",
                "How big the pointer grows when you shake the mouse.",
                "Sets the target pixel size (32 px to 128 px) when a shake is triggered.\n" +
                "• Higher values make the cursor easier to spot on large or multi-monitor setups.\n" +
                "• Click track to jump by 4 px, drag smoothly, or use Left/Right arrows for 1 px precision.",
                32, 128, 4, y,
                out _trkSize, out _valSize);

            y = AddSliderRow(
                "Minimum Shake Distance",
                "How wide each back-and-forth swipe must be to count as a shake.",
                "Minimum horizontal travel (30 px to 800 px) required per swipe before reversing direction.\n" +
                "• Increase this if small wrist jitters accidentally enlarge your cursor.\n" +
                "• Decrease this if you use a high-DPI mouse or small mousepad.",
                30, 800, 50, y,
                out _trkDistance, out _valDistance);

            y = AddSliderRow(
                "Minimum Shake Speed",
                "How fast you must flick the mouse (prevents slow movements from triggering).",
                "Minimum pointer velocity (400 px/s to 2500 px/s) required during each swipe.\n" +
                "• Prevents normal back-and-forth UI work (like scrubbing sliders or drawing) from triggering.\n" +
                "• Raise this if regular fast cursor movement triggers enlargement.",
                400, 2500, 100, y,
                out _trkVelocity, out _valVelocity);

            y = AddSliderRow(
                "Shake Reversals",
                "How many quick direction flips are needed before the cursor enlarges.",
                "Number of rapid left-right direction reversals (2 to 8) required within the detection window.\n" +
                "• 3–4 shakes gives the best balance between quick activation and zero false triggers.\n" +
                "• Higher values (6–8) work best with a wider Shake Detection Window.",
                2, 8, 1, y,
                out _trkReversals, out _valReversals);

            y = AddSliderRow(
                "Shake Detection Window",
                "Total time allowed to complete all required shake reversals.",
                "Time window (0.10 s to 1.50 s, default 0.55 s) to finish your shake.\n" +
                "• Widen this (e.g. 1.00–1.20 s) when using 6–8 Shake Reversals.\n" +
                "• Tighten this to avoid accidental triggers during fast mouse movements.",
                100, 1500, 50, y,
                out _trkWindow, out _valWindow);

            y = AddSliderRow(
                "Shrink-Back Delay",
                "How long the enlarged cursor stays visible after you stop moving.",
                "Hold duration (0.0 s to 3.0 s) after your mouse stops moving before shrinking back.\n" +
                "• The cursor stays enlarged while you continue moving, then counts down once you pause.\n" +
                "• Set to 0.0 s for immediate shrink-back as soon as your hand stops for a snappier feel.",
                0, 3000, 250, y,
                out _trkDelay, out _valDelay);

            _divider = new Panel();
            _divider.BackColor = ThemeHelper.GetDividerColor(_darkMode);
            _divider.Location = new Point(16, y + 4);
            _divider.Size = new Size(428, 1);
            Controls.Add(_divider);

            int optY = y + 14;

            _chkAutoUpdate = new CheckBox();
            _chkAutoUpdate.Text = "Auto-check for updates on startup";
            _chkAutoUpdate.Location = new Point(18, optY + 4);
            _chkAutoUpdate.Size = new Size(245, 22);
            _chkAutoUpdate.ForeColor = ThemeHelper.GetTextColor(_darkMode);
            _chkAutoUpdate.BackColor = ThemeHelper.GetBackColor(_darkMode);
            _chkAutoUpdate.CheckedChanged += new EventHandler(OnAutoUpdateToggled);
            Controls.Add(_chkAutoUpdate);
            _toolTip.SetToolTip(_chkAutoUpdate, "When enabled, ShakeCursor checks GitHub Releases for newer versions on launch. Turn off to stay completely offline.");

            _btnCheckUpdate = new Button();
            _btnCheckUpdate.Text = "Check Now";
            _btnCheckUpdate.Location = new Point(272, optY);
            _btnCheckUpdate.Size = new Size(92, 28);
            ThemeHelper.StyleButton(_btnCheckUpdate, _darkMode, false);
            _btnCheckUpdate.Click += new EventHandler(OnCheckUpdateClick);
            Controls.Add(_btnCheckUpdate);
            _toolTip.SetToolTip(_btnCheckUpdate, "Check GitHub for a newer release right now.");

            _btnAbout = new Button();
            _btnAbout.Text = "About";
            _btnAbout.Location = new Point(372, optY);
            _btnAbout.Size = new Size(72, 28);
            ThemeHelper.StyleButton(_btnAbout, _darkMode, false);
            _btnAbout.Click += new EventHandler(OnAboutClick);
            Controls.Add(_btnAbout);
            _toolTip.SetToolTip(_btnAbout, "View version info, GitHub link, and credits.");

            _chkAutoPauseFullscreen = new CheckBox();
            _chkAutoPauseFullscreen.Text = "Auto-pause in fullscreen apps & games";
            _chkAutoPauseFullscreen.Location = new Point(18, optY + 32);
            _chkAutoPauseFullscreen.Size = new Size(280, 22);
            _chkAutoPauseFullscreen.ForeColor = ThemeHelper.GetTextColor(_darkMode);
            _chkAutoPauseFullscreen.BackColor = ThemeHelper.GetBackColor(_darkMode);
            _chkAutoPauseFullscreen.CheckedChanged += new EventHandler(OnAutoPauseFullscreenToggled);
            Controls.Add(_chkAutoPauseFullscreen);
            _toolTip.SetToolTip(_chkAutoPauseFullscreen, "Automatically ignore mouse shakes while a fullscreen game, video, or presentation is active.");

            Label lblTheme = new Label();
            lblTheme.Text = "Theme:";
            lblTheme.Location = new Point(18, optY + 62);
            lblTheme.Size = new Size(52, 20);
            Controls.Add(lblTheme);
            _titleLabels.Add(lblTheme);

            _cmbTheme = new ComboBox();
            _cmbTheme.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbTheme.Items.AddRange(new object[] { "System", "Light", "Dark" });
            _cmbTheme.Location = new Point(74, optY + 59);
            _cmbTheme.Size = new Size(108, 24);
            _cmbTheme.BackColor = _darkMode ? Color.FromArgb(48, 48, 52) : Color.White;
            _cmbTheme.ForeColor = ThemeHelper.GetTextColor(_darkMode);
            _cmbTheme.SelectedIndexChanged += new EventHandler(OnThemeChanged);
            Controls.Add(_cmbTheme);
            _toolTip.SetToolTip(_cmbTheme, "Follow Windows light/dark mode automatically, or lock ShakeCursor to Light or Dark.");

            int btnY = optY + 96;

            _btnReset = new Button();
            _btnReset.Text = "Reset Defaults";
            _btnReset.Location = new Point(16, btnY);
            _btnReset.Size = new Size(98, 32);
            ThemeHelper.StyleButton(_btnReset, _darkMode, false);
            _btnReset.Click += new EventHandler(OnResetClick);
            Controls.Add(_btnReset);
            _toolTip.SetToolTip(_btnReset, "Restore all sliders and options to their recommended default values.");

            _btnPreview = new Button();
            _btnPreview.Text = "Test Size";
            _btnPreview.Location = new Point(120, btnY);
            _btnPreview.Size = new Size(82, 32);
            ThemeHelper.StyleButton(_btnPreview, _darkMode, false);
            _btnPreview.Click += new EventHandler(OnPreviewClick);
            Controls.Add(_btnPreview);
            _toolTip.SetToolTip(_btnPreview, "Preview your chosen Enlarged Cursor Size for a fixed 1.5 seconds (independent of Shrink-Back Delay).");

            _btnPause = new Button();
            _btnPause.Location = new Point(208, btnY);
            _btnPause.Size = new Size(92, 32);
            ThemeHelper.StyleButton(_btnPause, _darkMode, false);
            _btnPause.Click += new EventHandler(OnPauseClick);
            Controls.Add(_btnPause);

            _btnHide = new Button();
            _btnHide.Text = "Hide to Tray";
            _btnHide.Location = new Point(308, btnY);
            _btnHide.Size = new Size(136, 32);
            ThemeHelper.StyleButton(_btnHide, _darkMode, true);
            _btnHide.Click += new EventHandler(OnHideClick);
            Controls.Add(_btnHide);
            _toolTip.SetToolTip(_btnHide, "Close this settings window while keeping ShakeCursor active in the system tray (clicking X exits the app completely).");

            SyncFromConfig();
            RefreshPauseState();
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemeHelper.ApplyTitleBarTheme(Handle, _darkMode);
        }

        public void SyncFullscreenCheckbox()
        {
            if (_chkAutoPauseFullscreen == null) return;
            _isSyncing = true;
            _chkAutoPauseFullscreen.Checked = _config.AutoPauseFullscreen;
            _isSyncing = false;
        }

        public void RefreshPauseState()
        {
            if (_btnPause == null || _isPausedGetter == null) return;
            bool paused = _isPausedGetter();
            _btnPause.Text = paused ? "Resume" : "Pause";
            _btnPause.ForeColor = paused
                ? (_darkMode ? Color.FromArgb(255, 110, 100) : Color.FromArgb(180, 40, 40))
                : ThemeHelper.GetTextColor(_darkMode);
            if (_toolTip != null)
            {
                _toolTip.SetToolTip(_btnPause, paused
                    ? "Shake detection is currently paused. Click to re-enable cursor enlargement."
                    : "Temporarily pause shake detection (useful while gaming or drawing) without closing the app.");
            }
        }

        private int AddSliderRow(string title, string description, string tooltipText, int min, int max, int tickFreq, int topY, out SnapTrackBar tracker, out Label valueLabel)
        {
            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblTitle.ForeColor = ThemeHelper.GetTextColor(_darkMode);
            lblTitle.Location = new Point(18, topY);
            lblTitle.Size = new Size(280, 20);
            Controls.Add(lblTitle);

            valueLabel = new Label();
            valueLabel.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            valueLabel.ForeColor = ThemeHelper.GetAccentColor(_darkMode);
            valueLabel.TextAlign = ContentAlignment.MiddleRight;
            valueLabel.Location = new Point(310, topY);
            valueLabel.Size = new Size(132, 20);
            Controls.Add(valueLabel);

            tracker = new SnapTrackBar();
            tracker.Minimum = min;
            tracker.Maximum = max;
            tracker.TickFrequency = tickFreq;
            tracker.SnapStep = tickFreq;
            tracker.SmallChange = 1;
            tracker.LargeChange = tickFreq;
            tracker.BackColor = ThemeHelper.GetBackColor(_darkMode);
            tracker.Location = new Point(14, topY + 21);
            tracker.Size = new Size(432, 32);
            tracker.ValueChanged += new EventHandler(OnSliderChanged);
            Controls.Add(tracker);

            Label lblDesc = new Label();
            lblDesc.Text = description;
            lblDesc.Font = new Font("Segoe UI", 8.2F, FontStyle.Regular);
            lblDesc.ForeColor = ThemeHelper.GetSubTextColor(_darkMode);
            lblDesc.Location = new Point(18, topY + 53);
            lblDesc.Size = new Size(424, 18);
            Controls.Add(lblDesc);

            _toolTip.SetToolTip(lblTitle, tooltipText);
            _toolTip.SetToolTip(valueLabel, tooltipText);
            _toolTip.SetToolTip(tracker, tooltipText);
            _toolTip.SetToolTip(lblDesc, tooltipText);

            _titleLabels.Add(lblTitle);
            _valueLabels.Add(valueLabel);
            _descLabels.Add(lblDesc);
            _trackers.Add(tracker);

            return topY + 82;
        }

        private void SyncFromConfig()
        {
            _isSyncing = true;
            _trkSize.Value = _config.EnlargedSize;
            _trkDistance.Value = _config.MinStrokePx;
            _trkVelocity.Value = _config.MinVelocityPxPerSec;
            _trkReversals.Value = _config.ShakeThreshold;
            _trkWindow.Value = _config.TimeWindowMs;
            _trkDelay.Value = _config.ResetDelayMs;
            _chkAutoUpdate.Checked = _config.AutoCheckUpdates;
            _chkAutoPauseFullscreen.Checked = _config.AutoPauseFullscreen;
            _cmbTheme.SelectedItem = _config.ThemeMode;
            UpdateLabels();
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
        }

        private void ScheduleSave()
        {
            _hasPendingSave = true;
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        private void FlushPendingSave()
        {
            if (_saveTimer != null) _saveTimer.Stop();
            if (_hasPendingSave)
            {
                _hasPendingSave = false;
                _config.Save();
            }
        }

        private void OnSaveTimerTick(object sender, EventArgs e)
        {
            FlushPendingSave();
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
            ScheduleSave();

            if (sender == _trkReversals && _config.ShakeThreshold == 8 && !_hasShownEightShakePrompt && _config.TimeWindowMs < 1000)
            {
                _hasShownEightShakePrompt = true;
                const int recommendedMs = 1100;
                DialogResult res = MessageBox.Show(
                    this,
                    "You set Shake Reversals to 8, which can be hard to finish within the current " +
                    (_config.TimeWindowMs / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + " s detection window.\n\n" +
                    "Would you like to change Shake Detection Window to the recommended 1.10 s?",
                    "ShakeCursor - Recommended Detection Window",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information);

                if (res == DialogResult.Yes)
                {
                    _isSyncing = true;
                    _config.TimeWindowMs = recommendedMs;
                    _trkWindow.Value = recommendedMs;
                    UpdateLabels();
                    FlushPendingSave();
                    _config.Save();
                    _isSyncing = false;
                }
            }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (_isSyncing || _cmbTheme.SelectedItem == null) return;
            _config.ThemeMode = _cmbTheme.SelectedItem.ToString();
            _config.Save();
            ApplyTheme();
        }

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General || _config.ThemeMode != "System") return;
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((MethodInvoker)ApplyTheme);
            }
            catch { }
        }

        public void ApplyTheme()
        {
            _darkMode = ThemeHelper.ResolveDarkMode(_config.ThemeMode);
            Color bg = ThemeHelper.GetBackColor(_darkMode);
            Color fg = ThemeHelper.GetTextColor(_darkMode);
            Color sub = ThemeHelper.GetSubTextColor(_darkMode);
            Color acc = ThemeHelper.GetAccentColor(_darkMode);

            BackColor = bg;
            ForeColor = fg;
            ThemeHelper.ApplyTitleBarTheme(Handle, _darkMode);

            if (_divider != null) _divider.BackColor = ThemeHelper.GetDividerColor(_darkMode);

            foreach (Label l in _titleLabels) l.ForeColor = fg;
            foreach (Label l in _valueLabels) l.ForeColor = acc;
            foreach (Label l in _descLabels) l.ForeColor = sub;
            foreach (SnapTrackBar t in _trackers) t.BackColor = bg;

            _chkAutoUpdate.ForeColor = fg;
            _chkAutoUpdate.BackColor = bg;
            _chkAutoPauseFullscreen.ForeColor = fg;
            _chkAutoPauseFullscreen.BackColor = bg;
            _cmbTheme.BackColor = _darkMode ? Color.FromArgb(48, 48, 52) : Color.White;
            _cmbTheme.ForeColor = fg;

            ThemeHelper.StyleButton(_btnCheckUpdate, _darkMode, false);
            ThemeHelper.StyleButton(_btnAbout, _darkMode, false);
            ThemeHelper.StyleButton(_btnReset, _darkMode, false);
            ThemeHelper.StyleButton(_btnPreview, _darkMode, false);
            ThemeHelper.StyleButton(_btnPause, _darkMode, false);
            ThemeHelper.StyleButton(_btnHide, _darkMode, true);
            RefreshPauseState();
        }

        private void OnAutoUpdateToggled(object sender, EventArgs e)
        {
            if (_isSyncing) return;
            _config.AutoCheckUpdates = _chkAutoUpdate.Checked;
            _config.Save();
        }

        private void OnAutoPauseFullscreenToggled(object sender, EventArgs e)
        {
            if (_isSyncing) return;
            _config.AutoPauseFullscreen = _chkAutoPauseFullscreen.Checked;
            _config.Save();
        }

        private void OnCheckUpdateClick(object sender, EventArgs e)
        {
            _btnCheckUpdate.Enabled = false;
            _btnCheckUpdate.Text = "Checking...";

            UpdateChecker.CheckAsync(delegate(UpdateChecker.UpdateResult res)
            {
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _btnCheckUpdate.Enabled = true;
                        _btnCheckUpdate.Text = "Check Now";

                        if (!res.Success)
                        {
                            MessageBox.Show(
                                this,
                                "Could not check for updates:\n" + res.ErrorMessage,
                                "ShakeCursor Update Check",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                        }
                        else if (res.UpdateAvailable)
                        {
                            DialogResult open = MessageBox.Show(
                                this,
                                "A new version of ShakeCursor (v" + res.LatestVersion + ") is available!\n" +
                                "You are currently running v" + AppInfo.Version + ".\n\n" +
                                "Open the GitHub release page?",
                                "ShakeCursor Update Available",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Information);
                            if (open == DialogResult.Yes)
                            {
                                try { Process.Start(res.ReleaseUrl); } catch { }
                            }
                        }
                        else
                        {
                            MessageBox.Show(
                                this,
                                "You're already up to date (v" + AppInfo.Version + ").",
                                "ShakeCursor Update Check",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                    });
                }
                catch { }
            });
        }

        private void OnAboutClick(object sender, EventArgs e)
        {
            if (_onAbout != null) _onAbout();
        }

        private void OnResetClick(object sender, EventArgs e)
        {
            if (_saveTimer != null) _saveTimer.Stop();
            _hasPendingSave = false;
            _config.ResetDefaults();
            _config.Save();
            SyncFromConfig();
            ApplyTheme();
        }

        private void OnPreviewClick(object sender, EventArgs e)
        {
            if (_onPreview != null) _onPreview();
        }

        private void OnPauseClick(object sender, EventArgs e)
        {
            if (_onTogglePause != null) _onTogglePause();
            RefreshPauseState();
        }

        private void OnHideClick(object sender, EventArgs e)
        {
            FlushPendingSave();
            Hide();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                FlushPendingSave();
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
                if (_saveTimer != null)
                {
                    _saveTimer.Dispose();
                    _saveTimer = null;
                }
                if (_toolTip != null)
                {
                    _toolTip.Dispose();
                    _toolTip = null;
                }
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

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _menuPause;
        private ToolStripMenuItem _menuAutoPauseFs;
        private ToolStripMenuItem _menuStartup;
        private Icon _activeIcon;
        private Icon _pausedIcon;

        private bool _isPaused = false;
        private SynchronizationContext _uiSyncContext;

        private const int WH_MOUSE_LL = 14;
        private const int WM_MOUSEMOVE = 0x0200;
        private const uint IMAGE_CURSOR = 2;
        private const uint LR_LOADFROMFILE = 0x00000010;
        private const uint SPI_SETCURSORS = 0x0057;

        private static readonly uint[] CursorIds = new uint[]
        {
            32512, 32513, 32514, 32515, 32516, 32642, 32643,
            32644, 32645, 32646, 32648, 32649, 32650, 32651
        };

        private static readonly string[] RegNames = new string[]
        {
            "Arrow", "IBeam", "Wait", "Crosshair", "UpArrow", "SizeNWSE", "SizeNESW",
            "SizeWE", "SizeNS", "SizeAll", "No", "Hand", "AppStarting", "Help"
        };

        private static readonly string[] DefaultFiles = new string[]
        {
            "aero_arrow.cur", "beam_r.cur", "aero_busy.ani", "cross_r.cur", "aero_up.cur",
            "aero_nwse.cur", "aero_nesw.cur", "aero_ew.cur", "aero_ns.cur", "aero_move.cur",
            "aero_unavail.cur", "aero_link.cur", "aero_working.ani", "aero_helpsel.cur"
        };

        private Dictionary<uint, string> _cursorPaths = new Dictionary<uint, string>();
        private bool _pathsLoaded = false;

        private IntPtr _hookId = IntPtr.Zero;
        private LowLevelMouseProc _mouseProc;

        private int _lastX = -1;
        private int _lastY = -1;
        private int _lastDirX = 0;
        private int _strokeStartX = -1;
        private long _strokeStartTick = 0;
        private int _shakeCount = 0;
        private long _windowStartTick = 0;
        private long _lastMoveTick = 0;
        private long _previewHoldUntilTick = 0;

        private int _currentSize = 32;

        private System.Windows.Forms.Timer _resetTimer;
        private System.Windows.Forms.Timer _animTimer;
        private int _animStep = 0;
        private int _animStartSize = 32;
        private int _animTargetSize = 32;

        public ShakeCursorContext(bool openSettingsOnStart)
        {
            _uiSyncContext = SynchronizationContext.Current;
            AppConfig.CleanLegacyRegistryRun();
            _config.Load();

            // Crash-safe recovery: if the last run exited while enlarged, restore default cursors
            if (_config.CursorsModified)
            {
                SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
                _config.CursorsModified = false;
                _config.Save();
            }

            _currentSize = _config.DefaultSize;

            LoadCursorPaths();

            _mouseProc = HookCallback;
            _hookId = SetHook(_mouseProc);

            _resetTimer = new System.Windows.Forms.Timer();
            _resetTimer.Interval = 50;
            _resetTimer.Tick += ResetTimer_Tick;

            _animTimer = new System.Windows.Forms.Timer();
            _animTimer.Interval = AppConfig.FrameDelayMs;
            _animTimer.Tick += AnimTimer_Tick;

            InitTrayIcon();

            if (openSettingsOnStart)
            {
                ShowSettings();
            }

            if (_config.AutoCheckUpdates)
            {
                CheckUpdatesSilently();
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
                        DialogResult open = MessageBox.Show(
                            "A new version of ShakeCursor (v" + res.LatestVersion + ") is available!\n" +
                            "You are currently running v" + AppInfo.Version + ".\n\n" +
                            "Open the GitHub release page?",
                            "ShakeCursor Update Available",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);
                        if (open == DialogResult.Yes)
                        {
                            try { Process.Start(res.ReleaseUrl); } catch { }
                        }
                    }, null);
                }
            });
        }

        private void InitTrayIcon()
        {
            _activeIcon = CreateCursorTrayIcon(false);
            _pausedIcon = CreateCursorTrayIcon(true);

            _trayMenu = new ContextMenuStrip();
            _trayMenu.Opening += new System.ComponentModel.CancelEventHandler(OnTrayMenuOpening);

            _menuPause = new ToolStripMenuItem("Pause Shake Detection");
            _menuPause.Click += new EventHandler(OnMenuPauseClick);
            _trayMenu.Items.Add(_menuPause);

            _menuAutoPauseFs = new ToolStripMenuItem("Auto-Pause in Fullscreen");
            _menuAutoPauseFs.Click += new EventHandler(OnMenuAutoPauseFsClick);
            _trayMenu.Items.Add(_menuAutoPauseFs);

            ToolStripMenuItem menuSettings = new ToolStripMenuItem("Open Settings");
            menuSettings.Font = new Font(_trayMenu.Font, FontStyle.Bold);
            menuSettings.Click += new EventHandler(OnMenuSettingsClick);
            _trayMenu.Items.Add(menuSettings);

            _menuStartup = new ToolStripMenuItem("Start at Startup");
            _menuStartup.Click += new EventHandler(OnMenuStartupClick);
            _trayMenu.Items.Add(_menuStartup);

            ToolStripMenuItem menuAbout = new ToolStripMenuItem("About ShakeCursor");
            menuAbout.Click += new EventHandler(OnMenuAboutClick);
            _trayMenu.Items.Add(menuAbout);

            _trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem menuQuit = new ToolStripMenuItem("Quit");
            menuQuit.Click += new EventHandler(OnMenuQuitClick);
            _trayMenu.Items.Add(menuQuit);

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _activeIcon;
            _trayIcon.Text = "ShakeCursor (Active)";
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.DoubleClick += new EventHandler(OnTrayDoubleClick);
            _trayIcon.Visible = true;
        }

        private static Icon CreateCursorTrayIcon(bool paused)
        {
            using (Bitmap bmp = new Bitmap(16, 16))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.None;
                g.Clear(Color.Transparent);

                Point[] arrow = new Point[]
                {
                    new Point(1, 1),
                    new Point(1, 13),
                    new Point(4, 10),
                    new Point(6, 14),
                    new Point(8, 13),
                    new Point(6, 9),
                    new Point(10, 9)
                };

                Color fill = paused ? Color.FromArgb(165, 172, 180) : Color.White;
                Color border = Color.FromArgb(18, 20, 24);

                using (SolidBrush brush = new SolidBrush(fill))
                using (Pen pen = new Pen(border, 1f))
                {
                    g.FillPolygon(brush, arrow);
                    g.DrawPolygon(pen, arrow);
                }

                using (SolidBrush bg = new SolidBrush(Color.FromArgb(220, 18, 20, 24)))
                {
                    g.FillRectangle(bg, 8, 8, 8, 8);
                }

                if (!paused)
                {
                    Point[] playTri = new Point[]
                    {
                        new Point(10, 9),
                        new Point(10, 15),
                        new Point(15, 12)
                    };
                    using (SolidBrush playBrush = new SolidBrush(Color.FromArgb(46, 213, 115)))
                    {
                        g.FillPolygon(playBrush, playTri);
                    }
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
                Icon temp = Icon.FromHandle(hIcon);
                Icon cloned = (Icon)temp.Clone();
                DestroyIcon(hIcon);
                return cloned;
            }
        }

        private void OnTrayMenuOpening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _menuPause.Text = _isPaused ? "Resume Shake Detection" : "Pause Shake Detection";
            _menuAutoPauseFs.Checked = _config.AutoPauseFullscreen;
            _menuStartup.Checked = AppConfig.IsStartupEnabled();
        }

        private void OnMenuPauseClick(object sender, EventArgs e)
        {
            TogglePause();
        }

        private void OnMenuAutoPauseFsClick(object sender, EventArgs e)
        {
            _config.AutoPauseFullscreen = !_config.AutoPauseFullscreen;
            _config.Save();
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.SyncFullscreenCheckbox();
            }
        }

        private void OnMenuSettingsClick(object sender, EventArgs e)
        {
            ShowSettings();
        }

        private void OnMenuAboutClick(object sender, EventArgs e)
        {
            ShowAbout();
        }

        private void OnTrayDoubleClick(object sender, EventArgs e)
        {
            ShowSettings();
        }

        private void OnMenuStartupClick(object sender, EventArgs e)
        {
            if (AppConfig.IsRunningFromStartupFolder())
            {
                DialogResult res = MessageBox.Show(
                    "Remove ShakeCursor from the Windows Startup folder?\n\n" +
                    "• Yes: Moves ShakeCursor.exe to your Desktop, keeps it running for this session, and disables automatic startup on future reboots.\n" +
                    "• No: Keeps Start at Startup enabled.",
                    "ShakeCursor - Disable Startup",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (res == DialogResult.Yes)
                {
                    try
                    {
                        string desktopCopy = AppConfig.DesktopFallbackPath;
                        File.Copy(Application.ExecutablePath, desktopCopy, true);
                        Process.Start(desktopCopy, "--cleanup-startup");
                        ExitThread();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            "Could not move ShakeCursor out of Startup:\n" + ex.Message,
                            "ShakeCursor",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
                return;
            }

            DialogResult installChoice = MessageBox.Show(
                "Proceeding will create a copy of ShakeCursor.exe in your Windows Startup folder so it launches automatically when Windows starts.\n\n" +
                "• Yes: Copy to Startup folder, switch to the installed background process, and enable Startup.\n" +
                "• No: Stay in the current folder with Startup unchecked.",
                "ShakeCursor - Enable Startup",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (installChoice == DialogResult.Yes)
            {
                try
                {
                    string targetExe = AppConfig.StartupTargetPath;
                    File.Copy(Application.ExecutablePath, targetExe, true);
                    Process.Start(targetExe);
                    ExitThread();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Could not copy ShakeCursor to the Startup folder:\n" + ex.Message,
                        "ShakeCursor",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            else
            {
                _menuStartup.Checked = false;
            }
        }

        private void OnMenuQuitClick(object sender, EventArgs e)
        {
            ExitThread();
        }

        private void TogglePause()
        {
            _isPaused = !_isPaused;
            _shakeCount = 0;
            _lastDirX = 0;
            _previewHoldUntilTick = 0;

            if (_isPaused)
            {
                _resetTimer.Stop();
                _animTimer.Stop();
                ApplyCursorSize(_config.DefaultSize);
                _trayIcon.Icon = _pausedIcon;
                _trayIcon.Text = "ShakeCursor (Paused)";
            }
            else
            {
                _trayIcon.Icon = _activeIcon;
                _trayIcon.Text = "ShakeCursor (Active)";
            }

            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.RefreshPauseState();
            }
        }

        private bool IsPaused()
        {
            return _isPaused;
        }

        private void ShowSettings()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _settingsForm = new SettingsForm(_config, TriggerPreview, TogglePause, IsPaused, ShowAbout);
                if (_activeIcon != null) _settingsForm.Icon = _activeIcon;
            }
            _settingsForm.RefreshPauseState();
            _settingsForm.Show();
            _settingsForm.WindowState = FormWindowState.Normal;
            _settingsForm.Activate();
        }

        private void ShowAbout()
        {
            using (AboutForm about = new AboutForm(_config))
            {
                if (_activeIcon != null) about.Icon = _activeIcon;
                if (_settingsForm != null && !_settingsForm.IsDisposed && _settingsForm.Visible)
                {
                    about.ShowDialog(_settingsForm);
                }
                else
                {
                    about.StartPosition = FormStartPosition.CenterScreen;
                    about.ShowDialog();
                }
            }
        }

        private void SetCursorsModifiedFlag(bool modified)
        {
            if (_config.CursorsModified != modified)
            {
                _config.CursorsModified = modified;
                _config.Save();
            }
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
                    if (key != null)
                    {
                        object val = key.GetValue(RegNames[i]);
                        if (val != null)
                        {
                            path = Environment.ExpandEnvironmentVariables(val.ToString().Trim());
                        }
                    }

                    if (string.IsNullOrEmpty(path) || !File.Exists(path))
                    {
                        string fallback = Path.Combine(winCursors, DefaultFiles[i]);
                        if (File.Exists(fallback)) path = fallback;
                    }

                    if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    {
                        _cursorPaths[CursorIds[i]] = path;
                    }
                }
            }
            _pathsLoaded = true;
        }

        private void ApplyCursorSize(int size)
        {
            if (size == _currentSize)
            {
                return;
            }

            if (size <= _config.DefaultSize)
            {
                SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
                _currentSize = _config.DefaultSize;
                SetCursorsModifiedFlag(false);
                SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
                return;
            }

            if (!_pathsLoaded)
            {
                LoadCursorPaths();
            }

            if (!_config.CursorsModified)
            {
                SetCursorsModifiedFlag(true);
            }

            foreach (KeyValuePair<uint, string> kv in _cursorPaths)
            {
                IntPtr hCur = LoadImageW(IntPtr.Zero, kv.Value, IMAGE_CURSOR, size, size, LR_LOADFROMFILE);
                if (hCur != IntPtr.Zero)
                {
                    if (!SetSystemCursor(hCur, kv.Key))
                    {
                        DestroyCursor(hCur);
                    }
                }
            }
            _currentSize = size;
        }

        private void StartScaleAnimation(int targetSize)
        {
            if (_animTargetSize == targetSize && (_animTimer.Enabled || _currentSize == targetSize))
                return;

            _animStartSize = _currentSize;
            _animTargetSize = targetSize;
            _animStep = 0;
            _animTimer.Start();
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            _animStep++;
            if (_animStep >= AppConfig.AnimSteps)
            {
                _animTimer.Stop();
                ApplyCursorSize(_animTargetSize);
                return;
            }

            double t = (double)_animStep / AppConfig.AnimSteps;
            double ease = 1.0 - Math.Pow(1.0 - t, 3.0);
            int nextSize = (int)Math.Round(_animStartSize + (_animTargetSize - _animStartSize) * ease);
            ApplyCursorSize(nextSize);
        }

        private void TriggerEnlarge()
        {
            if (_isPaused) return;
            if (_config.AutoPauseFullscreen && FullscreenHelper.IsFullscreenAppActive())
            {
                _shakeCount = 0;
                return;
            }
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
                if (now >= _previewHoldUntilTick)
                {
                    _previewHoldUntilTick = 0;
                    _resetTimer.Stop();
                    StartScaleAnimation(_config.DefaultSize);
                }
                return;
            }

            double idleMs = (now - _lastMoveTick) * 1000.0 / Stopwatch.Frequency;
            double effectiveDelayMs = 45.0 + (double)_config.ResetDelayMs;
            if (idleMs >= effectiveDelayMs)
            {
                _resetTimer.Stop();
                StartScaleAnimation(_config.DefaultSize);
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (!_isPaused && nCode >= 0 && wParam == (IntPtr)WM_MOUSEMOVE)
            {
                MSLLHOOKSTRUCT hookStruct = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(MSLLHOOKSTRUCT));
                int x = hookStruct.pt.x;
                int y = hookStruct.pt.y;
                long now = Stopwatch.GetTimestamp();

                if (_lastX != -1)
                {
                    double dt = (now - _lastMoveTick) / (double)Stopwatch.Frequency;
                    int dx = x - _lastX;

                    if (dt > 0.15)
                    {
                        _shakeCount = 0;
                        _lastDirX = 0;
                        _strokeStartX = x;
                        _strokeStartTick = now;
                    }
                    else if (Math.Abs(dx) >= 2)
                    {
                        int dirX = dx > 0 ? 1 : -1;

                        if (_lastDirX == 0)
                        {
                            _lastDirX = dirX;
                            _strokeStartX = _lastX;
                            _strokeStartTick = _lastMoveTick;
                        }
                        else if (dirX != _lastDirX)
                        {
                            int strokeDist = Math.Abs(_lastX - _strokeStartX);
                            double strokeTime = (_lastMoveTick - _strokeStartTick) / (double)Stopwatch.Frequency;
                            double velocity = strokeTime > 0.001 ? strokeDist / strokeTime : 0;

                            if (strokeDist >= _config.MinStrokePx && velocity >= _config.MinVelocityPxPerSec)
                            {
                                double windowElapsed = (now - _windowStartTick) / (double)Stopwatch.Frequency;
                                if (_shakeCount == 0 || windowElapsed > _config.TimeWindowSec)
                                {
                                    _shakeCount = 1;
                                    _windowStartTick = now;
                                }
                                else
                                {
                                    _shakeCount++;
                                }

                                if (_shakeCount >= _config.ShakeThreshold)
                                {
                                    _shakeCount = 0;
                                    TriggerEnlarge();
                                }
                            }
                            else
                            {
                                _shakeCount = 0;
                            }

                            _lastDirX = dirX;
                            _strokeStartX = _lastX;
                            _strokeStartTick = _lastMoveTick;
                        }
                    }
                }

                _lastX = x;
                _lastY = y;
                _lastMoveTick = now;
            }

            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        protected override void Dispose(bool disposing)
        {
            if (_resetTimer != null)
            {
                _resetTimer.Stop();
                _resetTimer.Dispose();
                _resetTimer = null;
            }
            if (_animTimer != null)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
                _animTimer = null;
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_trayMenu != null)
            {
                _trayMenu.Dispose();
                _trayMenu = null;
            }
            if (_activeIcon != null)
            {
                _activeIcon.Dispose();
                _activeIcon = null;
            }
            if (_pausedIcon != null)
            {
                _pausedIcon.Dispose();
                _pausedIcon = null;
            }
            if (_hookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
            SystemParametersInfoW(SPI_SETCURSORS, 0, IntPtr.Zero, 0);
            SetCursorsModifiedFlag(false);
            base.Dispose(disposing);
        }

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        private static IntPtr SetHook(LowLevelMouseProc proc)
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                return SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadImageW(IntPtr hInst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetSystemCursor(IntPtr hcur, uint id);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyCursor(IntPtr hCursor);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);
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
                if (string.Equals(args[i], "--settings", StringComparison.OrdinalIgnoreCase))
                {
                    openSettings = true;
                }
                else if (string.Equals(args[i], "--cleanup-startup", StringComparison.OrdinalIgnoreCase))
                {
                    cleanupStartup = true;
                }
            }

            if (cleanupStartup)
            {
                AppConfig.DeleteStartupCopyWithRetry();
            }
            else if (TryInstallToStartup())
            {
                return;
            }

            Application.Run(new ShakeCursorContext(openSettings));
        }

        private static bool TryInstallToStartup()
        {
            try
            {
                if (AppConfig.IsRunningFromStartupFolder())
                {
                    return false;
                }

                string startupPath = AppConfig.StartupTargetPath;

                if (File.Exists(startupPath))
                {
                    Version currentVer;
                    Version existingVer;
                    bool hasCurrent = Version.TryParse(AppInfo.Version, out currentVer);
                    bool hasExisting = false;

                    try
                    {
                        FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(startupPath);
                        string rawExisting = fvi.ProductVersion;
                        if (string.IsNullOrEmpty(rawExisting)) rawExisting = fvi.FileVersion;
                        if (!string.IsNullOrEmpty(rawExisting))
                        {
                            Match m = Regex.Match(rawExisting.Trim(), @"^\d+(\.\d+){1,3}");
                            if (m.Success)
                            {
                                hasExisting = Version.TryParse(m.Value, out existingVer);
                            }
                            else
                            {
                                existingVer = null;
                            }
                        }
                        else
                        {
                            existingVer = null;
                        }
                    }
                    catch
                    {
                        existingVer = null;
                    }

                    if (hasCurrent && (!hasExisting || currentVer > existingVer))
                    {
                        int currentPid = Process.GetCurrentProcess().Id;
                        Process[] procs = Process.GetProcessesByName("ShakeCursor");
                        for (int i = 0; i < procs.Length; i++)
                        {
                            try
                            {
                                if (procs[i].Id != currentPid)
                                {
                                    procs[i].Kill();
                                    procs[i].WaitForExit(2000);
                                }
                            }
                            catch { }
                            finally
                            {
                                procs[i].Dispose();
                            }
                        }

                        if (AppConfig.ReplaceStartupCopyWithRetry(Application.ExecutablePath))
                        {
                            Process.Start(startupPath);
                            return true;
                        }
                    }

                    return false;
                }

                DialogResult choice = MessageBox.Show(
                    "Would you like to install ShakeCursor into your Windows Startup folder so it runs automatically in the background?\n\n" +
                    "• Yes: Copies ShakeCursor.exe to Startup and opens Settings.\n" +
                    "• No: Runs once from the current folder without installing.",
                    "ShakeCursor - First-Time Setup",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (choice == DialogResult.Yes)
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