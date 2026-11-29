<#
    start_appium.ps1
    Kiem tra cong 4723 va khoi dong Appium Server (dung driver wincore).
    Chay o Terminal 1: powershell -ExecutionPolicy Bypass -File .\scripts\start_appium.ps1
#>
param(
    [int]$Port = 4723
)

$ErrorActionPreference = "Stop"

if (-not (Get-Command appium -ErrorAction SilentlyContinue)) {
    Write-Error "Khong tim thay lenh 'appium'. Hay cai Node.js roi chay: npm install -g appium && appium driver install wincore"
    exit 1
}

# Kiem tra cong da co tien trinh chiem chua
$tcp = New-Object System.Net.Sockets.TcpClient
try {
    $async = $tcp.BeginConnect("127.0.0.1", $Port, $null, $null)
    $connected = $async.AsyncWaitHandle.WaitOne(500, $false)
    if ($connected -and $tcp.Connected) {
        $tcp.EndConnect($async)
        Write-Host ("[LOI] Cong {0} dang bi chiem!" -f $Port) -ForegroundColor Red
        $wadProc = Get-Process -Name "WinAppDriver" -ErrorAction SilentlyContinue
        if ($wadProc) {
            Write-Host "Phat hien WinAppDriver.exe dang chay thu cong. Hay tat WinAppDriver.exe truoc khi bat Appium Wincore." -ForegroundColor Yellow
        }
        else {
            Write-Host ("Hay kiem tra xem da co mot cua so Appium khac dang chay tren cong {0} hay chua." -f $Port) -ForegroundColor Yellow
        }
        exit 1
    }
}
catch {
    # Cong chua duoc su dung -> an toan de khoi dong Appium
}
finally {
    $tcp.Dispose()
}

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host (" Appium Server (Wincore) dang khoi dong tai http://127.0.0.1:{0}" -f $Port) -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

& appium --port $Port
