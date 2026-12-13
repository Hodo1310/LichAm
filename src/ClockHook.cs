// Bắt cú bấm chuột trái vào đồng hồ taskbar để mở lịch âm thay cho khay lịch của Windows.
// Vị trí đồng hồ được dò ở luồng nền: Windows 10 dùng cửa sổ TrayClockWClass/ClockButton,
// Windows 11 dùng UI Automation (nút SystemTray.OmniButton trong Shell_TrayWnd). Dò đầy đủ khá tốn máy nên
// chỉ dò lại khi taskbar đổi chỗ hoặc đổi cỡ, khi đổi màn hình, khi bấm vào taskbar mà không trúng đồng hồ,
// và 15 giây một lần cho chắc; còn lại mỗi 2 giây chỉ xem nhanh vị trí taskbar.
// Lúc bấm, chương trình xem lại cửa sổ nằm trên cùng ở điểm bấm có đúng là taskbar không: xem video toàn
// màn hình, trình chiếu, chơi game, cửa sổ video nhỏ nổi trên cùng hay taskbar tự ẩn thì chỗ đồng hồ là của
// cửa sổ khác (ví dụ nút cài đặt YouTube), cú bấm phải để nguyên cho cửa sổ đó.
// Vùng đồng hồ chỉ lấy đúng phần chữ giờ và ngày, và trừ ra mọi nút khác nằm chồng lên nó (loa, mạng, pin,
// chuông thông báo, nút thu nhỏ hết cửa sổ), để bấm các biểu tượng cạnh đồng hồ không mở nhầm lịch.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;

namespace LichAm
{
    public class ClockHook : IDisposable
    {
        delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumProc fn, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr pid);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

        const int WH_MOUSE_LL = 14;
        const uint GA_ROOT = 2;
        const int WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_RBUTTONDOWN = 0x204, WM_MBUTTONDOWN = 0x207;

        readonly LowLevelMouseProc proc;
        IntPtr hook = IntPtr.Zero;
        // Mỗi đồng hồ đi kèm cửa sổ taskbar chứa nó, để lúc bấm xem lại taskbar đó có đang hiện không.
        // Excl là các nút khác nằm chồng lên vùng đồng hồ, bấm vào đó thì để nguyên cho Windows.
        class Clock { public Rectangle Rect; public IntPtr Tray; public Rectangle[] Excl = new Rectangle[0]; }
        volatile Clock[] clocks = new Clock[0];
        volatile Rectangle[] trayRects = new Rectangle[0];
        volatile bool running = true;
        bool swallowUp;
        Thread scanner;
        readonly AutoResetEvent rescan = new AutoResetEvent(false);
        static readonly Regex timeRx = new Regex(@"\d{1,2}[:.]\d{2}");
        static readonly Regex dateRx = new Regex(@"\d{1,4}[/.\-]\d{1,2}([/.\-]\d{1,4})?");

        public volatile bool Enabled = true;
        public Func<Rectangle> PopupBounds;        // vùng cửa sổ lịch đang mở (Empty nếu đang ẩn)
        public event Action<Rectangle> ClockClicked;
        public event Action OutsideClick;

        public ClockHook()
        {
            proc = HookProc;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }
        [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint min, uint max);
        [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG m);
        [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] static extern bool PostThreadMessage(uint thread, uint msg, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        Thread hookThread;
        volatile uint hookThreadId;

        // Phần bắt chuột chạy trên luồng riêng chỉ để nhận sự kiện chuột. Giao diện có bận vẽ thì
        // Windows vẫn nhận được trả lời ngay, không bỏ qua cú bấm và không tự gỡ phần bắt chuột.
        public void Start()
        {
            ManualResetEvent ready = new ManualResetEvent(false);
            hookThread = new Thread(delegate()
            {
                hookThreadId = GetCurrentThreadId();
                hook = SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(null), 0);
                Log.W("Hook: cai " + (hook != IntPtr.Zero ? "OK" : "LOI"));
                ready.Set();
                MSG m;
                while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { TranslateMessage(ref m); DispatchMessage(ref m); }
                if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
            });
            hookThread.IsBackground = true;
            hookThread.Priority = ThreadPriority.AboveNormal;
            hookThread.Start();
            ready.WaitOne(3000);

            scanner = new Thread(ScanLoop);
            scanner.IsBackground = true;
            scanner.SetApartmentState(ApartmentState.MTA);
            scanner.Start();
        }

