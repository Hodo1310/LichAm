// Kiểm tra thuật toán âm lịch với các mốc đã biết. Chạy: tests\chay_test.ps1
using System;
using LichAm;

static class TestLunar
{
    static int fail = 0;

    static void Check(int d, int m, int y, int ld, int lm, int ly, bool leap)
    {
        DateTime s = new DateTime(y, m, d);
        LunarDate l = Lunar.FromSolar(s);
        bool ok = l.Day == ld && l.Month == lm && l.Year == ly && l.Leap == leap;
        DateTime back = Lunar.ToSolar(ld, lm, ly, leap);
        ok = ok && back == s;
        Console.WriteLine((ok ? "OK   " : "SAI  ") + s.ToString("dd/MM/yyyy") + " -> " + l.Day + "/" + l.Month + (l.Leap ? "n" : "") + "/" + l.Year + "  (ngược lại: " + back.ToString("dd/MM/yyyy") + ")");
        if (!ok) fail++;
    }

    static void CheckTiet(int d, int m, int y, string ten)
    {
        int jd = Lunar.JdFromDate(d, m, y);
        bool ok = Almanac.BatDauTiet(jd) && Almanac.TietKhi[Almanac.TietKhiIndex(jd)] == ten;
        Console.WriteLine((ok ? "OK   " : "SAI  ") + "Tiết " + ten + " bắt đầu " + d + "/" + m + "/" + y + " -> " + Almanac.TietKhi[Almanac.TietKhiIndex(jd)] + (Almanac.BatDauTiet(jd) ? " (bắt đầu)" : ""));
        if (!ok) fail++;
    }

    static void Ok(bool ok, string ten)
    {
        Console.WriteLine((ok ? "OK   " : "SAI  ") + ten);
        if (!ok) fail++;
    }

