param(
    [string]$Configuration = "Release"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root "src\SportsAccounting"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path -LiteralPath $csc)) {
    throw "Не найден компилятор C# .NET Framework 4.x: $csc"
}
$files = Get-ChildItem -Path $src -Recurse -Filter "*.cs" -File | Sort-Object FullName
if ($files.Count -eq 0) { throw "В папке src\SportsAccounting нет исходных файлов." }
$arguments = @(
    "/nologo", "/target:winexe", "/platform:x64", "/optimize+",
    "/out:$root\SportsAccounting.exe",
    "/win32icon:$src\app.ico",
    "/win32manifest:$src\app.manifest",
    "/r:System.dll", "/r:System.Core.dll", "/r:System.Data.dll", "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll", "/r:$root\System.Data.SQLite.dll"
)
$arguments += $files.FullName
& $csc @arguments
if ($LASTEXITCODE -ne 0) { throw "Ошибка компиляции C# (код $LASTEXITCODE)" }
Write-Output ("Собрано: " + (Join-Path $root "SportsAccounting.exe"))
Write-Output ("Исходников: " + $files.Count)
