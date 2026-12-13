<#
.SYNOPSIS
    SALESFLOW ERP - one-time setup on a new computer (Eng. Mohamed Ahmed Mansy).

.DESCRIPTION
    1. Checks that the .NET 10 SDK is installed.
    2. Finds a SQL Server on this computer (localhost, .\SQLEXPRESS or LocalDB), or uses -Server.
    3. Creates the database SalesInventoryDB if it does not exist, then runs the scripts in
       01_Database\SQL_Scripts: schema v1, schema v2 (users and audit), and the company data.
    4. Writes 02_Application\SalesInventory.Web\appsettings.Local.json (connection string + first admin).
       This file stays on this computer only; it is listed in .gitignore.
    5. Builds the application.

    Safe to run again: it never drops or deletes anything. An existing database is kept as it is,
    and the company data is loaded only into an empty database.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\setup.ps1
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File .\setup.ps1 -Server ".\SQLEXPRESS"
#>
param(
    [string]$Server,                 # SQL Server instance; leave empty to detect automatically
    [string]$Database = 'SalesInventoryDB',
    [switch]$SkipData                # create the tables only, without the company data
)
$ErrorActionPreference = 'Stop'
$root    = $PSScriptRoot
$app     = Join-Path $root '02_Application\SalesInventory.Web'
$scripts = Join-Path $root '01_Database\SQL_Scripts'
$local   = Join-Path $app 'appsettings.Local.json'

function Step($n, $text) { Write-Host ""; Write-Host "[$n/5] $text" -ForegroundColor Cyan }
function Ok($text)   { Write-Host "      OK  $text" -ForegroundColor Green }
function Warn($text) { Write-Host "      !   $text" -ForegroundColor Yellow }
function Fail($text) { Write-Host ""; Write-Host "  SETUP STOPPED: $text" -ForegroundColor Red; Write-Host ""; exit 1 }

function New-Conn([string]$srv, [string]$db) {
    $cs = "Server=$srv;Database=$db;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=8"
    $c = New-Object System.Data.SqlClient.SqlConnection $cs
    $c.add_InfoMessage({ param($s, $e) foreach ($m in $e.Errors) { Write-Host "      sql: $($m.Message)" -ForegroundColor DarkGray } })
    $c.Open(); return $c
}
function Invoke-Sql($conn, [string]$sql) {
    $cmd = $conn.CreateCommand(); $cmd.CommandTimeout = 600; $cmd.CommandText = $sql
    return $cmd.ExecuteScalar()
}
function Invoke-SqlFile($conn, [string]$path) {
    $text = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)
    $batches = [regex]::Split($text, '(?im)^\s*GO\s*$') | Where-Object { $_.Trim() }
    foreach ($b in $batches) { [void](Invoke-Sql $conn $b) }
}

Write-Host ""
Write-Host "  SALESFLOW ERP - setup" -ForegroundColor White
Write-Host "  Sales & Inventory ERP  |  ASP.NET Core 10 + SQL Server" -ForegroundColor DarkGray

# ---------------------------------------------------------------- 1. .NET SDK
Step 1 'Checking the .NET 10 SDK'
$sdk = $null
try { $sdk = (& dotnet --list-sdks 2>$null) | Where-Object { $_ -match '^10\.' } | Select-Object -First 1 } catch {}
if (-not $sdk) {
    Fail ".NET 10 SDK is not installed. Install it, close this window, open a new one and run setup again:`n      winget install Microsoft.DotNet.SDK.10`n      or download it from https://dotnet.microsoft.com/download/dotnet/10.0"
}
Ok ".NET SDK $($sdk.Split(' ')[0])"

# ---------------------------------------------------------------- 2. SQL Server
Step 2 'Looking for SQL Server'
$candidates = if ($Server) { @($Server) } else { @('localhost', '.\SQLEXPRESS', '(localdb)\MSSQLLocalDB') }
$master = $null
foreach ($s in $candidates) {
    try { $master = New-Conn $s 'master'; $Server = $s; break } catch { Warn "not reachable: $s" }
}
if (-not $master) {
    Fail "No SQL Server found. Install SQL Server 2022/2025 Express or Developer (see README), or pass the instance name:`n      .\setup.ps1 -Server "".\SQLEXPRESS"""
}
$ver = Invoke-Sql $master "SELECT CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(30)) + N' ' + CAST(SERVERPROPERTY('Edition') AS nvarchar(60))"
Ok "$Server  (SQL Server $ver)"

