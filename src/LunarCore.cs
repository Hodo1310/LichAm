// Tính âm lịch Việt Nam theo thuật toán thiên văn của Hồ Ngọc Đức (múi giờ +7).
using System;

namespace LichAm
{
    public struct LunarDate
    {
        public int Day, Month, Year;
        public bool Leap;
        public LunarDate(int d, int m, int y, bool leap) { Day = d; Month = m; Year = y; Leap = leap; }
    }

    public static class Lunar
    {
        public const double TZ = 7.0;

        public static readonly string[] Can = { "Giáp", "Ất", "Bính", "Đinh", "Mậu", "Kỷ", "Canh", "Tân", "Nhâm", "Quý" };
        public static readonly string[] Chi = { "Tý", "Sửu", "Dần", "Mão", "Thìn", "Tỵ", "Ngọ", "Mùi", "Thân", "Dậu", "Tuất", "Hợi" };
        public static readonly string[] TenThang = { "", "Giêng", "Hai", "Ba", "Tư", "Năm", "Sáu", "Bảy", "Tám", "Chín", "Mười", "Một", "Chạp" };

        static int Int(double d) { return (int)Math.Floor(d); }

        public static int JdFromDate(int dd, int mm, int yy)
        {
            int a = (14 - mm) / 12;
            int y = yy + 4800 - a;
            int m = mm + 12 * a - 3;
            int jd = dd + (153 * m + 2) / 5 + 365 * y + y / 4 - y / 100 + y / 400 - 32045;
            if (jd < 2299161) jd = dd + (153 * m + 2) / 5 + 365 * y + y / 4 - 32083;
            return jd;
        }

        public static int JdFromDate(DateTime d) { return JdFromDate(d.Day, d.Month, d.Year); }

        public static DateTime JdToDate(int jd)
        {
            int a, b, c;
            if (jd > 2299160) { a = jd + 32044; b = (4 * a + 3) / 146097; c = a - (b * 146097) / 4; }
            else { b = 0; c = jd + 32082; }
            int d = (4 * c + 3) / 1461;
            int e = c - (1461 * d) / 4;
            int m = (5 * e + 2) / 153;
            int day = e - (153 * m + 2) / 5 + 1;
            int month = m + 3 - 12 * (m / 10);
            int year = b * 100 + d - 4800 + m / 10;
            return new DateTime(year, month, day);
        }

        static double NewMoon(int k)
        {
            double T = k / 1236.85, T2 = T * T, T3 = T2 * T, dr = Math.PI / 180;
            double Jd1 = 2415020.75933 + 29.53058868 * k + 0.0001178 * T2 - 0.000000155 * T3;
            Jd1 += 0.00033 * Math.Sin((166.56 + 132.87 * T - 0.009173 * T2) * dr);
            double M = 359.2242 + 29.10535608 * k - 0.0000333 * T2 - 0.00000347 * T3;
            double Mpr = 306.0253 + 385.81691806 * k + 0.0107306 * T2 + 0.00001236 * T3;
            double F = 21.2964 + 390.67050646 * k - 0.0016528 * T2 - 0.00000239 * T3;
            double C1 = (0.1734 - 0.000393 * T) * Math.Sin(M * dr) + 0.0021 * Math.Sin(2 * dr * M);
            C1 = C1 - 0.4068 * Math.Sin(Mpr * dr) + 0.0161 * Math.Sin(dr * 2 * Mpr);
            C1 = C1 - 0.0004 * Math.Sin(dr * 3 * Mpr);
            C1 = C1 + 0.0104 * Math.Sin(dr * 2 * F) - 0.0051 * Math.Sin(dr * (M + Mpr));
            C1 = C1 - 0.0074 * Math.Sin(dr * (M - Mpr)) + 0.0004 * Math.Sin(dr * (2 * F + M));
            C1 = C1 - 0.0004 * Math.Sin(dr * (2 * F - M)) - 0.0006 * Math.Sin(dr * (2 * F + Mpr));
            C1 = C1 + 0.0010 * Math.Sin(dr * (2 * F - Mpr)) + 0.0005 * Math.Sin(dr * (2 * Mpr + M));
            double deltat;
            if (T < -11) deltat = 0.001 + 0.000839 * T + 0.0002261 * T2 - 0.00000845 * T3 - 0.000000081 * T * T3;
            else deltat = -0.000278 + 0.000265 * T + 0.000262 * T2;
            return Jd1 + C1 - deltat;
        }

        static int NewMoonDay(int k) { return Int(NewMoon(k) + 0.5 + TZ / 24); }

        // Kinh độ mặt trời (radian) tại ngày Julius jdn.
        public static double SunLongitude(double jdn)
        {
            double T = (jdn - 2451545.0) / 36525, T2 = T * T, dr = Math.PI / 180;
            double M = 357.52910 + 35999.05030 * T - 0.0001559 * T2 - 0.00000048 * T * T2;
            double L0 = 280.46645 + 36000.76983 * T + 0.0003032 * T2;
            double DL = (1.914600 - 0.004817 * T - 0.000014 * T2) * Math.Sin(dr * M);
            DL += (0.019993 - 0.000101 * T) * Math.Sin(dr * 2 * M) + 0.000290 * Math.Sin(dr * 3 * M);
            double L = L0 + DL;
            double omega = 125.04 - 1934.136 * T;
            L = L - 0.00569 - 0.00478 * Math.Sin(omega * dr);
            L = L * dr;
            L = L - Math.PI * 2 * Int(L / (Math.PI * 2));
            return L;
        }

