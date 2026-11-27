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

        public static void ForceForeground(IntPtr h)
        {
            IntPtr fg = GetForegroundWindow();
            uint fgThread = GetWindowThreadProcessId(fg, IntPtr.Zero);
            uint me = GetCurrentThreadId();
            if (fgThread != me && fgThread != 0)
            {
                AttachThreadInput(me, fgThread, true);
                SetForegroundWindow(h);
                AttachThreadInput(me, fgThread, false);
            }
            else SetForegroundWindow(h);
        }
    }
}
