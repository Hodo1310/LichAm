# Biên dịch rồi đóng gói VN_LichAm_<phiên bản>.zip để mang sang máy khác. Chỉ giữ gói mới nhất.
$ErrorActionPreference = 'Stop'
$goc = $PSScriptRoot
& (Join-Path $goc 'build.ps1')

$exe = Join-Path $goc 'VN_LichAm.exe'
$ver = (Get-Item $exe).VersionInfo.FileVersion -replace '\.0$', '' -replace '\.0$', ''
$tam = Join-Path $env:TEMP 'VN_LichAm_dong_goi'
$thu = Join-Path $tam 'VN_LichAm'
if (Test-Path $tam) { Remove-Item $tam -Recurse -Force }
New-Item -ItemType Directory $thu | Out-Null
Copy-Item $exe $thu
Get-ChildItem (Join-Path $goc 'dong_goi') | Copy-Item -Destination $thu

Get-ChildItem $goc -Filter 'VN_LichAm_*.zip' | Remove-Item
$zip = Join-Path $goc "VN_LichAm_$ver.zip"
Compress-Archive -Path $thu -DestinationPath $zip
Remove-Item $tam -Recurse -Force
Write-Host "Đã đóng gói $zip"
