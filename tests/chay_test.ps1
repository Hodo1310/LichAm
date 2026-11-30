$ErrorActionPreference = 'Stop'
$goc = Split-Path $PSScriptRoot -Parent
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$ra = Join-Path $env:TEMP 'LichAm_TestLunar.exe'
$nguon = @('LunarCore.cs', 'Almanac.cs', 'Events.cs', 'Updater.cs') | ForEach-Object { Join-Path $goc "src\$_" }
$nguon += Join-Path $PSScriptRoot 'TestLunar.cs'
& $csc /nologo /codepage:65001 "/out:$ra" $nguon
if ($LASTEXITCODE -ne 0) { throw 'Biên dịch test lỗi' }
[Console]::OutputEncoding = [Text.Encoding]::UTF8
& $ra
exit $LASTEXITCODE
