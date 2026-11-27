// Màu sắc theo chế độ sáng/tối và màu nhấn của Windows, cùng vài hàm Win32 dùng chung.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace LichAm
{
    public class Theme
    {
        public bool Dark;
        public Color Back, Panel, Text, SubText, Accent, AccentText, Hover, Sunday, Holiday, Border, LunarFirst;

        public static Theme Current()
        {
            Theme t = new Theme();
            t.Dark = ReadDword(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) == 0;
            int abgr = ReadDword(@"Software\Microsoft\Windows\DWM", "AccentColor", unchecked((int)0xFFD77800));
            Color acc = Color.FromArgb(abgr & 0xFF, (abgr >> 8) & 0xFF, (abgr >> 16) & 0xFF);
            if (t.Dark)
            {
                t.Back = Color.FromArgb(32, 32, 32);
                t.Panel = Color.FromArgb(44, 44, 44);
                t.Text = Color.FromArgb(240, 240, 240);
                t.SubText = Color.FromArgb(160, 160, 160);
                t.Hover = Color.FromArgb(56, 56, 56);
                t.Border = Color.FromArgb(70, 70, 70);
                t.Sunday = Color.FromArgb(255, 120, 110);
                t.Holiday = Color.FromArgb(255, 140, 90);
                t.Accent = Lighten(acc, 0.35);
            }
            else
            {
                t.Back = Color.FromArgb(249, 249, 249);
                t.Panel = Color.FromArgb(238, 238, 238);
                t.Text = Color.FromArgb(25, 25, 25);
                t.SubText = Color.FromArgb(105, 105, 105);
                t.Hover = Color.FromArgb(229, 229, 229);
                t.Border = Color.FromArgb(214, 214, 214);
                t.Sunday = Color.FromArgb(200, 40, 30);
                t.Holiday = Color.FromArgb(210, 80, 0);
                t.Accent = Darken(acc, 0.1);
            }
            t.AccentText = Luma(t.Accent) > 150 ? Color.Black : Color.White;
            t.LunarFirst = t.Dark ? Color.FromArgb(255, 200, 90) : Color.FromArgb(190, 110, 0);
            return t;
        }

        static double Luma(Color c) { return 0.299 * c.R + 0.587 * c.G + 0.114 * c.B; }
        static Color Lighten(Color c, double f) { return Color.FromArgb((int)(c.R + (255 - c.R) * f), (int)(c.G + (255 - c.G) * f), (int)(c.B + (255 - c.B) * f)); }
        static Color Darken(Color c, double f) { return Color.FromArgb((int)(c.R * (1 - f)), (int)(c.G * (1 - f)), (int)(c.B * (1 - f))); }

        static int ReadDword(string key, string name, int def)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(key))
                {
                    if (k == null) return def;
                    object v = k.GetValue(name);
                    if (v is int) return (int)v;
                }
            }
            catch { }
            return def;
        }

        public static GraphicsPath RoundRect(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // Nhật ký chẩn đoán, chỉ ghi khi biến môi trường VN_LICHAM_LOG=1.
    static class Log
    {
        static readonly bool on = Environment.GetEnvironmentVariable("VN_LICHAM_LOG") == "1";
        public static void W(string s)
        {
            if (!on) return;
            try { System.IO.File.AppendAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "VN_LichAm.log"), DateTime.Now.ToString("HH:mm:ss.fff") + " " + s + "\r\n"); }
            catch { }
        }
    }

    static class Native
    {
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr pid);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool attach);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);

        // Bo góc tròn và chọn nền tối/sáng cho khung cửa sổ trên Windows 11.
        public static void StyleWindow(IntPtr h, bool dark)
        {
            try
            {
                int round = 2; DwmSetWindowAttribute(h, 33, ref round, 4);
                int d = dark ? 1 : 0; DwmSetWindowAttribute(h, 20, ref d, 4);
            }
            catch { }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)]
        struct INPUT { public uint type; public MOUSEINPUT mi; }
        [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);

        // Đưa cửa sổ lên trên cùng và giành quyền được chọn. Windows chỉ cho việc này khi tiến trình vừa
        // tạo ra thao tác nhập, nên gửi một thao tác chuột "rỗng" (không di chuyển, không bấm) trước.
        public static void ForceForeground(IntPtr h)
        {
            SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040);   // HWND_TOPMOST, NOSIZE|NOMOVE|SHOWWINDOW
            if (GetForegroundWindow() == h) return;
            try
            {
                INPUT[] inp = new INPUT[1];
                inp[0].type = 0;   // INPUT_MOUSE, không cờ nào: không làm gì cả
                SendInput(1, inp, Marshal.SizeOf(typeof(INPUT)));
            }
            catch { }
            SetForegroundWindow(h);
            if (GetForegroundWindow() == h) return;
            IntPtr fg = GetForegroundWindow();
            uint fgThread = GetWindowThreadProcessId(fg, IntPtr.Zero);
            uint me = GetCurrentThreadId();
            if (fgThread != me && fgThread != 0)
            {
                AttachThreadInput(me, fgThread, true);
                SetForegroundWindow(h);
                AttachThreadInput(me, fgThread, false);
            }
        }

        // Cửa sổ có đang thật sự nhìn thấy được ở điểm giữa và góc trên không (không bị cửa sổ khác che).
        public static bool OnTopAt(IntPtr h, System.Drawing.Rectangle r)
        {
            System.Drawing.Point[] pts = { new System.Drawing.Point(r.Left + r.Width / 2, r.Top + r.Height / 2), new System.Drawing.Point(r.Left + 30, r.Top + 30) };
            foreach (System.Drawing.Point p in pts)
                if (GetAncestor(WindowFromPoint(p), 2) != h) return false;   // GA_ROOT
            return true;
        }
    }
}
