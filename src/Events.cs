// Sự kiện riêng của người dùng (ngày giỗ, sinh nhật...) lặp lại hằng năm theo âm hoặc dương lịch.
// Lưu ở %APPDATA%\VN_LichAm\su_kien.txt, mỗi dòng: AM|ngày|tháng|nhắc trước|tên  (hoặc DUONG|...)
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LichAm
{
    public class UserEvent
    {
        public bool IsLunar = true;
        public int Day = 1, Month = 1, Remind = 3;
        public string Name = "";

        public string DateText
        {
            get { return Day + "/" + Month + (IsLunar ? " âm lịch" : " dương lịch"); }
        }

        public bool OccursOn(DateTime d, LunarDate l)
        {
            if (IsLunar)
            {
                if (l.Leap || l.Month != Month) return false;   // giỗ rơi vào tháng nhuận thì làm ở tháng thường
                if (l.Day == Day) return true;
                // Ngày 30 mà tháng năm đó thiếu thì làm vào ngày 29.
                return Day == 30 && l.Day == 29 && Lunar.MonthLength(l.Month, l.Year, false) == 29;
            }
            if (d.Month != Month) return false;
            if (d.Day == Day) return true;
            return Month == 2 && Day == 29 && d.Day == 28 && !DateTime.IsLeapYear(d.Year);
        }

        // Ngày dương gần nhất (kể cả hôm nay) mà sự kiện diễn ra.
        public DateTime Next(DateTime from)
        {
            from = from.Date;
            if (IsLunar)
            {
                int ly = Lunar.FromSolar(from).Year;
                for (int y = ly - 1; y <= ly + 2; y++)
                {
                    int len = Lunar.MonthLength(Month, y, false);
                    DateTime d = Lunar.ToSolar(Math.Min(Day, len), Month, y, false);
                    if (d >= from) return d;
                }
                return from.AddYears(1);
            }
            for (int y = from.Year; y <= from.Year + 1; y++)
            {
                int dd = Math.Min(Day, DateTime.DaysInMonth(y, Month));
                DateTime d = new DateTime(y, Month, dd);
                if (d >= from) return d;
            }
            return from.AddYears(1);
        }
    }

    public static class EventStore
    {
        static List<UserEvent> items;
        public static event EventHandler Changed;

        public static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"VN_LichAm\su_kien.txt"); }
        }

        public static List<UserEvent> All
        {
            get { if (items == null) Load(); return items; }
        }

        public static void Load()
        {
            items = new List<UserEvent>();
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    string[] p = line.Split(new char[] { '|' }, 5);
                    if (p.Length < 5) continue;
                    UserEvent e = new UserEvent();
                    e.IsLunar = p[0].Trim().ToUpperInvariant() != "DUONG";
                    if (!int.TryParse(p[1], out e.Day) || !int.TryParse(p[2], out e.Month) || !int.TryParse(p[3], out e.Remind)) continue;
                    if (e.Month < 1 || e.Month > 12 || e.Day < 1 || e.Day > (e.IsLunar ? 30 : 31)) continue;
                    e.Name = p[4].Trim();
                    items.Add(e);
                }
            }
            catch { }
        }

        public static void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            List<string> lines = new List<string>();
            foreach (UserEvent e in All)
                lines.Add((e.IsLunar ? "AM" : "DUONG") + "|" + e.Day + "|" + e.Month + "|" + e.Remind + "|" + e.Name.Replace("\r", " ").Replace("\n", " "));
            File.WriteAllLines(FilePath, lines.ToArray(), new UTF8Encoding(true));
            if (Changed != null) Changed(null, EventArgs.Empty);
        }

        public static List<UserEvent> On(DateTime d, LunarDate l)
        {
            List<UserEvent> r = new List<UserEvent>();
            foreach (UserEvent e in All) if (e.OccursOn(d, l)) r.Add(e);
            return r;
        }

        // Các sự kiện cần nhắc vào ngày today: đang trong khoảng "nhắc trước" hoặc đúng ngày.
        public static List<KeyValuePair<UserEvent, DateTime>> Upcoming(DateTime today)
        {
            List<KeyValuePair<UserEvent, DateTime>> r = new List<KeyValuePair<UserEvent, DateTime>>();
            foreach (UserEvent e in All)
            {
                DateTime n = e.Next(today);
                if ((n - today.Date).Days <= e.Remind) r.Add(new KeyValuePair<UserEvent, DateTime>(e, n));
            }
            r.Sort(delegate(KeyValuePair<UserEvent, DateTime> a, KeyValuePair<UserEvent, DateTime> b) { return a.Value.CompareTo(b.Value); });
            return r;
        }
    }
}
