# Biên dịch VN_LichAm.exe bằng csc.exe có sẵn trong .NET Framework 4 của Windows.
# Chạy: powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
$goc = $PSScriptRoot
$src = Join-Path $goc 'src'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$gac = "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL"
$ico = Join-Path $src 'app.ico'

if (-not (Test-Path $ico)) {
    # Icon chương trình (trăng lưỡi liềm trên nền đỏ) do tao_icon.ps1 vẽ
    & (Join-Path $goc 'tao_icon.ps1')
}

$exe = Join-Path $goc 'VN_LichAm.exe'
$files = Get-ChildItem $src -Filter *.cs | ForEach-Object FullName
& $csc /nologo /target:winexe /optimize+ /platform:anycpu /codepage:65001 `
    "/out:$exe" "/win32icon:$ico" "/win32manifest:$src\app.manifest" `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    "/r:$gac\UIAutomationClient\v4.0_4.0.0.0__31bf3856ad364e35\UIAutomationClient.dll" `
    "/r:$gac\UIAutomationTypes\v4.0_4.0.0.0__31bf3856ad364e35\UIAutomationTypes.dll" `
    "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" `
    $files
if ($LASTEXITCODE -ne 0) { throw 'Biên dịch lỗi' }
Write-Host "Đã tạo $exe"
