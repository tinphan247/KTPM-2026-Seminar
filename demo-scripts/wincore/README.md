# MiniSum v3 — Desktop Automation Testing (Appium Wincore + Python Pytest)

Bộ kiểm thử tự động cho ứng dụng desktop WinForms (.NET 8) `case-study-app/MiniSum_v3.exe` sử dụng **Appium Wincore (`automationName = Wincore`)**, **Python Pytest**, **Page Object Model (POM)**, Data-Driven từ Excel và tự động chụp ảnh lỗi vào báo cáo HTML.

---

## 1. Cấu trúc thư mục

```text
demo-scripts/wincore/
├── data/
│   └── BVA_TC.xlsx             # 12 ca kiểm thử giá trị biên BVA
├── pages/
│   ├── __init__.py
│   ├── login_page.py           # POM màn hình Đăng nhập (winLogin)
│   └── calculator_page.py      # POM màn hình Tính tổng (winMain + btnLogout)
├── tests/
│   ├── __init__.py
│   ├── conftest.py             # Fixture Appium Wincore, Explicit Wait, hook chụp ảnh
│   ├── test_login.py           # 2 TC Login (pass/fail) + 1 TC demo_fail
│   ├── test_bva.py             # 12 TC BVA đọc từ data/BVA_TC.xlsx
│   └── test_e2e.py             # TC E2E Happy Path: Login -> 15+25=40 -> Logout -> Login
├── scripts/
│   ├── setup_env.ps1           # Tạo .venv và cài thư viện từ requirements.txt
│   ├── check_env.ps1           # Kiểm tra môi trường (Node, Appium Wincore, Python, AUT)
│   ├── start_appium.ps1        # Khởi động Appium Server trên cổng 4723
│   └── run_tests.ps1           # Chạy test theo chế độ (pass, e2e, login, bva, full, demo_fail)
├── screenshots/
│   ├── errors/                 # Ảnh minh chứng các ca lỗi/negative
│   └── failures/               # Ảnh tự động chụp khi có TC bị FAIL
├── reports/                    # Báo cáo pytest-html tự chứa (--self-contained-html)
├── pytest.ini
├── requirements.txt
└── README.md
```

---

## 2. Kịch bản kiểm thử

| File | Nội dung |
|---|---|
| `tests/test_login.py` | Kiểm tra đăng nhập thành công (`admin`/`1234`), đăng nhập thất bại (`admin`/`1`) kèm chụp ảnh minh chứng, và 1 TC `demo_fail` minh họa auto-screenshot khi FAIL. |
| `tests/test_bva.py` | Data-Driven Testing đọc 12 ca kiểm thử biên miền `[-99, 99]` từ `data/BVA_TC.xlsx` qua `CalculatorPage`. |
| `tests/test_e2e.py` | Kịch bản **End-to-End (E2E) Happy Path** theo chuẩn POM: `Login ("admin", "1234")` → xác minh `Dang nhap thanh cong` → Explicit Wait chuyển sang `MiniSum - Tinh tong` → tính `15 + 25` → xác minh `Ket qua: 15 + 25 = 40` → bấm `btnLogout` → Explicit Wait quay về `MiniSum - Dang nhap` → xác minh `login_page.is_displayed()`. |

---

## 3. Hướng dẫn chạy nhanh

1. **Cài đặt môi trường Python & kiểm tra công cụ** (chạy 1 lần):
   ```powershell
   cd demo-scripts\wincore
   powershell -ExecutionPolicy Bypass -File .\scripts\setup_env.ps1
   powershell -ExecutionPolicy Bypass -File .\scripts\check_env.ps1
   ```
   *(Cài Appium Wincore nếu chưa có: `npm install -g appium` và `appium driver install wincore`)*

2. **Terminal 1 — Bật Appium Server (Wincore):**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\start_appium.ps1
   ```

3. **Terminal 2 — Chạy kiểm thử & mở báo cáo HTML:**
   ```powershell
   # Chạy riêng kịch bản E2E (Login -> Calculate -> Verify -> Logout)
   powershell -ExecutionPolicy Bypass -File .\scripts\run_tests.ps1 -Mode e2e -OpenReport

   # Chạy toàn bộ bộ test PASS (Login + 12 BVA + E2E)
   powershell -ExecutionPolicy Bypass -File .\scripts\run_tests.ps1 -Mode pass -Clean -OpenReport

   # Chạy cả test demo_fail để kiểm tra tự động chụp ảnh lỗi
   powershell -ExecutionPolicy Bypass -File .\scripts\run_tests.ps1 -Mode full -OpenReport
   ```
