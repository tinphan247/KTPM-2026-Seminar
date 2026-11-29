from __future__ import annotations

import time
from appium.webdriver.common.appiumby import AppiumBy
from selenium.common.exceptions import WebDriverException
from selenium.webdriver.common.keys import Keys


def clear_and_type(element, text: str) -> None:
    """
    Xóa sạch nội dung cũ trong TextBox WinForms rồi nhập chuỗi mới.
    Dùng Ctrl+A + Backspace ổn định hơn element.clear() trên Appium Wincore / WinAppDriver.
    """
    element.click()
    element.send_keys(Keys.CONTROL + "a" + Keys.NULL)
    element.send_keys(Keys.BACK_SPACE)
    if text:
        element.send_keys(text)


class LoginPage:
    """Page Object cho màn hình Đăng nhập (winLogin - 'MiniSum - Dang nhap')."""

    WINDOW_TITLE = "MiniSum - Dang nhap"

    def __init__(self, driver) -> None:
        self.driver = driver

    @property
    def txt_user(self):
        return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "txtUser")

    @property
    def txt_pass(self):
        return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "txtPass")

    @property
    def btn_login(self):
        return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "btnLogin")

    @property
    def lbl_message(self):
        return self.driver.find_element(AppiumBy.ACCESSIBILITY_ID, "lblMessage")

    def enter_username(self, username: str) -> None:
        clear_and_type(self.txt_user, username)

    def enter_password(self, password: str) -> None:
        clear_and_type(self.txt_pass, password)

    def click_login(self) -> None:
        self.btn_login.click()

    def login(self, username: str, password: str) -> None:
        self.enter_username(username)
        self.enter_password(password)
        self.click_login()

    def get_message(self) -> str:
        try:
            return (self.lbl_message.text or "").strip()
        except WebDriverException:
            return ""

    def wait_for_message(self, expected: str, timeout: float = 3.0) -> str:
        """Explicit Wait chờ nội dung lblMessage khớp chuỗi kỳ vọng."""
        deadline = time.time() + timeout
        last_text = ""

        while time.time() < deadline:
            last_text = self.get_message()
            if last_text == expected:
                return last_text
            time.sleep(0.1)

        return last_text

    def is_displayed(self) -> bool:
        """Kiểm tra màn hình Đăng nhập đã hiển thị đầy đủ (dùng sau khi khởi động hoặc sau Logout)."""
        try:
            return self.txt_user.is_displayed() and self.btn_login.is_displayed()
        except WebDriverException:
            return False
