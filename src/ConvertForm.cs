// Hộp đổi ngày dương ↔ âm.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace LichAm
{
    public class ConvertForm : Form
    {
        static readonly string[] ThuDai = { "Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };

        NumericUpDown sD, sM, sY, lD, lM, lY;
        CheckBox lLeap;
        Label sRes, lRes, lHint;
        Button sGo, lGo, close;
        DateTime? sDate, lDate;
        Theme th;

        public event Action<DateTime> ShowOnCalendar;

        public ConvertForm()
        {
            th = Theme.Current();
            Text = "Đổi ngày âm ↔ dương";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(440, 330);
            BackColor = th.Back;
            ForeColor = th.Text;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            AddHeader("Dương lịch → Âm lịch", 14);
            AddRow(44, out sD, out sM, out sY, 31, 2199);
            sGo = AddButton("Xem trên lịch", 330, 42);
            sRes = AddResult(78, 46);

            Panel sep = new Panel();
            sep.BackColor = th.Border;
            sep.SetBounds(16, 134, 408, 1);
            Controls.Add(sep);

            AddHeader("Âm lịch → Dương lịch", 146);
            AddRow(176, out lD, out lM, out lY, 30, 2199);
            lGo = AddButton("Xem trên lịch", 330, 174);
            lLeap = new CheckBox();
            lLeap.Text = "Tháng nhuận";
            lLeap.AutoSize = true;
            lLeap.Location = new Point(16, 208);
            lLeap.ForeColor = th.Text;
            Controls.Add(lLeap);
            lHint = new Label();
            lHint.AutoSize = false;
            lHint.SetBounds(140, 210, 284, 20);
            lHint.ForeColor = th.SubText;
            Controls.Add(lHint);
            lRes = AddResult(236, 46);

            close = AddButton("Đóng", 330, 290);
            close.Click += delegate { Hide(); };
            CancelButton = close;

            EventHandler s = delegate { UpdateSolar(); };
            sD.ValueChanged += s; sM.ValueChanged += s; sY.ValueChanged += s;
            EventHandler l = delegate { UpdateLunar(); };
            lD.ValueChanged += l; lM.ValueChanged += l; lY.ValueChanged += l; lLeap.CheckedChanged += l;
            sGo.Click += delegate { if (sDate.HasValue && ShowOnCalendar != null) ShowOnCalendar(sDate.Value); };
            lGo.Click += delegate { if (lDate.HasValue && ShowOnCalendar != null) ShowOnCalendar(lDate.Value); };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.StyleWindow(Handle, th.Dark);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
            base.OnFormClosing(e);
        }

        public void OpenWith(DateTime d)
        {
            sD.Value = d.Day; sM.Value = d.Month; sY.Value = d.Year;
            LunarDate ld = Lunar.FromSolar(d);
            lD.Value = ld.Day; lM.Value = ld.Month; lY.Value = ld.Year; lLeap.Checked = ld.Leap;
            UpdateSolar(); UpdateLunar();
            if (!Visible) Show();
            WindowState = FormWindowState.Normal;
            Activate();
            Native.ForceForeground(Handle);
        }

        void AddHeader(string s, int y)
        {
            Label h = new Label();
            h.Text = s;
            h.AutoSize = true;
            h.Font = new Font("Segoe UI Semibold", 10.5f);
            h.ForeColor = th.Accent;
            h.Location = new Point(14, y);
            Controls.Add(h);
        }

        void AddRow(int y, out NumericUpDown d, out NumericUpDown m, out NumericUpDown yy, int maxDay, int maxYear)
        {
            AddLabel("Ngày", 16, y + 3);
            d = AddNum(58, y, 52, 1, maxDay);
            AddLabel("Tháng", 120, y + 3);
            m = AddNum(168, y, 52, 1, 12);
            AddLabel("Năm", 230, y + 3);
            yy = AddNum(266, y, 58, 1900, maxYear);
        }

        void AddLabel(string s, int x, int y)
        {
            Label l = new Label();
            l.Text = s;
            l.AutoSize = true;
            l.Location = new Point(x, y);
            l.ForeColor = th.SubText;
            Controls.Add(l);
        }

        NumericUpDown AddNum(int x, int y, int w, int min, int max)
        {
            NumericUpDown n = new NumericUpDown();
            n.Minimum = min; n.Maximum = max; n.Value = min;
            n.SetBounds(x, y, w, 26);
            n.BackColor = th.Panel;
            n.ForeColor = th.Text;
            n.BorderStyle = BorderStyle.FixedSingle;
            n.TextAlign = HorizontalAlignment.Center;
            Controls.Add(n);
            return n;
        }

        Button AddButton(string s, int x, int y)
        {
            Button b = new Button();
            b.Text = s;
            b.SetBounds(x, y, 94, 30);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = th.Border;
            b.BackColor = th.Panel;
            b.ForeColor = th.Text;
            b.UseVisualStyleBackColor = false;
            Controls.Add(b);
            return b;
        }

        Label AddResult(int y, int h)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.SetBounds(16, y, 408, h);
            l.ForeColor = th.Text;
            l.Font = new Font("Segoe UI Semibold", 10f);
            Controls.Add(l);
            return l;
        }

        void UpdateSolar()
        {
            sDate = null;
            int d = (int)sD.Value, m = (int)sM.Value, y = (int)sY.Value;
            if (d > DateTime.DaysInMonth(y, m)) { sRes.Text = "Tháng " + m + "/" + y + " chỉ có " + DateTime.DaysInMonth(y, m) + " ngày."; sRes.ForeColor = th.Sunday; return; }
            DateTime dt = new DateTime(y, m, d);
            LunarDate l = Lunar.FromSolar(dt);
            string s = (l.Day <= 10 ? "Mùng " : "Ngày ") + l.Day + " tháng " + l.Month + (l.Leap ? " nhuận" : "") + " năm " + Lunar.CanChiNam(l.Year) + " (" + l.Year + ")";
            s += "\n" + ThuDai[(int)dt.DayOfWeek] + " · ngày " + Lunar.CanChiNgay(Lunar.JdFromDate(dt)) + " · tháng " + Lunar.CanChiThang(l.Month, l.Year);
            List<string> h = Holidays.Get(dt, l);
            if (h.Count > 0) s += " · " + string.Join(", ", h.ToArray());
            sRes.Text = s;
            sRes.ForeColor = th.Text;
            sDate = dt;
        }

        static string KhoangCach(int n)
        {
            if (n == 0) return "chính là hôm nay";
            return n > 0 ? "còn " + n + " ngày nữa" : "cách đây " + (-n) + " ngày";
        }

        void UpdateLunar()
        {
            lDate = null;
            int d = (int)lD.Value, m = (int)lM.Value, y = (int)lY.Value;
            int leapM = Lunar.LeapMonthOfYear(y);
            lHint.Text = leapM > 0 ? "Năm " + Lunar.CanChiNam(y) + " có tháng " + leapM + " nhuận" : "Năm " + Lunar.CanChiNam(y) + " không có tháng nhuận";
            try
            {
                DateTime dt = Lunar.ToSolar(d, m, y, lLeap.Checked);
                lRes.Text = ThuDai[(int)dt.DayOfWeek] + ", ngày " + dt.ToString("dd/MM/yyyy") + "\nNgày " + Lunar.CanChiNgay(Lunar.JdFromDate(dt)) + " · " + KhoangCach((dt - DateTime.Today).Days);
                lRes.ForeColor = th.Text;
                lDate = dt;
            }
            catch (ArgumentException ex)
            {
                lRes.Text = ex.Message;
                lRes.ForeColor = th.Sunday;
            }
        }
    }
}
