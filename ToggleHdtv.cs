using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class ToggleHdtv
{
    private const uint AllPaths = 1, ActivePaths = 2;
    private const uint PathActive = 1;
    private const uint Validate = 0x40, Apply = 0x80, Supplied = 0x20;
    private const uint Save = 0x200, AllowChanges = 0x400;
    private const uint SavedTopology = 0x10, IgnorePathOrder = 0x2000;
    private const uint NoMode = uint.MaxValue;
    private const uint Hdmi = 5, DisplayPort = 10;
    private const string TvModel = "SAM735C", MonitorModel = "SAM7CB0";
    private const string Title = "Samsung HDTV Control";
    private static readonly uint ShowControlsMessage = RegisterWindowMessage("SamsungHDTVControl.ShowControls.2");

    [STAThread]
    private static int Main(string[] args)
    {
        bool check = args.Length == 1 && args[0] == "--check";
        bool startup = args.Length == 1 && args[0] == "--startup";
        try
        {
            if (check)
            {
                Run(true, null);
                return 0;
            }
            using (var mutex = new Mutex(false, @"Local\ToggleSamsungHDTV-SAM735C"))
            {
                try
                {
                    if (!mutex.WaitOne(0))
                    {
                        if (!startup)
                        {
                            IntPtr existingWindow = FindWindow(null, Title);
                            if (existingWindow != IntPtr.Zero)
                                PostMessage(existingWindow, ShowControlsMessage, IntPtr.Zero, IntPtr.Zero);
                        }
                        return 0;
                    }
                }
                catch (AbandonedMutexException) { }
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using (var window = new ControlWindow(startup))
                        Application.Run(window);
                }
                finally { mutex.ReleaseMutex(); }
            }
            return 0;
        }
        catch (Exception error)
        {
            if (check) Console.Error.WriteLine(error.Message);
            else MessageBox.Show(error.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 1;
        }
    }

    private sealed class ControlWindow : Form
    {
        private readonly Label status;
        private readonly Button toggle;
        private readonly NotifyIcon trayIcon;
        private bool tvOn;
        private bool startInTray;
        private bool exiting;
        private int startupAttempts;
        private bool startupFailed;

        public ControlWindow(bool startup)
        {
            startInTray = startup;
            startupAttempts = startup ? 10 : 0;
            Text = Title;
            Font = new Font("Segoe UI", 10F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(360, 164);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            var windowIcon = LoadAppIcon(SystemInformation.IconSize);
            var notificationIcon = LoadAppIcon(SystemInformation.SmallIconSize);
            Icon = windowIcon;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 14, 20, 14),
                ColumnCount = 1,
                RowCount = 3
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var heading = new Label
            {
                AutoSize = true,
                Text = "Samsung HDTV · HDMI",
                Font = new Font(Font, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 4)
            };
            status = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0)
            };
            toggle = new Button
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                MinimumSize = new Size(0, 40),
                Margin = new Padding(0)
            };
            toggle.Click += ChangeOutput;
            layout.Controls.Add(heading, 0, 0);
            layout.Controls.Add(status, 0, 1);
            layout.Controls.Add(toggle, 0, 2);
            Controls.Add(layout);
            ActiveControl = toggle;

            var trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Open controls", null, (sender, args) => ShowControls());
            trayMenu.Items.Add("Exit", null, (sender, args) =>
            {
                exiting = true;
                Close();
            });
            trayIcon = new NotifyIcon { Icon = notificationIcon, Text = Title, ContextMenuStrip = trayMenu, Visible = true };
            trayIcon.DoubleClick += (sender, args) => ShowControls();

            // The desktop shortcut can reach this window even before it has been shown.
            CreateHandle();
            RefreshStatus();
            var refresh = new System.Windows.Forms.Timer { Interval = 2000 };
            refresh.Tick += (sender, args) =>
            {
                ApplyStartupDefault();
                RefreshStatus();
            };
            refresh.Start();
            Disposed += (sender, args) =>
            {
                refresh.Dispose();
                trayIcon.Dispose();
                trayMenu.Dispose();
                notificationIcon.Dispose();
                windowIcon.Dispose();
            };
        }

        private static Icon LoadAppIcon(Size size)
        {
            using (var stream = typeof(ToggleHdtv).Assembly.GetManifestResourceStream("SamsungHdtvIcon"))
                return new Icon(stream, size);
        }

        protected override void SetVisibleCore(bool value)
        {
            base.SetVisibleCore(value && !startInTray);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized) Hide();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.CloseReason == CloseReason.UserClosing && !exiting)
            {
                e.Cancel = true;
                Hide();
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == ShowControlsMessage)
            {
                ShowControls();
                return;
            }
            base.WndProc(ref message);
        }

        private void ShowControls()
        {
            startInTray = false;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void RefreshStatus()
        {
            try
            {
                Mode[] modes;
                Path[] active = Query(ActivePaths, out modes);
                Path displayPort;
                tvOn = GetActiveDisplays(active, out displayPort);
                toggle.Text = tvOn ? "Turn TV output off" : "Turn TV output on";
                trayIcon.Text = tvOn ? "Samsung HDTV output is on" : "Samsung HDTV output is off";
                if (!tvOn)
                    status.Text = "TV output is off. The DisplayPort monitor is active.";
                else if (startupFailed)
                    status.Text = "Windows left the TV output on at sign-in. You can turn it off below.";
                else
                    status.Text = "TV output is on.";
                toggle.Enabled = true;
            }
            catch (Exception error)
            {
                status.Text = error.Message;
                toggle.Text = "TV output unavailable";
                trayIcon.Text = "Samsung HDTV output unavailable";
                toggle.Enabled = false;
            }
        }

        private void ChangeOutput(object sender, EventArgs args)
        {
            startupAttempts = 0;
            startupFailed = false;
            bool turnOn = !tvOn;
            toggle.Enabled = false;
            try
            {
                Run(false, turnOn);
            }
            catch (Exception error)
            {
                MessageBox.Show(this, error.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                RefreshStatus();
            }
        }

        private void ApplyStartupDefault()
        {
            if (startupAttempts == 0) return;
            try
            {
                Run(false, false);
                startupAttempts = 0;
            }
            catch (InvalidOperationException)
            {
                startupAttempts--;
                startupFailed = startupAttempts == 0;
            }
        }
    }

    private static bool GetActiveDisplays(Path[] active, out Path displayPort)
    {
        Path[] monitor = active.Where(p => IsDisplay(p, MonitorModel, DisplayPort)).ToArray();
        int tvCount = active.Count(p => IsDisplay(p, TvModel, Hdmi));
        if (monitor.Length != 1 || active.Length != monitor.Length + tvCount || tvCount > 1)
            throw new InvalidOperationException("Keep the Samsung DisplayPort monitor active and check Settings > System > Display.");
        displayPort = monitor[0];
        return tvCount == 1;
    }

    private static void Run(bool check, bool? requestedOn)
    {
        Mode[] originalModes, unused;
        Path[] original = Query(ActivePaths, out originalModes);
        Path displayPort;
        bool tvOn = GetActiveDisplays(original, out displayPort);
        if (requestedOn == tvOn) return;
        Path[] available = Query(AllPaths, out unused);
        if (check)
        {
            foreach (Path path in original)
                Console.WriteLine("Active: {0}, connector {1}", Model(path), path.Target.Connector);
            foreach (Path path in available.Where(p => p.Target.Available != 0).GroupBy(TargetKey).Select(g => g.First()))
                Console.WriteLine("Available: {0}, connector {1}", Model(path), path.Target.Connector);
        }

        bool turnOn = !tvOn;
        Path[][] candidates;
        Mode[] modes;

        if (turnOn)
        {
            candidates = ExtendedPaths(available, displayPort);
            modes = new Mode[0];
        }
        else
        {
            candidates = new[] { new[] { displayPort } };
            modes = MonitorModes(candidates[0], originalModes);
        }

        int status = 87;
        foreach (Path[] candidate in candidates)
        {
            status = Set(candidate, modes, Validate | Supplied | AllowChanges);
            if (status != 0) continue;
            if (check)
            {
                Console.WriteLine("Windows validated the {0} configuration.", turnOn ? "HDTV on" : "HDTV off");
                if (!turnOn)
                {
                    bool extendValid = ExtendedPaths(available, displayPort)
                        .Any(paths => Set(paths, new Mode[0], Validate | Supplied | AllowChanges) == 0);
                    if (!extendValid) throw new InvalidOperationException("Windows did not validate an extended configuration.");
                    Console.WriteLine("Windows validated the HDTV on configuration.");
                }
                return;
            }

            if (turnOn)
                status = Set(candidate, modes, Apply | SavedTopology | IgnorePathOrder);
            else
                status = Set(candidate, modes, Apply | Supplied | Save | AllowChanges);

            if (turnOn && status != 0)
                status = Set(candidate, modes, Apply | Supplied | Save | AllowChanges);
            if (status != 0) continue;

            Mode[] afterModes;
            Path[] after = Query(ActivePaths, out afterModes);
            bool monitorActive = after.Any(p => TargetKey(p) == TargetKey(displayPort));
            bool tvActive = turnOn && after.Any(p => TargetKey(p) == TargetKey(candidate[1]) &&
                after.Any(m => TargetKey(m) == TargetKey(displayPort) && !SameSource(p, m)));
            if (monitorActive && (turnOn ? tvActive && after.Length == 2 : after.Length == 1))
                return;

            int restored = Set(original, originalModes, Apply | Supplied | Save | AllowChanges);
            throw new InvalidOperationException(restored == 0
                ? "Windows chose a different display configuration. The previous configuration was restored."
                : "Windows chose a different display configuration. Use Settings > System > Display to restore the layout.");
        }
        throw Error(turnOn ? "Windows could not enable the Samsung HDTV" : "Windows could not disconnect the Samsung HDTV", status);
    }

    private static Path[][] ExtendedPaths(Path[] available, Path displayPort)
    {
        Path[] tvPaths = available.Where(p => p.Target.Available != 0 && IsDisplay(p, TvModel, Hdmi)).ToArray();
        if (tvPaths.Select(TargetKey).Distinct().Count() != 1)
            throw new InvalidOperationException("Windows needs to detect one matching Samsung HDTV over HDMI. Check the HDMI cable and turn on the TV if it is asleep.");
        return tvPaths.Where(p => !SameSource(p, displayPort))
            .Select(p => new[] { WithoutModes(displayPort), WithoutModes(p) }).ToArray();
    }

    private static Mode[] MonitorModes(Path[] paths, Mode[] original)
    {
        Path path = paths[0];
        var modes = new List<Mode>(2);
        if (path.Source.ModeIndex < original.Length)
        {
            Mode source = original[path.Source.ModeIndex];
            source.X = 0;
            source.Y = 0;
            path.Source.ModeIndex = (uint)modes.Count;
            modes.Add(source);
        }
        if (path.Target.ModeIndex < original.Length)
        {
            Mode target = original[path.Target.ModeIndex];
            path.Target.ModeIndex = (uint)modes.Count;
            modes.Add(target);
        }
        paths[0] = path;
        return modes.ToArray();
    }

    private static Path WithoutModes(Path path)
    {
        path.Source.ModeIndex = NoMode;
        path.Target.ModeIndex = NoMode;
        path.Target.Refresh = new Rational();
        path.Target.Scanline = 0;
        path.Flags |= PathActive;
        return path;
    }

    private static bool IsDisplay(Path path, string model, uint connector)
    {
        uint actualConnector;
        return Model(path, out actualConnector) == model && actualConnector == connector;
    }

    private static string Model(Path path)
    {
        uint connector;
        return Model(path, out connector);
    }

    private static string Model(Path path, out uint connector)
    {
        var name = new TargetName
        {
            Type = 2, Size = (uint)Marshal.SizeOf(typeof(TargetName)),
            Adapter = path.Target.Adapter, Id = path.Target.Id
        };
        int status = DisplayConfigGetDeviceInfo(ref name);
        connector = name.Connector;
        if (status != 0) return "";
        string[] fields = (name.DevicePath ?? "").Split('#');
        return fields.Length > 1 ? fields[1].ToUpperInvariant() : "";
    }

    private static string TargetKey(Path path)
    {
        return path.Target.Adapter.High + ":" + path.Target.Adapter.Low + ":" + path.Target.Id;
    }

    private static bool SameSource(Path first, Path second)
    {
        return first.Source.Id == second.Source.Id &&
            first.Source.Adapter.Low == second.Source.Adapter.Low &&
            first.Source.Adapter.High == second.Source.Adapter.High;
    }

    private static Path[] Query(uint flags, out Mode[] modes)
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            uint pathCount, modeCount;
            int status = GetDisplayConfigBufferSizes(flags, out pathCount, out modeCount);
            if (status != 0) throw Error("Windows could not read display configuration", status);
            var paths = new Path[Math.Max(1u, pathCount)];
            modes = new Mode[Math.Max(1u, modeCount)];
            status = QueryDisplayConfig(flags, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero);
            if (status == 122) continue; // A display changed while Windows was enumerating paths.
            if (status != 0) throw Error("Windows could not list display paths", status);
            Array.Resize(ref paths, (int)pathCount);
            Array.Resize(ref modes, (int)modeCount);
            return paths;
        }
        throw new InvalidOperationException("The display connections are changing. Wait a moment and try again.");
    }

    private static int Set(Path[] paths, Mode[] modes, uint flags)
    {
        return SetDisplayConfig((uint)paths.Length, paths, (uint)modes.Length,
            modes.Length == 0 ? null : modes, flags);
    }

    private static Exception Error(string operation, int status)
    {
        return new InvalidOperationException(operation + ". " + new Win32Exception(status).Message + " (Windows error " + status + ")");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Luid { public uint Low; public int High; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rational { public uint Numerator, Denominator; }

    [StructLayout(LayoutKind.Sequential)]
    private struct PathSource
    {
        public Luid Adapter;
        public uint Id, ModeIndex, Status;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PathTarget
    {
        public Luid Adapter;
        public uint Id, ModeIndex, Connector, Rotation, Scaling;
        public Rational Refresh;
        public uint Scanline;
        public int Available;
        public uint Status;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Path
    {
        public PathSource Source;
        public PathTarget Target;
        public uint Flags;
    }

    // DISPLAYCONFIG_MODE_INFO has a 48-byte union at offset 16.
    [StructLayout(LayoutKind.Explicit, Size = 64)]
    private struct Mode
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(4)] public uint Id;
        [FieldOffset(8)] public Luid Adapter;
        [FieldOffset(16)] public ulong UnionPart1;
        [FieldOffset(24)] public ulong UnionPart2;
        [FieldOffset(32)] public ulong UnionPart3;
        [FieldOffset(40)] public ulong UnionPart4;
        [FieldOffset(48)] public ulong UnionPart5;
        [FieldOffset(56)] public ulong UnionPart6;
        [FieldOffset(28)] public int X;
        [FieldOffset(32)] public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct TargetName
    {
        public uint Type, Size;
        public Luid Adapter;
        public uint Id, Flags, Connector;
        public ushort Manufacturer, Product;
        public uint ConnectorInstance;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string FriendlyName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DevicePath;
    }

    [DllImport("user32.dll")]
    private static extern int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount);
    [DllImport("user32.dll")]
    private static extern int QueryDisplayConfig(uint flags, ref uint pathCount, [Out] Path[] paths,
        ref uint modeCount, [Out] Mode[] modes, IntPtr topology);
    [DllImport("user32.dll")]
    private static extern int SetDisplayConfig(uint pathCount, [In] Path[] paths, uint modeCount,
        [In] Mode[] modes, uint flags);
    [DllImport("user32.dll")]
    private static extern int DisplayConfigGetDeviceInfo(ref TargetName request);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string message);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string windowName);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
