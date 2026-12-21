// window glue - keeps two windows together in one box.
// build with build.bat (uses the c# compiler that ships with windows, nothing to install).
// written for c# 5 so the built-in csc.exe can compile it.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("window glue")]
[assembly: System.Reflection.AssemblyProduct("window glue")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace WindowGlue
{
    static class Program
    {
        public const string Version = "1.0.0";

        [STAThread]
        static void Main()
        {
            bool created;
            using (Mutex m = new Mutex(true, "WindowGlue_SingleInstance_7f3a", out created))
            {
                if (!created)
                {
                    MessageBox.Show("window glue is already running. look for its icon in the tray.", "window glue");
                    return;
                }
                Native.MakeDpiAware();
                Log.Start();
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Log.Write("error: " + e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Log.Write("crash: " + e.ExceptionObject); };
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new GlueApp());
            }
        }
    }

    // ------------------------------------------------------------------ a small log, so problems can be reported
    static class Log
    {
        static string path;
        public static string FilePath { get { return path; } }

        public static void Start()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WindowGlue");
                Directory.CreateDirectory(dir);
                path = Path.Combine(dir, "log.txt");
                if (File.Exists(path) && new FileInfo(path).Length > 256 * 1024) File.Delete(path);
                Write("---- window glue " + Program.Version + " started on windows " + Environment.OSVersion.Version);
            }
            catch { path = null; }
        }

        public static void Write(string line)
        {
            if (path == null) return;
            try { File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + line + Environment.NewLine); } catch { }
        }
    }

    // ------------------------------------------------------------------ win32
    static class Native
    {
        public delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);
        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public IntPtr dwExtraInfo; }

        public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        public const uint EVENT_SYSTEM_MINIMIZESTART = 0x0016;
        public const uint EVENT_SYSTEM_MINIMIZEEND = 0x0017;
        public const uint EVENT_OBJECT_DESTROY = 0x8001;
        public const uint EVENT_OBJECT_NAMECHANGE = 0x800C;
        public const uint EVENT_SYSTEM_MOVESIZEEND = 0x000B;
        public const uint EVENT_OBJECT_SHOW = 0x8002, EVENT_OBJECT_HIDE = 0x8003, EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
        public const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        public const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

        public const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010, SWP_ASYNCWINDOWPOS = 0x4000;
        public static readonly IntPtr HWND_TOP = IntPtr.Zero;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        public const int SW_SHOWMINNOACTIVE = 7, SW_SHOWNOACTIVATE = 4, SW_RESTORE = 9;
        public const uint GA_ROOT = 2;
        public const uint GW_OWNER = 4;
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x80;
        public const int WS_EX_TOPMOST = 0x8;
        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        public const int DWMWA_CLOAKED = 14;
        public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmod, WinEventDelegate proc, uint idProcess, uint idThread, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hook, int n, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int cmd);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT r, int size);
        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] public static extern int DwmGetWindowAttributeInt(IntPtr hwnd, int attr, out int value, int size);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr l);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint timeout, out IntPtr result);
        [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] static extern IntPtr GetClassLongPtr64(IntPtr h, int idx);
        [DllImport("user32.dll", EntryPoint = "GetClassLongW")] static extern uint GetClassLong32(IntPtr h, int idx);

        // per-monitor dpi awareness so windows land on the right pixels on every screen.
        public static void MakeDpiAware()
        {
            try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; } catch { } // per_monitor_aware_v2
            try { SetProcessDPIAware(); } catch { }
        }

        public static float DpiScale(IntPtr h)
        {
            try { uint d = GetDpiForWindow(h); if (d > 0) return d / 96f; } catch { }
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f;
        }

        public static string TitleOf(IntPtr h)
        {
            int n = GetWindowTextLength(h);
            if (n <= 0) return "";
            StringBuilder sb = new StringBuilder(n + 1);
            GetWindowText(h, sb, sb.Capacity);
            return sb.ToString();
        }

        public static string ClassOf(IntPtr h)
        {
            StringBuilder sb = new StringBuilder(256);
            GetClassName(h, sb, sb.Capacity);
            return sb.ToString();
        }

        public static string ExeOf(IntPtr h)
        {
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            try { using (Process p = Process.GetProcessById((int)pid)) return p.ProcessName; }
            catch { return ""; }
        }

        // the window's own small icon, without hanging if that app is frozen.
        public static Bitmap IconOf(IntPtr h)
        {
            IntPtr hIcon = IntPtr.Zero, r;
            const uint WM_GETICON = 0x007F, SMTO_ABORTIFHUNG = 0x0002;
            if (SendMessageTimeout(h, WM_GETICON, new IntPtr(2), IntPtr.Zero, SMTO_ABORTIFHUNG, 100, out r) != IntPtr.Zero) hIcon = r; // icon_small2
            if (hIcon == IntPtr.Zero && SendMessageTimeout(h, WM_GETICON, IntPtr.Zero, IntPtr.Zero, SMTO_ABORTIFHUNG, 100, out r) != IntPtr.Zero) hIcon = r;
            if (hIcon == IntPtr.Zero && SendMessageTimeout(h, WM_GETICON, new IntPtr(1), IntPtr.Zero, SMTO_ABORTIFHUNG, 100, out r) != IntPtr.Zero) hIcon = r;
            if (hIcon == IntPtr.Zero)
            {
                try { hIcon = IntPtr.Size == 8 ? GetClassLongPtr64(h, -34) : new IntPtr((int)GetClassLong32(h, -34)); } catch { } // gcl_hiconsm
            }
            if (hIcon == IntPtr.Zero) return null;
            try { using (Icon ic = Icon.FromHandle(hIcon)) return ic.ToBitmap(); } catch { return null; }
        }

        // moves a window so its visible edges land exactly on target.
        // windows 10/11 windows have invisible resize borders, so we measure and compensate.
        // live = true while you drag (asynchronous, so a slow app can't freeze the drag)
        public static void PlaceWindow(IntPtr h, Rectangle target, bool live)
        {
            if (IsIconic(h) || IsZoomed(h)) ShowWindow(h, SW_SHOWNOACTIVATE);
            if (IsZoomed(h)) ShowWindow(h, SW_RESTORE);
            RECT wr, fr;
            int l = 0, t = 0, r = 0, b = 0;
            if (GetWindowRect(h, out wr) &&
                DwmGetWindowAttribute(h, DWMWA_EXTENDED_FRAME_BOUNDS, out fr, Marshal.SizeOf(typeof(RECT))) == 0)
            {
                l = fr.Left - wr.Left; t = fr.Top - wr.Top; r = wr.Right - fr.Right; b = wr.Bottom - fr.Bottom;
            }
            SetWindowPos(h, IntPtr.Zero, target.X - l, target.Y - t, target.Width + l + r, target.Height + t + b,
                SWP_NOZORDER | SWP_NOACTIVATE | (live ? SWP_ASYNCWINDOWPOS : 0));
        }

        public static Rectangle VisibleRect(IntPtr h)
        {
            RECT fr;
            if (DwmGetWindowAttribute(h, DWMWA_EXTENDED_FRAME_BOUNDS, out fr, Marshal.SizeOf(typeof(RECT))) != 0)
                GetWindowRect(h, out fr);
            return Rectangle.FromLTRB(fr.Left, fr.Top, fr.Right, fr.Bottom);
        }

        public static void PutBelow(IntPtr h, IntPtr above)
        {
            SetWindowPos(h, above, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        public static void SetTopmost(IntPtr h, bool on)
        {
            SetWindowPos(h, on ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        // true if a is above b in the stack of windows
        public static bool IsAbove(IntPtr a, IntPtr b)
        {
            IntPtr h = a;
            for (int i = 0; i < 2000 && h != IntPtr.Zero; i++)
            {
                h = GetWindow(h, 2); // gw_hwndnext = the window below
                if (h == b) return true;
            }
            return false;
        }

        public static string Describe(IntPtr h)
        {
            if (h == IntPtr.Zero) return "(none)";
            return ExeOf(h) + " \"" + TitleOf(h) + "\" " + h.ToString("X");
        }

        public static bool IsTopmost(IntPtr h)
        {
            return (GetWindowLong(h, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0;
        }
    }

    // ------------------------------------------------------------------ tiny ini reader
    static class Ini
    {
        public static Dictionary<string, string> Read(string path)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(path)) return d;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#") || line.StartsWith("[")) continue;
                int i = line.IndexOf('=');
                if (i <= 0) continue;
                d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
            }
            return d;
        }

        public static string Get(Dictionary<string, string> d, string k, string def)
        {
            string v;
            return d.TryGetValue(k, out v) && v.Length > 0 ? v : def;
        }

        public static int GetInt(Dictionary<string, string> d, string k, int def)
        {
            int v;
            return int.TryParse(Get(d, k, ""), out v) ? v : def;
        }

        public static double GetDouble(Dictionary<string, string> d, string k, double def)
        {
            double v;
            return double.TryParse(Get(d, k, ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : def;
        }

        public static bool GetBool(Dictionary<string, string> d, string k, bool def)
        {
            string v = Get(d, k, "").ToLowerInvariant();
            if (v == "1" || v == "true" || v == "yes" || v == "on") return true;
            if (v == "0" || v == "false" || v == "no" || v == "off") return false;
            return def;
        }

        public static Color GetColor(Dictionary<string, string> d, string k, Color def)
        {
            string v = Get(d, k, "");
            if (v.Length == 0) return def;
            try
            {
                if (v.StartsWith("#") && v.Length == 9) return Color.FromArgb(Convert.ToInt32(v.Substring(1), 16)); // #aarrggbb
                return ColorTranslator.FromHtml(v);
            }
            catch { return def; }
        }
    }

    // ------------------------------------------------------------------ skin
    class Skin
    {
        public static readonly string[] ButtonIds = { "left", "right", "swap", "layout", "pin", "snap", "hide" };

        public string Name = "Default";
        public string Title = "window glue";
        // sizes at 100% scaling; the box multiplies them for high-dpi screens
        public int BarHeight = 36, BorderWidth = 6, Gap = 8, ButtonSize = 26, CornerRadius = 6, AccentLine = 2;
        public double Opacity = 1.0;
        public bool ShowWindowNames = true;
        public Color BorderColor = Color.FromArgb(27, 28, 43);
        public Color BarColor = Color.FromArgb(30, 31, 46);
        public Color TextColor = Color.FromArgb(242, 242, 242);
        public Color AccentColor = Color.FromArgb(124, 92, 255);
        public Color Accent2Color = Color.FromArgb(62, 199, 255);
        public Color DividerColor = Color.FromArgb(42, 43, 64);
        public Color EmptySlotColor = Color.FromArgb(20, 21, 33);
        public string FontName = "Segoe UI";
        public float FontSize = 9f;
        public bool FontBold;
        public Image Bar, Border, Divider, Logo, EmptySlot;
        public Dictionary<string, Image> Buttons = new Dictionary<string, Image>();
        public Icon TrayIcon;

        static Image LoadImage(string folder, string file)
        {
            string p = Path.Combine(folder, file);
            if (!File.Exists(p)) return null;
            try
            {
                using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(p)))
                using (Image img = Image.FromStream(ms))
                    return new Bitmap(img); // copy, so the file is not locked while you edit it
            }
            catch { return null; }
        }

        static Color NotKey(Color c)
        {
            // pure magenta is the see-through colour; nudge it so a skin can't punch holes by accident
            return (c.R == 255 && c.G == 0 && c.B == 255) ? Color.FromArgb(c.A, 254, 0, 254) : c;
        }

        public static Skin Load(string folder)
        {
            Skin s = new Skin();
            if (folder == null || !Directory.Exists(folder)) return s;
            s.Name = Path.GetFileName(folder);
            Dictionary<string, string> d = Ini.Read(Path.Combine(folder, "skin.ini"));
            s.Title = Ini.Get(d, "Title", s.Title);
            s.BarHeight = Math.Max(24, Ini.GetInt(d, "BarHeight", s.BarHeight));
            s.BorderWidth = Math.Max(0, Ini.GetInt(d, "BorderWidth", s.BorderWidth));
            s.Gap = Math.Max(4, Ini.GetInt(d, "Gap", s.Gap));
            s.ButtonSize = Math.Max(16, Math.Min(s.BarHeight - 4, Ini.GetInt(d, "ButtonSize", s.ButtonSize)));
            s.CornerRadius = Math.Max(0, Ini.GetInt(d, "ButtonCornerRadius", s.CornerRadius));
            s.AccentLine = Math.Max(0, Ini.GetInt(d, "AccentLine", s.AccentLine));
            s.Opacity = Math.Max(0.3, Math.Min(1.0, Ini.GetDouble(d, "Opacity", 1.0)));
            s.ShowWindowNames = Ini.GetBool(d, "ShowWindowNames", true);
            s.BorderColor = NotKey(Ini.GetColor(d, "BorderColor", s.BorderColor));
            s.BarColor = NotKey(Ini.GetColor(d, "BarColor", s.BarColor));
            s.TextColor = NotKey(Ini.GetColor(d, "TextColor", s.TextColor));
            s.AccentColor = NotKey(Ini.GetColor(d, "AccentColor", s.AccentColor));
            s.Accent2Color = NotKey(Ini.GetColor(d, "Accent2Color", s.AccentColor));
            s.DividerColor = NotKey(Ini.GetColor(d, "DividerColor", s.DividerColor));
            s.EmptySlotColor = NotKey(Ini.GetColor(d, "EmptySlotColor", s.EmptySlotColor));
            s.FontName = Ini.Get(d, "Font", s.FontName);
            s.FontSize = (float)Math.Max(6, Math.Min(20, Ini.GetDouble(d, "FontSize", 9)));
            s.FontBold = Ini.GetBool(d, "FontBold", false);
            s.Bar = LoadImage(folder, "bar.png");
            s.Border = LoadImage(folder, "border.png");
            s.Divider = LoadImage(folder, "divider.png");
            s.Logo = LoadImage(folder, "logo.png");
            s.EmptySlot = LoadImage(folder, "empty.png");
            foreach (string id in ButtonIds)
            {
                Image img = LoadImage(folder, "btn_" + id + ".png");
                if (img != null) s.Buttons[id] = img;
            }
            string ico = Path.Combine(folder, "tray.ico");
            if (File.Exists(ico)) { try { s.TrayIcon = new Icon(ico); } catch { } }
            return s;
        }
    }

    // ------------------------------------------------------------------ the box
    // ------------------------------------------------------------------ the box
    // the box is drawn behind the two glued windows. where a window really sits in its slot, the box
    // leaves a see-through hole so nothing covers the window. where a slot has no window (empty,
    // minimized, maximized elsewhere), the box paints a solid card instead, so you never stare at
    // an empty hole and never click through to the desktop by accident.
    class BoxForm : Form
    {
        class Btn { public string Id, Text, Tip; public Rectangle R; }

        readonly GlueApp app;
        Skin skin;
        public string Status;
        readonly List<Btn> buttons = new List<Btn>();
        readonly ToolTip tip = new ToolTip();
        string hover, pressed;
        bool draggingDivider;
        public bool InMoveLoop;

        float scale = 1f;
        Font font, smallFont, bigFont;

        public static readonly Color Key = Color.FromArgb(255, 0, 255);

        public BoxForm(GlueApp app, Skin skin)
        {
            this.app = app;
            Text = "window glue box";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Key;
            TransparencyKey = Key;
            AutoScaleMode = AutoScaleMode.None;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Skin = skin;
        }

        public Skin Skin
        {
            get { return skin; }
            set { skin = value; Opacity = value.Opacity; UpdateScale(true); Invalidate(); }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 /*WS_EX_NOACTIVATE*/ | 0x80 /*WS_EX_TOOLWINDOW: not in Alt+Tab*/;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateScale(true); }

        void UpdateScale(bool force)
        {
            float s = IsHandleCreated ? Native.DpiScale(Handle) : 1f;
            if (!force && Math.Abs(s - scale) < 0.01f && font != null) return;
            scale = s;
            if (font != null) font.Dispose();
            if (smallFont != null) smallFont.Dispose();
            if (bigFont != null) bigFont.Dispose();
            float px = skin.FontSize * 96f / 72f * scale;
            try { font = new Font(skin.FontName, px, skin.FontBold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }
            catch { font = new Font("Segoe UI", px, FontStyle.Regular, GraphicsUnit.Pixel); }
            smallFont = new Font(font.FontFamily, px * 0.92f, FontStyle.Regular, GraphicsUnit.Pixel);
            bigFont = new Font(font.FontFamily, px * 1.35f, FontStyle.Bold, GraphicsUnit.Pixel);
            MinimumSize = new Size(S(460), S(220));
        }

        public int S(int v) { return (int)Math.Round(v * scale); }

        public int BarH { get { return S(skin.BarHeight); } }
        public int BorderW { get { return skin.BorderWidth == 0 ? 0 : Math.Max(1, S(skin.BorderWidth)); } }
        public int GapW { get { return Math.Max(4, S(skin.Gap)); } }
        int BtnS { get { return S(skin.ButtonSize); } }

        // ---- geometry (client coordinates; the form has no border so client == window)
        public Rectangle Content
        {
            get
            {
                int b = BorderW;
                return new Rectangle(b, BarH, Math.Max(0, ClientSize.Width - 2 * b), Math.Max(0, ClientSize.Height - BarH - b));
            }
        }

        // the outer box rectangle that puts the content exactly on screen rect c
        public Rectangle OuterFor(Rectangle c)
        {
            return new Rectangle(c.X - BorderW, c.Y - BarH, c.Width + 2 * BorderW, c.Height + BarH + BorderW);
        }

        bool Stacked { get { return app.Stacked; } }

        int FirstSize
        {
            get
            {
                Rectangle c = Content;
                int len = Stacked ? c.Height : c.Width;
                return (int)Math.Round((len - GapW) * app.Split);
            }
        }

        public Rectangle Slot(int i)
        {
            Rectangle c = Content; int f = FirstSize, g = GapW;
            if (i == 0) return Stacked ? new Rectangle(c.X, c.Y, c.Width, f) : new Rectangle(c.X, c.Y, f, c.Height);
            return Stacked
                ? new Rectangle(c.X, c.Y + f + g, c.Width, c.Height - f - g)
                : new Rectangle(c.X + f + g, c.Y, c.Width - f - g, c.Height);
        }

        public Rectangle DividerRect
        {
            get
            {
                Rectangle c = Content; int f = FirstSize;
                return Stacked ? new Rectangle(c.X, c.Y + f, c.Width, GapW) : new Rectangle(c.X + f, c.Y, GapW, c.Height);
            }
        }

        Rectangle DividerGrip
        {
            get { Rectangle r = DividerRect; if (Stacked) r.Inflate(0, S(3)); else r.Inflate(S(3), 0); return r; }
        }

        public Rectangle ToScreen(Rectangle r) { r.Offset(Location); return r; }

        void LayoutButtons()
        {
            buttons.Clear();
            string first = Stacked ? "top" : "left", second = Stacked ? "bottom" : "right";
            string[][] defs = new string[][] {
                new string[] { "hide",   "\u2013", "hide the box (ctrl+alt+b). the windows stay glued." },
                new string[] { "snap",   "\u21BB", "snap the windows back into the box" },
                new string[] { "pin",    "\u25B2", app.Pinned ? "unpin: let other windows cover the pair again" : "keep the pair on top of everything" },
                new string[] { "layout", "\u25A5", Stacked ? "side by side (ctrl+alt+l)" : "stacked, one above the other (ctrl+alt+l)" },
                new string[] { "swap",   "\u21C4", "swap the two windows (ctrl+alt+s)" },
                new string[] { "right",  "2",      "pick the " + second + " window: press, then click a window" },
                new string[] { "left",   "1",      "pick the " + first + " window: press, then click a window" },
            };
            int s = BtnS;
            int x = ClientSize.Width - BorderW - S(6) - s;
            int y = (BarH - s) / 2;
            foreach (string[] d in defs)
            {
                Btn b = new Btn();
                b.Id = d[0]; b.Text = d[1]; b.Tip = d[2];
                b.R = new Rectangle(x, y, s, s);
                buttons.Add(b);
                x -= s + S(3);
            }
        }

        Btn ButtonAt(Point p)
        {
            foreach (Btn b in buttons) if (b.R.Contains(p)) return b;
            return null;
        }

        static GraphicsPath Rounded(Rectangle r, int rad)
        {
            GraphicsPath gp = new GraphicsPath();
            rad = Math.Min(rad, Math.Min(r.Width, r.Height) / 2);
            if (rad <= 0) { gp.AddRectangle(r); return gp; }
            int d = rad * 2;
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        void FillPart(Graphics g, Rectangle r, Image img, Color fallback, bool tile)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (SolidBrush sb = new SolidBrush(fallback)) g.FillRectangle(sb, r);
            if (img == null) return;
            if (tile)
            {
                using (TextureBrush tb = new TextureBrush(img, WrapMode.Tile))
                {
                    tb.TranslateTransform(r.X, r.Y);
                    g.FillRectangle(tb, r);
                }
            }
            else g.DrawImage(img, r);
        }

        void AccentGradient(Graphics g, Rectangle r, bool vertical)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (LinearGradientBrush lb = new LinearGradientBrush(r, skin.AccentColor, skin.Accent2Color,
                vertical ? LinearGradientMode.Vertical : LinearGradientMode.Horizontal))
                g.FillRectangle(lb, r);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            try { Draw(e.Graphics); }
            catch (Exception ex) { Log.Write("paint failed: " + ex.Message); }
        }

        void Draw(Graphics g)
        {
            UpdateScale(false);
            g.Clear(Key);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            LayoutButtons();

            int W = ClientSize.Width, H = ClientSize.Height, B = BorderW, BH = BarH;

            FillPart(g, new Rectangle(0, BH, B, H - BH), skin.Border, skin.BorderColor, true);
            FillPart(g, new Rectangle(W - B, BH, B, H - BH), skin.Border, skin.BorderColor, true);
            FillPart(g, new Rectangle(0, H - B, W, B), skin.Border, skin.BorderColor, true);

            FillPart(g, new Rectangle(0, 0, W, BH), skin.Bar, skin.BarColor, false);
            if (skin.AccentLine > 0)
            {
                int lh = Math.Max(1, S(skin.AccentLine));
                if (app.GlueOn) AccentGradient(g, new Rectangle(0, BH - lh, W, lh), false);
                else using (SolidBrush sb = new SolidBrush(Color.FromArgb(110, 110, 120))) g.FillRectangle(sb, new Rectangle(0, BH - lh, W, lh));
            }

            Rectangle dv = DividerRect;
            FillPart(g, dv, null, skin.DividerColor, false);
            if (draggingDivider || hover == "divider")
            {
                Rectangle hl = dv;
                if (Stacked) hl.Inflate(-S(40), -Math.Max(0, dv.Height / 2 - S(1))); else hl.Inflate(-Math.Max(0, dv.Width / 2 - S(1)), -S(40));
                AccentGradient(g, hl, !Stacked);
            }
            if (skin.Divider != null && dv.Width > 0 && dv.Height > 0)
            {
                if (Stacked)
                {
                    int gw = Math.Min(dv.Width, skin.Divider.Height * dv.Height / Math.Max(1, skin.Divider.Width));
                    using (Image rot = (Image)skin.Divider.Clone())
                    {
                        rot.RotateFlip(RotateFlipType.Rotate90FlipNone);
                        g.DrawImage(rot, new Rectangle(dv.X + (dv.Width - gw) / 2, dv.Y, gw, dv.Height));
                    }
                }
                else
                {
                    int gh = Math.Min(dv.Height, skin.Divider.Height * dv.Width / Math.Max(1, skin.Divider.Width));
                    g.DrawImage(skin.Divider, new Rectangle(dv.X, dv.Y + (dv.Height - gh) / 2, dv.Width, gh));
                }
            }

            int x = B + S(10);
            if (skin.Logo != null)
            {
                int ls = Math.Min(BH - S(10), S(22));
                g.DrawImage(skin.Logo, new Rectangle(x, (BH - ls) / 2, ls, ls));
                x += ls + S(8);
            }
            int textRight = buttons.Count > 0 ? buttons[buttons.Count - 1].R.Left - S(8) : W - S(8);
            Rectangle textArea = new Rectangle(x, 0, Math.Max(0, textRight - x), BH);
            if (Status != null)
                DrawText(g, Status, font, textArea, skin.AccentColor);
            else if (skin.ShowWindowNames && (app.Wnd(0) != IntPtr.Zero || app.Wnd(1) != IntPtr.Zero))
                DrawChips(g, textArea);
            else
                DrawText(g, app.GlueOn ? skin.Title : skin.Title + "  (paused)", font, textArea, skin.TextColor);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (Btn b in buttons)
            {
                bool active = (b.Id == "left" && app.PickingSlot == 0) || (b.Id == "right" && app.PickingSlot == 1) ||
                              (b.Id == "pin" && app.Pinned);
                if (b.Id == hover || active)
                {
                    using (GraphicsPath gp = Rounded(b.R, S(skin.CornerRadius)))
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(b.Id == pressed || active ? 190 : 100, skin.AccentColor)))
                        g.FillPath(hb, gp);
                }
                Image img;
                if (skin.Buttons.TryGetValue(b.Id, out img))
                {
                    int s = b.R.Width - S(6);
                    Rectangle ir = new Rectangle(b.R.X + (b.R.Width - s) / 2, b.R.Y + (b.R.Height - s) / 2, s, s);
                    if (b.Id == "layout" && Stacked)
                    {
                        using (Image rot = (Image)img.Clone()) { rot.RotateFlip(RotateFlipType.Rotate90FlipNone); g.DrawImage(rot, ir); }
                    }
                    else g.DrawImage(img, ir);
                }
                else
                {
                    TextRenderer.DrawText(g, b.Text, font, b.R, skin.TextColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
            g.SmoothingMode = SmoothingMode.None;

            PaintSlot(g, 0);
            PaintSlot(g, 1);
        }

        static void DrawText(Graphics g, string text, Font f, Rectangle r, Color c)
        {
            TextRenderer.DrawText(g, text, f, r, c,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        void DrawChips(Graphics g, Rectangle area)
        {
            int plus = S(22);
            int each = Math.Max(0, (area.Width - plus) / 2);
            int x = area.X;
            for (int i = 0; i < 2; i++)
            {
                IntPtr h = app.Wnd(i);
                Rectangle r = new Rectangle(x, 0, each, area.Height);
                int ic = S(16);
                if (h == IntPtr.Zero)
                {
                    DrawText(g, "(empty)", smallFont, r, Color.FromArgb(140, skin.TextColor));
                }
                else
                {
                    Bitmap icon = app.IconFor(h);
                    int tx = r.X;
                    if (icon != null) { g.DrawImage(icon, new Rectangle(r.X, (area.Height - ic) / 2, ic, ic)); tx += ic + S(6); }
                    DrawText(g, app.ShortTitle(h), smallFont, new Rectangle(tx, 0, Math.Max(0, r.Right - tx), area.Height), skin.TextColor);
                }
                x += each;
                if (i == 0)
                {
                    TextRenderer.DrawText(g, "+", font, new Rectangle(x, 0, plus, area.Height), skin.AccentColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    x += plus;
                }
            }
        }

        void PaintSlot(Graphics g, int slot)
        {
            Rectangle r = Slot(slot);
            if (r.Width <= 0 || r.Height <= 0) return;
            GlueApp.SlotState st = app.StateOf(slot);
            if (st == GlueApp.SlotState.InPlace) return; // the real window sits here: leave the hole

            using (SolidBrush sb = new SolidBrush(skin.EmptySlotColor)) g.FillRectangle(sb, r);

            bool waiting = app.PickingSlot == slot;
            Rectangle o = r; o.Inflate(-S(10), -S(10));
            if (o.Width > 0 && o.Height > 0)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(Color.FromArgb(waiting ? 230 : 110, skin.AccentColor), Math.Max(1, S(waiting ? 2 : 1))))
                using (GraphicsPath gp = Rounded(o, S(10)))
                {
                    p.DashStyle = DashStyle.Dash;
                    g.DrawPath(p, gp);
                }
                g.SmoothingMode = SmoothingMode.None;
            }

            string side = Stacked ? (slot == 0 ? "top" : "bottom") : (slot == 0 ? "left" : "right");
            string title, hint;
            if (waiting) { title = "click a window"; hint = "it goes on the " + side + ". right-click to cancel."; }
            else if (st == GlueApp.SlotState.Minimized) { title = app.ShortTitle(app.Wnd(slot)); hint = "minimized. click here to bring it back."; }
            else if (st == GlueApp.SlotState.Elsewhere) { title = app.ShortTitle(app.Wnd(slot)); hint = "moved out of the box. click here to put it back."; }
            else { title = "empty " + side + " side"; hint = "click here, then click the window you want.\nor put two windows side by side and press ctrl+alt+g."; }

            int y = r.Y + r.Height / 2 - S(46);
            if (skin.EmptySlot != null && st == GlueApp.SlotState.Empty && !waiting)
            {
                int s = Math.Min(Math.Min(r.Width, r.Height) / 3, S(skin.EmptySlot.Width));
                g.DrawImage(skin.EmptySlot, new Rectangle(r.X + (r.Width - s) / 2, y - s - S(4), s, s));
            }
            else if (st != GlueApp.SlotState.Empty && !waiting)
            {
                Bitmap icon = app.IconFor(app.Wnd(slot));
                if (icon != null) { int s = S(32); g.DrawImage(icon, new Rectangle(r.X + (r.Width - s) / 2, y - s - S(6), s, s)); }
            }
            TextRenderer.DrawText(g, title, bigFont, new Rectangle(r.X + S(14), y, Math.Max(0, r.Width - S(28)), S(30)), skin.TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, hint, font, new Rectangle(r.X + S(14), y + S(32), Math.Max(0, r.Width - S(28)), S(60)), Color.FromArgb(200, skin.TextColor),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        // ---- mouse
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (draggingDivider)
            {
                Rectangle c = Content;
                double split = Stacked
                    ? (e.Y - c.Y - GapW / 2.0) / Math.Max(1, c.Height - GapW)
                    : (e.X - c.X - GapW / 2.0) / Math.Max(1, c.Width - GapW);
                app.SetSplit(split, true);
                return;
            }
            Btn b = ButtonAt(e.Location);
            bool onGrip = !app.Locked && DividerGrip.Contains(e.Location);
            int slot = SlotAt(e.Location);
            string h = b != null ? b.Id : (onGrip ? "divider" : (slot >= 0 ? "slot" + slot : null));
            if (h != hover)
            {
                hover = h;
                tip.SetToolTip(this, b != null ? b.Tip : (onGrip ? "drag to resize, double-click for 50/50" : null));
                Invalidate();
            }
            Cursor = onGrip ? (Stacked ? Cursors.HSplit : Cursors.VSplit) : (slot >= 0 ? Cursors.Hand : Cursors.Default);
        }

        int SlotAt(Point p)
        {
            for (int i = 0; i < 2; i++)
                if (app.StateOf(i) != GlueApp.SlotState.InPlace && Slot(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != null && !draggingDivider) { hover = null; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Btn b = ButtonAt(e.Location);
            if (b != null) { pressed = b.Id; Invalidate(); return; }
            if (!app.Locked && DividerGrip.Contains(e.Location)) { draggingDivider = true; Invalidate(); return; }
            int slot = SlotAt(e.Location);
            if (slot >= 0) pressed = "slot" + slot;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right) { if (app.PickingSlot >= 0) app.CancelPick(); else app.ShowBoxMenu(Cursor.Position); return; }
            if (draggingDivider) { draggingDivider = false; Invalidate(); app.SetSplit(app.Split, false); app.SaveSoon(); return; }
            string p = pressed; pressed = null;
            Invalidate();
            Btn b = ButtonAt(e.Location);
            if (b != null && b.Id == p) { app.OnBoxButton(b.Id); return; }
            int slot = SlotAt(e.Location);
            if (slot >= 0 && p == "slot" + slot) app.OnSlotClicked(slot);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (!app.Locked && DividerGrip.Contains(e.Location)) app.SetSplit(0.5, false);
        }

        protected override void OnLocationChanged(EventArgs e) { base.OnLocationChanged(e); app.OnBoxGeometryChanged(InMoveLoop); }
        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); app.OnBoxGeometryChanged(InMoveLoop); }

        int HitTest(Point p)
        {
            LayoutButtons();
            if (p.Y < BarH && ButtonAt(p) != null) return 1; // htclient: buttons always work
            if (app.Locked) return 1;
            int W = ClientSize.Width, H = ClientSize.Height;
            int g = Math.Max(BorderW, S(6));
            bool l = p.X < g, r = p.X >= W - g, t = p.Y < S(5), b = p.Y >= H - g;
            if (t && l) return 13; if (t && r) return 14; if (b && l) return 16; if (b && r) return 17;
            if (l) return 10; if (r) return 11; if (t) return 12; if (b) return 15;
            if (p.Y < BarH) return 2; // htcaption: drag to move
            return 1;
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x0021: // wm_mouseactivate: never steal focus
                    m.Result = (IntPtr)3; // ma_noactivate
                    return;
                case 0x0312: // wm_hotkey
                    app.OnHotkey(m.WParam.ToInt32());
                    return;
                case 0x00A3: // wm_nclbuttondblclk on the bar: snap instead of maximize
                    app.SnapNow();
                    return;
                case 0x00A4: // wm_ncrbuttondown
                    return;
                case 0x00A5: // wm_ncrbuttonup: right-click on the bar
                    app.ShowBoxMenu(Cursor.Position);
                    return;
                case 0x0231: // wm_entersizemove
                    InMoveLoop = true;
                    break;
                case 0x0232: // wm_exitsizemove
                    base.WndProc(ref m);
                    InMoveLoop = false;
                    app.SnapNow();
                    app.SaveSoon();
                    return;
                case 0x02E0: // wm_dpichanged: moved to a screen with different scaling
                    base.WndProc(ref m);
                    UpdateScale(true);
                    if (!InMoveLoop) app.SnapNow();
                    return;
                case 0x0084: // wm_nchittest
                    base.WndProc(ref m);
                    long lp = m.LParam.ToInt64();
                    Point screen = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
                    m.Result = (IntPtr)HitTest(PointToClient(screen));
                    return;
            }
            base.WndProc(ref m);
        }
    }

    // ------------------------------------------------------------------ the app (tray + glue logic)
    class GlueApp : ApplicationContext
    {
        public enum SlotState { Empty, InPlace, Minimized, Elsewhere }

        readonly IntPtr[] wnd = new IntPtr[2];       // 0 = left/top, 1 = right/bottom
        readonly string[] exe = { "", "" }, title = { "", "" };
        public double Split = 0.5;
        public bool BoxVisible = true, GlueOn = true, MinimizeTogether = true, FollowMoves = true, Stacked, Pinned, Locked;
        public int PickingSlot = -1;

        string skinName = "Midnight";
        Rectangle savedBox = Rectangle.Empty;

        readonly string baseDir, skinsDir, settingsDir, settingsPath;
        readonly uint ownPid;
        Skin skin;
        readonly BoxForm box;
        readonly NotifyIcon tray;
        readonly ContextMenuStrip trayMenu, boxMenu;
        readonly System.Windows.Forms.Timer saveTimer = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer pickTimer = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer settleTimer = new System.Windows.Forms.Timer();
        readonly Dictionary<IntPtr, Bitmap> icons = new Dictionary<IntPtr, Bitmap>();

        readonly Native.WinEventDelegate winEventProc; // keep a reference so it is not garbage collected
        readonly List<IntPtr> winHooks = new List<IntPtr>();
        Native.LowLevelMouseProc mouseProc;
        IntPtr mouseHook = IntPtr.Zero;
        bool pickChain, ready, busy;
        readonly List<string> failedHotkeys = new List<string>();

        const int HK_BOX = 1, HK_GLUE = 2, HK_PICK = 3, HK_LAYOUT = 4, HK_FILL = 5, HK_NARROW = 6, HK_WIDEN = 7, HK_SWAP = 8, HK_RELEASE = 9;

        public IntPtr Wnd(int i) { return wnd[i]; }

        public GlueApp()
        {
            baseDir = AppDomain.CurrentDomain.BaseDirectory;
            skinsDir = Path.Combine(baseDir, "skins");
            settingsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WindowGlue");
            settingsPath = Path.Combine(settingsDir, "settings.ini");
            ownPid = (uint)Process.GetCurrentProcess().Id;
            bool firstRun = !File.Exists(settingsPath);

            LoadSettings();
            skin = Skin.Load(Path.Combine(skinsDir, skinName));
            if (!Directory.Exists(Path.Combine(skinsDir, skinName))) Log.Write("skin folder not found: " + skinName + " (using built-in colours)");

            box = new BoxForm(this, skin);
            IntPtr handle = box.Handle; // create the window now so hotkeys have somewhere to go
            Rectangle r = savedBox;
            if (r.Width < 300 || r.Height < 200 || !OnAnyScreen(r)) r = DefaultBox();
            box.Bounds = r;

            Hotkey(handle, HK_GLUE, Keys.G, "Ctrl+Alt+G");
            Hotkey(handle, HK_BOX, Keys.B, "Ctrl+Alt+B");
            Hotkey(handle, HK_PICK, Keys.P, "Ctrl+Alt+P");
            Hotkey(handle, HK_LAYOUT, Keys.L, "Ctrl+Alt+L");
            Hotkey(handle, HK_FILL, Keys.F, "Ctrl+Alt+F");
            Hotkey(handle, HK_SWAP, Keys.S, "Ctrl+Alt+S");
            Hotkey(handle, HK_RELEASE, Keys.U, "Ctrl+Alt+U");
            Hotkey(handle, HK_NARROW, Keys.OemMinus, "Ctrl+Alt+-");
            Hotkey(handle, HK_WIDEN, Keys.Oemplus, "Ctrl+Alt+=");

            winEventProc = OnWinEvent;
            uint flags = Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS;
            AddHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND, flags);
            AddHook(Native.EVENT_SYSTEM_MOVESIZEEND, Native.EVENT_SYSTEM_MOVESIZEEND, flags);
            AddHook(Native.EVENT_SYSTEM_MINIMIZESTART, Native.EVENT_SYSTEM_MINIMIZEEND, flags);
            AddHook(Native.EVENT_OBJECT_DESTROY, Native.EVENT_OBJECT_HIDE, flags); // destroy, show, hide
            AddHook(Native.EVENT_OBJECT_LOCATIONCHANGE, Native.EVENT_OBJECT_NAMECHANGE, flags); // location, name

            saveTimer.Interval = 800;
            saveTimer.Tick += delegate { saveTimer.Stop(); SaveSettings(); };
            pickTimer.Interval = 20000;
            pickTimer.Tick += delegate { CancelPick(); };
            settleTimer.Interval = 250; // windows send lots of events; look again once things calm down
            settleTimer.Tick += delegate { settleTimer.Stop(); Reconcile(); };

            trayMenu = new ContextMenuStrip();
            trayMenu.Opening += delegate { BuildMenu(trayMenu.Items, true); };
            boxMenu = new ContextMenuStrip();
            boxMenu.Opening += delegate { BuildMenu(boxMenu.Items, false); };

            tray = new NotifyIcon();
            tray.Icon = TrayIconFor(skin);
            tray.ContextMenuStrip = trayMenu;
            tray.Visible = true;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ToggleBox(); };

            Reconnect();
            ready = true;
            if (Pinned) ApplyPin();
            if (BoxVisible) ShowBox(); else Reconcile();

            if (firstRun)
            {
                Balloon("window glue is running",
                    "put two windows side by side and press ctrl+alt+g to glue them. ctrl+alt+b shows or hides the box.");
                SaveSettings();
            }
            else if (failedHotkeys.Count > 0)
            {
                Balloon("some shortcuts are taken", "another app already uses " + string.Join(", ", failedHotkeys.ToArray()) + ". the tray menu still has everything.");
            }
        }

        void AddHook(uint min, uint max, uint flags)
        {
            IntPtr h = Native.SetWinEventHook(min, max, IntPtr.Zero, winEventProc, 0, 0, flags);
            if (h == IntPtr.Zero) Log.Write("could not watch window events " + min.ToString("X") + "-" + max.ToString("X"));
            winHooks.Add(h);
        }

        void Hotkey(IntPtr h, int id, Keys key, string label)
        {
            if (!Native.RegisterHotKey(h, id, Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_NOREPEAT, (uint)key))
            {
                failedHotkeys.Add(label);
                Log.Write("shortcut taken by another app: " + label);
            }
        }

        void Balloon(string title, string text) { tray.ShowBalloonTip(5000, title, text, ToolTipIcon.None); }

        static bool OnAnyScreen(Rectangle r)
        {
            foreach (Screen s in Screen.AllScreens) if (s.WorkingArea.IntersectsWith(r)) return true;
            return false;
        }

        static Rectangle DefaultBox()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w = (int)(wa.Width * 0.8), h = (int)(wa.Height * 0.8);
            return new Rectangle(wa.X + (wa.Width - w) / 2, wa.Y + (wa.Height - h) / 2, w, h);
        }

        static Icon TrayIconFor(Skin s)
        {
            if (s.TrayIcon != null) return s.TrayIcon;
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { return SystemIcons.Application; }
        }

        // ---------------------------------------------------------- window info
        public Bitmap IconFor(IntPtr h)
        {
            if (h == IntPtr.Zero) return null;
            Bitmap b;
            if (icons.TryGetValue(h, out b)) return b;
            b = Native.IconOf(h);
            icons[h] = b;
            return b;
        }

        public string ShortTitle(IntPtr h)
        {
            if (h == IntPtr.Zero) return "";
            string t = Native.TitleOf(h);
            string[] tails = { " - Google Chrome", " - Microsoft\u200b Edge", " - Microsoft Edge", " \u2014 Mozilla Firefox", " - Mozilla Firefox", " - Opera", " - Brave" };
            foreach (string s in tails)
                if (t.EndsWith(s)) { t = t.Substring(0, t.Length - s.Length); break; }
            return t.Length == 0 ? Native.ExeOf(h) : t;
        }

        static bool Valid(IntPtr h) { return h != IntPtr.Zero && Native.IsWindow(h); }

        int SlotOf(IntPtr h) { return h == IntPtr.Zero ? -1 : (h == wnd[0] ? 0 : (h == wnd[1] ? 1 : -1)); }

        public SlotState StateOf(int i)
        {
            IntPtr h = wnd[i];
            if (!Valid(h)) return SlotState.Empty;
            if (Native.IsIconic(h)) return SlotState.Minimized;
            if (Native.IsZoomed(h) || !Native.IsWindowVisible(h)) return SlotState.Elsewhere;
            if (box.InMoveLoop) return SlotState.InPlace; // windows lag a moment behind while you drag the box
            // only count it as in place if it really covers most of its slot (it may have been snapped or moved away)
            Rectangle slot = box.ToScreen(box.Slot(i));
            Rectangle over = Rectangle.Intersect(slot, Native.VisibleRect(h));
            long slotArea = (long)slot.Width * slot.Height;
            if (slotArea > 0 && (over.IsEmpty || (long)over.Width * over.Height < slotArea * 6 / 10)) return SlotState.Elsewhere;
            return SlotState.InPlace;
        }

        // ---------------------------------------------------------- events from windows
        void OnWinEvent(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            if (hwnd == IntPtr.Zero || idObject != 0 || idChild != 0) return; // only whole windows
            int slot = SlotOf(hwnd);
            if (slot < 0) return;
            try { HandleEvent(ev, hwnd, slot); }
            catch (Exception ex) { Log.Write("event " + ev.ToString("X") + " failed: " + ex.Message); }
        }

        void HandleEvent(uint ev, IntPtr hwnd, int slot)
        {
            IntPtr partner = Valid(wnd[1 - slot]) ? wnd[1 - slot] : IntPtr.Zero;

            switch (ev)
            {
                case Native.EVENT_OBJECT_DESTROY:
                    Log.Write("window closed: slot " + (slot + 1));
                    Forget(slot);
                    break;

                case Native.EVENT_OBJECT_NAMECHANGE:
                    box.Invalidate(); // tab or video changed: refresh the names in the bar
                    UpdateTrayText();
                    return;

                case Native.EVENT_SYSTEM_FOREGROUND:
                    // you alt+tabbed (or clicked) to one of the pair: pull the other one up right behind it.
                    if (GlueOn && partner != IntPtr.Zero)
                    {
                        if (Native.IsIconic(partner)) Native.ShowWindow(partner, Native.SW_SHOWNOACTIVATE);
                        Native.PutBelow(partner, hwnd);
                    }
                    if (box.Visible) KeepBoxUnderWindows();
                    break;

                case Native.EVENT_SYSTEM_MINIMIZESTART:
                    if (GlueOn && MinimizeTogether && partner != IntPtr.Zero && !Native.IsIconic(partner))
                        Native.ShowWindow(partner, Native.SW_SHOWMINNOACTIVE);
                    break;

                case Native.EVENT_SYSTEM_MINIMIZEEND:
                    if (GlueOn && partner != IntPtr.Zero)
                    {
                        if (Native.IsIconic(partner)) Native.ShowWindow(partner, Native.SW_SHOWNOACTIVATE);
                        Native.PutBelow(partner, hwnd);
                    }
                    break;

                case Native.EVENT_SYSTEM_MOVESIZEEND:
                    // you dragged or resized one of the glued windows yourself: the box follows it.
                    if (GlueOn && FollowMoves && !busy) Follow(slot);
                    break;
            }
            settleTimer.Stop(); settleTimer.Start();
        }

        // decide, from how the two windows really are right now, whether the box should show and where it sits.
        void Reconcile()
        {
            if (!ready) return;
            try
            {
                SlotState a = StateOf(0), b = StateOf(1);
                bool anyGlued = a != SlotState.Empty || b != SlotState.Empty;
                bool allAway = anyGlued && (a == SlotState.Minimized || a == SlotState.Empty) && (b == SlotState.Minimized || b == SlotState.Empty);
                bool anyMax = (Valid(wnd[0]) && Native.IsZoomed(wnd[0])) || (Valid(wnd[1]) && Native.IsZoomed(wnd[1]));
                bool show = BoxVisible && !allAway && !anyMax;

                if (show && !box.Visible) box.Show();
                if (!show && box.Visible) box.Hide();
                if (show) KeepBoxUnderWindows();
                box.Invalidate();
            }
            catch (Exception ex) { Log.Write("reconcile failed: " + ex.Message); }
        }

        // the box always sits right under the lower of the two windows, so it never covers them.
        void KeepBoxUnderWindows()
        {
            IntPtr a = StateOf(0) == SlotState.InPlace ? wnd[0] : IntPtr.Zero;
            IntPtr b = StateOf(1) == SlotState.InPlace ? wnd[1] : IntPtr.Zero;
            IntPtr lower = a;
            if (a == IntPtr.Zero) lower = b;
            else if (b != IntPtr.Zero && Native.IsAbove(b, a) == false && Native.IsAbove(a, b)) lower = b;
            if (lower != IntPtr.Zero) Native.PutBelow(box.Handle, lower);
        }

        void Follow(int slot)
        {
            IntPtr h = wnd[slot];
            if (!Valid(h) || Native.IsZoomed(h) || Native.IsIconic(h)) return;
            Rectangle now = Native.VisibleRect(h);
            Rectangle was = box.ToScreen(box.Slot(slot));
            if (now == was) return;
            busy = true;
            try
            {
                if (Math.Abs(now.Width - was.Width) <= 2 && Math.Abs(now.Height - was.Height) <= 2)
                {
                    // moved: carry the whole box along
                    box.Location = new Point(box.Left + now.X - was.X, box.Top + now.Y - was.Y);
                }
                else
                {
                    // resized: keep the other window's size and rebuild the box around the new size
                    Rectangle other = box.ToScreen(box.Slot(1 - slot));
                    int g = box.GapW;
                    Rectangle c;
                    if (!Stacked)
                    {
                        c = slot == 0 ? new Rectangle(now.X, now.Y, now.Width + g + other.Width, now.Height)
                                      : new Rectangle(now.X - g - other.Width, now.Y, other.Width + g + now.Width, now.Height);
                        Split = (double)(slot == 0 ? now.Width : other.Width) / Math.Max(1, c.Width - g);
                    }
                    else
                    {
                        c = slot == 0 ? new Rectangle(now.X, now.Y, now.Width, now.Height + g + other.Height)
                                      : new Rectangle(now.X, now.Y - g - other.Height, now.Width, other.Height + g + now.Height);
                        Split = (double)(slot == 0 ? now.Height : other.Height) / Math.Max(1, c.Height - g);
                    }
                    Split = Clamp(Split);
                    box.Bounds = box.OuterFor(c);
                }
                Relayout(false);
                SaveSoon();
            }
            finally { busy = false; }
        }

        // ---------------------------------------------------------- moving windows
        static double Clamp(double s) { return Math.Max(0.1, Math.Min(0.9, s)); }

        public void Relayout(bool live)
        {
            if (!ready) return;
            for (int i = 0; i < 2; i++)
            {
                IntPtr h = wnd[i];
                if (!Valid(h)) continue;
                if (Native.IsIconic(h)) continue; // leave minimized windows minimized
                Rectangle target = box.ToScreen(box.Slot(i));
                Native.PlaceWindow(h, target, live);
            }
            box.Invalidate();
        }

        public void RaiseGroup()
        {
            IntPtr fg = Native.GetForegroundWindow();
            int top = SlotOf(fg) >= 0 ? SlotOf(fg) : 0;
            IntPtr after = Pinned ? Native.HWND_TOPMOST : Native.HWND_TOP;
            uint f = Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE;
            if (box.Visible) Native.SetWindowPos(box.Handle, after, 0, 0, 0, 0, f);
            if (Valid(wnd[1 - top])) Native.SetWindowPos(wnd[1 - top], after, 0, 0, 0, 0, f);
            if (Valid(wnd[top])) Native.SetWindowPos(wnd[top], after, 0, 0, 0, 0, f);
        }

        public void OnBoxGeometryChanged(bool live)
        {
            if (!ready || busy || !box.Visible) return;
            Relayout(live);
        }

        public void SetSplit(double s, bool live)
        {
            Split = Clamp(s);
            Relayout(live);
            if (!live) RaiseGroup();
            SaveSoon();
        }

        // put both windows back in their slots, un-minimizing and un-maximizing them, and bring the pair up.
        public void SnapNow()
        {
            for (int i = 0; i < 2; i++)
                if (Valid(wnd[i]) && (Native.IsIconic(wnd[i]) || Native.IsZoomed(wnd[i]))) Native.ShowWindow(wnd[i], Native.SW_RESTORE);
            Relayout(false);
            if (BoxVisible && !box.Visible) box.Show();
            RaiseGroup();
            Reconcile();
        }

        public void ShowBox()
        {
            BoxVisible = true;
            SnapNow();
            UpdateTrayText();
            SaveSoon();
        }

        public void HideBox()
        {
            BoxVisible = false;
            box.Hide();
            UpdateTrayText();
            SaveSoon();
        }

        public void ToggleBox() { if (BoxVisible) HideBox(); else ShowBox(); }

        void TogglePause()
        {
            GlueOn = !GlueOn;
            Balloon("window glue", GlueOn ? "glue is back on" : "glue paused: the windows act on their own until you turn it back on");
            box.Invalidate();
            UpdateTrayText();
            SaveSoon();
        }

        void ToggleLayout() { Stacked = !Stacked; SnapNow(); SaveSoon(); }

        void TogglePin() { Pinned = !Pinned; ApplyPin(); box.Invalidate(); SaveSoon(); }

        void ApplyPin()
        {
            for (int i = 0; i < 2; i++) if (Valid(wnd[i])) Native.SetTopmost(wnd[i], Pinned);
            Native.SetTopmost(box.Handle, Pinned);
            if (Pinned) RaiseGroup();
        }

        void FillScreen()
        {
            BoxVisible = true;
            box.Bounds = Screen.FromHandle(box.Handle).WorkingArea;
            SnapNow();
            SaveSoon();
        }

        void UpdateTrayText()
        {
            string t = "window glue" + (GlueOn ? "" : " (paused)") + (BoxVisible ? "" : ", box hidden");
            if (Valid(wnd[0]) && Valid(wnd[1])) t += "\n" + ShortTitle(wnd[0]) + " + " + ShortTitle(wnd[1]);
            tray.Text = t.Length > 63 ? t.Substring(0, 60) + "..." : t;
        }

        void Swap()
        {
            IntPtr t = wnd[0]; wnd[0] = wnd[1]; wnd[1] = t;
            string e = exe[0]; exe[0] = exe[1]; exe[1] = e;
            string n = title[0]; title[0] = title[1]; title[1] = n;
            SnapNow();
            SaveSoon();
        }

        void Forget(int slot)
        {
            IntPtr h = wnd[slot];
            Bitmap b;
            if (h != IntPtr.Zero && icons.TryGetValue(h, out b)) { if (b != null) b.Dispose(); icons.Remove(h); }
            wnd[slot] = IntPtr.Zero;
            box.Invalidate();
            UpdateTrayText();
        }

        void Release()
        {
            if (Pinned) { Pinned = false; ApplyPin(); }
            Forget(0); Forget(1);
            exe[0] = exe[1] = title[0] = title[1] = "";
            Log.Write("released both windows");
            Reconcile();
            SaveSoon();
        }

        void SetSlot(int slot, IntPtr h)
        {
            IntPtr old = wnd[slot];
            if (old != IntPtr.Zero && old != h)
            {
                if (Pinned && Valid(old)) Native.SetTopmost(old, false);
                Forget(slot);
            }
            wnd[slot] = h;
            exe[slot] = Native.ExeOf(h);
            title[slot] = Native.TitleOf(h);
            if (Pinned) Native.SetTopmost(h, true);
            Log.Write("slot " + (slot + 1) + " = " + Native.Describe(h));
            UpdateTrayText();
        }

        // ---------------------------------------------------------- the easy way: glue the two windows in front
        List<IntPtr> FrontWindows()
        {
            List<IntPtr> list = new List<IntPtr>();
            Native.EnumWindows(delegate(IntPtr h, IntPtr p)
            {
                if (Native.GetWindow(h, Native.GW_OWNER) == IntPtr.Zero && Native.GetWindowTextLength(h) > 0 &&
                    IsPickable(h) && !Native.IsIconic(h)) list.Add(h);
                return list.Count < 2;
            }, IntPtr.Zero);
            return list;
        }

        void GlueFrontTwo()
        {
            CancelPick();
            List<IntPtr> two = FrontWindows();
            if (two.Count < 2) { Balloon("window glue", "open two windows first, then press ctrl+alt+g."); return; }
            Rectangle a = Native.VisibleRect(two[0]), b = Native.VisibleRect(two[1]);
            Rectangle overlap = Rectangle.Intersect(a, b);
            long overlapArea = overlap.IsEmpty ? 0 : (long)overlap.Width * overlap.Height;
            long smaller = Math.Min((long)a.Width * a.Height, (long)b.Width * b.Height);
            bool sideBySide = overlapArea < smaller / 5; // they barely overlap, so you arranged them already

            if (Native.IsZoomed(two[0])) sideBySide = false;
            if (Native.IsZoomed(two[1])) sideBySide = false;

            if (sideBySide)
            {
                // you already arranged them: keep that arrangement and fit the box around it
                Stacked = Math.Abs(a.Y - b.Y) > Math.Abs(a.X - b.X);
                bool aFirst = Stacked ? a.Y <= b.Y : a.X <= b.X;
                SetSlot(0, aFirst ? two[0] : two[1]);
                SetSlot(1, aFirst ? two[1] : two[0]);
                FitBoxToWindows();
            }
            else
            {
                // they overlap: put them side by side in the box, the one in front on the left
                SetSlot(0, two[0]);
                SetSlot(1, two[1]);
                if (savedBox.Width < 300) box.Bounds = Screen.FromHandle(two[0]).WorkingArea;
                BoxVisible = true;
                SnapNow();
            }
            Balloon("glued", ShortTitle(wnd[0]) + "  +  " + ShortTitle(wnd[1]));
            SaveSoon();
        }

        void FitBoxToWindows()
        {
            if (!Valid(wnd[0]) || !Valid(wnd[1])) { Balloon("window glue", "glue two windows first."); return; }
            for (int i = 0; i < 2; i++) if (Native.IsZoomed(wnd[i]) || Native.IsIconic(wnd[i])) Native.ShowWindow(wnd[i], Native.SW_RESTORE);
            Rectangle a = Native.VisibleRect(wnd[0]), b = Native.VisibleRect(wnd[1]);
            Rectangle u = Rectangle.Union(a, b);
            int gap = box.GapW;
            Split = Stacked ? Clamp((double)a.Height / Math.Max(1, u.Height - gap)) : Clamp((double)a.Width / Math.Max(1, u.Width - gap));
            BoxVisible = true;
            // keep the whole box (bar and borders too) on the screen, even when the windows fill it edge to edge
            Rectangle wa = Screen.FromRectangle(u).WorkingArea;
            Rectangle allowed = new Rectangle(wa.X + box.BorderW, wa.Y + box.BarH, wa.Width - 2 * box.BorderW, wa.Height - box.BarH - box.BorderW);
            if (allowed.IntersectsWith(u)) u = Rectangle.Intersect(u, allowed);
            busy = true;
            try { box.Bounds = box.OuterFor(u); } finally { busy = false; }
            SnapNow();
            SaveSoon();
        }

        // ---------------------------------------------------------- hotkeys and buttons
        public void OnHotkey(int id)
        {
            try
            {
                switch (id)
                {
                    case HK_GLUE: GlueFrontTwo(); break;
                    case HK_BOX: ToggleBox(); break;
                    case HK_PICK: StartPick(0, true); break;
                    case HK_LAYOUT: ToggleLayout(); break;
                    case HK_FILL: FillScreen(); break;
                    case HK_SWAP: Swap(); break;
                    case HK_RELEASE: Release(); break;
                    case HK_NARROW: SetSplit(Split - 0.05, false); break;
                    case HK_WIDEN: SetSplit(Split + 0.05, false); break;
                }
            }
            catch (Exception ex) { Log.Write("shortcut failed: " + ex.Message); }
        }

        public void OnBoxButton(string id)
        {
            switch (id)
            {
                case "left": StartPick(0, false); break;
                case "right": StartPick(1, false); break;
                case "swap": Swap(); break;
                case "layout": ToggleLayout(); break;
                case "pin": TogglePin(); break;
                case "snap": SnapNow(); break;
                case "hide": HideBox(); break;
            }
        }

        public void OnSlotClicked(int slot)
        {
            if (StateOf(slot) == SlotState.Empty) StartPick(slot, false);
            else SnapNow();
        }

        // ---------------------------------------------------------- picking a window by clicking it
        bool IsPickable(IntPtr h)
        {
            if (h == IntPtr.Zero || !Native.IsWindow(h) || !Native.IsWindowVisible(h)) return false;
            if (h == box.Handle) return false;
            uint pid; Native.GetWindowThreadProcessId(h, out pid);
            if (pid == ownPid) return false;
            string cls = Native.ClassOf(h);
            if (cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" || cls == "Progman" || cls == "WorkerW" ||
                cls == "NotifyIconOverflowWindow" || cls == "TopLevelWindowForOverflowXamlIsland" ||
                cls == "Windows.UI.Core.CoreWindow" || cls == "XamlExplorerHostIslandWindow" ||
                cls == "ForegroundStaging" || cls == "MultitaskingViewFrame") return false;
            if ((Native.GetWindowLong(h, Native.GWL_EXSTYLE) & Native.WS_EX_TOOLWINDOW) != 0) return false;
            int cloaked;
            if (Native.DwmGetWindowAttributeInt(h, Native.DWMWA_CLOAKED, out cloaked, 4) == 0 && cloaked != 0) return false;
            return true;
        }

        public void StartPick(int slot, bool chain)
        {
            CancelPick();
            mouseProc = MouseHookProc;
            mouseHook = Native.SetWindowsHookEx(14 /*WH_MOUSE_LL*/, mouseProc, Native.GetModuleHandle(null), 0);
            if (mouseHook == IntPtr.Zero)
            {
                Log.Write("could not start picking (mouse hook refused)");
                Balloon("window glue", "couldn't start picking. put the two windows side by side and press ctrl+alt+g instead.");
                return;
            }
            PickingSlot = slot;
            pickChain = chain;
            string side = Stacked ? (slot == 0 ? "top" : "bottom") : (slot == 0 ? "left" : "right");
            box.Status = "click the window for the " + side + "   (right-click to cancel)";
            BoxVisible = true;
            if (!box.Visible) box.Show();
            box.Invalidate();
            pickTimer.Stop(); pickTimer.Start();
        }

        public void CancelPick()
        {
            pickTimer.Stop();
            if (mouseHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(mouseHook); mouseHook = IntPtr.Zero; }
            PickingSlot = -1;
            box.Status = null;
            box.Invalidate();
        }

        IntPtr MouseHookProc(int n, IntPtr w, IntPtr l)
        {
            try
            {
                if (n >= 0 && PickingSlot >= 0)
                {
                    int msg = w.ToInt32();
                    if (msg == 0x0201) // wm_lbuttondown
                    {
                        Native.MSLLHOOKSTRUCT info = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(l, typeof(Native.MSLLHOOKSTRUCT));
                        IntPtr target = Native.GetAncestor(Native.WindowFromPoint(info.pt), Native.GA_ROOT);
                        if (IsPickable(target))
                        {
                            int slot = PickingSlot;
                            PickingSlot = -2; // ignore further clicks until finishpick runs
                            box.BeginInvoke(new Action(delegate { FinishPick(slot, target); }));
                        }
                    }
                    else if (msg == 0x0204) // wm_rbuttondown cancels
                    {
                        box.BeginInvoke(new Action(CancelPick));
                    }
                }
            }
            catch { }
            return Native.CallNextHookEx(mouseHook, n, w, l);
        }

        void FinishPick(int slot, IntPtr target)
        {
            bool chain = pickChain;
            CancelPick();
            if (target == wnd[1 - slot]) { Swap(); return; } // picked the window from the other side: just swap
            SetSlot(slot, target);
            BoxVisible = true;
            SnapNow();
            SaveSoon();
            if (chain && slot == 0 && !Valid(wnd[1])) StartPick(1, false);
        }

        // after a restart, find the same apps again (by program name, preferring the same title).
        void Reconnect()
        {
            if (exe[0].Length == 0 && exe[1].Length == 0) return;
            List<IntPtr> wins = new List<IntPtr>();
            Native.EnumWindows(delegate(IntPtr h, IntPtr p)
            {
                if (Native.GetWindow(h, Native.GW_OWNER) == IntPtr.Zero && Native.GetWindowTextLength(h) > 0 && IsPickable(h)) wins.Add(h);
                return true;
            }, IntPtr.Zero);
            IntPtr a = Find(wins, exe[0], title[0], IntPtr.Zero);
            IntPtr b = Find(wins, exe[1], title[1], a);
            if (a != IntPtr.Zero) wnd[0] = a;
            if (b != IntPtr.Zero) wnd[1] = b;
            Log.Write("reconnected: 1 = " + Native.Describe(wnd[0]) + ", 2 = " + Native.Describe(wnd[1]));
        }

        static IntPtr Find(List<IntPtr> wins, string exeName, string titleText, IntPtr exclude)
        {
            if (exeName.Length == 0) return IntPtr.Zero;
            IntPtr fallback = IntPtr.Zero;
            foreach (IntPtr h in wins)
            {
                if (h == exclude || !string.Equals(Native.ExeOf(h), exeName, StringComparison.OrdinalIgnoreCase)) continue;
                if (Native.TitleOf(h) == titleText) return h;
                if (fallback == IntPtr.Zero) fallback = h;
            }
            return fallback;
        }

        // ---------------------------------------------------------- menus
        public void ShowBoxMenu(Point screen) { boxMenu.Show(screen); }

        static ToolStripMenuItem Item(string text, string keys, bool check, EventHandler click)
        {
            ToolStripMenuItem i = new ToolStripMenuItem(text);
            if (keys != null) i.ShortcutKeyDisplayString = keys;
            i.Checked = check;
            i.Click += delegate(object s, EventArgs e)
            {
                try { click(s, e); }
                catch (Exception ex) { Log.Write("menu '" + text + "' failed: " + ex.Message); }
            };
            return i;
        }

        void BuildMenu(ToolStripItemCollection items, bool full)
        {
            items.Clear();
            ToolStripMenuItem head = new ToolStripMenuItem("window glue " + Program.Version);
            head.Enabled = false;
            head.Font = new Font(head.Font, FontStyle.Bold);
            items.Add(head);
            items.Add(Item("glue the two front windows", "Ctrl+Alt+G", false, delegate { GlueFrontTwo(); }));
            items.Add(Item("show box", "Ctrl+Alt+B", BoxVisible, delegate { ToggleBox(); }));
            items.Add(new ToolStripSeparator());
            string a = Stacked ? "top" : "left", b = Stacked ? "bottom" : "right";
            items.Add(Item("pick both by clicking", "Ctrl+Alt+P", false, delegate { StartPick(0, true); }));
            items.Add(Item("pick " + a + " window" + Describe(wnd[0]), null, false, delegate { StartPick(0, false); }));
            items.Add(Item("pick " + b + " window" + Describe(wnd[1]), null, false, delegate { StartPick(1, false); }));
            items.Add(Item("swap", "Ctrl+Alt+S", false, delegate { Swap(); }));

            ToolStripMenuItem layout = new ToolStripMenuItem("layout");
            layout.DropDownItems.Add(Item("side by side", null, !Stacked, delegate { if (Stacked) ToggleLayout(); }));
            layout.DropDownItems.Add(Item("stacked (one above the other)", null, Stacked, delegate { if (!Stacked) ToggleLayout(); }));
            layout.DropDownItems.Add(Item("switch", "Ctrl+Alt+L", false, delegate { ToggleLayout(); }));
            layout.DropDownItems.Add(new ToolStripSeparator());
            foreach (int pct in new int[] { 50, 60, 40, 70, 30, 75, 25 })
            {
                int p = pct;
                layout.DropDownItems.Add(Item("split " + p + " / " + (100 - p), null, Math.Abs(Split * 100 - p) < 0.5, delegate { SetSplit(p / 100.0, false); }));
            }
            layout.DropDownItems.Add(Item("first window bigger", "Ctrl+Alt+=", false, delegate { SetSplit(Split + 0.05, false); }));
            layout.DropDownItems.Add(Item("first window smaller", "Ctrl+Alt+-", false, delegate { SetSplit(Split - 0.05, false); }));
            items.Add(layout);

            items.Add(Item("fill this screen", "Ctrl+Alt+F", false, delegate { FillScreen(); }));
            items.Add(Item("snap windows into box", null, false, delegate { SnapNow(); }));
            items.Add(Item("fit box around windows", null, false, delegate { FitBoxToWindows(); }));
            items.Add(Item("pin on top of everything", null, Pinned, delegate { TogglePin(); }));
            items.Add(Item("lock box in place", null, Locked, delegate { Locked = !Locked; SaveSoon(); }));
            items.Add(Item("release windows", "Ctrl+Alt+U", false, delegate { Release(); }));

            if (!full) return;
            items.Add(new ToolStripSeparator());
            items.Add(Item("pause glue", null, !GlueOn, delegate { TogglePause(); }));
            items.Add(Item("minimize together", null, MinimizeTogether, delegate { MinimizeTogether = !MinimizeTogether; SaveSoon(); }));
            items.Add(Item("box follows when i drag a window", null, FollowMoves, delegate { FollowMoves = !FollowMoves; SaveSoon(); }));

            ToolStripMenuItem skins = new ToolStripMenuItem("skin");
            if (Directory.Exists(skinsDir))
            {
                foreach (string dir in Directory.GetDirectories(skinsDir))
                {
                    string name = Path.GetFileName(dir);
                    skins.DropDownItems.Add(Item(name, null, string.Equals(name, skinName, StringComparison.OrdinalIgnoreCase), delegate { ApplySkin(name); }));
                }
                skins.DropDownItems.Add(new ToolStripSeparator());
            }
            skins.DropDownItems.Add(Item("reload skin (after editing pictures)", null, false, delegate { ApplySkin(skinName); }));
            skins.DropDownItems.Add(Item("open skins folder", null, false, delegate
            {
                Directory.CreateDirectory(skinsDir);
                Process.Start("explorer.exe", "\"" + skinsDir + "\"");
            }));
            items.Add(skins);
            items.Add(Item("start with windows", null, StartsWithWindows(), delegate { SetStartWithWindows(!StartsWithWindows()); }));
            items.Add(Item("open log (for bug reports)", null, false, delegate
            {
                if (Log.FilePath != null && File.Exists(Log.FilePath)) Process.Start("notepad.exe", "\"" + Log.FilePath + "\"");
            }));
            items.Add(new ToolStripSeparator());
            items.Add(Item("exit", null, false, delegate { ExitApp(); }));
        }

        string Describe(IntPtr h)
        {
            if (!Valid(h)) return "  (empty)";
            string t = ShortTitle(h);
            if (t.Length > 30) t = t.Substring(0, 30) + "...";
            return "  (" + t.Replace("&", "&&") + ")";
        }

        void ApplySkin(string name)
        {
            skinName = name;
            skin = Skin.Load(Path.Combine(skinsDir, name));
            box.Skin = skin;
            tray.Icon = TrayIconFor(skin);
            SnapNow();
            SaveSoon();
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        static bool StartsWithWindows()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue("WindowGlue") != null;
            }
            catch { return false; }
        }

        static void SetStartWithWindows(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    if (on) k.SetValue("WindowGlue", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("WindowGlue", false);
                }
            }
            catch (Exception ex) { Log.Write("start with windows failed: " + ex.Message); }
        }

        // ---------------------------------------------------------- settings
        void LoadSettings()
        {
            Dictionary<string, string> d = Ini.Read(settingsPath);
            Split = Clamp(Ini.GetDouble(d, "Split", 0.5));
            BoxVisible = Ini.GetBool(d, "BoxVisible", true);
            GlueOn = Ini.GetBool(d, "GlueOn", true);
            MinimizeTogether = Ini.GetBool(d, "MinimizeTogether", true);
            FollowMoves = Ini.GetBool(d, "FollowMoves", true);
            Stacked = Ini.GetBool(d, "Stacked", false);
            Pinned = Ini.GetBool(d, "Pinned", false);
            Locked = Ini.GetBool(d, "Locked", false);
            skinName = Ini.Get(d, "Skin", "Midnight");
            exe[0] = Ini.Get(d, "FirstExe", ""); title[0] = Ini.Get(d, "FirstTitle", "");
            exe[1] = Ini.Get(d, "SecondExe", ""); title[1] = Ini.Get(d, "SecondTitle", "");
            savedBox = new Rectangle(Ini.GetInt(d, "BoxX", 0), Ini.GetInt(d, "BoxY", 0), Ini.GetInt(d, "BoxW", 0), Ini.GetInt(d, "BoxH", 0));
        }

        public void SaveSoon() { saveTimer.Stop(); saveTimer.Start(); }

        static string OneLine(string s) { return s.Replace("\r", " ").Replace("\n", " "); }

        void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(settingsDir);
                Rectangle b = box.Bounds;
                savedBox = b;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("[WindowGlue]");
                sb.AppendLine("Version=" + Program.Version);
                sb.AppendLine("Split=" + Split.ToString(System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("BoxVisible=" + BoxVisible);
                sb.AppendLine("GlueOn=" + GlueOn);
                sb.AppendLine("MinimizeTogether=" + MinimizeTogether);
                sb.AppendLine("FollowMoves=" + FollowMoves);
                sb.AppendLine("Stacked=" + Stacked);
                sb.AppendLine("Pinned=" + Pinned);
                sb.AppendLine("Locked=" + Locked);
                sb.AppendLine("Skin=" + skinName);
                sb.AppendLine("BoxX=" + b.X); sb.AppendLine("BoxY=" + b.Y);
                sb.AppendLine("BoxW=" + b.Width); sb.AppendLine("BoxH=" + b.Height);
                sb.AppendLine("FirstExe=" + exe[0]); sb.AppendLine("FirstTitle=" + OneLine(title[0]));
                sb.AppendLine("SecondExe=" + exe[1]); sb.AppendLine("SecondTitle=" + OneLine(title[1]));
                File.WriteAllText(settingsPath, sb.ToString());
            }
            catch (Exception ex) { Log.Write("saving settings failed: " + ex.Message); }
        }

        void ExitApp()
        {
            CancelPick();
            if (Pinned) { Pinned = false; ApplyPin(); Pinned = true; } // don't leave other apps stuck on top
            SaveSettings();
            foreach (IntPtr h in winHooks) if (h != IntPtr.Zero) Native.UnhookWinEvent(h);
            for (int id = HK_BOX; id <= HK_RELEASE; id++) Native.UnregisterHotKey(box.Handle, id);
            Log.Write("exit");
            tray.Visible = false;
            tray.Dispose();
            box.Close();
            ExitThread();
        }
    }
}
