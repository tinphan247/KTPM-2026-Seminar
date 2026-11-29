import pytest

from pages import CalculatorPage, LoginPage
from tests.conftest import wait_and_switch_window


@pytest.mark.e2e
def test_e2e_login_calculate_verify_logout_success(app_driver):
    """
    Kịch bản End-to-End (E2E) Happy Path theo chuẩn Page Object Model (POM):
    Login -> Calculate (15 + 25 = 40) -> Verify -> Logout -> Verify Login.
    """
    # Bước 1: Fixture app_driver đã khởi tạo session Appium Wincore tới MiniSum
    login_page = LoginPage(app_driver)
    assert login_page.is_displayed(), "Man hinh Dang nhap (winLogin) chua san sang."

    # Bước 2: Đăng nhập hợp lệ với admin / 1234 và xác minh thông báo
    login_page.login("admin", "1234")
    login_msg = login_page.wait_for_message("Dang nhap thanh cong", timeout=3.0)
    assert login_msg == "Dang nhap thanh cong", (
        f"Thong bao dang nhap khong khop: {login_msg!r}"
    )

    # Bước 3: Chờ chuyển màn hình bằng Explicit Wait và switch sang cửa sổ MiniSum - Tinh tong
    wait_and_switch_window(app_driver, CalculatorPage.WINDOW_TITLE, timeout=10.0)
    calc_page = CalculatorPage(app_driver)
    assert calc_page.is_displayed(), "Man hinh Tinh tong (CalculatorPage) chua hien thi."

    # Bước 4: Tính tổng hợp lệ 15 + 25 và xác minh chuỗi kết quả đầy đủ
    calc_page.calculate_sum("15", "25")
    actual_result, actual_error = calc_page.wait_for_feedback(timeout=3.0)
    assert actual_error == "", f"Khong ky vong loi nhung nhan: {actual_error!r}"
    assert actual_result == "Ket qua: 15 + 25 = 40", (
        f"Ket qua tinh tong khong khop: {actual_result!r}"
    )

    # Bước 5: Đăng xuất (click btnLogout)
    calc_page.logout()

    # Bước 6: Chờ bằng Explicit Wait & switch window handle quay về cửa sổ MiniSum - Dang nhap
    wait_and_switch_window(app_driver, LoginPage.WINDOW_TITLE, timeout=10.0)
    login_page = LoginPage(app_driver)
    assert login_page.is_displayed(), (
        "Khong quay ve man hinh Dang nhap sau khi bam DANG XUAT."
    )

    # Bước 7: Fixture teardown sẽ đóng session và dọn sạch tiến trình MiniSum
