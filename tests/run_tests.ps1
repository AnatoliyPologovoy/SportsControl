param(
    [string]$Database = ""
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
if ([string]::IsNullOrWhiteSpace($Database)) { $Database = Join-Path $root "sports_accounting.db" }
if (!(Test-Path -LiteralPath $Database)) { throw "Не найдена база: $Database" }

& (Join-Path $root "tests\DatabaseChecks.exe") $Database
if ($LASTEXITCODE -ne 0) { throw "Проверки базы данных завершились с ошибкой" }
& (Join-Path $root "tests\ReportChecks.exe") $Database
if ($LASTEXITCODE -ne 0) { throw "Проверки отчётов завершились с ошибкой" }
Write-Output "Все проверки пройдены."
