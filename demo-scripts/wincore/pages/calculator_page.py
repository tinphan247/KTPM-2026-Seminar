from __future__ import annotations

import time
from appium.webdriver.common.appiumby import AppiumBy
from selenium.common.exceptions import WebDriverException

from pages.login_page import clear_and_type


class CalculatorPage:
    """Page Object cho màn hình Tính tổng (winMain - 'MiniSum - Tinh tong')."""

    WINDOW_TITLE = "MiniSum - Tinh tong"

    def __init__(self, driver) -> None:
        self.driver = driver

    @property
    def txt_a(self):
        return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "txtA")

    @property
    def txt_b(self):
        return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "txtB")

    @property
    def btn_sum(self):
        try:
            return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "btnSum")
        except WebDriverException:
            return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "btnCalculate")

    @property
    def lbl_result(self):
        return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "lblResult")

    @property
    def lbl_error(self):
        return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "lblError")

    @property
    def btn_logout(self):
        try:
            return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "btnLogout")
        except WebDriverException:
            return self.driver.find_element(AppiumBy.NAME, "DANG XUAT")

    def is_displayed(self) -> bool:
        """Kiểm tra màn hình Tính tổng đã hiển thị sẵn sàng."""
        try:
            return self.txt_a.is_displayed() and self.btn_sum.is_displayed()
        except WebDriverException:
            return False

    def calculate_sum(self, a: str, b: str) -> None:
        """Nhập hai số A, B và bấm nút TÍNH TỔNG."""
        clear_and_type(self.txt_a, a)
        clear_and_type(self.txt_b, b)
        self.btn_sum.click()

    def logout(self) -> None:
        """Bấm nút ĐĂNG XUẤT (btnLogout) để quay lại màn hình Đăng nhập."""
        self.btn_logout.click()

    def get_full_result_text(self) -> str:
        """Lấy toàn bộ chuỗi kết quả (Ví dụ: 'Ket qua: 15 + 25 = 40')."""
        try:
            return (self.lbl_result.text or "").strip()
        except WebDriverException:
            return ""

    def get_error_text(self) -> str:
        """Lấy nội dung nhãn lỗi lblError (MiniSum_v3)."""
        try:
            return (self.lbl_error.text or "").strip()
        except WebDriverException:
            return ""

    def wait_for_feedback(self, timeout: float = 3.0) -> tuple[str, str]:
        """Explicit Wait chờ lblResult hoặc lblError có nội dung sau khi bấm Tính tổng."""
        deadline = time.time() + timeout
        result_text = ""
        error_text = ""

        while time.time() < deadline:
            result_text = self.get_full_result_text()
            error_text = self.get_error_text()
            if result_text or error_text:
                return result_text, error_text
            time.sleep(0.1)

        return result_text, error_text
