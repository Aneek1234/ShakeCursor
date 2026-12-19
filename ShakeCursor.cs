using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ShakeCursor")]
[assembly: AssemblyDescription("Lightweight macOS-style Shake-to-Locate cursor utility for Windows")]
[assembly: AssemblyProduct("ShakeCursor")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Aneek")]
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyFileVersion("1.1.1.0")]

namespace ShakeCursor
{
    public class AppConfig
    {
        public int DefaultSize = 32;
        public int EnlargedSize = 96;
        public int MinStrokePx = 80;
        public int MinVelocityPxPerSec = 1200;
        public int ShakeThreshold = 4;
        public int TimeWindowMs = 550;      // 100 - 1500 ms (0.10 s - 1.50 s)
        public int ResetDelayMs = 500;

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

        public void ResetDefaults()
        {
            DefaultSize = 32;
            EnlargedSize = 96;
            MinStrokePx = 80;
            MinVelocityPxPerSec = 1200;
            ShakeThreshold = 4;
            TimeWindowMs = 550;
            ResetDelayMs = 500;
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
                    "ResetDelayMs=" + ResetDelayMs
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

                    int parsed;
                    if (!int.TryParse(val, out parsed)) continue;

                    if (key == "EnlargedSize") EnlargedSize = Clamp(parsed, 32, 128);
                    else if (key == "MinStrokePx") MinStrokePx = Clamp(parsed, 30, 800);
                    else if (key == "MinVelocityPxPerSec") MinVelocityPxPerSec = Clamp(parsed, 400, 2500);
                    else if (key == "ShakeThreshold") ShakeThreshold = Clamp(parsed, 2, 8);
                    else if (key == "TimeWindowMs") TimeWindowMs = Clamp(parsed, 100, 1500);
                    else if (key == "ResetDelayMs") ResetDelayMs = Clamp(parsed, 0, 3000);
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
        private Func<bool> _isPausedGetter;

        private ToolTip _toolTip;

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

        private Button _btnPause;
        private bool _isSyncing = false;

        // Once per app/Windows session prompt flag
        private static bool _hasShownEightShakePrompt = false;

        public SettingsForm(AppConfig config, Action onPreview, Action onTogglePause, Func<bool> isPausedGetter)
        {
            _config = config;
            _onPreview = onPreview;
            _onTogglePause = onTogglePause;
            _isPausedGetter = isPausedGetter;

            Text = "ShakeCursor v1.1.1 - Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(460, 582);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            BackColor = Color.FromArgb(248, 249, 250);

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

            Panel divider = new Panel();
            divider.BackColor = Color.FromArgb(220, 224, 228);
            divider.Location = new Point(16, y + 4);
            divider.Size = new Size(428, 1);
            Controls.Add(divider);

            int btnY = y + 18;

            Button btnReset = new Button();
            btnReset.Text = "Reset Defaults";
            btnReset.Location = new Point(16, btnY);
            btnReset.Size = new Size(98, 32);
            btnReset.Click += new EventHandler(OnResetClick);
            Controls.Add(btnReset);
            _toolTip.SetToolTip(btnReset, "Restore all six sliders to their recommended default values (96 px, 80 px, 1200 px/s, 4 shakes, 0.55 s, 0.5 s).");

            Button btnPreview = new Button();
            btnPreview.Text = "Test Size";
            btnPreview.Location = new Point(120, btnY);
            btnPreview.Size = new Size(82, 32);
            btnPreview.Click += new EventHandler(OnPreviewClick);
            Controls.Add(btnPreview);
            _toolTip.SetToolTip(btnPreview, "Preview your chosen Enlarged Cursor Size for a fixed 1.5 seconds (independent of Shrink-Back Delay).");

            _btnPause = new Button();
            _btnPause.Location = new Point(208, btnY);
            _btnPause.Size = new Size(92, 32);
            _btnPause.Click += new EventHandler(OnPauseClick);
            Controls.Add(_btnPause);

            Button btnHide = new Button();
            btnHide.Text = "Hide to Tray";
            btnHide.Location = new Point(308, btnY);
            btnHide.Size = new Size(136, 32);
            btnHide.BackColor = Color.FromArgb(0, 103, 192);
            btnHide.ForeColor = Color.White;
            btnHide.FlatStyle = FlatStyle.Flat;
            btnHide.Click += new EventHandler(OnHideClick);
            Controls.Add(btnHide);
            _toolTip.SetToolTip(btnHide, "Close this settings window while keeping ShakeCursor active in the system tray (clicking X exits the app completely).");

            SyncFromConfig();
            RefreshPauseState();
        }

        public void RefreshPauseState()
        {
            if (_btnPause == null || _isPausedGetter == null) return;
            bool paused = _isPausedGetter();
            _btnPause.Text = paused ? "Resume" : "Pause";
            _btnPause.ForeColor = paused ? Color.FromArgb(180, 40, 40) : Color.FromArgb(30, 34, 38);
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
            lblTitle.ForeColor = Color.FromArgb(30, 34, 38);
            lblTitle.Location = new Point(18, topY);
            lblTitle.Size = new Size(280, 20);
            Controls.Add(lblTitle);

            valueLabel = new Label();
            valueLabel.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            valueLabel.ForeColor = Color.FromArgb(0, 103, 192);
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
            tracker.Location = new Point(14, topY + 21);
            tracker.Size = new Size(432, 32);
            tracker.ValueChanged += new EventHandler(OnSliderChanged);
            Controls.Add(tracker);

            Label lblDesc = new Label();
            lblDesc.Text = description;
            lblDesc.Font = new Font("Segoe UI", 8.2F, FontStyle.Regular);
            lblDesc.ForeColor = Color.FromArgb(95, 102, 110);
            lblDesc.Location = new Point(18, topY + 53);
            lblDesc.Size = new Size(424, 18);
            Controls.Add(lblDesc);

            _toolTip.SetToolTip(lblTitle, tooltipText);
            _toolTip.SetToolTip(valueLabel, tooltipText);
            _toolTip.SetToolTip(tracker, tooltipText);
            _toolTip.SetToolTip(lblDesc, tooltipText);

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
            _config.Save();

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
                    _config.Save();
                    _isSyncing = false;
                }
            }
        }

