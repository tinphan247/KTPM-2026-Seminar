import pytest

from pages import CalculatorPage, LoginPage
from tests.conftest import capture_evidence_screenshot, wait_and_switch_window


def test_login_success(app_driver):
    """TC_LOGIN_01: admin / 1234 -> Dang nhap thanh cong -> chuyen sang man hinh Tinh tong."""
    login_page = LoginPage(app_driver)
    assert login_page.is_displayed(), "Man hinh Dang nhap chua san sang."

    login_page.login("admin", "1234")

    # App giữ màn hình Login trong 1000 ms để test runner kịp đọc lblMessage
    msg = login_page.wait_for_message("Dang nhap thanh cong", timeout=3.0)
    assert msg == "Dang nhap thanh cong"

    # Chờ chuyển màn hình bằng Explicit Wait sang cửa sổ Tính tổng
    wait_and_switch_window(app_driver, CalculatorPage.WINDOW_TITLE, timeout=10.0)
    calc_page = CalculatorPage(app_driver)
    assert app_driver.title == CalculatorPage.WINDOW_TITLE
    assert calc_page.is_displayed()


def test_login_failed(app_driver, request):
    """TC_LOGIN_02: admin / 1 -> bao loi 'Sai tai khoan hoac mat khau' va chu dong chup anh."""
    login_page = LoginPage(app_driver)
    login_page.login("admin", "1")

    actual_msg = login_page.wait_for_message("Sai tai khoan hoac mat khau", timeout=3.0)

    capture_evidence_screenshot(
        app_driver,
        request,
        filename_stem="login_failed_admin_1",
        label="Minh chung loi Login (admin/1)",
    )

    assert actual_msg == "Sai tai khoan hoac mat khau"
    assert app_driver.title == LoginPage.WINDOW_TITLE


@pytest.mark.demo_fail
def test_login_failed_demo_auto_screenshot(app_driver):
    """
    TC DEMO: Cố tình kỳ vọng sai ('Dang nhap thanh cong' khi nhập admin/1)
    để minh họa hook pytest_runtest_makereport tự động chụp ảnh khi FAIL.
    """
    login_page = LoginPage(app_driver)
    login_page.login("admin", "1")

    actual_msg = login_page.wait_for_message("Sai tai khoan hoac mat khau", timeout=3.0)
    assert actual_msg == "Dang nhap thanh cong", (
        f"Demo Auto-Screenshot khi FAIL: ky vong 'Dang nhap thanh cong' "
        f"nhung thuc te nhan '{actual_msg}'"
    )
