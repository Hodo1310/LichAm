// Tự cài vào máy khi bấm đúp VN_LichAm.exe ở ngoài thư mục cài (không cần quyền Admin):
// chép vào %LOCALAPPDATA%\Programs\VN_LichAm, tạo lối tắt ở menu Start và Desktop, chạy cùng Windows,
// ghi mục gỡ cài đặt trong Settings > Apps. Giống phần cài của HaKey.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LichAm
{
    static class Installer
    {
        const string AppName = "Lịch âm Việt Nam";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\VN_LichAm";

        public static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "VN_LichAm"); }
        }
        public static string InstalledExe { get { return Path.Combine(InstallDir, "VN_LichAm.exe"); } }
        public static bool IsRunningInstalled
        {
            get { return string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase); }
        }
        static string StartMenuLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); } }
        static string DesktopLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); } }

        /// Tắt các bản Lịch âm khác đang chạy (trừ chính nó) để chép đè hoặc xoá được file.
        static void StopOthers()
        {
            int me = Process.GetCurrentProcess().Id;
            foreach (Process p in Process.GetProcessesByName("VN_LichAm"))
            {
                try { if (p.Id != me) { p.Kill(); p.WaitForExit(3000); } } catch { }
            }
        }

        /// Chép file và đăng ký. Lỗi thì ném ngoại lệ.
        public static void Install()
        {
            StopOthers();
            Directory.CreateDirectory(InstallDir);
            for (int i = 0; ; i++)
            {
                try { File.Copy(Application.ExecutablePath, InstalledExe, true); break; }
                catch { if (i >= 10) throw; Thread.Sleep(300); }
            }
            DeleteFile(InstalledExe + ":Zone.Identifier");   // bỏ dấu "tải từ Internet"
            foreach (string f in new[] { "VN_LichAm.old", "VN_LichAm.new" })
                try { File.Delete(Path.Combine(InstallDir, f)); } catch { }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                k.SetValue("VN_LichAm", "\"" + InstalledExe + "\" --auto");
            Register();
        }

        /// Tạo lối tắt ở menu Start và Desktop, ghi mục gỡ cài đặt, làm mới icon.
        /// Gọi cả sau mỗi lần tự cập nhật, để máy cài từ bản cũ cũng có lối tắt ngoài màn hình.
        public static void Register()
        {
            CreateShortcut(StartMenuLink, InstalledExe);
            CreateShortcut(DesktopLink, InstalledExe);
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
                {
                    k.SetValue("DisplayName", AppName);
                    k.SetValue("DisplayIcon", InstalledExe);
                    k.SetValue("DisplayVersion", Updater.Current.ToString(3));
                    k.SetValue("Publisher", "Huu-Ha");
                    k.SetValue("InstallLocation", InstallDir);
                    k.SetValue("UninstallString", "\"" + InstalledExe + "\" --uninstall");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    k.SetValue("EstimatedSize", (int)(new FileInfo(InstalledExe).Length / 1024), RegistryValueKind.DWord);
                }
            }
            catch { }
            Updater.RefreshIcons(InstalledExe);
        }

        /// Gỡ: tắt chương trình, xoá đăng ký, lối tắt, thư mục cài. Sự kiện trong %APPDATA%\VN_LichAm giữ lại.
        public static void Uninstall()
        {
            StopOthers();
            try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) k.DeleteValue("VN_LichAm", false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\VN_LichAm", false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }
            try { File.Delete(StartMenuLink); } catch { }
            try { File.Delete(DesktopLink); } catch { }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"" + InstallDir + "\"");
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch { }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool DeleteFile(string path);

        // IShellLinkW: tạo lối tắt có tên tiếng Việt (WScript.Shell không lưu được tên có dấu).
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        class ShellLink { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int cch, IntPtr fd, int flags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetHotkey(out short k);
            void SetHotkey(short k);
            void GetShowCmd(out int c);
            void SetShowCmd(int c);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch, out int i);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, int r);
            void Resolve(IntPtr hwnd, int flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
        }

        static void CreateShortcut(string lnk, string target)
        {
            try
            {
                IShellLinkW link = (IShellLinkW)new ShellLink();
                link.SetPath(target);
                link.SetWorkingDirectory(Path.GetDirectoryName(target));
                link.SetIconLocation(target, 0);
                link.SetDescription("Lịch âm Việt Nam cho đồng hồ taskbar");
                ((IPersistFile)link).Save(lnk, true);
            }
            catch { }
        }
    }
}