        public bool Hooked { get { return hook != IntPtr.Zero; } }
        public void Rescan() { rescan.Set(); }

        /// Đồng hồ trên taskbar chính (Empty nếu chưa dò được), dùng để đặt lịch khi mở bằng phím tắt.
        public Rectangle MainClock
        {
            get { Clock[] c = clocks; return c.Length > 0 ? c[0].Rect : Rectangle.Empty; }
        }

        public Rectangle ClockAt(Point p)
        {
            Clock[] c = clocks;
            for (int i = 0; i < c.Length; i++)
                if (c[i].Rect.Contains(p) && !InAny(c[i].Excl, p) && TrayShownAt(c[i].Tray, p)) return c[i].Rect;
            return Rectangle.Empty;
        }

        static bool InAny(Rectangle[] rs, Point p)
        {
            for (int i = 0; i < rs.Length; i++) if (rs[i].Contains(p)) return true;
            return false;
        }

        // Luồng bắt chuột không có cửa sổ nào, nên WindowFromPoint không gửi tin nhắn sang tiến trình khác
        // (Windows chỉ hỏi WM_NCHITTEST các cửa sổ cùng luồng), phần bắt chuột vẫn trả lời Windows ngay.
        static bool TrayShownAt(IntPtr tray, Point p)
        {
            // Taskbar tự ẩn đã trượt ra ngoài màn hình: vị trí đồng hồ dò lúc trước không còn đúng.
            RECT tr;
            if (tray == IntPtr.Zero || !GetWindowRect(tray, out tr) || !Rectangle.FromLTRB(tr.L, tr.T, tr.R, tr.B).Contains(p)) return false;

            // Cửa sổ khác đang nằm trên taskbar ở điểm bấm: video toàn màn hình, trình chiếu, game, cửa sổ nổi.
            POINT pt; pt.X = p.X; pt.Y = p.Y;
            IntPtr top = WindowFromPoint(pt);
            if (top == IntPtr.Zero) return false;
            IntPtr root = GetAncestor(top, GA_ROOT);
            if (root == IntPtr.Zero) root = top;
            if (root == tray) return true;
            // Taskbar Windows 11 có thể vẽ một phần bằng cửa sổ phụ, cửa sổ đó chạy cùng luồng với taskbar.
            if (GetWindowThreadProcessId(root, IntPtr.Zero) == GetWindowThreadProcessId(tray, IntPtr.Zero)) return true;
            Log.W("Hook: dong ho dang bi che boi " + ClassOf(root));
            return false;
        }

        IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    int msg = wParam.ToInt32();
                    if (msg == WM_LBUTTONDOWN || msg == WM_LBUTTONUP || msg == WM_RBUTTONDOWN || msg == WM_MBUTTONDOWN)
                    {
                        Point p = new Point(Marshal.ReadInt32(lParam, 0), Marshal.ReadInt32(lParam, 4));
                        if (msg == WM_LBUTTONUP)
                        {
                            if (swallowUp) { swallowUp = false; return (IntPtr)1; }
                        }
                        else
                        {
                            Rectangle clock = Enabled && msg == WM_LBUTTONDOWN ? ClockAt(p) : Rectangle.Empty;
                            if (!clock.IsEmpty)
                            {
                                Log.W("Hook: bam dong ho");
                                swallowUp = true;
                                if (ClockClicked != null) ClockClicked(clock);
                                return (IntPtr)1;   // nuốt cú bấm để Windows không mở khay lịch gốc
                            }
                            // Bấm vào taskbar mà không trúng đồng hồ: có thể đồng hồ vừa dời chỗ, dò lại ngay.
                            if (Enabled && msg == WM_LBUTTONDOWN)
                            {
                                Rectangle[] t = trayRects;
                                for (int i = 0; i < t.Length; i++) if (t[i].Contains(p)) { rescan.Set(); break; }
                            }
                            Rectangle pb = PopupBounds != null ? PopupBounds() : Rectangle.Empty;
                            if (!pb.IsEmpty && !pb.Contains(p) && OutsideClick != null) OutsideClick();
                        }
                    }
                }
            }
            catch { }
            return CallNextHookEx(hook, nCode, wParam, lParam);
        }

        void ScanLoop()
        {
            string lastSig = null;
            DateTime lastFull = DateTime.MinValue;
            bool forced = true;
            while (running)
            {
                try
                {
                    Rectangle[] tr = TrayRects();
                    string sig = string.Join(";", Array.ConvertAll(tr, delegate(Rectangle r) { return r.ToString(); }));
                    double age = (DateTime.Now - lastFull).TotalSeconds;
                    if (forced || sig != lastSig || age >= 15 || (clocks.Length == 0 && age >= 5))
                    {
                        clocks = FindClocks();
                        lastFull = DateTime.Now;
                    }
                    trayRects = tr;
                    lastSig = sig;
                }
                catch { }
                forced = rescan.WaitOne(2000);
            }
        }

        static Rectangle[] TrayRects()
        {
            List<Rectangle> r = new List<Rectangle>();
            foreach (IntPtr t in TrayWindows())
            {
                RECT rc;
                if (GetWindowRect(t, out rc)) r.Add(Rectangle.FromLTRB(rc.L, rc.T, rc.R, rc.B));
            }
            return r.ToArray();
        }

        static string ClassOf(IntPtr h)
        {
            StringBuilder sb = new StringBuilder(128);
            GetClassName(h, sb, sb.Capacity);
            return sb.ToString();
        }

        static List<IntPtr> TrayWindows()
        {
            List<IntPtr> r = new List<IntPtr>();
            IntPtr main = FindWindow("Shell_TrayWnd", null);
            if (main != IntPtr.Zero) r.Add(main);
            IntPtr sec = IntPtr.Zero;
            while ((sec = FindWindowEx(IntPtr.Zero, sec, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) r.Add(sec);
            return r;
        }

        static Clock[] FindClocks()
        {
            List<Clock> found = new List<Clock>();
            List<IntPtr> trays = TrayWindows();

            // Windows 10: đồng hồ là cửa sổ con thật.
            foreach (IntPtr tray in trays)
            {
                IntPtr owner = tray;
                List<KeyValuePair<IntPtr, Rectangle>> kids = new List<KeyValuePair<IntPtr, Rectangle>>();
                List<Clock> mine = new List<Clock>();
                EnumChildWindows(tray, delegate(IntPtr h, IntPtr lp)
                {
                    RECT rc;
                    if (!IsWindowVisible(h) || !GetWindowRect(h, out rc) || rc.R <= rc.L) return true;
                    Rectangle r = Rectangle.FromLTRB(rc.L, rc.T, rc.R, rc.B);
                    string c = ClassOf(h);
                    if (c == "TrayClockWClass" || c == "ClockButton") mine.Add(new Clock { Rect = r, Tray = owner });
                    else kids.Add(new KeyValuePair<IntPtr, Rectangle>(h, r));
                    return true;
                }, IntPtr.Zero);
                foreach (Clock ck in mine)
                {
                    // Cửa sổ con khác chồng lên đồng hồ mà không bao trọn nó (nút loa, mạng, thu nhỏ cửa sổ...).
                    List<Rectangle> ex = new List<Rectangle>();
                    foreach (KeyValuePair<IntPtr, Rectangle> k in kids)
                        if (k.Value.IntersectsWith(ck.Rect) && !k.Value.Contains(ck.Rect)) ex.Add(k.Value);
                    ck.Excl = ex.ToArray();
                    found.Add(ck);
                }
            }
            if (found.Count > 0) { LogClocks("Win32", found); return found.ToArray(); }

            // Windows 11: taskbar XAML, tìm nút đồng hồ bằng UI Automation.
            foreach (IntPtr tray in trays)
            {
                AutomationElement el;
                try { el = AutomationElement.FromHandle(tray); } catch { continue; }
                AutomationElementCollection btns = el.FindAll(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ClassNameProperty, "SystemTray.OmniButton"));
                AutomationElement clockEl = null, rightEl = null;
                Rectangle best = Rectangle.Empty;
                foreach (AutomationElement b in btns)
                {
                    Rectangle r = RectOf(b);
                    if (r.IsEmpty) continue;
                    if (timeRx.IsMatch(b.Current.Name ?? "") && (clockEl == null || HasTimeText(b))) clockEl = b;
                    if (best.IsEmpty || r.Right > best.Right) { best = r; rightEl = b; }
                }
                if (clockEl == null)
                    foreach (AutomationElement b in btns) if (!RectOf(b).IsEmpty && HasTimeText(b)) { clockEl = b; break; }
                if (clockEl == null) clockEl = rightEl;
                if (clockEl == null) continue;

                Rectangle btn = RectOf(clockEl);
                Rectangle clock = TextArea(clockEl, btn);
                // Mọi nút khác chồng lên vùng đồng hồ (kể cả nút nằm bên trong nút đồng hồ) đều bị trừ ra.
                List<Rectangle> ex = new List<Rectangle>();
                AutomationElementCollection all = el.FindAll(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
                foreach (AutomationElement b in all)
                {
                    if (Automation.Compare(b, clockEl)) continue;
                    Rectangle r = RectOf(b);
                    if (!r.IsEmpty && r.IntersectsWith(clock) && !r.Contains(clock)) ex.Add(r);
                }
                found.Add(new Clock { Rect = clock, Tray = tray, Excl = ex.ToArray() });
            }
            LogClocks("UIA", found);
            return found.ToArray();
        }

        static Rectangle RectOf(AutomationElement e)
        {
            try
            {
                System.Windows.Rect r = e.Current.BoundingRectangle;
                if (r.IsEmpty || r.Width < 1 || r.Height < 1) return Rectangle.Empty;
                return new Rectangle((int)r.X, (int)r.Y, (int)Math.Ceiling(r.Width), (int)Math.Ceiling(r.Height));
            }
            catch { return Rectangle.Empty; }
        }

        static AutomationElementCollection Texts(AutomationElement e)
        {
            return e.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text));
        }

        static bool HasTimeText(AutomationElement e)
        {
            try
            {
                foreach (AutomationElement t in Texts(e)) if (timeRx.IsMatch(t.Current.Name ?? "")) return true;
            }
            catch { }
            return false;
        }

        // Vùng đồng hồ = phần chữ giờ và ngày trong nút (cao bằng nút), thêm chút lề cho dễ bấm.
        // Nút gộp cả biểu tượng loa, mạng, chuông thì phần biểu tượng nằm ngoài vùng này.
        static Rectangle TextArea(AutomationElement e, Rectangle btn)
        {
            Rectangle u = Rectangle.Empty;
            try
            {
                foreach (AutomationElement t in Texts(e))
                {
                    string n = t.Current.Name ?? "";
                    if (!timeRx.IsMatch(n) && !dateRx.IsMatch(n)) continue;
                    Rectangle r = RectOf(t);
                    if (r.IsEmpty || !r.IntersectsWith(btn)) continue;
                    u = u.IsEmpty ? r : Rectangle.Union(u, r);
                }
            }
            catch { }
            if (u.IsEmpty) return btn;
            int pad = Math.Max(4, btn.Height / 6);
            int l = Math.Max(btn.Left, u.Left - pad), rgt = Math.Min(btn.Right, u.Right + pad);
            return Rectangle.FromLTRB(l, btn.Top, rgt, btn.Bottom);
        }

        static void LogClocks(string how, List<Clock> cs)
        {
            foreach (Clock c in cs)
            {
                string ex = string.Join(" ", Array.ConvertAll(c.Excl, delegate(Rectangle r) { return r.ToString(); }));
                Log.W("Dong ho (" + how + "): " + c.Rect + " tru ra: " + (ex.Length > 0 ? ex : "khong"));
            }
        }

        public void Dispose()
        {
            running = false;
            rescan.Set();
            if (hookThreadId != 0) PostThreadMessage(hookThreadId, 0x0012, IntPtr.Zero, IntPtr.Zero);   // WM_QUIT
        }
    }
}
