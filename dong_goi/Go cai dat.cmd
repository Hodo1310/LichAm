@echo off
chcp 65001 >nul
setlocal
set "DICH=%LOCALAPPDATA%\Programs\VN_LichAm"

echo Đang gỡ Lịch âm Việt Nam ...
taskkill /im VN_LichAm.exe /f >nul 2>&1
ping -n 2 127.0.0.1 >nul

reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v VN_LichAm /f >nul 2>&1
reg delete "HKCU\Software\VN_LichAm" /f >nul 2>&1
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\VN_LichAm" /f >nul 2>&1
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ten='L'+[char]0x1ECB+'ch '+[char]0xE2+'m Vi'+[char]0x1EC7+'t Nam';" ^
  "Remove-Item -LiteralPath (Join-Path ([Environment]::GetFolderPath('Programs')) ($ten+'.lnk')) -ErrorAction SilentlyContinue;" ^
  "Remove-Item -LiteralPath (Join-Path ([Environment]::GetFolderPath('Desktop')) ($ten+'.lnk')) -ErrorAction SilentlyContinue"
rmdir /s /q "%DICH%" >nul 2>&1

echo.
echo Đã gỡ xong.
echo Danh sách sự kiện, ngày giỗ vẫn giữ lại ở %APPDATA%\VN_LichAm.
echo Không dùng nữa thì xoá thư mục đó.
echo.
if not defined KHONG_DUNG pause
