<#
    setup_env.ps1
    Tao moi truong ao Python (.venv) va cai dat thu vien tu requirements.txt cho bo test Wincore.
    Chay: powershell -ExecutionPolicy Bypass -File .\scripts\setup_env.ps1
#>
$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$VenvDir = Join-Path $ProjectRoot ".venv"
$VenvPython = Join-Path $VenvDir "Scripts\python.exe"
$Requirements = Join-Path $ProjectRoot "requirements.txt"

if (-not (Get-Command python -ErrorAction SilentlyContinue)) {
    throw "Khong tim thay Python trong PATH. Hay cai Python 3.10+ va chon 'Add python.exe to PATH'."
}

if (-not (Test-Path $VenvPython)) {
    Write-Host "==> Tao virtual environment tai $VenvDir" -ForegroundColor Cyan
    & python -m venv $VenvDir
    if ($LASTEXITCODE -ne 0) { throw "Tao .venv that bai." }
}
else {
    Write-Host "==> Da co .venv tai $VenvDir" -ForegroundColor Green
}

Write-Host "==> Nang cap pip va cai dat thu vien tu requirements.txt" -ForegroundColor Cyan
& $VenvPython -m pip install --upgrade pip
if ($LASTEXITCODE -ne 0) { throw "Nang cap pip that bai." }

& $VenvPython -m pip install -r $Requirements
if ($LASTEXITCODE -ne 0) { throw "Cai dat requirements.txt that bai." }

Write-Host ""
if (-not (Get-Command appium -ErrorAction SilentlyContinue)) {
    Write-Host "[LUU Y] Chua thay Appium CLI trong PATH." -ForegroundColor Yellow
    Write-Host "Hay chay 2 lenh sau (yeu cau Node.js LTS):" -ForegroundColor Yellow
    Write-Host "  npm install -g appium"
    Write-Host "  appium driver install wincore"
}
else {
    Write-Host "[OK] Moi truong Python da san sang. Hay chay .\scripts\check_env.ps1 de kiem tra toan bo." -ForegroundColor Green
}
