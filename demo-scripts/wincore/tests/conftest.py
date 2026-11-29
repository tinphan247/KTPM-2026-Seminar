from __future__ import annotations

import base64
import os
import re
import subprocess
import time
from pathlib import Path

import pytest
from appium import webdriver
from appium.options.windows import WindowsOptions
from selenium.common.exceptions import WebDriverException

from pages import CalculatorPage, LoginPage

try:
    from pytest_html import extras as html_extras
except ImportError:
    html_extras = None

PROJECT_ROOT = Path(__file__).resolve().parent.parent
REPO_ROOT = PROJECT_ROOT.parent.parent

MINISUM_EXE = Path(
    os.environ.get(
        "MINISUM_EXE",
        REPO_ROOT / "case-study-app" / "MiniSum_v3.exe",
    )
)
BVA_EXCEL = Path(
    os.environ.get(
        "BVA_EXCEL",
        PROJECT_ROOT / "data" / "BVA_TC.xlsx",
    )
)
APPIUM_URL = os.environ.get("APPIUM_URL", "http://127.0.0.1:4723")
APPIUM_AUTOMATION_NAME = os.environ.get("APPIUM_AUTOMATION_NAME", "Wincore")

ERROR_SCREENSHOT_DIR = PROJECT_ROOT / "screenshots" / "errors"
FAIL_SCREENSHOT_DIR = PROJECT_ROOT / "screenshots" / "failures"

ERROR_SCREENSHOT_DIR.mkdir(parents=True, exist_ok=True)
FAIL_SCREENSHOT_DIR.mkdir(parents=True, exist_ok=True)


def _safe_filename(name: str) -> str:
    """Chuyển tên test hoặc mô tả thành tên file an toàn trên Windows."""
    return re.sub(r"[^A-Za-z0-9._-]+", "_", name).strip("_")


def kill_lingering_minisum() -> None:
    """
    Dọn tiến trình MiniSum còn sót lại.
    Lý do: sau khi Login thành công, LoginForm gọi Hide() thay vì Close(),
    nên đóng CalculatorForm bằng driver.quit() đôi khi vẫn còn tiến trình chạy ngầm.
    """
    for exe_name in ("MiniSum_v3.exe", "MiniSum_v2.exe", "MiniSum.exe"):
        subprocess.run(
            ["taskkill", "/F", "/IM", exe_name],
            capture_output=True,
            check=False,
        )


def create_minisum_driver() -> webdriver.Remote:
    """Khởi tạo phiên Appium Wincore mở mới MiniSum_v3.exe."""
    if not MINISUM_EXE.exists():
        raise FileNotFoundError(f"Khong tim thay file ung dung: {MINISUM_EXE}")

    options = WindowsOptions()
    options.platform_name = "Windows"
    options.automation_name = APPIUM_AUTOMATION_NAME
    options.app = str(MINISUM_EXE)
    options.app_working_dir = str(MINISUM_EXE.parent)
    options.set_capability("appium:createSessionTimeout", 15000)

    driver = webdriver.Remote(command_executor=APPIUM_URL, options=options)
    driver.implicitly_wait(2)
    return driver


def wait_and_switch_window(
    driver: webdriver.Remote,
    expected_title: str,
    timeout: float = 10.0,
) -> None:
    """
    Explicit Wait chờ cửa sổ có tiêu đề expected_title xuất hiện và switch sang window handle đó.
    Không dùng sleep cứng cố định.
    """
    deadline = time.time() + timeout
    last_titles: list[str] = []

    while time.time() < deadline:
        current_titles: list[str] = []
        for handle in driver.window_handles:
            try:
                driver.switch_to.window(handle)
                title = (driver.title or "").strip()
                current_titles.append(title)
                if title == expected_title:
                    return
            except WebDriverException:
                # Bỏ qua handle của form đang ở trạng thái Hide() hoặc vừa đóng
                continue
        last_titles = current_titles
        time.sleep(0.2)

    raise TimeoutError(
        f"Het thoi gian cho cua so '{expected_title}'. Cac cua so thay duoc: {last_titles}"
    )


def capture_evidence_screenshot(
    driver: webdriver.Remote,
    request: pytest.FixtureRequest,
    filename_stem: str,
    label: str,
) -> Path:
    """
    Chủ động chụp ảnh màn hình minh chứng, lưu file PNG vào screenshots/errors/
    và gắn vào báo cáo pytest-html.
    """
    safe_stem = _safe_filename(filename_stem)
    out_path = ERROR_SCREENSHOT_DIR / f"{safe_stem}.png"

    png_bytes = driver.get_screenshot_as_png()
    out_path.write_bytes(png_bytes)

    b64_img = base64.b64encode(png_bytes).decode("utf-8")
    evidences = getattr(request.node, "_evidence_screenshots", [])
    evidences.append((label, b64_img))
    request.node._evidence_screenshots = evidences
    return out_path


@pytest.hookimpl(hookwrapper=True)
def pytest_runtest_makereport(item, call):
    """
    Hook của pytest:
    1. Gắn các ảnh bằng chứng đã chủ động chụp vào báo cáo pytest-html.
    2. Nếu test bị FAIL trong pha thực thi ('call'), tự động chụp màn hình
       lưu vào screenshots/failures/ và nhúng vào báo cáo pytest-html.
    """
    outcome = yield
    report = outcome.get_result()

    if report.when != "call":
        return

    extras = getattr(report, "extras", [])

    for label, b64_img in getattr(item, "_evidence_screenshots", []):
        if html_extras is not None:
            extras.append(html_extras.png(b64_img, name=label))

    if report.failed:
        driver = item.funcargs.get("app_driver") or item.funcargs.get("calc_driver")
        if driver is not None:
            safe_name = _safe_filename(item.name)
            fail_path = FAIL_SCREENSHOT_DIR / f"{safe_name}.png"
            try:
                png_bytes = driver.get_screenshot_as_png()
                fail_path.write_bytes(png_bytes)
                if html_extras is not None:
                    b64_fail = base64.b64encode(png_bytes).decode("utf-8")
                    extras.append(
                        html_extras.png(
                            b64_fail,
                            name=f"Auto Screenshot FAILED: {safe_name}",
                        )
                    )
            except Exception as exc:
                print(f"[WARN] Khong the chup anh tu dong khi FAIL: {exc}")

    report.extras = extras


@pytest.fixture(scope="function")
def app_driver():
    """Fixture mở mới MiniSum_v3 cho từng ca kiểm thử Login / E2E."""
    kill_lingering_minisum()
    driver = create_minisum_driver()
    try:
        yield driver
    finally:
        try:
            driver.quit()
        except Exception:
            pass
        kill_lingering_minisum()


@pytest.fixture(scope="module")
def calc_driver():
    """
    Fixture dùng chung cho 12 ca BVA:
    Đăng nhập sẵn 1 lần bằng admin/1234 và chuyển sang cửa sổ Tính tổng.
    """
    kill_lingering_minisum()
    driver = create_minisum_driver()
    try:
        login_page = LoginPage(driver)
        login_page.login("admin", "1234")

        wait_and_switch_window(driver, CalculatorPage.WINDOW_TITLE, timeout=10.0)
        calc_page = CalculatorPage(driver)
        assert calc_page.is_displayed(), "Khong the chuyen sang man hinh Tinh tong."
        yield driver
    finally:
        try:
            driver.quit()
        except Exception:
            pass
        kill_lingering_minisum()