        static int SunLongitudeSector(int dayNumber) { return Int(SunLongitude(dayNumber - 0.5 - TZ / 24) / Math.PI * 6); }

        static int LunarMonth11(int yy)
        {
            int off = JdFromDate(31, 12, yy) - 2415021;
            int k = Int(off / 29.530588853);
            int nm = NewMoonDay(k);
            if (SunLongitudeSector(nm) >= 9) nm = NewMoonDay(k - 1);
            return nm;
        }

        static int LeapMonthOffset(int a11)
        {
            int k = Int((a11 - 2415021.076998695) / 29.530588853 + 0.5);
            int last, i = 1;
            int arc = SunLongitudeSector(NewMoonDay(k + i));
            do { last = arc; i++; arc = SunLongitudeSector(NewMoonDay(k + i)); } while (arc != last && i < 14);
            return i - 1;
        }

        public static LunarDate FromSolar(DateTime d) { return FromJd(JdFromDate(d)); }

        public static LunarDate FromJd(int dayNumber)
        {
            int yy = JdToDate(dayNumber).Year;
            int k = Int((dayNumber - 2415021.076998695) / 29.530588853);
            int monthStart = NewMoonDay(k + 1);
            // Dò lùi đến kỳ sóc gần nhất không sau ngày đang xét (tránh lỗi "mùng 0" ở vài ngày biên).
            while (monthStart > dayNumber) { monthStart = NewMoonDay(k); k--; }
            int a11 = LunarMonth11(yy), b11 = a11, lunarYear;
            if (a11 >= monthStart) { lunarYear = yy; a11 = LunarMonth11(yy - 1); }
            else { lunarYear = yy + 1; b11 = LunarMonth11(yy + 1); }
            int lunarDay = dayNumber - monthStart + 1;
            int diff = Int((monthStart - a11) / 29.0);
            bool leap = false;
            int lunarMonth = diff + 11;
            if (b11 - a11 > 365)
            {
                int leapDiff = LeapMonthOffset(a11);
                if (diff >= leapDiff) { lunarMonth = diff + 10; if (diff == leapDiff) leap = true; }
            }
            if (lunarMonth > 12) lunarMonth -= 12;
            if (lunarMonth >= 11 && diff < 4) lunarYear -= 1;
            return new LunarDate(lunarDay, lunarMonth, lunarYear, leap);
        }

        // Trả về ngày Julius của mùng 1 tháng âm đã cho, -1 nếu tháng nhuận không tồn tại.
        public static int MonthStartJd(int lunarMonth, int lunarYear, bool leap)
        {
            int a11, b11;
            if (lunarMonth < 11) { a11 = LunarMonth11(lunarYear - 1); b11 = LunarMonth11(lunarYear); }
            else { a11 = LunarMonth11(lunarYear); b11 = LunarMonth11(lunarYear + 1); }
            int k = Int(0.5 + (a11 - 2415021.076998695) / 29.530588853);
            int off = lunarMonth - 11;
            if (off < 0) off += 12;
            if (b11 - a11 > 365)
            {
                int leapOff = LeapMonthOffset(a11);
                int leapMonth = leapOff - 2;
                if (leapMonth < 0) leapMonth += 12;
                if (leap && lunarMonth != leapMonth) return -1;
                if (leap || off >= leapOff) off += 1;
            }
            else if (leap) return -1;
            return NewMoonDay(k + off);
        }

        // Tháng nhuận của năm âm lịch (0 nếu không có).
        public static int LeapMonthOfYear(int lunarYear)
        {
            for (int m = 1; m <= 12; m++)
                if (MonthStartJd(m, lunarYear, true) > 0) return m;
            return 0;
        }

        public static int MonthLength(int lunarMonth, int lunarYear, bool leap)
        {
            int start = MonthStartJd(lunarMonth, lunarYear, leap);
            if (start < 0) return 0;
            // Tháng âm có 29 hoặc 30 ngày: nếu ngày thứ 30 đã là mùng 1 tháng sau thì tháng thiếu.
            return FromJd(start + 29).Day == 1 ? 29 : 30;
        }

        // Đổi âm sang dương; ném ArgumentException nếu ngày âm không hợp lệ.
        public static DateTime ToSolar(int day, int month, int year, bool leap)
        {
            if (month < 1 || month > 12) throw new ArgumentException("Tháng âm phải từ 1 đến 12.");
            int start = MonthStartJd(month, year, leap);
            if (start < 0) throw new ArgumentException("Năm " + year + " không có tháng " + month + " nhuận.");
            int len = MonthLength(month, year, leap);
            if (day < 1 || day > len) throw new ArgumentException("Tháng " + month + (leap ? " nhuận" : "") + " năm " + year + " chỉ có " + len + " ngày.");
            return JdToDate(start + day - 1);
        }

        public static string CanChiNam(int lunarYear) { return Can[(lunarYear + 6) % 10] + " " + Chi[(lunarYear + 8) % 12]; }
        public static string CanChiThang(int lunarMonth, int lunarYear) { return Can[(lunarYear * 12 + lunarMonth + 3) % 10] + " " + Chi[(lunarMonth + 1) % 12]; }
        public static string CanChiNgay(int jd) { return Can[(jd + 9) % 10] + " " + Chi[(jd + 1) % 12]; }

        public static string TenNgay(int d) { return d <= 10 ? "Mùng " + d : d.ToString(); }

        public static string MoTa(LunarDate l)
        {
            return "Ngày " + l.Day + " tháng " + l.Month + (l.Leap ? " (nhuận)" : "") + " năm " + CanChiNam(l.Year);
        }
    }
}
