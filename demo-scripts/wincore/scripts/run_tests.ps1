<#
    run_tests.ps1
    Chay bo kiem thu tu dong MiniSum_v3 bang Appium Wincore + Python Pytest (Login, BVA, E2E)
    va xuat bao cao HTML kem anh chup loi.
    Vi du:
      .\scripts\run_tests.ps1 -Mode e2e -OpenReport
      .\scripts\run_tests.ps1 -Mode pass -Clean -OpenReport
      .\scripts\run_tests.ps1 -Mode full -OpenReport
      .\scripts\run_tests.ps1 -Mode demo_fail -OpenReport
#>
param(
    [ValidateSet("pass", "full", "login", "bva", "e2e", "demo_fail")]
    [string]$Mode = "pass",
    [switch]$Clean,
    [switch]$OpenReport,
    [int]$AppiumPort = 4723
)

$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$ReportsDir = Join-Path $ProjectRoot "reports"
$ErrShotsDir = Join-Path $ProjectRoot "screenshots\errors"
$FailShotsDir = Join-Path $ProjectRoot "screenshots\failures"

foreach ($dir in @($ReportsDir, $ErrShotsDir, $FailShotsDir)) {
    if (-not (Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
}

# Kiem tra Appium Server dang lang nghe tren cong $AppiumPort
$tcp = New-Object System.Net.Sockets.TcpClient
$appiumReady = $false
try {
    $async = $tcp.BeginConnect("127.0.0.1", $AppiumPort, $null, $null)
    if ($async.AsyncWaitHandle.WaitOne(1000, $false) -and $tcp.Connected) {
        $tcp.EndConnect($async)
        $appiumReady = $true
    }
}
catch {
    $appiumReady = $false
}
finally {
    $tcp.Dispose()
}

if (-not $appiumReady) {
    Write-Host ("[LOI] Chua thay Appium Server tren 127.0.0.1:{0}." -f $AppiumPort) -ForegroundColor Red
    Write-Host "Hay mo mot Terminal khac va chay truoc: .\scripts\start_appium.ps1" -ForegroundColor Yellow
    exit 1
}

if ($Clean) {
    Write-Host "==> Don sach anh chup va bao cao cu..." -ForegroundColor Cyan
    Get-ChildItem -Path $ErrShotsDir -Filter "*.png" -ErrorAction SilentlyContinue | Remove-Item -Force
    Get-ChildItem -Path $FailShotsDir -Filter "*.png" -ErrorAction SilentlyContinue | Remove-Item -Force
    Get-ChildItem -Path $ReportsDir -Filter "*.html" -ErrorAction SilentlyContinue | Remove-Item -Force
}

$venvPy = Join-Path $ProjectRoot ".venv\Scripts\python.exe"
$pythonExe = if (Test-Path $venvPy) { $venvPy } else { "python" }

$reportName = "report_{0}.html" -f $Mode
$reportPath = Join-Path $ReportsDir $reportName

$pytestArgs = @("-m", "pytest", "-v")
switch ($Mode) {
    "pass"      { $pytestArgs += @("-m", "not demo_fail") }
    "full"      { }
    "login"     { $pytestArgs += @("tests\test_login.py", "-m", "not demo_fail") }
    "bva"       { $pytestArgs += @("tests\test_bva.py") }
    "e2e"       { $pytestArgs += @("tests\test_e2e.py") }
    "demo_fail" { $pytestArgs += @("-m", "demo_fail") }
}
$pytestArgs += @("--html=$reportPath", "--self-contained-html")

Write-Host ("==> Chay che do '{0}' voi {1}" -f $Mode, $pythonExe) -ForegroundColor Cyan
Write-Host ("==> Bao cao se luu tai: {0}" -f $reportPath) -ForegroundColor Cyan

Push-Location $ProjectRoot
try {
    & $pythonExe @pytestArgs
    $exitCode = $LASTEXITCODE
}
finally {
    Pop-Location
}

Write-Host ""
Write-Host ("Anh loi (evidence): {0}" -f $ErrShotsDir)
Write-Host ("Anh FAIL tu dong : {0}" -f $FailShotsDir)
Write-Host ("Bao cao HTML     : {0}" -f $reportPath)

if ($OpenReport -and (Test-Path $reportPath)) {
    Start-Process $reportPath
}

exit $exitCode