# ---------------------------------------------------------------- 3. database
Step 3 "Preparing the database $Database"
$exists = Invoke-Sql $master "SELECT COUNT(*) FROM sys.databases WHERE name = N'$Database'"
if ($exists -eq 0) {
    [void](Invoke-Sql $master "CREATE DATABASE [$Database]")
    Ok "database created"
} else {
    Ok "database already exists - it is kept as it is (nothing is deleted)"
}
$master.Close()

$db = New-Conn $Server $Database
try {
    Invoke-SqlFile $db (Join-Path $scripts '01_CreateSchema.sql');        Ok 'schema v1: 14 business tables'
    Invoke-SqlFile $db (Join-Path $scripts '02_SchemaV2_UsersAudit.sql'); Ok 'schema v2: users and audit log'
} catch { Fail "the schema scripts failed: $($_.Exception.InnerException.Message) $($_.Exception.Message)" }

if ($SkipData) {
    Warn 'company data skipped (-SkipData)'
} else {
    # The script checks by itself that the database is new; on a database with its own data it changes nothing.
    try { Invoke-SqlFile $db (Join-Path $scripts '03_LoadCompanyData.sql') } catch { Fail "loading the company data failed (nothing was saved): $($_.Exception.Message)" }
    Ok 'company data step done'
}
$counts = Invoke-Sql $db "SELECT CONCAT((SELECT COUNT(*) FROM dbo.Products), N' products, ', (SELECT COUNT(*) FROM dbo.Customers), N' customers, ', (SELECT COUNT(*) FROM dbo.SalesInvoices), N' sales invoices, ', (SELECT COUNT(*) FROM dbo.PurchaseInvoices), N' purchase invoices')"
Ok $counts
$users = Invoke-Sql $db "SELECT COUNT(*) FROM dbo.AppUsers"
$db.Close()

# ---------------------------------------------------------------- 4. local settings + first admin
Step 4 'Writing local settings (appsettings.Local.json)'
$cfg = [ordered]@{}
if (Test-Path $local) {
    $old = Get-Content $local -Raw -Encoding UTF8 | ConvertFrom-Json
    foreach ($p in $old.PSObject.Properties) { $cfg[$p.Name] = $p.Value }
}
$cfg['ConnectionStrings'] = [ordered]@{
    DefaultConnection = "Server=$Server;Database=$Database;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True;Application Name=SalesInventoryERP;"
}
$newPassword = $null
if ($users -eq 0 -and -not $cfg.Contains('SeedAdmin')) {
    Write-Host "      Choose a password for the admin account (at least 8 characters)." -ForegroundColor White
    Write-Host "      Press Enter without typing to get a generated one." -ForegroundColor DarkGray
    while ($true) {
        $sec = Read-Host '      Admin password' -AsSecureString
        $pw  = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec))
        if (-not $pw) {
            $chars = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789'.ToCharArray()
            $pw = -join (1..12 | ForEach-Object { $chars | Get-Random }); $newPassword = $pw; break
        }
        if ($pw.Length -ge 8) { break }
        Warn 'too short, try again'
    }
    $cfg['SeedAdmin'] = [ordered]@{ UserName = 'admin'; FullName = 'م. محمد أحمد منسي'; Password = $pw }
    Ok 'admin account will be created on the first start (user name: admin)'
} elseif ($users -gt 0) {
    Ok "$users user account(s) already exist - sign in with your existing account"
}
[IO.File]::WriteAllText($local, ($cfg | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding $false))
Ok $local

# ---------------------------------------------------------------- 5. build
Step 5 'Building the application (the first build downloads packages, needs internet)'
& dotnet build $app -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) { Fail 'the build failed - see the errors above.' }
Ok 'build succeeded'

Write-Host ""
Write-Host "  Setup finished." -ForegroundColor Green
Write-Host "  Start the system with:   powershell -ExecutionPolicy Bypass -File .\run.ps1" -ForegroundColor White
Write-Host "  Then open:               http://localhost:5280" -ForegroundColor White
if ($newPassword) {
    Write-Host ""
    Write-Host "  Admin sign-in   user: admin    password: $newPassword" -ForegroundColor Yellow
    Write-Host "  Write it down now - it is shown only once (it is also kept in appsettings.Local.json)." -ForegroundColor Yellow
}
Write-Host ""
