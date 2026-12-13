// Cửa sổ lịch bật lên cạnh đồng hồ taskbar, vẽ tay toàn bộ.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LichAm
{
    public class CalendarForm : Form
    {
        static readonly string[] ThuDai = { "Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };
        static readonly string[] ThuNgan = { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };

        Theme th;
        float sc;
        DateTime viewMonth, selected, today;
        readonly DateTime[] cellDate = new DateTime[42];
        readonly LunarDate[] cellLunar = new LunarDate[42];
        readonly bool[] cellHoliday = new bool[42];
        readonly bool[] cellOff = new bool[42];
        readonly bool[] cellEvent = new bool[42];
        readonly bool[] cellGood = new bool[42];
        readonly Rectangle[] cellRect = new Rectangle[42];
        Rectangle rCard, rPrev, rNext, rToday, rConvert, rEvents, rSettings, rMonthTitle, rUpdate;
        int pad, yInfo, ySep, yMonth, yWeek, yGrid, cellW, cellH, yLegend, yFooter;
        ContextMenuStrip cellMenu;
        DateTime menuDate;
        static readonly Color EventColor = Color.FromArgb(0, 150, 200);
        static readonly Color GoodColor = Color.FromArgb(40, 160, 70);
        string hover = "";
        int hoverCell = -1;
        string monthSub = "";
        // Dòng "Sắp tới" tính một lần cho mỗi ngày đang chọn, không tính lại mỗi lần vẽ.
        DateTime upcomingFor = DateTime.MinValue;
        List<InfoRow> upcomingRows;
        const int InfoRows = 4;   // số dòng tối đa của vùng ngày lễ, sự kiện

        // Một dòng ở vùng ngày lễ: chấm màu, ngày, tên, còn bao lâu.
        class InfoRow
        {
            public DateTime Date;
            public string Name;
            public Color Dot;
            public bool Today;
            public InfoRow(DateTime d, string n, Color c, bool today) { Date = d; Name = n; Dot = c; Today = today; }
        }

        Font fBig, fCardSmall, fTitle, fLunar, fSmall, fMonth, fMonthSub, fWeek, fCellNum, fCellLunar, fBtn, fIcon;

        public DateTime LastHidden = DateTime.MinValue;
        public Rectangle ShownBounds = Rectangle.Empty;
        public event EventHandler ConvertRequested;
        public event EventHandler EventsRequested;
        public event Action<DateTime> AddEventRequested;
        public event EventHandler UpdateRequested;
        string updateText;          // khác null: có bản mới, chân lịch hiện dải bấm để cập nhật
        bool layoutDirty;

        public CalendarForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            Text = "Lịch âm";
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            using (Graphics g = CreateGraphics()) sc = g.DpiX / 96f;
            fBig = new Font("Segoe UI Semibold", 26f);
            fCardSmall = new Font("Segoe UI", 8.5f);
            fTitle = new Font("Segoe UI Semibold", 11.5f);
            fLunar = new Font("Segoe UI Semibold", 10f);
            fSmall = new Font("Segoe UI", 9f);
            fMonth = new Font("Segoe UI Semibold", 11.5f);
            fMonthSub = new Font("Segoe UI", 8.5f);
            fWeek = new Font("Segoe UI Semibold", 8.5f);
            fCellNum = new Font("Segoe UI", 11f);
            fCellLunar = new Font("Segoe UI", 7.5f);
            fBtn = new Font("Segoe UI", 9f);
            fIcon = new Font("Segoe MDL2 Assets", 9f);

            BuildLayout();
            th = Theme.Current();
            BackColor = th.Back;
            today = DateTime.Today;
            SetView(today, today);

            cellMenu = new ContextMenuStrip();
            cellMenu.Font = new Font("Segoe UI", 9.5f);
            cellMenu.Opening += delegate
            {
                LunarDate l = Lunar.FromSolar(menuDate);
                cellMenu.Items[0].Text = "Thêm sự kiện vào ngày " + l.Day + "/" + l.Month + " âm lịch...";
            };
            cellMenu.Items.Add("Thêm sự kiện", null, delegate { HidePopup(); if (AddEventRequested != null) AddEventRequested(menuDate); });
            cellMenu.Items.Add("Đổi ngày này sang âm/dương...", null, delegate { selected = menuDate; if (ConvertRequested != null) ConvertRequested(this, EventArgs.Empty); });
            cellMenu.Items.Add("Quản lý sự kiện...", null, delegate { HidePopup(); if (EventsRequested != null) EventsRequested(this, EventArgs.Empty); });

            EventStore.Changed += delegate { if (IsHandleCreated) BeginInvoke((Action)delegate { SetView(viewMonth, selected); }); };
        }

        public bool MenuOpen { get { return cellMenu != null && cellMenu.Visible; } }

        int S(float v) { return (int)Math.Round(v * sc); }

        void BuildLayout()
        {
            pad = S(16);
            int w = S(372);
            rCard = new Rectangle(pad, pad, S(78), S(78));
            yInfo = rCard.Bottom + S(10);
            ySep = yInfo + S(60) + InfoRows * S(19) + S(2);   // mỗi ngày lễ, sự kiện một dòng
            yMonth = ySep + S(10);
            int bh = S(32);
            rNext = new Rectangle(w - pad - bh, yMonth + S(2), bh, bh);
            rPrev = new Rectangle(rNext.Left - bh - S(2), rNext.Top, bh, bh);
            rToday = new Rectangle(rPrev.Left - S(74), rNext.Top, S(70), bh);
            rMonthTitle = new Rectangle(pad, yMonth, rToday.Left - pad, S(40));
            yWeek = yMonth + S(46);
            yGrid = yWeek + S(26);
            cellW = (w - 2 * pad) / 7;
            cellH = S(44);
            for (int i = 0; i < 42; i++)
                cellRect[i] = new Rectangle(pad + (i % 7) * cellW, yGrid + (i / 7) * cellH, cellW, cellH);
            yLegend = yGrid + 6 * cellH + S(6);
            yFooter = yLegend + S(24);
            rConvert = new Rectangle(pad - S(6), yFooter, S(178), S(30));
            rEvents = new Rectangle(rConvert.Right + S(2), yFooter, S(86), S(30));
            rSettings = new Rectangle(w - pad - S(84) + S(6), yFooter, S(84), S(30));
            int h = yFooter + S(30) + S(12);
            rUpdate = Rectangle.Empty;
            if (updateText != null)
            {
                rUpdate = new Rectangle(pad - S(6), h - S(4), w - 2 * pad + S(12), S(34));
                h = rUpdate.Bottom + S(12);
            }
            ClientSize = new Size(w, h);
            layoutDirty = false;
        }

        /// Báo có bản mới (text là số bản, ví dụ "1.5") hoặc null để ẩn dải cập nhật.
        public void SetUpdate(string text)
        {
            if (text == updateText) return;
            updateText = text;
            if (Visible) layoutDirty = true;   // đang mở thì đổi cỡ ở lần mở sau
            else BuildLayout();
            Invalidate();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;   // CS_DROPSHADOW
                cp.ExStyle |= 0x80;         // WS_EX_TOOLWINDOW: không hiện trong Alt+Tab
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.StyleWindow(Handle, th != null && th.Dark);
        }

        public void SetView(DateTime month, DateTime sel)
        {
            viewMonth = new DateTime(month.Year, month.Month, 1);
            selected = sel.Date;
            upcomingFor = DateTime.MinValue;   // sự kiện có thể vừa đổi
            int offset = ((int)viewMonth.DayOfWeek + 6) % 7;
            DateTime start = viewMonth.AddDays(-offset);
            for (int i = 0; i < 42; i++)
            {
                DateTime d = start.AddDays(i);
                cellDate[i] = d;
                cellLunar[i] = Lunar.FromSolar(d);
                cellHoliday[i] = Holidays.Get(d, cellLunar[i]).Count > 0;
                cellOff[i] = Holidays.IsDayOff(d, cellLunar[i]);
                cellEvent[i] = EventStore.On(d, cellLunar[i]).Count > 0;
                cellGood[i] = Almanac.HoangDao(Lunar.JdFromDate(d), cellLunar[i]);
            }
            LunarDate a = Lunar.FromSolar(viewMonth);
            LunarDate b = Lunar.FromSolar(viewMonth.AddMonths(1).AddDays(-1));
            string ta = a.Month + (a.Leap ? " nhuận" : "");
            string tb = b.Month + (b.Leap ? " nhuận" : "");
            if (a.Year == b.Year)
                monthSub = "Âm lịch: tháng " + (ta == tb ? ta : ta + " – " + tb) + " năm " + Lunar.CanChiNam(a.Year);
            else
                monthSub = "Âm lịch: tháng " + ta + " " + Lunar.CanChiNam(a.Year) + " – tháng " + tb + " " + Lunar.CanChiNam(b.Year);
            Invalidate();
        }

        public void ShowNear(Rectangle anchor)
        {
            Theme nt = Theme.Current();
            th = nt;
            BackColor = th.Back;
            Native.StyleWindow(Handle, th.Dark);
            today = DateTime.Today;
            SetView(today, today);
            Place(anchor);
            Popup();
        }

        public void ShowDate(DateTime d)
        {
            th = Theme.Current();
            BackColor = th.Back;
            Native.StyleWindow(Handle, th.Dark);
            today = DateTime.Today;
            SetView(d, d);
            if (!Visible) Place(Rectangle.Empty);
            Popup();
        }

        DateTime shownAt = DateTime.MinValue;

        // Lịch đang mở và người dùng thật sự nhìn thấy (không bị che, không bị Win+D giấu).
        public bool ReallyShown
        {
            get { return Visible && WindowState != FormWindowState.Minimized && Native.OnTopAt(Handle, Bounds); }
        }

        void Popup()
        {
            Log.W("Popup: hien");
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            shownAt = DateTime.Now;
            Show();
            Native.ForceForeground(Handle);
            Activate();
            ShownBounds = Bounds;
            Log.W("Popup: xong, Visible=" + Visible + " fg=" + (Native.GetForegroundWindow() == Handle));
        }

        void Place(Rectangle anchor)
        {
            if (layoutDirty) BuildLayout();
            Point p = anchor.IsEmpty ? Cursor.Position : new Point(anchor.Left + anchor.Width / 2, anchor.Top + anchor.Height / 2);
            Screen scr = Screen.FromPoint(p);
            Rectangle wa = scr.WorkingArea, b = scr.Bounds;
            int gap = S(12);
            int x = wa.Right - Width - gap;
            int y = wa.Bottom - Height - gap;
            if (wa.Top > b.Top) y = wa.Top + gap;                 // taskbar ở trên
            if (wa.Left > b.Left) x = wa.Left + gap;              // taskbar bên trái
            Location = new Point(x, y);
        }

        public void HidePopup()
        {
            if (!Visible) return;
            Log.W("HidePopup tu: " + new System.Diagnostics.StackTrace().GetFrame(1).GetMethod().Name);
            Hide();
            LastHidden = DateTime.Now;
            ShownBounds = Rectangle.Empty;
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            // Bỏ qua lần mất chọn ngay sau khi vừa hiện (Windows chuyển quyền chọn qua lại), bấm ra ngoài đã có phần bắt chuột lo.
            if ((DateTime.Now - shownAt).TotalMilliseconds < 600) { Log.W("Deactivate bo qua (vua hien)"); return; }
            if (!MenuOpen) HidePopup();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; HidePopup(); }
            base.OnFormClosing(e);
        }

        // ---------- Vẽ ----------

        static string MoTaNgayAm(LunarDate l)
        {
            string ngay = l.Day <= 10 ? "Mùng " + l.Day : "Ngày " + l.Day;
            return ngay + " tháng " + l.Month + (l.Leap ? " nhuận" : "") + " năm " + Lunar.CanChiNam(l.Year);
        }

        void DrawText(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, s, f, r, c, flags | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        void FillRound(Graphics g, Rectangle r, float rad, Color c)
        {
            using (GraphicsPath p = Theme.RoundRect(r, rad)) using (SolidBrush br = new SolidBrush(c)) g.FillPath(br, p);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(th.Back);

            LunarDate sl = Lunar.FromSolar(selected);
            int jd = Lunar.JdFromDate(selected);

            // Thẻ ngày dương đang chọn
            FillRound(g, rCard, S(8), th.Accent);
            Rectangle rNum = new Rectangle(rCard.X, rCard.Y + S(6), rCard.Width, S(48));
            DrawText(g, selected.Day.ToString(), fBig, rNum, th.AccentText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            Rectangle rMon = new Rectangle(rCard.X, rCard.Bottom - S(24), rCard.Width, S(18));
            DrawText(g, "Tháng " + selected.Month, fCardSmall, rMon, th.AccentText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int tx = rCard.Right + S(14), tw = ClientSize.Width - tx - pad;
            DrawText(g, ThuDai[(int)selected.DayOfWeek] + ", " + selected.ToString("dd/MM/yyyy"), fTitle, new Rectangle(tx, rCard.Y + S(2), tw, S(24)), th.Text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            DrawText(g, MoTaNgayAm(sl), fLunar, new Rectangle(tx, rCard.Y + S(28), tw, S(22)), th.Accent, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            string cc = "Ngày " + Lunar.CanChiNgay(jd) + " · Tháng " + Lunar.CanChiThang(sl.Month, sl.Year);
            DrawText(g, cc, fSmall, new Rectangle(tx, rCard.Y + S(52), tw, S(20)), th.SubText, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

            // Ngày hoàng đạo/hắc đạo và tiết khí
            int iw = ClientSize.Width - 2 * pad;
            bool good = Almanac.HoangDao(jd, sl);
            string hd = (good ? "Ngày hoàng đạo (" : "Ngày hắc đạo (") + Almanac.TenThan(jd, sl) + ")";
            Size hdSize = TextRenderer.MeasureText(g, hd, fLunar, new Size(iw, S(20)), TextFormatFlags.NoPadding);
            DrawText(g, hd, fLunar, new Rectangle(pad, yInfo, iw, S(20)), good ? GoodColor : th.SubText, TextFormatFlags.Left);
            int tk = Almanac.TietKhiIndex(jd);
            string tiet = (Almanac.BatDauTiet(jd) ? " · Bắt đầu tiết " : " · Tiết ") + Almanac.TietKhi[tk];
            DrawText(g, tiet, fSmall, new Rectangle(pad + hdSize.Width, yInfo + S(1), iw - hdSize.Width, S(20)), th.SubText, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

            // Giờ hoàng đạo
            string gio = "Giờ tốt: " + string.Join(", ", Almanac.GioHoangDao(jd).ToArray());
            DrawText(g, gio, fSmall, new Rectangle(pad, yInfo + S(22), iw, S(36)), th.SubText, TextFormatFlags.Left | TextFormatFlags.WordBreak);

            // Mỗi ngày lễ, sự kiện một dòng: của ngày đang chọn trước, rồi các ngày sắp tới, cuối cùng là Tết.
            List<InfoRow> rows = new List<InfoRow>();
            foreach (UserEvent ue in EventStore.On(selected, sl)) rows.Add(new InfoRow(selected, ue.Name, EventColor, true));
            List<string> hl = Holidays.Get(selected, sl);
            if (sl.Day == 15 && !hl.Exists(delegate(string s) { return s.Contains("Rằm"); })) hl.Add("Ngày Rằm");
            if (sl.Day == 1 && !(sl.Month == 1 && !sl.Leap)) hl.Add("Mùng Một");
            foreach (string h in hl) rows.Add(new InfoRow(selected, h, th.Holiday, true));
            if (rows.Count > 2) rows.RemoveRange(2, rows.Count - 2);
            int tetYear = sl.Year + 1;
            DateTime tet = Lunar.ToSolar(1, 1, tetYear, false);
            bool showTet = (tet - selected).Days <= 330;
            List<InfoRow> next = UpcomingRows();
            int room = InfoRows - rows.Count - (showTet ? 1 : 0);
            List<InfoRow> later = new List<InfoRow>();
            for (int i = 0; i < next.Count && i < room; i++) later.Add(next[i]);
            if (showTet) later.Add(new InfoRow(tet, "Tết " + Lunar.CanChiNam(tetYear), th.Holiday, false));
            later.Sort(delegate(InfoRow a, InfoRow b) { return a.Date.CompareTo(b.Date); });
            rows.AddRange(later);
            int ly = yInfo + S(60);
            int xDate = pad + S(12), xName = xDate + S(42);
            foreach (InfoRow r in rows)
            {
                Rectangle line = new Rectangle(pad, ly, iw, S(19));
                using (SolidBrush br = new SolidBrush(r.Dot)) g.FillEllipse(br, pad + S(1), ly + S(7), S(6), S(6));
                int n = (r.Date - DateTime.Today).Days;
                string khi = r.Today ? (n == 0 ? "hôm nay" : "") : n == 1 ? "ngày mai" : n > 1 ? "còn " + n + " ngày" : "";
                int kw = khi.Length > 0 ? TextRenderer.MeasureText(g, khi, fSmall, new Size(iw, S(19)), TextFormatFlags.NoPadding).Width + S(8) : 0;
                DrawText(g, r.Date.ToString("dd/MM"), fSmall, new Rectangle(xDate, ly, S(40), S(19)), th.SubText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                DrawText(g, r.Name, r.Today ? fLunar : fSmall, new Rectangle(xName, ly, line.Right - xName - kw, S(19)), th.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                if (khi.Length > 0) DrawText(g, khi, fSmall, new Rectangle(line.Right - kw, ly, kw, S(19)), th.SubText, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                ly += S(19);
            }

            using (Pen pen = new Pen(th.Border)) g.DrawLine(pen, pad, ySep, ClientSize.Width - pad, ySep);

            // Tiêu đề tháng
            DrawText(g, "Tháng " + viewMonth.Month + ", " + viewMonth.Year, fMonth, new Rectangle(rMonthTitle.X, rMonthTitle.Y, rMonthTitle.Width, S(22)), th.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            DrawText(g, monthSub, fMonthSub, new Rectangle(rMonthTitle.X, rMonthTitle.Y + S(22), rMonthTitle.Width + S(80), S(18)), th.SubText, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            DrawButton(g, rToday, "Hôm nay", fBtn, "today");
            DrawButton(g, rPrev, "", fIcon, "prev");
            DrawButton(g, rNext, "", fIcon, "next");

            // Hàng thứ
            for (int c = 0; c < 7; c++)
            {
                Rectangle r = new Rectangle(pad + c * cellW, yWeek, cellW, S(20));
                DrawText(g, ThuNgan[c], fWeek, r, c == 6 ? th.Sunday : th.SubText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            // Lưới ngày
            for (int i = 0; i < 42; i++)
            {
                DateTime d = cellDate[i];
                LunarDate l = cellLunar[i];
                Rectangle r = cellRect[i];
                Rectangle inner = Rectangle.Inflate(r, -S(2), -S(2));
                bool isToday = d == today, isSel = d == selected, other = d.Month != viewMonth.Month;
                if (isToday) FillRound(g, inner, S(6), th.Accent);
                else if (i == hoverCell) FillRound(g, inner, S(6), th.Hover);
                if (isSel && !isToday)
                    using (GraphicsPath p = Theme.RoundRect(new RectangleF(inner.X + 0.5f, inner.Y + 0.5f, inner.Width - 1, inner.Height - 1), S(6)))
                    using (Pen pen = new Pen(th.Accent, Math.Max(1.5f, 1.5f * sc))) g.DrawPath(pen, p);

                Color cn, cl;
                if (isToday) { cn = th.AccentText; cl = th.AccentText; }
                else
                {
                    cn = (d.DayOfWeek == DayOfWeek.Sunday || cellOff[i]) ? th.Sunday : th.Text;
                    cl = (l.Day == 1 || l.Day == 15) ? th.LunarFirst : th.SubText;
                    if (other) { cn = Blend(cn, th.Back, 0.55); cl = Blend(cl, th.Back, 0.55); }
                }
                DrawText(g, d.Day.ToString(), fCellNum, new Rectangle(r.X, r.Y + S(4), r.Width, S(22)), cn, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                string ls = l.Day == 1 ? l.Day + "/" + l.Month + (l.Leap ? "N" : "") : l.Day.ToString();
                DrawText(g, ls, fCellLunar, new Rectangle(r.X, r.Y + S(25), r.Width, S(14)), cl, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                if (cellHoliday[i])
                {
                    int dot = Math.Max(4, S(5));
                    Color dc = isToday ? th.AccentText : th.Holiday;
                    if (other && !isToday) dc = Blend(dc, th.Back, 0.55);
                    using (SolidBrush br = new SolidBrush(dc)) g.FillEllipse(br, inner.Right - dot - S(4), inner.Top + S(4), dot, dot);
                }
                if (cellEvent[i])
                {
                    int dot = Math.Max(4, S(5));
                    Color dc = isToday ? th.AccentText : EventColor;
                    if (other && !isToday) dc = Blend(dc, th.Back, 0.55);
                    using (SolidBrush br = new SolidBrush(dc)) g.FillEllipse(br, inner.Left + S(4), inner.Top + S(4), dot, dot);
                }
                if (cellGood[i])
                {
                    Color gc = isToday ? th.AccentText : GoodColor;
                    if (other && !isToday) gc = Blend(gc, th.Back, 0.6);
                    using (Pen pen = new Pen(gc, Math.Max(1.5f, 2f * sc)))
                        g.DrawLine(pen, r.X + r.Width / 2 - S(6), r.Bottom - S(4), r.X + r.Width / 2 + S(6), r.Bottom - S(4));
                }
            }

            // Chú thích
            int lx = pad;
            lx = DrawLegend(g, lx, th.Holiday, "Ngày lễ", false);
            lx = DrawLegend(g, lx, EventColor, "Sự kiện của bạn", false);
            DrawLegend(g, lx, GoodColor, "Hoàng đạo", true);

            // Chân
            DrawLink(g, rConvert, "", "Đổi ngày âm ↔ dương", "convert", th.Accent, TextFormatFlags.Left);
            DrawLink(g, rEvents, "", "Sự kiện...", "events", th.Accent, TextFormatFlags.Left);
            DrawLink(g, rSettings, "", "Cài đặt giờ", "settings", th.SubText, TextFormatFlags.Right);

            // Dải cập nhật: chỉ hiện khi có bản mới
            if (!rUpdate.IsEmpty)
            {
                FillRound(g, rUpdate, S(6), hover == "update" ? Blend(th.Accent, th.AccentText, 0.15) : th.Accent);
                Rectangle tr = Rectangle.Inflate(rUpdate, -S(12), 0);
                DrawText(g, "Có Lịch âm " + updateText + " mới", fSmall, tr, th.AccentText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                DrawText(g, "Cập nhật ngay  ›", fLunar, tr, th.AccentText, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
        }

        // Ngày lễ và sự kiện riêng trong 45 ngày sau ngày đang chọn, mỗi cái một dòng, gần trước xa sau
        // (bỏ qua mấy ngày Tết, Tết có dòng riêng). Chỉ tính lại khi đổi ngày chọn hoặc sự kiện thay đổi.
        List<InfoRow> UpcomingRows()
        {
            if (upcomingFor == selected && upcomingRows != null) return upcomingRows;
            upcomingFor = selected;
            upcomingRows = new List<InfoRow>();
            for (int n = 1; n <= 45 && upcomingRows.Count < InfoRows; n++)
            {
                DateTime d = selected.AddDays(n);
                LunarDate l = Lunar.FromSolar(d);
                foreach (UserEvent ue in EventStore.On(d, l)) upcomingRows.Add(new InfoRow(d, ue.Name, EventColor, false));
                foreach (string h in Holidays.Get(d, l))
                    if (!h.Contains("Tết Nguyên Đán")) upcomingRows.Add(new InfoRow(d, h, th.Holiday, false));
            }
            return upcomingRows;
        }

        int DrawLegend(Graphics g, int x, Color c, string s, bool line)
        {
            int cy = yLegend + S(9);
            using (SolidBrush br = new SolidBrush(c))
            using (Pen pen = new Pen(c, Math.Max(1.5f, 2f * sc)))
            {
                if (line) g.DrawLine(pen, x, cy, x + S(10), cy);
                else g.FillEllipse(br, x + S(2), cy - S(3), S(6), S(6));
            }
            Size sz = TextRenderer.MeasureText(g, s, fCellLunar, new Size(S(200), S(18)), TextFormatFlags.NoPadding);
            DrawText(g, s, fCellLunar, new Rectangle(x + S(14), yLegend, sz.Width + S(2), S(18)), th.SubText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            return x + S(14) + sz.Width + S(16);
        }

        void DrawButton(Graphics g, Rectangle r, string s, Font f, string key)
        {
            if (hover == key) FillRound(g, r, S(6), th.Hover);
            DrawText(g, s, f, r, th.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        void DrawLink(Graphics g, Rectangle r, string icon, string s, string key, Color c, TextFormatFlags align)
        {
            if (hover == key) FillRound(g, r, S(6), th.Hover);
            Rectangle tr = Rectangle.Inflate(r, -S(6), 0);
            if (icon.Length > 0)
            {
                DrawText(g, icon, fIcon, new Rectangle(tr.X, tr.Y, S(18), tr.Height), c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                tr = new Rectangle(tr.X + S(22), tr.Y, tr.Width - S(22), tr.Height);
            }
            DrawText(g, s, fSmall, tr, c, align | TextFormatFlags.VerticalCenter);
        }

        static Color Blend(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        // ---------- Chuột, bàn phím ----------

        string HitButton(Point p)
        {
            if (rPrev.Contains(p)) return "prev";
            if (rNext.Contains(p)) return "next";
            if (rToday.Contains(p)) return "today";
            if (rConvert.Contains(p)) return "convert";
            if (rEvents.Contains(p)) return "events";
            if (rSettings.Contains(p)) return "settings";
            if (rUpdate.Contains(p)) return "update";
            return "";
        }

        int HitCell(Point p)
        {
            for (int i = 0; i < 42; i++) if (cellRect[i].Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string h = HitButton(e.Location);
            int c = HitCell(e.Location);
            Cursor = (h.Length > 0 || c >= 0) ? Cursors.Hand : Cursors.Default;
            if (h != hover || c != hoverCell) { hover = h; hoverCell = c; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover.Length > 0 || hoverCell >= 0) { hover = ""; hoverCell = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                int rc = HitCell(e.Location);
                if (rc >= 0) { menuDate = cellDate[rc]; Select(menuDate); cellMenu.Show(this, e.Location); }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            string h = HitButton(e.Location);
            if (h == "events") { HidePopup(); if (EventsRequested != null) EventsRequested(this, EventArgs.Empty); return; }
            if (h == "update") { HidePopup(); if (UpdateRequested != null) UpdateRequested(this, EventArgs.Empty); return; }
            if (h == "prev") SetView(viewMonth.AddMonths(-1), selected);
            else if (h == "next") SetView(viewMonth.AddMonths(1), selected);
            else if (h == "today") { today = DateTime.Today; SetView(today, today); }
            else if (h == "convert") { if (ConvertRequested != null) ConvertRequested(this, EventArgs.Empty); }
            else if (h == "settings")
            {
                HidePopup();
                try { System.Diagnostics.Process.Start("ms-settings:dateandtime"); } catch { }
            }
            else
            {
                int c = HitCell(e.Location);
                if (c >= 0) Select(cellDate[c]);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            SetView(viewMonth.AddMonths(e.Delta > 0 ? -1 : 1), selected);
        }

        void Select(DateTime d)
        {
            if (d.Month != viewMonth.Month || d.Year != viewMonth.Year) SetView(d, d);
            else { selected = d; Invalidate(); }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Escape: HidePopup(); return true;
                case Keys.Left: Select(selected.AddDays(-1)); return true;
                case Keys.Right: Select(selected.AddDays(1)); return true;
                case Keys.Up: Select(selected.AddDays(-7)); return true;
                case Keys.Down: Select(selected.AddDays(7)); return true;
                case Keys.PageUp: Select(selected.AddMonths(-1)); return true;
                case Keys.PageDown: Select(selected.AddMonths(1)); return true;
                case Keys.Home: today = DateTime.Today; SetView(today, today); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public DateTime Selected { get { return selected; } }
    }
}
