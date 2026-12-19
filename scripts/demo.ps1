# Starts the site in demo mode (launch profile "demo": database IFA_DEMO, uploads-demo, demo clock).
#   powershell -ExecutionPolicy Bypass -File scripts/demo.ps1           start, keep the demo data
#   powershell -ExecutionPolicy Bypass -File scripts/demo.ps1 -Reset    delete the demo data first: it is created again
#                                                                       with dates calculated from today (a few minutes)
#   powershell -ExecutionPolicy Bypass -File scripts/demo.ps1 -Phone    only connect the phone again (see below)
# Phone: connect it with USB debugging (or wireless debugging). "adb reverse" makes http://localhost:5000 on the phone
# reach this computer, so the normal APK (flutter build apk --release) works on any network, even without Wi-Fi.
# The normal database (IFA_DB) and the folder uploads are never touched. Stop the site with Ctrl+C.
param([switch]$Reset, [switch]$Phone)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$web = Join-Path $root "src\InstituteOfFineArts.Web"
$database = "IFA_DEMO"
$container = "ifa-sqlserver"

function Connect-Phone {
    $adb = (Get-Command adb -ErrorAction SilentlyContinue).Source
    if (-not $adb) { $adb = Join-Path $env:LOCALAPPDATA "Android\Sdk\platform-tools\adb.exe" }
    if (-not (Test-Path $adb)) { Write-Host "Phone: adb was not found."; return }
    $serials = @(& $adb devices | Select-Object -Skip 1 | Where-Object { $_ -match "\tdevice$" } | ForEach-Object { ($_ -split "\t")[0] })
    if ($serials.Count -eq 0) { Write-Host "Phone: none connected. Connect it, then run this script with -Phone in another window."; return }
    foreach ($serial in $serials) {
        & $adb -s $serial reverse tcp:5000 tcp:5000 | Out-Null
        if ($LASTEXITCODE -eq 0) { Write-Host "Phone:     $serial reaches the site at http://localhost:5000" }
    }
}
if ($Phone) { Connect-Phone; return }

if (Get-NetTCPConnection -LocalPort 5000 -State Listen -ErrorAction SilentlyContinue) {
    throw "Port 5000 is in use: stop the site that is already running first."
}

# SQL Server in Docker
$running = docker inspect -f "{{.State.Running}}" $container
if ($LASTEXITCODE -ne 0) { throw "Docker is not running. Open Docker Desktop, wait until it is ready, then run this script again." }
if ($running -ne "true") { docker start $container | Out-Null }

$line = Get-Content (Join-Path $root ".env") | Where-Object { $_ -match "^MSSQL_SA_PASSWORD=" } | Select-Object -First 1
if (-not $line) { throw "MSSQL_SA_PASSWORD is missing in .env" }
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$builder["Data Source"] = "localhost,1433"
$builder["Initial Catalog"] = "master"
$builder["User ID"] = "sa"
$builder["Password"] = $line.Substring($line.IndexOf("=") + 1).Trim().Trim('"')
$builder["TrustServerCertificate"] = $true
$connection = New-Object System.Data.SqlClient.SqlConnection $builder.ConnectionString
for ($i = 0; ; $i++) {
    try { $connection.Open(); break } catch { if ($i -ge 30) { throw }; Start-Sleep -Seconds 2 }
}
if ($Reset) {
    $command = $connection.CreateCommand()
    $command.CommandTimeout = 120
    $command.CommandText = "IF DB_ID('$database') IS NOT NULL BEGIN ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database]; END"
    $command.ExecuteNonQuery() | Out-Null
    $uploads = Join-Path $web "uploads-demo"
    if (Test-Path $uploads) { Remove-Item $uploads -Recurse -Force }
    Write-Host "Demo data deleted; it is created again now."
}
$connection.Close()

Write-Host "Browser:   http://localhost:5000"
Connect-Phone

dotnet run --project $web --launch-profile demo