    // Đọc thông tin bản phát hành trên GitHub và đổi file khi cập nhật
    static void CheckUpdater()
    {
        string json = "{\"tag_name\": \"v1.3\", \"assets\": [{\"browser_download_url\": \"https://github.com/Hodo1310/LichAm/releases/download/v1.3/VN_LichAm_1.3.zip\"}," +
                      "{\"browser_download_url\": \"https://github.com/Hodo1310/LichAm/releases/download/v1.3/VN_LichAm.exe\"}]}";
        string err;
        UpdateInfo u = Updater.Parse(json, new Version("1.2.0.0"), out err);
        Ok(u != null && u.Version == new Version(1, 3, 0, 0) && u.DownloadUrl.EndsWith("/v1.3/VN_LichAm.exe"), "Cập nhật: 1.2 thấy bản 1.3 và đúng file exe");
        Ok(Updater.Parse(json, new Version("1.3.0.0"), out err) == null && err == null, "Cập nhật: đang 1.3 thì không báo");
        Ok(Updater.Parse(json, new Version("1.10.0.0"), out err) == null, "Cập nhật: 1.10 mới hơn 1.3");
        string chiZip = "{\"tag_name\": \"v1.4\", \"browser_download_url\": \"https://x/VN_LichAm_1.4.zip\"}";
        Ok(Updater.Parse(chiZip, new Version("1.3.0.0"), out err) == null && err != null, "Cập nhật: bản mới chỉ có zip thì báo tải tay");

        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "LichAm_TestSwap");
        if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
        System.IO.Directory.CreateDirectory(dir);
        string exe = System.IO.Path.Combine(dir, "VN_LichAm.exe"), moi = System.IO.Path.Combine(dir, "VN_LichAm.new"), cu = System.IO.Path.Combine(dir, "VN_LichAm.old");
        System.IO.File.WriteAllText(exe, "cu"); System.IO.File.WriteAllText(moi, "moi"); System.IO.File.WriteAllText(cu, "rat cu");
        Updater.Swap(exe, moi, cu);
        Ok(System.IO.File.ReadAllText(exe) == "moi" && System.IO.File.ReadAllText(cu) == "cu" && !System.IO.File.Exists(moi), "Cập nhật: đổi file mới vào chỗ cũ");
        System.IO.Directory.Delete(dir, true);
    }

    // Xuất sự kiện ra file lịch .ics
    static void CheckIcs()
    {
        System.Collections.Generic.List<UserEvent> ds = new System.Collections.Generic.List<UserEvent>();
        UserEvent gio = new UserEvent(); gio.IsLunar = true; gio.Day = 10; gio.Month = 3; gio.Remind = 3; gio.Name = "Giỗ ông nội; bà nội, cụ";
        UserEvent sn = new UserEvent(); sn.IsLunar = false; sn.Day = 20; sn.Month = 10; sn.Remind = 0; sn.Name = "Sinh nhật vợ";
        ds.Add(gio); ds.Add(sn);
        string ics = EventStore.ToIcs(ds, new DateTime(2026, 12, 12), 10);
        int lunarCount = 0, yearly = 0, idx = 0;
        while ((idx = ics.IndexOf("(10/3 âm lịch)", idx)) >= 0) { lunarCount++; idx++; }
        idx = 0;
        while ((idx = ics.IndexOf("RRULE:FREQ=YEARLY", idx)) >= 0) { yearly++; idx++; }
        bool lines = true;
        foreach (string ln in ics.Split(new string[] { "\r\n" }, StringSplitOptions.None))
            if (System.Text.Encoding.UTF8.GetByteCount(ln) > 75) lines = false;
        string unfolded = ics.Replace("\r\n ", "");
        Ok(ics.StartsWith("BEGIN:VCALENDAR\r\n") && ics.EndsWith("END:VCALENDAR\r\n"), "File .ics mở đầu và kết thúc đúng");
        Ok(lunarCount == 10 && unfolded.Contains("DTSTART;VALUE=DATE:20270416"), "Giỗ 10/3 âm ghi đủ 10 năm, năm 2027 rơi vào 16/04/2027 (" + lunarCount + " lần)");
        Ok(yearly == 1 && unfolded.Contains("DTSTART;VALUE=DATE:20271020"), "Sinh nhật dương lịch dùng lặp hằng năm từ 20/10/2027");
        Ok(unfolded.Contains("Giỗ ông nội\\; bà nội\\, cụ") && unfolded.Contains("TRIGGER:-P3D"), "Tên có dấu ; , được thoát đúng, nhắc trước 3 ngày");
        Ok(lines, "Không dòng nào dài quá 75 byte");
    }

    static int Main()
    {
        Check(29, 1, 2025, 1, 1, 2025, false);   // Tết Ất Tỵ
        Check(17, 2, 2026, 1, 1, 2026, false);   // Tết Bính Ngọ
        Check(6, 2, 2027, 1, 1, 2027, false);    // Tết Đinh Mùi
        Check(10, 2, 2024, 1, 1, 2024, false);   // Tết Giáp Thìn
        Check(22, 1, 2023, 1, 1, 2023, false);   // Tết Quý Mão
        Check(25, 7, 2025, 1, 6, 2025, true);    // mùng 1 tháng 6 nhuận Ất Tỵ
        Check(22, 3, 2023, 1, 2, 2023, true);    // mùng 1 tháng 2 nhuận Quý Mão
        Check(1, 1, 2026, 13, 11, 2025, false);
        Check(6, 10, 2025, 15, 8, 2025, false);  // Trung thu 2025
        Check(27, 11, 2026, 19, 10, 2026, false); // sóc 9/11/2026 nên 27/11 là 19/10
        Check(7, 5, 2054, 30, 3, 2054, false);    // ngày biên từng ra "mùng 0"
        Check(28, 1, 2025, 29, 12, 2024, false); // Giao thừa Giáp Thìn
        Check(5, 2, 1984, 4, 1, 1984, false);
        Check(1, 1, 2000, 25, 11, 1999, false);

        Console.WriteLine("Năm 2025 nhuận tháng " + Lunar.LeapMonthOfYear(2025) + ", 2026 nhuận tháng " + Lunar.LeapMonthOfYear(2026) + ", 2028 nhuận tháng " + Lunar.LeapMonthOfYear(2028));
        Console.WriteLine("Can chi năm 2026: " + Lunar.CanChiNam(2026) + ", ngày 27/11/2026: " + Lunar.CanChiNgay(Lunar.JdFromDate(27, 11, 2026)));
        Console.WriteLine("Tháng 12 âm 2024 dài " + Lunar.MonthLength(12, 2024, false) + " ngày");

        // Tiết khí: ngày bắt đầu
        CheckTiet(4, 2, 2026, "Lập xuân");
        CheckTiet(21, 6, 2026, "Hạ chí");
        CheckTiet(22, 12, 2026, "Đông chí");
        CheckTiet(20, 3, 2025, "Xuân phân");
        // Hoàng đạo: tháng Giêng Thanh Long tại ngày Tý; giờ hoàng đạo ngày Dần
        int jdTy = Lunar.JdFromDate(19, 2, 2026); // tìm ngày Tý gần đó trong tháng Giêng Bính Ngọ
        while ((jdTy + 1) % 12 != 0) jdTy++;
        LunarDate lTy = Lunar.FromJd(jdTy);
        bool okHD = lTy.Month == 1 && Almanac.TenThan(jdTy, lTy) == "Thanh Long";
        Console.WriteLine((okHD ? "OK   " : "SAI  ") + "Ngày Tý tháng Giêng: " + Almanac.TenThan(jdTy, lTy));
        if (!okHD) fail++;
        int jdDan = jdTy + 2;
        string gio = string.Join(", ", Almanac.GioHoangDao(jdDan).ToArray());
        bool okGio = gio.StartsWith("Tý") && gio.Contains("Thìn") && gio.Contains("Tuất") && !gio.Contains("Dần");
        Console.WriteLine((okGio ? "OK   " : "SAI  ") + "Giờ hoàng đạo ngày Dần: " + gio);
        if (!okGio) fail++;

        // Sự kiện lặp: giỗ 30 tháng Chạp rơi vào năm tháng Chạp thiếu thì làm ngày 29
        UserEvent gio30 = new UserEvent(); gio30.IsLunar = true; gio30.Day = 30; gio30.Month = 12;
        DateTime n1 = gio30.Next(new DateTime(2025, 1, 1));
        bool okE1 = n1 == new DateTime(2025, 1, 28);
        Console.WriteLine((okE1 ? "OK   " : "SAI  ") + "Giỗ 30/12 âm lịch năm Giáp Thìn rơi vào " + n1.ToString("dd/MM/yyyy"));
        if (!okE1) fail++;
        UserEvent sn = new UserEvent(); sn.IsLunar = false; sn.Day = 29; sn.Month = 2;
        DateTime n2 = sn.Next(new DateTime(2025, 3, 1));
        bool okE2 = n2 == new DateTime(2026, 2, 28);
        Console.WriteLine((okE2 ? "OK   " : "SAI  ") + "Sinh nhật 29/2 năm 2026 rơi vào " + n2.ToString("dd/MM/yyyy"));
        if (!okE2) fail++;
        UserEvent ram = new UserEvent(); ram.IsLunar = true; ram.Day = 15; ram.Month = 6;
        DateTime n3 = ram.Next(new DateTime(2025, 7, 1));
        bool okE3 = n3 == new DateTime(2025, 7, 9) && ram.OccursOn(n3, Lunar.FromSolar(n3)) && !ram.OccursOn(new DateTime(2025, 8, 8), Lunar.FromSolar(new DateTime(2025, 8, 8)));
        Console.WriteLine((okE3 ? "OK   " : "SAI  ") + "Rằm tháng 6 năm 2025 (có tháng 6 nhuận): " + n3.ToString("dd/MM/yyyy") + ", không lặp lại ở tháng nhuận");
        if (!okE3) fail++;

        // Kiểm tra vòng: mọi ngày 1900-2100 đổi sang âm rồi đổi lại phải ra đúng ngày cũ.
        int bad = 0;
        for (DateTime d = new DateTime(1900, 1, 1); d < new DateTime(2100, 1, 1); d = d.AddDays(1))
        {
            LunarDate l = Lunar.FromSolar(d);
            if (Lunar.ToSolar(l.Day, l.Month, l.Year, l.Leap) != d) { bad++; if (bad < 5) Console.WriteLine("Lệch vòng: " + d.ToString("dd/MM/yyyy")); }
        }
        Console.WriteLine("Kiểm tra vòng 1900-2099: " + (bad == 0 ? "OK" : bad + " ngày lệch"));
        if (bad > 0) fail++;
        CheckUpdater();
        CheckIcs();
        Console.WriteLine(fail == 0 ? "TẤT CẢ ĐÚNG" : "CÓ " + fail + " LỖI");
        return fail;
    }
}
