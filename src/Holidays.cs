// Ngày lễ dương lịch và âm lịch.
using System;
using System.Collections.Generic;

namespace LichAm
{
    public static class Holidays
    {
        static readonly Dictionary<int, string> duong = new Dictionary<int, string>
        {
            { 101, "Tết Dương lịch" },
            { 203, "Thành lập Đảng Cộng sản Việt Nam" },
            { 214, "Lễ Tình nhân (Valentine)" },
            { 308, "Quốc tế Phụ nữ" },
            { 326, "Thành lập Đoàn TNCS Hồ Chí Minh" },
            { 430, "Ngày Giải phóng miền Nam" },
            { 501, "Quốc tế Lao động" },
            { 519, "Ngày sinh Chủ tịch Hồ Chí Minh" },
            { 601, "Quốc tế Thiếu nhi" },
            { 628, "Ngày Gia đình Việt Nam" },
            { 727, "Ngày Thương binh Liệt sĩ" },
            { 819, "Cách mạng Tháng Tám" },
            { 902, "Quốc khánh Việt Nam" },
            { 1013, "Ngày Doanh nhân Việt Nam" },
            { 1020, "Ngày Phụ nữ Việt Nam" },
            { 1120, "Ngày Nhà giáo Việt Nam" },
            { 1124, "Ngày Văn hóa Việt Nam" },
            { 1222, "Thành lập Quân đội Nhân dân Việt Nam" },
            { 1224, "Đêm Giáng sinh" },
            { 1225, "Lễ Giáng sinh (Noel)" },
        };

        static readonly Dictionary<int, string> am = new Dictionary<int, string>
        {
            { 101, "Mùng 1 Tết Nguyên Đán" },
            { 102, "Mùng 2 Tết Nguyên Đán" },
            { 103, "Mùng 3 Tết Nguyên Đán" },
            { 107, "Lễ Khai hạ (hạ nêu)" },
            { 109, "Vía Ngọc Hoàng" },
            { 110, "Vía Thần Tài" },
            { 115, "Tết Nguyên Tiêu (Rằm tháng Giêng)" },
            { 303, "Tết Hàn Thực" },
            { 310, "Giỗ Tổ Hùng Vương" },
            { 415, "Lễ Phật Đản" },
            { 505, "Tết Đoan Ngọ" },
            { 707, "Tết Thất Tịch" },
            { 715, "Lễ Vu Lan" },
            { 815, "Tết Trung Thu" },
            { 909, "Tết Trùng Cửu" },
            { 1010, "Tết Thường Tân (Tết cơm mới)" },
            { 1015, "Tết Hạ Nguyên" },
            { 1223, "Ông Công Ông Táo" },
        };

        // Danh sách tên lễ của một ngày (có thể rỗng).
        public static List<string> Get(DateTime d, LunarDate l)
        {
            List<string> r = new List<string>();
            string s;
            if (!l.Leap)
            {
                if (am.TryGetValue(l.Month * 100 + l.Day, out s)) r.Add(s);
                if (l.Month == 12 && l.Day == Lunar.MonthLength(12, l.Year, false)) r.Add("Giao thừa (Tất niên)");
            }
            if (duong.TryGetValue(d.Month * 100 + d.Day, out s)) r.Add(s);
            return r;
        }

        // Ngày nghỉ lễ chính thức (tô đỏ trên lịch).
        public static bool IsDayOff(DateTime d, LunarDate l)
        {
            int k = d.Month * 100 + d.Day;
            if (k == 101 || k == 430 || k == 501 || k == 902) return true;
            if (!l.Leap && l.Month == 1 && l.Day <= 3) return true;
            if (!l.Leap && l.Month == 3 && l.Day == 10) return true;
            return false;
        }
    }
}
