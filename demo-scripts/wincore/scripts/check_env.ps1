<#
    check_env.ps1
    Kiem tra toan bo cong cu can thiet cho du an MiniSum_v3 Automation (Appium Wincore + Python Pytest).
    Chay: powershell -ExecutionPolicy Bypass -File .\scripts\check_env.ps1
#>
$ErrorActionPreference = "Continue"

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$RepoRoot = Split-Path -Parent (Split-Path -Parent $ProjectRoot)
$script:missingCount = 0
$script:warnCount = 0

function Write-Check {
    param(
        [ValidateSet("OK", "WARN", "MISSING")]
        [string]$Status,
        [string]$Name,
        [string]$Detail
    )
    if ($Status -eq "OK") {
        Write-Host ("[OK]      {0,-32} {1}" -f $Name, $Detail) -ForegroundColor Green
    }
    elseif ($Status -eq "WARN") {
        Write-Host ("[WARN]    {0,-32} {1}" -f $Name, $Detail) -ForegroundColor Yellow
        $script:warnCount++
    }
    else {
        Write-Host ("[MISSING] {0,-32} {1}" -f $Name, $Detail) -ForegroundColor Red
        $script:missingCount++
    }
}

Write-Host "=== Kiem tra moi truong MiniSum_v3 Automation (Appium Wincore) ===" -ForegroundColor Cyan
Write-Host ("Thu muc du an: {0}" -f $ProjectRoot)
Write-Host ""

# 1. Windows Developer Mode
$devKey = Get-ItemProperty -Path "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock" -ErrorAction SilentlyContinue
if ($null -ne $devKey -and $devKey.AllowDevelopmentWithoutDevLicense -eq 1) {
    Write-Check -Status "OK" -Name "Windows Developer Mode" -Detail "Da bat (AllowDevelopmentWithoutDevLicense = 1)"
}
else {
    Write-Check -Status "MISSING" -Name "Windows Developer Mode" -Detail "Chua bat. Hay bat trong Settings -> For developers"
}

# 2. .NET Desktop Runtime 8.0
$dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
if ($null -ne $dotnetCmd) {
    $runtimes = & dotnet --list-runtimes 2>$null | Select-String "Microsoft\.WindowsDesktop\.App 8\."
    if ($runtimes) {
        $first = ($runtimes | Select-Object -First 1).ToString().Trim()
        Write-Check -Status "OK" -Name ".NET Desktop Runtime 8" -Detail $first
    }
    else {
        Write-Check -Status "MISSING" -Name ".NET Desktop Runtime 8" -Detail "Thieu Microsoft.WindowsDesktop.App 8.x"
    }
}
else {
    Write-Check -Status "MISSING" -Name ".NET CLI / Runtime" -Detail "Khong tim thay lenh dotnet"
}

# 3. Node.js & Appium + Wincore Driver
$nodeCmd = Get-Command node -ErrorAction SilentlyContinue
if ($nodeCmd) {
    $nodeVer = (& node --version 2>$null).Trim()
    Write-Check -Status "OK" -Name "Node.js" -Detail $nodeVer
}
else {
    Write-Check -Status "MISSING" -Name "Node.js" -Detail "Chua cai Node.js LTS"
}

$appiumCmd = Get-Command appium -ErrorAction SilentlyContinue
if ($appiumCmd) {
    $appiumVer = (& appium --version 2>$null | Out-String).Trim()
    if (-not $appiumVer) { $appiumVer = "Da cai dat (khong doc duoc version trong moi truong hien tai)" }
    Write-Check -Status "OK" -Name "Appium CLI" -Detail $appiumVer

    $driverList = (& appium driver list --installed 2>&1 | Out-String)
    if ($driverList -match "wincore@") {
        Write-Check -Status "OK" -Name "Appium Wincore Driver" -Detail "wincore driver da duoc cai dat"
    }
    elseif ($driverList -match "windows@") {
        Write-Check -Status "WARN" -Name "Appium Wincore Driver" -Detail "Chi thay windows driver cu; nen cai them: appium driver install wincore"
    }
    elseif ($driverList -match "EPERM|operation not permitted") {
        Write-Check -Status "WARN" -Name "Appium Wincore Driver" -Detail "Khong doc duoc cache Appium do quyen thu muc; hay kiem tra bang PowerShell thuong"
    }
    else {
        Write-Check -Status "MISSING" -Name "Appium Wincore Driver" -Detail "Chua cai. Chay: appium driver install wincore"
    }
}
else {
    Write-Check -Status "MISSING" -Name "Appium CLI" -Detail "Chua cai. Chay: npm install -g appium"
}

# 4. Python & .venv packages
$pythonCmd = Get-Command python -ErrorAction SilentlyContinue
if ($pythonCmd) {
    $pyVer = (& python --version 2>&1 | Out-String).Trim()
    Write-Check -Status "OK" -Name "Python (System)" -Detail $pyVer
}
else {
    Write-Check -Status "MISSING" -Name "Python (System)" -Detail "Khong tim thay python trong PATH"
}

$venvPy = Join-Path $ProjectRoot ".venv\Scripts\python.exe"
if (Test-Path $venvPy) {
    Write-Check -Status "OK" -Name "Python .venv" -Detail $venvPy
    $pipList = (& $venvPy -m pip list 2>$null | Out-String)
    foreach ($pkg in @("Appium-Python-Client", "pytest", "openpyxl", "pytest-html")) {
        if ($pipList -match ("(?im)^{0}\s+" -f [regex]::Escape($pkg))) {
            Write-Check -Status "OK" -Name ("Package: " + $pkg) -Detail "Da cai trong .venv"
        }
        else {
            Write-Check -Status "MISSING" -Name ("Package: " + $pkg) -Detail "Chua cai. Chay .\scripts\setup_env.ps1"
        }
    }
}
else {
    Write-Check -Status "WARN" -Name "Python .venv" -Detail "Chua tao .venv. Hay chay: .\scripts\setup_env.ps1"
}

# 5. AUT & Test Data
$exePath = Join-Path $RepoRoot "case-study-app\MiniSum_v3.exe"
if (Test-Path $exePath) {
    Write-Check -Status "OK" -Name "AUT (MiniSum_v3.exe)" -Detail $exePath
}
else {
    Write-Check -Status "MISSING" -Name "AUT (MiniSum_v3.exe)" -Detail "Thieu case-study-app\MiniSum_v3.exe"
}

$excelPath = Join-Path $ProjectRoot "data\BVA_TC.xlsx"
if (Test-Path $excelPath) {
    Write-Check -Status "OK" -Name "Test Data (BVA_TC.xlsx)" -Detail $excelPath
}
else {
    Write-Check -Status "MISSING" -Name "Test Data (BVA_TC.xlsx)" -Detail "Thieu data\BVA_TC.xlsx"
}

Write-Host ""
Write-Host ("Tong ket: {0} thieu (MISSING), {1} canh bao (WARN)" -f $script:missingCount, $script:warnCount) -ForegroundColor Cyan
if ($script:missingCount -gt 0) {
    exit 1
}
