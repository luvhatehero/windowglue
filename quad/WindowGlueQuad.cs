// window glue quad - keeps up to four windows together in one box.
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

[assembly: System.Reflection.AssemblyTitle("window glue quad")]
[assembly: System.Reflection.AssemblyProduct("window glue quad")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace WindowGlueQuad
{
    static class Program
    {
        public const string Version = "1.0.0";

        [STAThread]
        static void Main()
        {
            bool created;
            using (Mutex m = new Mutex(true, "WindowGlueQuad_SingleInstance_51c2", out created))
            {
                if (!created)
                {
                    MessageBox.Show("window glue quad is already running. look for its icon in the tray.", "window glue quad");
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
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WindowGlueQuad");
                Directory.CreateDirectory(dir);
                path = Path.Combine(dir, "log.txt");
                if (File.Exists(path) && new FileInfo(path).Length > 256 * 1024) File.Delete(path);
                Write("---- window glue quad " + Program.Version + " started on windows " + Environment.OSVersion.Version);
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
        public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_NOREPEAT = 0x4000;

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
        public static readonly string[] ButtonIds = { "swap", "layout", "pin", "snap", "hide" };

        public string Name = "Default";
        public string Title = "window glue quad";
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

    public enum Arrangement { Grid, MainLeft, Columns, Rows }

    // ------------------------------------------------------------------ the box
    // the box sits behind the glued windows. where a window really sits in its slot, the box leaves a
    // see-through hole. where a slot has no window (empty, minimized, moved away), the box paints a card,
    // so you never stare at an empty hole or click through to the desktop by accident.
    class BoxForm : Form
    {
        class Btn { public string Id, Text, Tip; public Rectangle R; }
        class Divider { public Rectangle R; public bool Vertical; } // vertical: drag left/right (splitx)

        readonly GlueApp app;
        Skin skin;
        public string Status;
        readonly List<Btn> buttons = new List<Btn>();
        readonly ToolTip tip = new ToolTip();
        string hover, pressed;
        Divider dragging;
        public bool InMoveLoop;

        float scale = 1f;
        Font font, smallFont, bigFont;

        public static readonly Color Key = Color.FromArgb(255, 0, 255);

        public BoxForm(GlueApp app, Skin skin)
        {
            this.app = app;
            Text = "window glue quad box";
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
            bigFont = new Font(font.FontFamily, px * 1.25f, FontStyle.Bold, GraphicsUnit.Pixel);
            MinimumSize = new Size(S(600), S(300));
        }

        public int S(int v) { return (int)Math.Round(v * scale); }

        public int BarH { get { return S(skin.BarHeight); } }
        public int BorderW { get { return skin.BorderWidth == 0 ? 0 : Math.Max(1, S(skin.BorderWidth)); } }
        public int GapW { get { return Math.Max(4, S(skin.Gap)); } }
        int BtnS { get { return S(skin.ButtonSize); } }

        public Rectangle Content
        {
            get
            {
                int b = BorderW;
                return new Rectangle(b, BarH, Math.Max(0, ClientSize.Width - 2 * b), Math.Max(0, ClientSize.Height - BarH - b));
            }
        }

        public Rectangle OuterFor(Rectangle c)
        {
            return new Rectangle(c.X - BorderW, c.Y - BarH, c.Width + 2 * BorderW, c.Height + BarH + BorderW);
        }

        int SplitXPx { get { Rectangle c = Content; return (int)Math.Round((c.Width - GapW) * app.SplitX); } }
        int SplitYPx { get { Rectangle c = Content; return (int)Math.Round((c.Height - GapW) * app.SplitY); } }

        // slot rectangles in client coordinates. slots are numbered 1 2 / 3 4 in the grid.
        public Rectangle Slot(int i)
        {
            Rectangle c = Content; int g = GapW;
            switch (app.Arr)
            {
                case Arrangement.Grid:
                {
                    int fw = SplitXPx, fh = SplitYPx;
                    int x = (i % 2 == 0) ? c.X : c.X + fw + g;
                    int w = (i % 2 == 0) ? fw : c.Width - fw - g;
                    int y = (i < 2) ? c.Y : c.Y + fh + g;
                    int h = (i < 2) ? fh : c.Height - fh - g;
                    return new Rectangle(x, y, w, h);
                }
                case Arrangement.MainLeft:
                {
                    int fw = SplitXPx;
                    if (i == 0) return new Rectangle(c.X, c.Y, fw, c.Height);
                    int x = c.X + fw + g, w = c.Width - fw - g;
                    int h = (c.Height - 2 * g) / 3;
                    int y = c.Y + (i - 1) * (h + g);
                    if (i == 3) h = c.Bottom - y;
                    return new Rectangle(x, y, w, h);
                }
                case Arrangement.Columns:
                {
                    int w = (c.Width - 3 * g) / 4;
                    int x = c.X + i * (w + g);
                    if (i == 3) w = c.Right - x;
                    return new Rectangle(x, c.Y, w, c.Height);
                }
                default: // rows
                {
                    int h = (c.Height - 3 * g) / 4;
                    int y = c.Y + i * (h + g);
                    if (i == 3) h = c.Bottom - y;
                    return new Rectangle(c.X, y, c.Width, h);
                }
            }
        }

        // strips you can drag to change the sizes
        List<Divider> Dividers()
        {
            List<Divider> list = new List<Divider>();
            Rectangle c = Content; int g = GapW;
            if (app.Arr == Arrangement.Grid || app.Arr == Arrangement.MainLeft)
            {
                Divider v = new Divider(); v.Vertical = true;
                v.R = new Rectangle(c.X + SplitXPx, c.Y, g, c.Height);
                list.Add(v);
            }
            if (app.Arr == Arrangement.Grid)
            {
                Divider h = new Divider(); h.Vertical = false;
                h.R = new Rectangle(c.X, c.Y + SplitYPx, c.Width, g);
                list.Add(h);
            }
            return list;
        }

        Divider DividerAt(Point p)
        {
            if (app.Locked) return null;
            foreach (Divider d in Dividers())
            {
                Rectangle r = d.R;
                if (d.Vertical) r.Inflate(S(3), 0); else r.Inflate(0, S(3));
                if (r.Contains(p)) return d;
            }
            return null;
        }

        public Rectangle ToScreen(Rectangle r) { r.Offset(Location); return r; }

        void LayoutButtons()
        {
            buttons.Clear();
            List<string[]> defs = new List<string[]>();
            defs.Add(new string[] { "hide",   "\u2013", "hide the box (ctrl+shift+alt+b). the windows stay glued." });
            defs.Add(new string[] { "snap",   "\u21BB", "snap the windows back into the box" });
            defs.Add(new string[] { "pin",    "\u25B2", app.Pinned ? "unpin: let other windows cover the group again" : "keep the group on top of everything" });
            defs.Add(new string[] { "layout", "\u25A6", "next layout: grid, big + 3, columns, rows (ctrl+shift+alt+l)" });
            defs.Add(new string[] { "swap",   "\u21BB", "rotate the windows one place (ctrl+shift+alt+s)" });
            for (int i = GlueApp.N - 1; i >= 0; i--)
                defs.Add(new string[] { "pick" + i, (i + 1).ToString(), "pick window " + (i + 1) + ": press, then click a window" });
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

            // the whole inside starts as divider colour; slots are cut out of it below
            FillPart(g, Content, null, skin.DividerColor, false);
            foreach (Divider d in Dividers())
            {
                if (dragging != null && dragging.Vertical == d.Vertical || hover == (d.Vertical ? "divV" : "divH"))
                {
                    Rectangle hl = d.R;
                    if (d.Vertical) hl.Inflate(-Math.Max(0, d.R.Width / 2 - S(1)), -S(40)); else hl.Inflate(-S(40), -Math.Max(0, d.R.Height / 2 - S(1)));
                    AccentGradient(g, hl, d.Vertical);
                }
                DrawGrip(g, d);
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
            else if (skin.ShowWindowNames && app.GluedCount > 0)
                DrawChips(g, textArea);
            else
                DrawText(g, app.GlueOn ? skin.Title : skin.Title + "  (paused)", font, textArea, skin.TextColor);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            foreach (Btn b in buttons)
            {
                bool active = (b.Id == "pick" + app.PickingSlot) || (b.Id == "pin" && app.Pinned);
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
                    g.DrawImage(img, new Rectangle(b.R.X + (b.R.Width - s) / 2, b.R.Y + (b.R.Height - s) / 2, s, s));
                }
                else
                {
                    TextRenderer.DrawText(g, b.Text, font, b.R, skin.TextColor,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
            g.SmoothingMode = SmoothingMode.None;

            for (int i = 0; i < GlueApp.N; i++) PaintSlot(g, i);
        }

        void DrawGrip(Graphics g, Divider d)
        {
            if (skin.Divider == null || d.R.Width <= 0 || d.R.Height <= 0) return;
            if (d.Vertical)
            {
                int gh = Math.Min(d.R.Height, skin.Divider.Height * d.R.Width / Math.Max(1, skin.Divider.Width));
                g.DrawImage(skin.Divider, new Rectangle(d.R.X, d.R.Y + (d.R.Height - gh) / 2, d.R.Width, gh));
            }
            else
            {
                int gw = Math.Min(d.R.Width, skin.Divider.Height * d.R.Height / Math.Max(1, skin.Divider.Width));
                using (Image rot = (Image)skin.Divider.Clone())
                {
                    rot.RotateFlip(RotateFlipType.Rotate90FlipNone);
                    g.DrawImage(rot, new Rectangle(d.R.X + (d.R.Width - gw) / 2, d.R.Y, gw, d.R.Height));
                }
            }
        }

        static void DrawText(Graphics g, string text, Font f, Rectangle r, Color c)
        {
            TextRenderer.DrawText(g, text, f, r, c,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        // four small chips: [icon] name
        void DrawChips(Graphics g, Rectangle area)
        {
            int each = Math.Max(0, area.Width / GlueApp.N);
            int ic = S(16);
            for (int i = 0; i < GlueApp.N; i++)
            {
                Rectangle r = new Rectangle(area.X + i * each, 0, each - S(6), area.Height);
                IntPtr h = app.Wnd(i);
                if (h == IntPtr.Zero) { DrawText(g, (i + 1) + " (empty)", smallFont, r, Color.FromArgb(130, skin.TextColor)); continue; }
                Bitmap icon = app.IconFor(h);
                int tx = r.X;
                if (icon != null) { g.DrawImage(icon, new Rectangle(r.X, (area.Height - ic) / 2, ic, ic)); tx += ic + S(5); }
                DrawText(g, app.ShortTitle(h), smallFont, new Rectangle(tx, 0, Math.Max(0, r.Right - tx), area.Height), skin.TextColor);
            }
        }

        void PaintSlot(Graphics g, int slot)
        {
            Rectangle r = Slot(slot);
            if (r.Width <= 0 || r.Height <= 0) return;
            GlueApp.SlotState st = app.StateOf(slot);
            if (st == GlueApp.SlotState.InPlace)
            {
                using (SolidBrush hole = new SolidBrush(Key)) g.FillRectangle(hole, r); // the real window sits here
                return;
            }

            using (SolidBrush sb = new SolidBrush(skin.EmptySlotColor)) g.FillRectangle(sb, r);

            bool waiting = app.PickingSlot == slot;
            Rectangle o = r; o.Inflate(-S(8), -S(8));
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

            string title, hint;
            if (waiting) { title = "click a window"; hint = "it goes in spot " + (slot + 1) + ". right-click to cancel."; }
            else if (st == GlueApp.SlotState.Minimized) { title = app.ShortTitle(app.Wnd(slot)); hint = "minimized. click to bring it back."; }
            else if (st == GlueApp.SlotState.Elsewhere) { title = app.ShortTitle(app.Wnd(slot)); hint = "moved out of the box. click to put it back."; }
            else { title = "spot " + (slot + 1) + " is empty"; hint = "click here, then click a window.\nor arrange your windows and press ctrl+shift+alt+g."; }

            int y = r.Y + r.Height / 2 - S(30);
            if (st != GlueApp.SlotState.Empty && !waiting)
            {
                Bitmap icon = app.IconFor(app.Wnd(slot));
                if (icon != null) { int s = S(28); g.DrawImage(icon, new Rectangle(r.X + (r.Width - s) / 2, y - s - S(6), s, s)); }
            }
            else if (skin.EmptySlot != null && !waiting && r.Height > S(200))
            {
                int s = Math.Min(Math.Min(r.Width, r.Height) / 3, S(skin.EmptySlot.Width));
                g.DrawImage(skin.EmptySlot, new Rectangle(r.X + (r.Width - s) / 2, y - s - S(4), s, s));
            }
            TextRenderer.DrawText(g, title, bigFont, new Rectangle(r.X + S(10), y, Math.Max(0, r.Width - S(20)), S(26)), skin.TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, hint, font, new Rectangle(r.X + S(10), y + S(28), Math.Max(0, r.Width - S(20)), S(56)), Color.FromArgb(200, skin.TextColor),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        }

        // ---- mouse
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging != null)
            {
                Rectangle c = Content;
                if (dragging.Vertical) app.SetSplits((e.X - c.X - GapW / 2.0) / Math.Max(1, c.Width - GapW), app.SplitY, true);
                else app.SetSplits(app.SplitX, (e.Y - c.Y - GapW / 2.0) / Math.Max(1, c.Height - GapW), true);
                return;
            }
            Btn b = ButtonAt(e.Location);
            Divider dv = b == null ? DividerAt(e.Location) : null;
            int slot = (b == null && dv == null) ? SlotAt(e.Location) : -1;
            string h = b != null ? b.Id : (dv != null ? (dv.Vertical ? "divV" : "divH") : (slot >= 0 ? "slot" + slot : null));
            if (h != hover)
            {
                hover = h;
                tip.SetToolTip(this, b != null ? b.Tip : (dv != null ? "drag to resize, double-click to even it out" : null));
                Invalidate();
            }
            Cursor = dv != null ? (dv.Vertical ? Cursors.VSplit : Cursors.HSplit) : (slot >= 0 ? Cursors.Hand : Cursors.Default);
        }

        int SlotAt(Point p)
        {
            for (int i = 0; i < GlueApp.N; i++)
                if (app.StateOf(i) != GlueApp.SlotState.InPlace && Slot(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover != null && dragging == null) { hover = null; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Btn b = ButtonAt(e.Location);
            if (b != null) { pressed = b.Id; Invalidate(); return; }
            Divider dv = DividerAt(e.Location);
            if (dv != null) { dragging = dv; Invalidate(); return; }
            int slot = SlotAt(e.Location);
            if (slot >= 0) pressed = "slot" + slot;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right) { if (app.PickingSlot >= 0) app.CancelPick(); else app.ShowBoxMenu(Cursor.Position); return; }
            if (dragging != null) { dragging = null; Invalidate(); app.SetSplits(app.SplitX, app.SplitY, false); return; }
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
            Divider dv = DividerAt(e.Location);
            if (dv != null)
            {
                if (dv.Vertical) app.SetSplits(0.5, app.SplitY, false); else app.SetSplits(app.SplitX, 0.5, false);
            }
        }

        protected override void OnLocationChanged(EventArgs e) { base.OnLocationChanged(e); app.OnBoxGeometryChanged(InMoveLoop); }
        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); app.OnBoxGeometryChanged(InMoveLoop); }

        int HitTest(Point p)
        {
            LayoutButtons();
            if (p.Y < BarH && ButtonAt(p) != null) return 1;
            if (app.Locked) return 1;
            int W = ClientSize.Width, H = ClientSize.Height;
            int g = Math.Max(BorderW, S(6));
            bool l = p.X < g, r = p.X >= W - g, t = p.Y < S(5), b = p.Y >= H - g;
            if (t && l) return 13; if (t && r) return 14; if (b && l) return 16; if (b && r) return 17;
            if (l) return 10; if (r) return 11; if (t) return 12; if (b) return 15;
            if (p.Y < BarH) return 2;
            return 1;
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x0021: m.Result = (IntPtr)3; return; // wm_mouseactivate: ma_noactivate
                case 0x0312: app.OnHotkey(m.WParam.ToInt32()); return; // wm_hotkey
                case 0x00A3: app.SnapNow(); return; // double-click the bar
                case 0x00A4: return;
                case 0x00A5: app.ShowBoxMenu(Cursor.Position); return; // right-click the bar
                case 0x0231: InMoveLoop = true; break;
                case 0x0232:
                    base.WndProc(ref m);
                    InMoveLoop = false;
                    app.SnapNow();
                    app.SaveSoon();
                    return;
                case 0x02E0:
                    base.WndProc(ref m);
                    UpdateScale(true);
                    if (!InMoveLoop) app.SnapNow();
                    return;
                case 0x0084:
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
        public const int N = 4;
        public enum SlotState { Empty, InPlace, Minimized, Elsewhere }

        readonly IntPtr[] wnd = new IntPtr[N];
        readonly string[] exe = { "", "", "", "" }, title = { "", "", "", "" };
        public double SplitX = 0.5, SplitY = 0.5;
        public Arrangement Arr = Arrangement.Grid;
        public bool BoxVisible = true, GlueOn = true, MinimizeTogether = true, FollowMoves = true, Pinned, Locked;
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

        readonly Native.WinEventDelegate winEventProc;
        readonly List<IntPtr> winHooks = new List<IntPtr>();
        Native.LowLevelMouseProc mouseProc;
        IntPtr mouseHook = IntPtr.Zero;
        bool pickChain, ready, busy;
        readonly List<string> failedHotkeys = new List<string>();

        // ctrl+shift+alt so these never clash with the two-window window glue
        const int HK_BOX = 1, HK_GLUE = 2, HK_PICK = 3, HK_LAYOUT = 4, HK_FILL = 5, HK_ROTATE = 6, HK_RELEASE = 7;

        public IntPtr Wnd(int i) { return wnd[i]; }

        public int GluedCount
        {
            get { int n = 0; for (int i = 0; i < N; i++) if (Valid(wnd[i])) n++; return n; }
        }

        public GlueApp()
        {
            baseDir = AppDomain.CurrentDomain.BaseDirectory;
            skinsDir = Path.Combine(baseDir, "skins");
            settingsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WindowGlueQuad");
            settingsPath = Path.Combine(settingsDir, "settings.ini");
            ownPid = (uint)Process.GetCurrentProcess().Id;
            bool firstRun = !File.Exists(settingsPath);

            LoadSettings();
            skin = Skin.Load(Path.Combine(skinsDir, skinName));

            box = new BoxForm(this, skin);
            IntPtr handle = box.Handle;
            Rectangle r = savedBox;
            if (r.Width < 300 || r.Height < 200 || !OnAnyScreen(r)) r = Screen.PrimaryScreen.WorkingArea;
            box.Bounds = r;

            Hotkey(handle, HK_GLUE, Keys.G, "Ctrl+Shift+Alt+G");
            Hotkey(handle, HK_BOX, Keys.B, "Ctrl+Shift+Alt+B");
            Hotkey(handle, HK_PICK, Keys.P, "Ctrl+Shift+Alt+P");
            Hotkey(handle, HK_LAYOUT, Keys.L, "Ctrl+Shift+Alt+L");
            Hotkey(handle, HK_FILL, Keys.F, "Ctrl+Shift+Alt+F");
            Hotkey(handle, HK_ROTATE, Keys.S, "Ctrl+Shift+Alt+S");
            Hotkey(handle, HK_RELEASE, Keys.U, "Ctrl+Shift+Alt+U");

            winEventProc = OnWinEvent;
            uint flags = Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS;
            AddHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND, flags);
            AddHook(Native.EVENT_SYSTEM_MOVESIZEEND, Native.EVENT_SYSTEM_MOVESIZEEND, flags);
            AddHook(Native.EVENT_SYSTEM_MINIMIZESTART, Native.EVENT_SYSTEM_MINIMIZEEND, flags);
            AddHook(Native.EVENT_OBJECT_DESTROY, Native.EVENT_OBJECT_HIDE, flags);
            AddHook(Native.EVENT_OBJECT_LOCATIONCHANGE, Native.EVENT_OBJECT_NAMECHANGE, flags);

            saveTimer.Interval = 800;
            saveTimer.Tick += delegate { saveTimer.Stop(); SaveSettings(); };
            pickTimer.Interval = 30000;
            pickTimer.Tick += delegate { CancelPick(); };
            settleTimer.Interval = 250;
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
                Balloon("window glue quad is running",
                    "arrange up to four windows and press ctrl+shift+alt+g to glue them. ctrl+shift+alt+b shows or hides the box.");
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
            if (!Native.RegisterHotKey(h, id, Native.MOD_CONTROL | Native.MOD_SHIFT | Native.MOD_ALT | Native.MOD_NOREPEAT, (uint)key))
            {
                failedHotkeys.Add(label);
                Log.Write("shortcut taken by another app: " + label);
            }
        }

        void Balloon(string t, string text) { tray.ShowBalloonTip(5000, t, text, ToolTipIcon.None); }

        static bool OnAnyScreen(Rectangle r)
        {
            foreach (Screen s in Screen.AllScreens) if (s.WorkingArea.IntersectsWith(r)) return true;
            return false;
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

        int SlotOf(IntPtr h)
        {
            if (h == IntPtr.Zero) return -1;
            for (int i = 0; i < N; i++) if (wnd[i] == h) return i;
            return -1;
        }

        public SlotState StateOf(int i)
        {
            IntPtr h = wnd[i];
            if (!Valid(h)) return SlotState.Empty;
            if (Native.IsIconic(h)) return SlotState.Minimized;
            if (Native.IsZoomed(h) || !Native.IsWindowVisible(h)) return SlotState.Elsewhere;
            if (box.InMoveLoop) return SlotState.InPlace;
            Rectangle slot = box.ToScreen(box.Slot(i));
            Rectangle over = Rectangle.Intersect(slot, Native.VisibleRect(h));
            long slotArea = (long)slot.Width * slot.Height;
            if (slotArea > 0 && (over.IsEmpty || (long)over.Width * over.Height < slotArea * 6 / 10)) return SlotState.Elsewhere;
            return SlotState.InPlace;
        }

        List<IntPtr> Others(IntPtr except)
        {
            List<IntPtr> list = new List<IntPtr>();
            for (int i = 0; i < N; i++) if (wnd[i] != except && Valid(wnd[i])) list.Add(wnd[i]);
            return list;
        }

        // ---------------------------------------------------------- events from windows
        void OnWinEvent(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            if (hwnd == IntPtr.Zero || idObject != 0 || idChild != 0) return;
            int slot = SlotOf(hwnd);
            if (slot < 0) return;
            try { HandleEvent(ev, hwnd, slot); }
            catch (Exception ex) { Log.Write("event " + ev.ToString("X") + " failed: " + ex.Message); }
        }

        void HandleEvent(uint ev, IntPtr hwnd, int slot)
        {
            List<IntPtr> others = Others(hwnd);

            switch (ev)
            {
                case Native.EVENT_OBJECT_DESTROY:
                    Log.Write("window closed: spot " + (slot + 1));
                    Forget(slot);
                    break;

                case Native.EVENT_OBJECT_NAMECHANGE:
                    box.Invalidate();
                    UpdateTrayText();
                    return;

                case Native.EVENT_SYSTEM_FOREGROUND:
                    // you switched to one of the group: line the others up right behind it
                    if (GlueOn)
                    {
                        IntPtr above = hwnd;
                        foreach (IntPtr o in others)
                        {
                            if (Native.IsIconic(o)) Native.ShowWindow(o, Native.SW_SHOWNOACTIVATE);
                            Native.PutBelow(o, above);
                            above = o;
                        }
                    }
                    if (box.Visible) KeepBoxUnderWindows();
                    break;

                case Native.EVENT_SYSTEM_MINIMIZESTART:
                    if (GlueOn && MinimizeTogether)
                        foreach (IntPtr o in others) if (!Native.IsIconic(o)) Native.ShowWindow(o, Native.SW_SHOWMINNOACTIVE);
                    break;

                case Native.EVENT_SYSTEM_MINIMIZEEND:
                    if (GlueOn)
                    {
                        IntPtr above = hwnd;
                        foreach (IntPtr o in others)
                        {
                            if (Native.IsIconic(o)) Native.ShowWindow(o, Native.SW_SHOWNOACTIVATE);
                            Native.PutBelow(o, above);
                            above = o;
                        }
                    }
                    break;

                case Native.EVENT_SYSTEM_MOVESIZEEND:
                    if (GlueOn && FollowMoves && !busy) Follow(slot);
                    break;
            }
            settleTimer.Stop(); settleTimer.Start();
        }

        void Reconcile()
        {
            if (!ready) return;
            try
            {
                bool anyGlued = false, allAway = true, anyMax = false;
                for (int i = 0; i < N; i++)
                {
                    SlotState s = StateOf(i);
                    if (s == SlotState.Empty) continue;
                    anyGlued = true;
                    if (s != SlotState.Minimized) allAway = false;
                    if (Native.IsZoomed(wnd[i])) anyMax = true;
                }
                bool show = BoxVisible && !(anyGlued && allAway) && !anyMax;
                if (show && !box.Visible) box.Show();
                if (!show && box.Visible) box.Hide();
                if (show) KeepBoxUnderWindows();
                box.Invalidate();
            }
            catch (Exception ex) { Log.Write("reconcile failed: " + ex.Message); }
        }

        void KeepBoxUnderWindows()
        {
            IntPtr lowest = IntPtr.Zero;
            for (int i = 0; i < N; i++)
            {
                if (StateOf(i) != SlotState.InPlace) continue;
                if (lowest == IntPtr.Zero || Native.IsAbove(lowest, wnd[i])) lowest = wnd[i];
            }
            if (lowest != IntPtr.Zero) Native.PutBelow(box.Handle, lowest);
        }

        // you dragged one of the glued windows: carry the box along. if you resized it, snap it back into its spot.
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
                    box.Location = new Point(box.Left + now.X - was.X, box.Top + now.Y - was.Y);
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
            for (int i = 0; i < N; i++)
            {
                IntPtr h = wnd[i];
                if (!Valid(h) || Native.IsIconic(h)) continue;
                Native.PlaceWindow(h, box.ToScreen(box.Slot(i)), live);
            }
            box.Invalidate();
        }

        public void RaiseGroup()
        {
            IntPtr fg = Native.GetForegroundWindow();
            IntPtr top = SlotOf(fg) >= 0 ? fg : IntPtr.Zero;
            IntPtr after = Pinned ? Native.HWND_TOPMOST : Native.HWND_TOP;
            uint f = Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE;
            if (box.Visible) Native.SetWindowPos(box.Handle, after, 0, 0, 0, 0, f);
            for (int i = N - 1; i >= 0; i--)
                if (Valid(wnd[i]) && wnd[i] != top) Native.SetWindowPos(wnd[i], after, 0, 0, 0, 0, f);
            if (top != IntPtr.Zero) Native.SetWindowPos(top, after, 0, 0, 0, 0, f);
        }

        public void OnBoxGeometryChanged(bool live)
        {
            if (!ready || busy || !box.Visible) return;
            Relayout(live);
        }

        public void SetSplits(double x, double y, bool live)
        {
            SplitX = Clamp(x); SplitY = Clamp(y);
            Relayout(live);
            if (!live) RaiseGroup();
            SaveSoon();
        }

        public void SnapNow()
        {
            for (int i = 0; i < N; i++)
                if (Valid(wnd[i]) && (Native.IsIconic(wnd[i]) || Native.IsZoomed(wnd[i]))) Native.ShowWindow(wnd[i], Native.SW_RESTORE);
            Relayout(false);
            if (BoxVisible && !box.Visible) box.Show();
            RaiseGroup();
            Reconcile();
        }

        public void ShowBox() { BoxVisible = true; SnapNow(); UpdateTrayText(); SaveSoon(); }

        public void HideBox() { BoxVisible = false; box.Hide(); UpdateTrayText(); SaveSoon(); }

        public void ToggleBox() { if (BoxVisible) HideBox(); else ShowBox(); }

        void TogglePause()
        {
            GlueOn = !GlueOn;
            Balloon("window glue quad", GlueOn ? "glue is back on" : "glue paused: the windows act on their own until you turn it back on");
            box.Invalidate();
            UpdateTrayText();
            SaveSoon();
        }

        void SetLayout(Arrangement l) { Arr = l; SnapNow(); SaveSoon(); }

        void NextLayout() { SetLayout((Arrangement)(((int)Arr + 1) % 4)); }

        void TogglePin() { Pinned = !Pinned; ApplyPin(); box.Invalidate(); SaveSoon(); }

        void ApplyPin()
        {
            for (int i = 0; i < N; i++) if (Valid(wnd[i])) Native.SetTopmost(wnd[i], Pinned);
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
            string t = "window glue quad" + (GlueOn ? "" : " (paused)") + (BoxVisible ? "" : ", box hidden") + "\n" + GluedCount + " of 4 glued";
            tray.Text = t.Length > 63 ? t.Substring(0, 60) + "..." : t;
        }

        // move every window one spot forward: 1 -> 2 -> 3 -> 4 -> 1
        void Rotate()
        {
            IntPtr lw = wnd[N - 1]; string le = exe[N - 1], lt = title[N - 1];
            for (int i = N - 1; i > 0; i--) { wnd[i] = wnd[i - 1]; exe[i] = exe[i - 1]; title[i] = title[i - 1]; }
            wnd[0] = lw; exe[0] = le; title[0] = lt;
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
            for (int i = 0; i < N; i++) { Forget(i); exe[i] = ""; title[i] = ""; }
            Log.Write("released all windows");
            Reconcile();
            SaveSoon();
        }

        void SetSlot(int slot, IntPtr h)
        {
            int already = SlotOf(h);
            if (already >= 0 && already != slot)
            {
                // that window was in another spot: swap the two spots
                IntPtr t = wnd[slot]; wnd[slot] = h; wnd[already] = t;
                string e = exe[slot]; exe[slot] = exe[already]; exe[already] = e;
                string n = title[slot]; title[slot] = title[already]; title[already] = n;
                return;
            }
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
            Log.Write("spot " + (slot + 1) + " = " + Native.Describe(h));
            UpdateTrayText();
        }

        // ---------------------------------------------------------- the easy way: glue the windows in front
        List<IntPtr> FrontWindows()
        {
            List<IntPtr> list = new List<IntPtr>();
            Native.EnumWindows(delegate(IntPtr h, IntPtr p)
            {
                if (Native.GetWindow(h, Native.GW_OWNER) == IntPtr.Zero && Native.GetWindowTextLength(h) > 0 &&
                    IsPickable(h) && !Native.IsIconic(h)) list.Add(h);
                return list.Count < N;
            }, IntPtr.Zero);
            return list;
        }

        void GlueFront()
        {
            CancelPick();
            List<IntPtr> front = FrontWindows();
            if (front.Count < 2) { Balloon("window glue quad", "open at least two windows first, then press ctrl+shift+alt+g."); return; }

            // order them the way you see them: top row left to right, then bottom row
            Rectangle union = Rectangle.Empty;
            foreach (IntPtr h in front) union = union.IsEmpty ? Native.VisibleRect(h) : Rectangle.Union(union, Native.VisibleRect(h));
            int midY = union.Y + union.Height / 2;
            front.Sort(delegate(IntPtr a, IntPtr b)
            {
                Rectangle ra = Native.VisibleRect(a), rb = Native.VisibleRect(b);
                int rowA = ra.Y + ra.Height / 2 < midY ? 0 : 1, rowB = rb.Y + rb.Height / 2 < midY ? 0 : 1;
                if (rowA != rowB) return rowA.CompareTo(rowB);
                return (ra.X + ra.Width / 2).CompareTo(rb.X + rb.Width / 2);
            });

            for (int i = 0; i < N; i++)
            {
                if (i < front.Count) SetSlot(i, front[i]);
                else if (wnd[i] != IntPtr.Zero) { if (Pinned && Valid(wnd[i])) Native.SetTopmost(wnd[i], false); Forget(i); exe[i] = ""; title[i] = ""; }
            }
            if (front.Count == 3) Arr = Arrangement.MainLeft;
            else if (front.Count == 4 && Arr != Arrangement.Columns && Arr != Arrangement.Rows) Arr = Arrangement.Grid;

            // the box takes the screen the windows are on
            BoxVisible = true;
            busy = true;
            try { box.Bounds = Screen.FromRectangle(union).WorkingArea; } finally { busy = false; }
            SplitX = 0.5; SplitY = 0.5;
            if (Arr == Arrangement.MainLeft) SplitX = 0.6;
            SnapNow();
            Balloon("glued " + front.Count + " windows", "ctrl+shift+alt+l changes the layout.");
            SaveSoon();
        }

        // ---------------------------------------------------------- hotkeys and buttons
        public void OnHotkey(int id)
        {
            try
            {
                switch (id)
                {
                    case HK_GLUE: GlueFront(); break;
                    case HK_BOX: ToggleBox(); break;
                    case HK_PICK: StartPick(0, true); break;
                    case HK_LAYOUT: NextLayout(); break;
                    case HK_FILL: FillScreen(); break;
                    case HK_ROTATE: Rotate(); break;
                    case HK_RELEASE: Release(); break;
                }
            }
            catch (Exception ex) { Log.Write("shortcut failed: " + ex.Message); }
        }

        public void OnBoxButton(string id)
        {
            if (id.StartsWith("pick")) { StartPick(int.Parse(id.Substring(4)), false); return; }
            switch (id)
            {
                case "swap": Rotate(); break;
                case "layout": NextLayout(); break;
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
                Balloon("window glue quad", "couldn't start picking. arrange your windows and press ctrl+shift+alt+g instead.");
                return;
            }
            PickingSlot = slot;
            pickChain = chain;
            box.Status = "click the window for spot " + (slot + 1) + "   (right-click to stop)";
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
                    if (msg == 0x0201)
                    {
                        Native.MSLLHOOKSTRUCT info = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(l, typeof(Native.MSLLHOOKSTRUCT));
                        IntPtr target = Native.GetAncestor(Native.WindowFromPoint(info.pt), Native.GA_ROOT);
                        if (IsPickable(target))
                        {
                            int slot = PickingSlot;
                            PickingSlot = -2;
                            box.BeginInvoke(new Action(delegate { FinishPick(slot, target); }));
                        }
                    }
                    else if (msg == 0x0204)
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
            SetSlot(slot, target);
            BoxVisible = true;
            SnapNow();
            SaveSoon();
            if (chain && slot + 1 < N) StartPick(slot + 1, true);
        }

        void Reconnect()
        {
            bool any = false;
            for (int i = 0; i < N; i++) if (exe[i].Length > 0) any = true;
            if (!any) return;
            List<IntPtr> wins = new List<IntPtr>();
            Native.EnumWindows(delegate(IntPtr h, IntPtr p)
            {
                if (Native.GetWindow(h, Native.GW_OWNER) == IntPtr.Zero && Native.GetWindowTextLength(h) > 0 && IsPickable(h)) wins.Add(h);
                return true;
            }, IntPtr.Zero);
            for (int i = 0; i < N; i++)
            {
                IntPtr found = Find(wins, exe[i], title[i]);
                if (found != IntPtr.Zero) { wnd[i] = found; wins.Remove(found); }
            }
            Log.Write("reconnected " + GluedCount + " windows");
        }

        static IntPtr Find(List<IntPtr> wins, string exeName, string titleText)
        {
            if (exeName.Length == 0) return IntPtr.Zero;
            IntPtr fallback = IntPtr.Zero;
            foreach (IntPtr h in wins)
            {
                if (!string.Equals(Native.ExeOf(h), exeName, StringComparison.OrdinalIgnoreCase)) continue;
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
            ToolStripMenuItem head = new ToolStripMenuItem("window glue quad " + Program.Version);
            head.Enabled = false;
            head.Font = new Font(head.Font, FontStyle.Bold);
            items.Add(head);
            items.Add(Item("glue the windows in front", "Ctrl+Shift+Alt+G", false, delegate { GlueFront(); }));
            items.Add(Item("show box", "Ctrl+Shift+Alt+B", BoxVisible, delegate { ToggleBox(); }));
            items.Add(new ToolStripSeparator());
            items.Add(Item("pick all four by clicking", "Ctrl+Shift+Alt+P", false, delegate { StartPick(0, true); }));
            ToolStripMenuItem pick = new ToolStripMenuItem("pick one spot");
            for (int i = 0; i < N; i++)
            {
                int s = i;
                pick.DropDownItems.Add(Item("spot " + (s + 1) + Describe(wnd[s]), null, false, delegate { StartPick(s, false); }));
            }
            items.Add(pick);
            items.Add(Item("rotate windows", "Ctrl+Shift+Alt+S", false, delegate { Rotate(); }));

            ToolStripMenuItem layout = new ToolStripMenuItem("layout");
            layout.DropDownItems.Add(Item("grid, 2 by 2", null, Arr == Arrangement.Grid, delegate { SetLayout(Arrangement.Grid); }));
            layout.DropDownItems.Add(Item("one big + three", null, Arr == Arrangement.MainLeft, delegate { SetLayout(Arrangement.MainLeft); }));
            layout.DropDownItems.Add(Item("four columns", null, Arr == Arrangement.Columns, delegate { SetLayout(Arrangement.Columns); }));
            layout.DropDownItems.Add(Item("four rows", null, Arr == Arrangement.Rows, delegate { SetLayout(Arrangement.Rows); }));
            layout.DropDownItems.Add(Item("next layout", "Ctrl+Shift+Alt+L", false, delegate { NextLayout(); }));
            layout.DropDownItems.Add(new ToolStripSeparator());
            layout.DropDownItems.Add(Item("even out the sizes", null, false, delegate { SetSplits(0.5, 0.5, false); }));
            items.Add(layout);

            items.Add(Item("fill this screen", "Ctrl+Shift+Alt+F", false, delegate { FillScreen(); }));
            items.Add(Item("snap windows into box", null, false, delegate { SnapNow(); }));
            items.Add(Item("pin on top of everything", null, Pinned, delegate { TogglePin(); }));
            items.Add(Item("lock box in place", null, Locked, delegate { Locked = !Locked; SaveSoon(); }));
            items.Add(Item("release windows", "Ctrl+Shift+Alt+U", false, delegate { Release(); }));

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
                    return k != null && k.GetValue("WindowGlueQuad") != null;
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
                    if (on) k.SetValue("WindowGlueQuad", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("WindowGlueQuad", false);
                }
            }
            catch (Exception ex) { Log.Write("start with windows failed: " + ex.Message); }
        }

        // ---------------------------------------------------------- settings
        void LoadSettings()
        {
            Dictionary<string, string> d = Ini.Read(settingsPath);
            SplitX = Clamp(Ini.GetDouble(d, "SplitX", 0.5));
            SplitY = Clamp(Ini.GetDouble(d, "SplitY", 0.5));
            int l = Ini.GetInt(d, "Layout", 0);
            Arr = (l >= 0 && l < 4) ? (Arrangement)l : Arrangement.Grid;
            BoxVisible = Ini.GetBool(d, "BoxVisible", true);
            GlueOn = Ini.GetBool(d, "GlueOn", true);
            MinimizeTogether = Ini.GetBool(d, "MinimizeTogether", true);
            FollowMoves = Ini.GetBool(d, "FollowMoves", true);
            Pinned = Ini.GetBool(d, "Pinned", false);
            Locked = Ini.GetBool(d, "Locked", false);
            skinName = Ini.Get(d, "Skin", "Midnight");
            for (int i = 0; i < N; i++)
            {
                exe[i] = Ini.Get(d, "Exe" + (i + 1), "");
                title[i] = Ini.Get(d, "Title" + (i + 1), "");
            }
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
                System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("[WindowGlueQuad]");
                sb.AppendLine("Version=" + Program.Version);
                sb.AppendLine("Layout=" + (int)Arr);
                sb.AppendLine("SplitX=" + SplitX.ToString(inv));
                sb.AppendLine("SplitY=" + SplitY.ToString(inv));
                sb.AppendLine("BoxVisible=" + BoxVisible);
                sb.AppendLine("GlueOn=" + GlueOn);
                sb.AppendLine("MinimizeTogether=" + MinimizeTogether);
                sb.AppendLine("FollowMoves=" + FollowMoves);
                sb.AppendLine("Pinned=" + Pinned);
                sb.AppendLine("Locked=" + Locked);
                sb.AppendLine("Skin=" + skinName);
                sb.AppendLine("BoxX=" + b.X); sb.AppendLine("BoxY=" + b.Y);
                sb.AppendLine("BoxW=" + b.Width); sb.AppendLine("BoxH=" + b.Height);
                for (int i = 0; i < N; i++)
                {
                    sb.AppendLine("Exe" + (i + 1) + "=" + exe[i]);
                    sb.AppendLine("Title" + (i + 1) + "=" + OneLine(title[i]));
                }
                File.WriteAllText(settingsPath, sb.ToString());
            }
            catch (Exception ex) { Log.Write("saving settings failed: " + ex.Message); }
        }

        void ExitApp()
        {
            CancelPick();
            if (Pinned) { Pinned = false; ApplyPin(); Pinned = true; }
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
