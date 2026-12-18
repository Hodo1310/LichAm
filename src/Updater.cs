// Kiểm tra bản mới trên GitHub Releases, tải VN_LichAm.exe mới rồi thay file đang chạy.
// File đang chạy không ghi đè được nhưng đổi tên được: đổi nó thành VN_LichAm.old, đặt file mới vào chỗ cũ,
// chạy bản mới (chờ bản này thoát) rồi thoát. Bản mới xoá VN_LichAm.old khi khởi động.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace LichAm
{
    class UpdateInfo
    {
        public Version Version;
        public string DownloadUrl;
    }

    static class Updater
    {
        public const string Repo = "Hodo1310/LichAm";
        public const string AssetName = "VN_LichAm.exe";
        public static string ReleasesPage { get { return "https://github.com/" + Repo + "/releases/latest"; } }

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            WebClient wc = new WebClient();
            wc.Headers[HttpRequestHeader.UserAgent] = "LichAm-updater";
            wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
            return wc;
        }

        public static Version Current { get { return Norm(new Version(Application.ProductVersion)); } }

        static Version Norm(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision)); }

        /// Đọc bản phát hành mới nhất. Trả về null nếu không có bản mới hơn hoặc không kết nối được (error ghi lý do).
        public static UpdateInfo CheckNewer(out string error)
        {
            error = null;
            try
            {
                string json;
                using (WebClient wc = Client()) json = wc.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest");
                return Parse(json, Current, out error);
            }
            catch (Exception ex) { error = ex.Message; return null; }
        }

        /// Tách phần đọc JSON ra để kiểm thử được.
        public static UpdateInfo Parse(string json, Version current, out string error)
        {
            error = null;
            Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9]+(\\.[0-9]+){1,3})\"");
            Match url = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+/" + Regex.Escape(AssetName) + ")\"", RegexOptions.IgnoreCase);
            if (!tag.Success) { error = "Không đọc được số phiên bản trên GitHub."; return null; }
            Version v = Norm(new Version(tag.Groups[1].Value));
            if (v <= Norm(current)) return null;
            if (!url.Success) { error = "Bản " + tag.Groups[1].Value + " chưa có file " + AssetName + ", tải tay ở trang GitHub."; return null; }
            UpdateInfo info = new UpdateInfo();
            info.Version = v;
            info.DownloadUrl = url.Groups[1].Value;
            return info;
        }

        /// Tải bản mới, đặt vào chỗ file đang chạy, chạy bản mới. Gọi xong thì chương trình này phải thoát ngay.
        public static void DownloadAndSwap(UpdateInfo info, bool auto)
        {
            string exe = Application.ExecutablePath;
            string dir = Path.GetDirectoryName(exe);
            string moi = Path.Combine(dir, "VN_LichAm.new");
            string cu = Path.Combine(dir, "VN_LichAm.old");
            using (WebClient wc = Client()) wc.DownloadFile(info.DownloadUrl, moi);
            byte[] dau = new byte[2];
            using (FileStream f = File.OpenRead(moi)) f.Read(dau, 0, 2);
            if (new FileInfo(moi).Length < 30000 || dau[0] != 'M' || dau[1] != 'Z')
            {
                File.Delete(moi);
                throw new Exception("File tải về không phải chương trình.");
            }
            Swap(exe, moi, cu);
            Process.Start(exe, "--cho" + (auto ? " --auto" : ""));
        }

        /// Đổi file đang chạy thành .old, đưa file mới vào chỗ cũ. Lỗi giữa chừng thì trả file cũ về.
        public static void Swap(string exe, string moi, string cu)
        {
            if (File.Exists(cu)) File.Delete(cu);
            File.Move(exe, cu);
            try { File.Move(moi, exe); }
            catch { File.Move(cu, exe); throw; }
        }

        /// Gọi lúc khởi động: xoá file cũ còn lại sau lần cập nhật trước.
        /// Vừa cập nhật xong (còn file .old) thì báo Windows vẽ lại icon, để lối tắt đổi theo icon của bản mới.
        public static void CleanUp()
        {
            try
            {
                string dir = Path.GetDirectoryName(Application.ExecutablePath);
                if (File.Exists(Path.Combine(dir, "VN_LichAm.old"))) RefreshIcons(Application.ExecutablePath);
                foreach (string f in new[] { "VN_LichAm.old", "VN_LichAm.new" })
                {
                    string p = Path.Combine(dir, f);
                    if (File.Exists(p)) File.Delete(p);
                }
            }
            catch { }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern void SHChangeNotify(int eventId, uint flags, string item1, IntPtr item2);

        public static void RefreshIcons(string exe)
        {
            try
            {
                SHChangeNotify(0x00002000, 0x0005 | 0x1000, exe, IntPtr.Zero);     // SHCNE_UPDATEITEM, SHCNF_PATHW | SHCNF_FLUSH
                SHChangeNotify(0x08000000, 0x0000 | 0x1000, null, IntPtr.Zero);    // SHCNE_ASSOCCHANGED, SHCNF_IDLIST | SHCNF_FLUSH
            }
            catch { }
        }
    }
}
