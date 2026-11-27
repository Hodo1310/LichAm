@echo off
chcp 65001 >nul
setlocal
set "DICH=%LOCALAPPDATA%\Programs\VN_LichAm"

echo Đang cài Lịch âm Việt Nam vào %DICH% ...
taskkill /im VN_LichAm.exe /f >nul 2>&1
ping -n 2 127.0.0.1 >nul

if not exist "%DICH%" mkdir "%DICH%"
copy /y "%~dp0VN_LichAm.exe" "%DICH%\VN_LichAm.exe" >nul
if errorlevel 1 (
    echo Không chép được file. Hãy giải nén cả thư mục rồi chạy lại.
    pause
    exit /b 1
)

rem Bỏ dấu "tải từ Internet" và tạo lối tắt trong menu Start (tên có dấu ghép bằng mã Unicode cho khỏi lỗi bảng mã)
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$exe=Join-Path $env:LOCALAPPDATA 'Programs\VN_LichAm\VN_LichAm.exe'; Unblock-File -LiteralPath $exe;" ^
  "$ten='L'+[char]0x1ECB+'ch '+[char]0xE2+'m Vi'+[char]0x1EC7+'t Nam';" ^
  "$lnk=Join-Path ([Environment]::GetFolderPath('Programs')) ($ten+'.lnk');" ^
    "$tmp=Join-Path (Split-Path $lnk) 'VN_LichAm_tam.lnk'; $s=(New-Object -ComObject WScript.Shell).CreateShortcut($tmp); $s.TargetPath=$exe; $s.WorkingDirectory=(Split-Path $exe); $s.Save(); Move-Item -LiteralPath $tmp -Destination $lnk -Force"

reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v VN_LichAm /t REG_SZ /d "\"%DICH%\VN_LichAm.exe\" --auto" /f >nul

start "" "%DICH%\VN_LichAm.exe"

echo.
echo Cài xong. Lịch âm đã chạy và sẽ tự chạy mỗi lần mở máy.
echo Bấm vào đồng hồ trên taskbar để mở lịch.
echo Nếu icon số ngày âm nằm trong nhóm ẩn (mũi tên cạnh đồng hồ), kéo nó ra taskbar.
echo.
if not defined KHONG_DUNG pause
