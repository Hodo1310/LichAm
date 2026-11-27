// Ngày hoàng đạo/hắc đạo (12 thần), giờ hoàng đạo, 24 tiết khí.
using System;
using System.Collections.Generic;

namespace LichAm
{
    public static class Almanac
    {
        static readonly string[] Than = { "Thanh Long", "Minh Đường", "Thiên Hình", "Chu Tước", "Kim Quỹ", "Kim Đường", "Bạch Hổ", "Ngọc Đường", "Thiên Lao", "Huyền Vũ", "Tư Mệnh", "Câu Trận" };
        static readonly bool[] ThanTot = { true, true, false, false, true, true, false, true, false, false, true, false };

        // Giờ hoàng đạo theo chi của ngày (chi % 6), 12 ký tự ứng với giờ Tý..Hợi.
        static readonly string[] GioHD = { "110100101100", "001101001011", "110011010010", "101100110100", "001011001101", "010010110011" };

        public static readonly string[] TietKhi = { "Xuân phân", "Thanh minh", "Cốc vũ", "Lập hạ", "Tiểu mãn", "Mang chủng", "Hạ chí", "Tiểu thử", "Đại thử", "Lập thu", "Xử thử", "Bạch lộ", "Thu phân", "Hàn lộ", "Sương giáng", "Lập đông", "Tiểu tuyết", "Đại tuyết", "Đông chí", "Tiểu hàn", "Đại hàn", "Lập xuân", "Vũ thủy", "Kinh trập" };

        static int ChiNgay(int jd) { return (jd + 1) % 12; }

        // Thần trực ngày: tháng Giêng và tháng 7 Thanh Long khởi tại Tý, mỗi cặp tháng sau lùi 2 chi.
        static int ThanIndex(int jd, LunarDate l)
        {
            int start = ((l.Month - 1) % 6) * 2;
            return ((ChiNgay(jd) - start) % 12 + 12) % 12;
        }

        public static bool HoangDao(int jd, LunarDate l) { return ThanTot[ThanIndex(jd, l)]; }
        public static string TenThan(int jd, LunarDate l) { return Than[ThanIndex(jd, l)]; }

        public static List<string> GioHoangDao(int jd)
        {
            List<string> r = new List<string>();
            string s = GioHD[ChiNgay(jd) % 6];
            for (int i = 0; i < 12; i++)
                if (s[i] == '1') r.Add(Lunar.Chi[i] + " (" + ((i * 2 + 23) % 24) + "–" + ((i * 2 + 1) % 24) + "h)");
            return r;
        }

        // Tiết khí đang ở vào cuối ngày jd (giờ Việt Nam).
        public static int TietKhiIndex(int jd)
        {
            double L = Lunar.SunLongitude(jd + 1 - 0.5 - Lunar.TZ / 24);
            return (int)Math.Floor(L / Math.PI * 12) % 24;
        }

        // Ngày jd có phải ngày bắt đầu một tiết khí không.
        public static bool BatDauTiet(int jd) { return TietKhiIndex(jd) != TietKhiIndex(jd - 1); }
    }
}
