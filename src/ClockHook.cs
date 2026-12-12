// Bắt cú bấm chuột trái vào đồng hồ taskbar để mở lịch âm thay cho khay lịch của Windows.
// Vị trí đồng hồ được dò ở luồng nền: Windows 10 dùng cửa sổ TrayClockWClass/ClockButton,
// Windows 11 dùng UI Automation (nút SystemTray.OmniButton trong Shell_TrayWnd). Dò đầy đủ khá tốn máy nên
// chỉ dò lại khi taskbar đổi chỗ hoặc đổi cỡ, khi đổi màn hình, khi bấm vào taskbar mà không trúng đồng hồ,
// và 15 giây một lần cho chắc; còn lại mỗi 2 giây chỉ xem nhanh vị trí taskbar.
// Lúc bấm, chương trình xem lại cửa sổ nằm trên cùng ở điểm bấm có đúng là taskbar không: xem video toàn
// màn hình, trình chiếu, chơi game, cửa sổ video nhỏ nổi trên cùng hay taskbar tự ẩn thì chỗ đồng hồ là của
// cửa sổ khác (ví dụ nút cài đặt YouTube), cú bấm phải để nguyên cho cửa sổ đó.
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
        class Clock { public Rectangle Rect; public IntPtr Tray; }
        volatile Clock[] clocks = new Clock[0];
        volatile Rectangle[] trayRects = new Rectangle[0];
        volatile bool running = true;
        bool swallowUp;
        Thread scanner;
        readonly AutoResetEvent rescan = new AutoResetEvent(false);
        static readonly Regex timeRx = new Regex(@"\d{1,2}[:.]\d{2}");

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
                if (c[i].Rect.Contains(p) && TrayShownAt(c[i].Tray, p)) return c[i].Rect;
            return Rectangle.Empty;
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
                EnumChildWindows(tray, delegate(IntPtr h, IntPtr lp)
                {
                    string c = ClassOf(h);
                    if ((c == "TrayClockWClass" || c == "ClockButton") && IsWindowVisible(h))
                    {
                        RECT rc;
                        if (GetWindowRect(h, out rc) && rc.R > rc.L)
                            found.Add(new Clock { Rect = Rectangle.FromLTRB(rc.L, rc.T, rc.R, rc.B), Tray = owner });
                    }
                    return true;
                }, IntPtr.Zero);
            }
            if (found.Count > 0) return found.ToArray();

            // Windows 11: taskbar XAML, tìm nút đồng hồ bằng UI Automation.
            foreach (IntPtr tray in trays)
            {
                AutomationElement el;
                try { el = AutomationElement.FromHandle(tray); } catch { continue; }
                AutomationElementCollection btns = el.FindAll(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ClassNameProperty, "SystemTray.OmniButton"));
                Rectangle best = Rectangle.Empty, timed = Rectangle.Empty;
                foreach (AutomationElement b in btns)
                {
                    System.Windows.Rect br = b.Current.BoundingRectangle;
                    if (br.IsEmpty || br.Width < 1) continue;
                    Rectangle r = new Rectangle((int)br.X, (int)br.Y, (int)br.Width, (int)br.Height);
                    if (timeRx.IsMatch(b.Current.Name ?? "")) timed = r;
                    if (best.IsEmpty || r.Right > best.Right) best = r;
                }
                if (!timed.IsEmpty) found.Add(new Clock { Rect = timed, Tray = tray });
                else if (!best.IsEmpty) found.Add(new Clock { Rect = best, Tray = tray });
            }
            return found.ToArray();
        }

        public void Dispose()
        {
            running = false;
            rescan.Set();
            if (hookThreadId != 0) PostThreadMessage(hookThreadId, 0x0012, IntPtr.Zero, IntPtr.Zero);   // WM_QUIT
        }
    }
}
