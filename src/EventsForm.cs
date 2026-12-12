// Hộp quản lý sự kiện riêng và hộp thêm/sửa một sự kiện.
using System;
using System.Drawing;
using System.Windows.Forms;

namespace LichAm
{
    static class Ui
    {
        public static readonly string[] ThuDai = { "Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };

        public static void Prepare(Form f, Theme th, string title, int w, int h)
        {
            f.Text = title;
            f.FormBorderStyle = FormBorderStyle.FixedSingle;
            f.MaximizeBox = false;
            f.MinimizeBox = false;
            f.AutoScaleDimensions = new SizeF(96f, 96f);
            f.AutoScaleMode = AutoScaleMode.Dpi;
            f.Font = new Font("Segoe UI", 9.5f);
            f.ClientSize = new Size(w, h);
            f.BackColor = th.Back;
            f.ForeColor = th.Text;
            try { f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        }

        public static Button Button(Control parent, Theme th, string s, int x, int y, int w)
        {
            Button b = new Button();
            b.Text = s;
            b.SetBounds(x, y, w, 30);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = th.Border;
            b.BackColor = th.Panel;
            b.ForeColor = th.Text;
            b.UseVisualStyleBackColor = false;
            parent.Controls.Add(b);
            return b;
        }

        public static Label Label(Control parent, Theme th, string s, int x, int y)
        {
            Label l = new Label();
            l.Text = s;
            l.AutoSize = true;
            l.Location = new Point(x, y);
            l.ForeColor = th.SubText;
            parent.Controls.Add(l);
            return l;
        }

        public static NumericUpDown Num(Control parent, Theme th, int x, int y, int w, int min, int max)
        {
            NumericUpDown n = new NumericUpDown();
            n.Minimum = min; n.Maximum = max; n.Value = min;
            n.SetBounds(x, y, w, 26);
            n.BackColor = th.Panel;
            n.ForeColor = th.Text;
            n.BorderStyle = BorderStyle.FixedSingle;
            n.TextAlign = HorizontalAlignment.Center;
            parent.Controls.Add(n);
            return n;
        }

        public static string KhoangCach(int n)
        {
            if (n == 0) return "hôm nay";
            if (n == 1) return "ngày mai";
            return n > 0 ? "còn " + n + " ngày" : "cách đây " + (-n) + " ngày";
        }
    }

    public class EventEditDialog : Form
    {
        readonly TextBox name;
        readonly RadioButton am, duong;
        readonly NumericUpDown day, month, remind;
        readonly Label preview;
        readonly Button ok;
        readonly Theme th;

        public EventEditDialog(UserEvent e, bool isNew)
        {
            th = Theme.Current();
            Ui.Prepare(this, th, isNew ? "Thêm sự kiện" : "Sửa sự kiện", 420, 268);
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;

            Ui.Label(this, th, "Tên sự kiện", 16, 16);
            name = new TextBox();
            name.SetBounds(16, 38, 388, 26);
            name.BackColor = th.Panel;
            name.ForeColor = th.Text;
            name.BorderStyle = BorderStyle.FixedSingle;
            name.Text = e.Name;
            Controls.Add(name);

            am = new RadioButton(); am.Text = "Âm lịch"; am.AutoSize = true; am.Location = new Point(16, 78); am.ForeColor = th.Text;
            duong = new RadioButton(); duong.Text = "Dương lịch"; duong.AutoSize = true; duong.Location = new Point(110, 78); duong.ForeColor = th.Text;
            Controls.Add(am); Controls.Add(duong);
            am.Checked = e.IsLunar; duong.Checked = !e.IsLunar;

            Ui.Label(this, th, "Ngày", 16, 115);
            day = Ui.Num(this, th, 58, 112, 52, 1, 31);
            Ui.Label(this, th, "Tháng", 122, 115);
            month = Ui.Num(this, th, 170, 112, 52, 1, 12);
            Ui.Label(this, th, "Nhắc trước", 236, 115);
            remind = Ui.Num(this, th, 316, 112, 46, 0, 60);
            Ui.Label(this, th, "ngày", 364, 115);
            day.Value = e.Day; month.Value = e.Month; remind.Value = Math.Min(60, Math.Max(0, e.Remind));

            preview = new Label();
            preview.AutoSize = false;
            preview.SetBounds(16, 152, 368, 60);
            preview.ForeColor = th.Accent;
            Controls.Add(preview);

            ok = Ui.Button(this, th, "Lưu", 216, 222, 90);
            Button cancel = Ui.Button(this, th, "Hủy", 314, 222, 90);
            ok.DialogResult = DialogResult.OK;
            cancel.DialogResult = DialogResult.Cancel;
            AcceptButton = ok;
            CancelButton = cancel;

            EventHandler u = delegate { UpdatePreview(); };
            am.CheckedChanged += u; day.ValueChanged += u; month.ValueChanged += u; remind.ValueChanged += u; name.TextChanged += u;
            UpdatePreview();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.StyleWindow(Handle, th.Dark);
        }

        public UserEvent Result()
        {
            UserEvent e = new UserEvent();
            e.Name = name.Text.Trim();
            e.IsLunar = am.Checked;
            e.Day = (int)day.Value;
            e.Month = (int)month.Value;
            e.Remind = (int)remind.Value;
            return e;
        }

        void UpdatePreview()
        {
            day.Maximum = am.Checked ? 30 : 31;
            UserEvent e = Result();
            if (!e.IsLunar && e.Day > DateTime.DaysInMonth(2024, e.Month))
            {
                preview.Text = "Tháng " + e.Month + " không có ngày " + e.Day + ".";
                preview.ForeColor = th.Sunday;
                ok.Enabled = false;
                return;
            }
            DateTime n = e.Next(DateTime.Today);
            string s = "Lần tới: " + Ui.ThuDai[(int)n.DayOfWeek] + ", " + n.ToString("dd/MM/yyyy") + " (" + Ui.KhoangCach((n - DateTime.Today).Days) + ")";
            if (e.IsLunar && e.Day == 30) s += "\nTháng thiếu (29 ngày) thì nhắc vào ngày 29.";
            if (e.Remind > 0) s += "\nThông báo từ " + e.Remind + " ngày trước.";
            preview.Text = s;
            preview.ForeColor = th.Accent;
            ok.Enabled = e.Name.Length > 0;
        }
    }

    public class EventsForm : Form
    {
        readonly ListView list;
        readonly Theme th;

        public EventsForm()
        {
            th = Theme.Current();
            Ui.Prepare(this, th, "Sự kiện của tôi", 620, 360);
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;

            list = new ListView();
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.MultiSelect = false;
            list.SetBounds(16, 16, 480, 328);
            list.BackColor = th.Panel;
            list.ForeColor = th.Text;
            list.BorderStyle = BorderStyle.FixedSingle;
            list.Columns.Add("Tên sự kiện", 170);
            list.Columns.Add("Ngày", 125);
            list.Columns.Add("Nhắc trước", 80);
            list.Columns.Add("Lần tới", 82);
            list.DoubleClick += delegate { EditSelected(); };
            list.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Delete) DeleteSelected(); };
            Controls.Add(list);

            Ui.Button(this, th, "Thêm...", 508, 16, 96).Click += delegate { Add(new DateTime?()); };
            Ui.Button(this, th, "Sửa...", 508, 52, 96).Click += delegate { EditSelected(); };
            Ui.Button(this, th, "Xóa", 508, 88, 96).Click += delegate { DeleteSelected(); };
            Ui.Button(this, th, "Xuất ra lịch...", 508, 124, 96).Click += delegate { ExportIcs(); };
            Button close = Ui.Button(this, th, "Đóng", 508, 314, 96);
            close.Click += delegate { Hide(); };
            CancelButton = close;

            Label note = new Label();
            note.AutoSize = false;
            note.SetBounds(508, 166, 100, 140);
            note.ForeColor = th.SubText;
            note.Font = new Font("Segoe UI", 8.5f);
            note.Text = "Sự kiện lặp lại mỗi năm. Ngày giỗ nên chọn âm lịch.\n\nBấm chuột phải vào một ngày trên lịch để thêm nhanh.";
            Controls.Add(note);

            EventStore.Changed += delegate { if (!IsDisposed) Reload(); };
            Reload();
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

        public void Open()
        {
            Reload();
            if (!Visible) Show();
            Activate();
            Native.ForceForeground(Handle);
        }

        void Reload()
        {
            list.BeginUpdate();
            list.Items.Clear();
            DateTime today = DateTime.Today;
            foreach (UserEvent e in EventStore.All)
            {
                DateTime n = e.Next(today);
                ListViewItem it = new ListViewItem(e.Name);
                it.SubItems.Add(e.DateText);
                it.SubItems.Add(e.Remind > 0 ? e.Remind + " ngày" : "—");
                it.SubItems.Add(n.ToString("dd/MM/yyyy"));
                it.Tag = e;
                list.Items.Add(it);
            }
            list.EndUpdate();
        }

        UserEvent Selected()
        {
            return list.SelectedItems.Count > 0 ? list.SelectedItems[0].Tag as UserEvent : null;
        }

        // Thêm sự kiện; nếu có ngày thì điền sẵn ngày âm của ngày đó.
        public static void Add(DateTime? on)
        {
            UserEvent e = new UserEvent();
            if (on.HasValue)
            {
                LunarDate l = Lunar.FromSolar(on.Value);
                e.Day = l.Day; e.Month = l.Month;
            }
            using (EventEditDialog d = new EventEditDialog(e, true))
            {
                if (d.ShowDialog() != DialogResult.OK) return;
                EventStore.All.Add(d.Result());
                Save();
            }
        }

        static void Save()
        {
            try { EventStore.Save(); }
            catch (Exception ex) { MessageBox.Show("Không lưu được sự kiện: " + ex.Message, "Lịch âm", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        void EditSelected()
        {
            UserEvent e = Selected();
            if (e == null) return;
            using (EventEditDialog d = new EventEditDialog(e, false))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                int i = EventStore.All.IndexOf(e);
                if (i >= 0) EventStore.All[i] = d.Result();
                Save();
            }
        }

        // Xuất sự kiện ra file .ics để nhập vào Google Calendar, lịch điện thoại sẽ tự có theo.
        void ExportIcs()
        {
            if (EventStore.All.Count == 0)
            {
                MessageBox.Show(this, "Chưa có sự kiện nào để xuất.", "Lịch âm", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Title = "Xuất sự kiện ra file lịch";
                d.Filter = "File lịch (*.ics)|*.ics";
                d.FileName = "Su kien Lich am.ics";
                d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    System.IO.File.WriteAllText(d.FileName, EventStore.ToIcs(EventStore.All, DateTime.Today, 10), new System.Text.UTF8Encoding(false));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Không ghi được file: " + ex.Message, "Lịch âm", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            MessageBox.Show(this, "Đã xuất " + EventStore.All.Count + " sự kiện, ngày âm lịch tính sẵn 10 năm tới.\n\n" +
                "Đưa vào Google Calendar: mở calendar.google.com trên máy tính, bấm bánh răng > Cài đặt > Nhập và xuất > " +
                "chọn file vừa lưu > Nhập. Điện thoại đăng nhập cùng tài khoản Google sẽ tự hiện và nhắc.\n\n" +
                "Thêm hoặc sửa sự kiện thì xuất lại file. Nhập lại vào cùng một lịch không bị trùng.",
                "Lịch âm", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void DeleteSelected()
        {
            UserEvent e = Selected();
            if (e == null) return;
            if (MessageBox.Show(this, "Xóa sự kiện \"" + e.Name + "\"?", "Lịch âm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            EventStore.All.Remove(e);
            Save();
        }
    }
}
