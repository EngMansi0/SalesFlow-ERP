# SALESFLOW ERP - local start script (Eng. Mohamed Ahmed Mansy)
# Builds into its own folder (bin\SalesFlowRun) so an older running copy can never lock the build,
# then starts the app on http://localhost:5280 and opens the browser.
$ErrorActionPreference = 'Stop'
$port = 5280
$app  = Join-Path $PSScriptRoot '02_Application\SalesInventory.Web'
$out  = Join-Path $app 'bin\SalesFlowRun'
$url  = "http://localhost:$port"

$busy = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
if ($busy) {
    Write-Host "SALESFLOW ERP is already running on $url (PID $($busy[0].OwningProcess)). Opening the browser." -ForegroundColor Yellow
    Start-Process $url
    return
}

if (-not (Test-Path (Join-Path $app 'appsettings.Local.json'))) {
    Write-Host "First time on this computer? Run setup first:  powershell -ExecutionPolicy Bypass -File .\setup.ps1" -ForegroundColor Yellow
    return
}

Write-Host "Building SALESFLOW ERP..." -ForegroundColor Cyan
dotnet build $app -c Release -o $out -nologo -v q
if ($LASTEXITCODE -ne 0) { Write-Host "Build failed - see the errors above." -ForegroundColor Red; return }

Write-Host "Starting SALESFLOW ERP on $url  (press Ctrl+C to stop)" -ForegroundColor Green
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = $url
Start-Job -ScriptBlock { param($u) Start-Sleep 6; Start-Process $u } -ArgumentList $url | Out-Null
Set-Location $app
dotnet (Join-Path $out 'SalesInventory.Web.dll') --contentRoot $app