        private void OnResetClick(object sender, EventArgs e)
        {
            _config.ResetDefaults();
            _config.Save();
            SyncFromConfig();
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
            Hide();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _toolTip != null)
            {
                _toolTip.Dispose();
                _toolTip = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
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
        private ToolStripMenuItem _menuStartup;
        private Icon _activeIcon;
        private Icon _pausedIcon;

        private bool _isPaused = false;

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
            AppConfig.CleanLegacyRegistryRun();
            _config.Load();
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

            ToolStripMenuItem menuSettings = new ToolStripMenuItem("Open Settings");
            menuSettings.Font = new Font(_trayMenu.Font, FontStyle.Bold);
            menuSettings.Click += new EventHandler(OnMenuSettingsClick);
            _trayMenu.Items.Add(menuSettings);

            _menuStartup = new ToolStripMenuItem("Start at Startup");
            _menuStartup.Click += new EventHandler(OnMenuStartupClick);
            _trayMenu.Items.Add(_menuStartup);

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
            _menuStartup.Checked = AppConfig.IsStartupEnabled();
        }

        private void OnMenuPauseClick(object sender, EventArgs e)
        {
            TogglePause();
        }

        private void OnMenuSettingsClick(object sender, EventArgs e)
        {
            ShowSettings();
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
                _settingsForm = new SettingsForm(_config, TriggerPreview, TogglePause, IsPaused);
                if (_activeIcon != null) _settingsForm.Icon = _activeIcon;
            }
            _settingsForm.RefreshPauseState();
            _settingsForm.Show();
            _settingsForm.WindowState = FormWindowState.Normal;
            _settingsForm.Activate();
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
                SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
                return;
            }

            if (!_pathsLoaded)
            {
                LoadCursorPaths();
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

                if (File.Exists(AppConfig.StartupTargetPath))
                {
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
                    File.Copy(Application.ExecutablePath, AppConfig.StartupTargetPath, true);
                    Process.Start(AppConfig.StartupTargetPath, "--settings");
                    return true;
                }
            }
            catch { }

            return false;
        }
    }
}