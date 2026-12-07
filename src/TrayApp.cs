// Điểm vào chương trình: icon khay hiện ngày âm, menu, cấu hình, chạy cùng Windows.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LichAm
{
    static class Settings
    {
        const string Key = @"Software\VN_LichAm";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "VN_LichAm";

        public static int Get(string name, int def)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key))
                {
                    if (k != null) { object v = k.GetValue(name); if (v is int) return (int)v; }
                }
            }
            catch { }
            return def;
        }

        public static void Set(string name, int value)
        {
            try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(name, value, RegistryValueKind.DWord); }
            catch { }
        }

        public static bool AutoStart
        {
            get
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                        return k != null && k.GetValue(RunName) != null;
                }
                catch { return false; }
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) k.SetValue(RunName, "\"" + Application.ExecutablePath + "\" --auto");
                    else k.DeleteValue(RunName, false);
                }
            }
        }

        // Windows 11 giấu icon khay mới vào nhóm ẩn. Đưa icon của chính chương trình ra taskbar một lần.
        public static bool PromoteTrayIcon()
        {
            if (Get("PromotedOnce", 0) == 1) return false;
            try
            {
                using (RegistryKey root = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings"))
                {
                    if (root == null) return false;
                    foreach (string sub in root.GetSubKeyNames())
                    {
                        using (RegistryKey k = root.OpenSubKey(sub, true))
                        {
                            if (k == null) continue;
                            string path = k.GetValue("ExecutablePath") as string;
                            if (path != null && string.Equals(path, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase))
                            {
                                k.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
                                Set("PromotedOnce", 1);
                                return true;
                            }
                        }
                    }
                }
            }
            catch { }
            return false;
        }
    }

    class TrayApp : ApplicationContext
    {
        static readonly string[] ThuDai = { "Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };

        readonly NotifyIcon tray;
        readonly CalendarForm cal;
        ConvertForm conv;
        readonly ClockHook hook;
        readonly System.Windows.Forms.Timer timer;
        readonly ToolStripMenuItem miReplace, miAuto, miUpdate, miDoUpdate;
        readonly ToolStripSeparator sepDoUpdate;
        readonly System.Windows.Forms.Timer updateTimer = new System.Windows.Forms.Timer();
        UpdateInfo pendingUpdate;
        bool balloonIsUpdate;
        DateTime iconDate = DateTime.MinValue;
        Icon curIcon;
        int promoteTries;

        public TrayApp(EventWaitHandle showSignal, bool showNow)
        {
            cal = new CalendarForm();
            IntPtr force = cal.Handle;   // tạo handle để BeginInvoke từ luồng khác
            cal.ConvertRequested += delegate { OpenConverter(cal.Selected); };
            cal.EventsRequested += delegate { OpenEvents(); };
            cal.AddEventRequested += delegate(DateTime d) { EventsForm.Add(d); };
            cal.UpdateRequested += delegate { AskUpdate(); };

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = new Font("Segoe UI", 9.5f);
            // Có bản mới thì đầu menu hiện dòng cập nhật, ở lại đến khi cập nhật xong
            miDoUpdate = new ToolStripMenuItem("Cập nhật");
            miDoUpdate.Font = new Font("Segoe UI Semibold", 9.5f);
            miDoUpdate.ForeColor = Color.FromArgb(0, 103, 192);
            miDoUpdate.Visible = false;
            miDoUpdate.Click += delegate { AskUpdate(); };
            menu.Items.Add(miDoUpdate);
            sepDoUpdate = new ToolStripSeparator();
            sepDoUpdate.Visible = false;
            menu.Items.Add(sepDoUpdate);
            menu.Items.Add("Mở lịch", null, delegate { cal.ShowNear(Rectangle.Empty); }).Font = new Font("Segoe UI Semibold", 9.5f);
            menu.Items.Add("Đổi ngày âm ↔ dương...", null, delegate { OpenConverter(DateTime.Today); });
            menu.Items.Add("Sự kiện của tôi...", null, delegate { OpenEvents(); });
            menu.Items.Add(new ToolStripSeparator());
            miReplace = new ToolStripMenuItem("Thay lịch Windows khi bấm đồng hồ");
            miReplace.Checked = Settings.Get("ReplaceFlyout", 1) == 1;
            miReplace.Click += delegate
            {
                miReplace.Checked = !miReplace.Checked;
                Settings.Set("ReplaceFlyout", miReplace.Checked ? 1 : 0);
                hook.Enabled = miReplace.Checked;
            };
            menu.Items.Add(miReplace);
            miAuto = new ToolStripMenuItem("Chạy cùng Windows");
            miAuto.Checked = Settings.AutoStart;
            miAuto.Click += delegate
            {
                try { Settings.AutoStart = !miAuto.Checked; miAuto.Checked = Settings.AutoStart; }
                catch (Exception ex) { MessageBox.Show("Không ghi được cấu hình khởi động: " + ex.Message, "Lịch âm", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            menu.Items.Add(miAuto);
            miUpdate = new ToolStripMenuItem("Tự báo bản mới");
            miUpdate.Checked = Settings.Get("AutoUpdate", 1) == 1;
            miUpdate.Click += delegate
            {
                miUpdate.Checked = !miUpdate.Checked;
                Settings.Set("AutoUpdate", miUpdate.Checked ? 1 : 0);
            };
            menu.Items.Add(miUpdate);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Kiểm tra bản mới", null, delegate { CheckUpdate(true); });
            menu.Items.Add("Giới thiệu", null, delegate { About(); });
            menu.Items.Add("Thoát", null, delegate { Quit(); });

            tray = new NotifyIcon();
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Toggle(Rectangle.Empty, false); };
            UpdateIcon(true);
            tray.Visible = true;

            hook = new ClockHook();
            hook.Enabled = miReplace.Checked;
            hook.PopupBounds = delegate { return cal.ShownBounds; };
            hook.ClockClicked += delegate(Rectangle r) { cal.BeginInvoke((Action)delegate { Toggle(r, true); }); };
            hook.OutsideClick += delegate { cal.BeginInvoke((Action)delegate { if (!cal.MenuOpen) cal.HidePopup(); }); };
            EventStore.Changed += delegate { Settings.Set("LastNotify", 0); cal.BeginInvoke((Action)CheckReminders); };
            tray.BalloonTipClicked += delegate
            {
                if (balloonIsUpdate) AskUpdate();
                else if (balloonDate.HasValue) cal.ShowDate(balloonDate.Value);
            };
            hook.Start();

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 20000;
            timer.Tick += delegate { UpdateIcon(false); TryPromote(); };
            timer.Start();
            System.Windows.Forms.Timer first = new System.Windows.Forms.Timer();
            first.Interval = 3000;
            first.Tick += delegate { first.Stop(); first.Dispose(); TryPromote(); CheckReminders(); };
            first.Start();
            // Hỏi GitHub bản mới: lần đầu sau 1 phút (mạng đã sẵn sàng), sau đó mỗi ngày một lần
            updateTimer.Interval = 60000;
            updateTimer.Tick += delegate { updateTimer.Interval = 24 * 3600 * 1000; CheckUpdate(false); };
            updateTimer.Start();
            SystemEvents.UserPreferenceChanged += delegate { cal.BeginInvoke((Action)delegate { UpdateIcon(true); }); };
            SystemEvents.DisplaySettingsChanged += delegate { hook.Rescan(); };

            Thread t = new Thread(delegate()
            {
                while (true)
                {
                    showSignal.WaitOne();
                    try { cal.BeginInvoke((Action)delegate { cal.ShowNear(Rectangle.Empty); }); } catch { return; }
                }
            });
            t.IsBackground = true;
            t.Start();

            if (showNow) cal.BeginInvoke((Action)delegate { cal.ShowNear(Rectangle.Empty); });
        }

        DateTime? balloonDate;
        EventsForm eventsForm;

        void OpenEvents()
        {
            cal.HidePopup();
            if (eventsForm == null || eventsForm.IsDisposed) eventsForm = new EventsForm();
            eventsForm.Open();
        }

        // Mỗi ngày nhắc một lần các sự kiện sắp tới (trong khoảng "nhắc trước").
        void CheckReminders()
        {
            DateTime today = DateTime.Today;
            int key = today.Year * 10000 + today.Month * 100 + today.Day;
            if (Settings.Get("LastNotify", 0) == key) return;
            System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<UserEvent, DateTime>> up = EventStore.Upcoming(today);
            Settings.Set("LastNotify", key);
            if (up.Count == 0) return;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (System.Collections.Generic.KeyValuePair<UserEvent, DateTime> p in up)
            {
                int n = (p.Value - today).Days;
                string when = n == 0 ? "Hôm nay" : n == 1 ? "Ngày mai" : "Còn " + n + " ngày (" + p.Value.ToString("dd/MM") + ")";
                sb.Append(when + ": " + p.Key.Name + (p.Key.IsLunar ? " – " + p.Key.Day + "/" + p.Key.Month + " ÂL" : "") + "\n");
            }
            string text = sb.ToString().TrimEnd();
            if (text.Length > 250) text = text.Substring(0, 247) + "...";
            balloonDate = up[0].Value;
            balloonIsUpdate = false;
            tray.ShowBalloonTip(15000, up.Count == 1 ? "Nhắc sự kiện" : "Nhắc " + up.Count + " sự kiện", text, ToolTipIcon.Info);
        }

        // ---------- Cập nhật từ GitHub ----------
        /// manual: người dùng bấm "Kiểm tra bản mới" (báo cả khi đang là bản mới nhất hoặc lỗi mạng).
        void CheckUpdate(bool manual)
        {
            if (!manual && !miUpdate.Checked) return;
            Thread th = new Thread(delegate()
            {
                string err;
                UpdateInfo info = Updater.CheckNewer(out err);
                Log.W("CheckUpdate: " + (info != null ? "co ban " + info.Version : "khong co") + (err != null ? ", loi: " + err : ""));
                try
                {
                    cal.BeginInvoke((Action)delegate
                    {
                        // Lỗi mạng thì giữ nguyên trạng thái cũ, không ẩn nút cập nhật đang hiện
                        if (info != null || err == null) ShowPending(info);
                        if (info != null)
                        {
                            if (manual) AskUpdate();
                            else
                            {
                                balloonIsUpdate = true;
                                tray.ShowBalloonTip(15000, "Có Lịch âm " + Ver(info.Version) + " mới", "Bấm vào đây để cập nhật.", ToolTipIcon.Info);
                            }
                        }
                        else if (manual)
                            MessageBox.Show(err != null ? "Không kiểm tra được: " + err : "Bạn đang dùng bản mới nhất (" + Ver(Updater.Current) + ").",
                                "Lịch âm", MessageBoxButtons.OK, err != null ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                    });
                }
                catch { }
            });
            th.IsBackground = true;
            th.Start();
        }

        // Hiện hoặc ẩn nút cập nhật ở chân lịch và đầu menu chuột phải.
        void ShowPending(UpdateInfo info)
        {
            pendingUpdate = info;
            string v = info != null ? Ver(info.Version) : null;
            cal.SetUpdate(v);
            miDoUpdate.Text = v != null ? "Cập nhật lên bản " + v : "Cập nhật";
            miDoUpdate.Visible = sepDoUpdate.Visible = v != null;
        }

        static string Ver(Version v) { return v.Build > 0 ? v.ToString(3) : v.ToString(2); }

        void AskUpdate()
        {
            if (pendingUpdate == null) return;
            if (MessageBox.Show("Cập nhật Lịch âm từ bản " + Ver(Updater.Current) + " lên bản " + Ver(pendingUpdate.Version) + "?\n\n" +
                    "Lịch âm sẽ tải bản mới từ GitHub rồi tự khởi động lại. Sự kiện và cài đặt của bạn giữ nguyên.",
                    "Lịch âm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                Updater.DownloadAndSwap(pendingUpdate, true);
                Quit();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không cập nhật được: " + ex.Message + "\n\nCó thể tải tay ở trang " + Updater.ReleasesPage,
                    "Lịch âm", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void TryPromote()
        {
            if (promoteTries++ >= 6) return;
            if (Settings.PromoteTrayIcon()) { tray.Visible = false; tray.Visible = true; }   // đăng ký lại để Explorer áp dụng
        }

        void Toggle(Rectangle anchor, bool fromClock)
        {
            bool really = cal.ReallyShown;
            Log.W("Toggle: clock=" + fromClock + " Visible=" + cal.Visible + " really=" + really + " tuLucDong=" + (DateTime.Now - cal.LastHidden).TotalMilliseconds);
            if (really) { cal.HidePopup(); return; }
            if (cal.Visible) { cal.ShowNear(anchor); return; }   // đang mở nhưng bị che hoặc bị giấu: đưa lên lại, không đóng
            // Bấm icon khay: lịch vừa tự đóng vì chính cú bấm này (mất chọn) thì không mở lại.
            if (!fromClock && (DateTime.Now - cal.LastHidden).TotalMilliseconds < 400) return;
            cal.ShowNear(anchor);
        }

        void OpenConverter(DateTime d)
        {
            cal.HidePopup();
            if (conv == null)
            {
                conv = new ConvertForm();
                conv.ShowOnCalendar += delegate(DateTime x) { cal.ShowDate(x); };
            }
            conv.OpenWith(d);
        }

        void UpdateIcon(bool force)
        {
            DateTime today = DateTime.Today;
            if (!force && today == iconDate) return;
            bool dayChanged = today != iconDate;
            iconDate = today;
            LunarDate l = Lunar.FromSolar(today);
            Theme th = Theme.Current();

            Icon old = curIcon;
            curIcon = MakeIcon(l, th);
            tray.Icon = curIcon;
            if (old != null) { Native.DestroyIcon(old.Handle); old.Dispose(); }

            string tip = "Âm lịch: " + l.Day + "/" + l.Month + (l.Leap ? " nhuận" : "") + " " + Lunar.CanChiNam(l.Year) + "\n" + ThuDai[(int)today.DayOfWeek] + ", " + today.ToString("dd/MM/yyyy");
            System.Collections.Generic.List<string> h = Holidays.Get(today, l);
            if (h.Count > 0) tip += "\n" + h[0];
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            tray.Text = tip;
            if (dayChanged && cal.Visible) cal.ShowNear(Rectangle.Empty);
            if (dayChanged && !force) CheckReminders();
        }

        static Icon MakeIcon(LunarDate l, Theme th)
        {
            Size sz = SystemInformation.SmallIconSize;
            int n = Math.Max(16, sz.Width);
            using (Bitmap bmp = new Bitmap(n, n))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.Transparent);
                    Color bg = (l.Day == 1 || l.Day == 15) ? Color.FromArgb(200, 60, 40) : th.Accent;
                    Color fg = (l.Day == 1 || l.Day == 15) ? Color.White : th.AccentText;
                    using (GraphicsPath p = Theme.RoundRect(new RectangleF(0, 0, n - 0.5f, n - 0.5f), n * 0.22f))
                    using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, p);
                    string s = l.Day.ToString();
                    float fs = n * (s.Length == 1 ? 0.78f : 0.66f);
                    using (Font f = new Font("Segoe UI Semibold", fs, GraphicsUnit.Pixel))
                    using (SolidBrush b = new SolidBrush(fg))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        g.DrawString(s, f, b, new RectangleF(-n * 0.1f, 0, n * 1.2f, n + n * 0.06f), sf);
                    }
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        void About()
        {
            MessageBox.Show("Lịch âm Việt Nam cho đồng hồ taskbar Windows 10/11.\n\n" +
                "• Bấm vào đồng hồ hoặc icon khay để mở lịch.\n" +
                "• Icon khay luôn hiện ngày âm hôm nay; mùng 1 và rằm có nền đỏ.\n" +
                "• Bấm chuột phải vào một ngày để thêm sự kiện (ngày giỗ, sinh nhật...). Mỗi ngày app nhắc một lần các sự kiện sắp tới.\n" +
                "• Gạch xanh dưới ô ngày: ngày hoàng đạo. Giờ tốt trong ngày hiện ở phần đầu lịch.\n" +
                "• Trong lịch: lăn chuột hoặc PageUp/PageDown để đổi tháng, phím mũi tên để chọn ngày, Home về hôm nay.\n\n" +
                "Thuật toán âm lịch: Hồ Ngọc Đức (múi giờ GMT+7).",
                "Lịch âm " + Application.ProductVersion, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void Quit()
        {
            hook.Dispose();
            timer.Stop();
            updateTimer.Stop();
            tray.Visible = false;
            tray.Dispose();
            ExitThread();
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool created;
            Mutex mutex = new Mutex(true, @"Local\VN_LichAm_SingleInstance", out created);
            EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\VN_LichAm_Show");
            // --cho: bản mới vừa cập nhật, chờ bản cũ thoát rồi mới chạy
            if (!created && Array.IndexOf(args, "--cho") >= 0)
            {
                try { created = mutex.WaitOne(20000); }
                catch (AbandonedMutexException) { created = true; }
            }
            if (!created) { show.Set(); return; }
            Updater.CleanUp();

            bool auto = Array.IndexOf(args, "--auto") >= 0;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TrayApp(show, !auto));
            try { mutex.ReleaseMutex(); } catch { }   // để bản mới (đang chờ sau khi cập nhật) chạy ngay
            GC.KeepAlive(mutex);
        }
    }
}
