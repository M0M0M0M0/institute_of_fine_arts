# Exports the database for hand-in (docs/plan/04): 02_seed_data.sql (data only) and, with -Backup, backups/IFA_DB.bak.
#   powershell -ExecutionPolicy Bypass -File database/export.ps1 [-Database IFA_DB] [-Backup]
# Reads the sa password from .env (never shown). Run it after the last reseed: the data refers to the pictures of
# src/InstituteOfFineArts.Web/uploads, which belong in the same ZIP.
# Left out: notifications, activity log, phones and password reset links (runtime data of this machine).
param(
    [string]$Database = "IFA_DB",
    [string]$Server = "localhost,1433",
    [string]$Container = "ifa-sqlserver",
    [string]$Out = "",
    [switch]$Backup
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $Out) { $Out = Join-Path $PSScriptRoot "02_seed_data.sql" }
$skip = @("__EFMigrationsHistory", "notification", "audit_log", "device_token", "password_reset_token")

$line = Get-Content (Join-Path $root ".env") | Where-Object { $_ -match "^MSSQL_SA_PASSWORD=" } | Select-Object -First 1
if (-not $line) { throw "MSSQL_SA_PASSWORD is missing in .env" }
$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$builder["Data Source"] = $Server
$builder["Initial Catalog"] = $Database
$builder["User ID"] = "sa"
$builder["Password"] = $line.Substring($line.IndexOf("=") + 1).Trim().Trim('"')
$builder["TrustServerCertificate"] = $true
$connection = New-Object System.Data.SqlClient.SqlConnection $builder.ConnectionString
$connection.Open()
$inv = [System.Globalization.CultureInfo]::InvariantCulture

function Read-Table([string]$sql) {
    $command = $connection.CreateCommand()
    $command.CommandText = $sql
    $command.CommandTimeout = 300
    $table = New-Object System.Data.DataTable
    $reader = $command.ExecuteReader()
    $table.Load($reader)
    $reader.Close()
    return , $table
}

function Format-Value($value) {
    if ($value -is [System.DBNull]) { return "NULL" }
    if ($value -is [string]) { return "N'" + $value.Replace("'", "''") + "'" }
    if ($value -is [bool]) { if ($value) { return "1" } else { return "0" } }
    if ($value -is [datetime]) { return "'" + $value.ToString("yyyy-MM-ddTHH:mm:ss.fffffff", $inv) + "'" }
    if ($value -is [byte[]]) { return "0x" + [System.BitConverter]::ToString($value).Replace("-", "") }
    return ([System.IFormattable]$value).ToString($null, $inv)
}

$tables = (Read-Table "SELECT name FROM sys.tables ORDER BY name").Rows | ForEach-Object { $_["name"] } | Where-Object { $skip -notcontains $_ }
$writer = New-Object System.IO.StreamWriter($Out, $false, (New-Object System.Text.UTF8Encoding($true)))
$writer.NewLine = "`r`n"
try {
    $writer.WriteLine("-- Sample data of $Database, exported by database/export.ps1. Run after 01_schema.sql on an empty database, e.g.")
    $writer.WriteLine("--   sqlcmd -S localhost -U sa -d IFA_DB -x -f 65001 -i 02_seed_data.sql   (-x: no variables, -f 65001: UTF-8)")
    $writer.WriteLine("SET NOCOUNT ON;")
    $writer.WriteLine("SET QUOTED_IDENTIFIER ON;")
    $writer.WriteLine("SET XACT_ABORT ON;")
    $writer.WriteLine("SET DATEFORMAT ymd;")
    $writer.WriteLine("GO")
    foreach ($t in $tables) { $writer.WriteLine("ALTER TABLE [$t] NOCHECK CONSTRAINT ALL;") }
    $writer.WriteLine("GO")
    foreach ($t in $tables) {
        # Columns the server fills by itself (rowversion, computed) are left out
        $columns = @((Read-Table "SELECT c.name FROM sys.columns c JOIN sys.types y ON y.user_type_id = c.user_type_id WHERE c.object_id = OBJECT_ID(N'$t') AND c.is_computed = 0 AND y.name <> 'timestamp' ORDER BY c.column_id").Rows | ForEach-Object { $_["name"] })
        $identity = (Read-Table "SELECT COUNT(*) n FROM sys.identity_columns WHERE object_id = OBJECT_ID(N'$t')").Rows[0]["n"] -gt 0
        $key = (Read-Table "SELECT TOP 1 c.name FROM sys.indexes i JOIN sys.index_columns k ON k.object_id = i.object_id AND k.index_id = i.index_id JOIN sys.columns c ON c.object_id = k.object_id AND c.column_id = k.column_id WHERE i.is_primary_key = 1 AND i.object_id = OBJECT_ID(N'$t') ORDER BY k.key_ordinal").Rows[0]["name"]
        $list = ($columns | ForEach-Object { "[$_]" }) -join ", "
        $rows = (Read-Table "SELECT $list FROM [$t] ORDER BY [$key]").Rows
        if ($rows.Count -eq 0) { continue }
        $writer.WriteLine("-- $t : $($rows.Count) row(s)")
        if ($identity) { $writer.WriteLine("SET IDENTITY_INSERT [$t] ON;") }
        for ($i = 0; $i -lt $rows.Count; $i += 200) {
            $writer.WriteLine("INSERT INTO [$t] ($list) VALUES")
            $last = [Math]::Min($i + 200, $rows.Count) - 1
            for ($r = $i; $r -le $last; $r++) {
                $values = foreach ($v in $rows[$r].ItemArray) { Format-Value $v }
                $end = if ($r -eq $last) { ";" } else { "," }
                $writer.WriteLine("(" + ($values -join ", ") + ")" + $end)
            }
            $writer.WriteLine("GO")
        }
        if ($identity) { $writer.WriteLine("SET IDENTITY_INSERT [$t] OFF;") }
        $writer.WriteLine("GO")
    }
    foreach ($t in $tables) { $writer.WriteLine("ALTER TABLE [$t] WITH CHECK CHECK CONSTRAINT ALL;") }
    $writer.WriteLine("GO")
}
finally {
    $writer.Close()
    $connection.Close()
}
Write-Output ("{0}: {1:N1} MB, {2} tables" -f $Out, ((Get-Item $Out).Length / 1MB), @($tables).Count)

if ($Backup) {
    $file = "/var/opt/mssql/backup/$Database.bak"
    $connection.Open()
    docker exec $Container mkdir -p /var/opt/mssql/backup
    $command = $connection.CreateCommand()
    $command.CommandTimeout = 600
    $command.CommandText = "BACKUP DATABASE [$Database] TO DISK = N'$file' WITH INIT, CHECKSUM; RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM;"
    [void]$command.ExecuteNonQuery()
    $connection.Close()
    $target = Join-Path $PSScriptRoot "backups\$Database.bak"
    docker cp "${Container}:$file" $target
    Write-Output ("{0}: {1:N1} MB" -f $target, ((Get-Item $target).Length / 1MB))
}
