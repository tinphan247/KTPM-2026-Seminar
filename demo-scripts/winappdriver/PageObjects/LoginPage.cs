using System;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium.Windows;
using OpenQA.Selenium.Support.UI;

namespace MiniSumTests.PageObjects
{
    public class LoginPage
    {
        private readonly WindowsDriver<WindowsElement> _driver;

        public LoginPage(WindowsDriver<WindowsElement> driver)
        {
            _driver = driver;
        }

        private WindowsElement FindByIdOrName(string accessibilityId, string fallbackName)
        {
            try
            {
                return _driver.FindElementByAccessibilityId(accessibilityId);
            }
            catch (WebDriverException)
            {
                return _driver.FindElementByName(fallbackName);
            }
        }

        public WindowsElement TxtUser => FindByIdOrName("txtUser", "Tai khoan:");
        public WindowsElement TxtPass => FindByIdOrName("txtPass", "Mat khau:");
        public WindowsElement BtnLogin => FindByIdOrName("btnLogin", "DANG NHAP");

        public WindowsElement LblMessage
        {
            get
            {
                try
                {
                    return _driver.FindElementByAccessibilityId("lblMessage");
                }
                catch (WebDriverException)
                {
                    return _driver.FindElementByXPath(
                        "//Text[contains(@Name, 'Sai') or contains(@Name, 'tai khoan') or contains(@Name, 'thanh cong') or contains(@Name, 'Vui long') or contains(@Name, 'khong duoc de trong')]"
                    );
                }
            }
        }

        private static void ClearAndType(WindowsElement element, string text)
        {
            element.Click();
            element.Clear();
            if (!string.IsNullOrEmpty(element.Text))
            {
                element.SendKeys(Keys.Control + "a" + Keys.Control);
                element.SendKeys(Keys.Backspace);
            }
            if (!string.IsNullOrEmpty(text))
            {
                element.SendKeys(text);
            }
        }

        public void EnterUsername(string username)
        {
            ClearAndType(TxtUser, username);
        }

        public void EnterPassword(string password)
        {
            ClearAndType(TxtPass, password);
        }

        public void ClickLogin()
        {
            BtnLogin.Click();
        }

        public void Login(string username, string password)
        {
            EnterUsername(username);
            EnterPassword(password);
            ClickLogin();
        }

        public string GetMessage()
        {
            try
            {
                return (LblMessage.Text ?? string.Empty).Trim();
            }
            catch (WebDriverException)
            {
                return string.Empty;
            }
        }

        public string WaitForMessage(string expectedMessage, int timeoutSeconds = 5)
        {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(timeoutSeconds))
            {
                PollingInterval = TimeSpan.FromMilliseconds(100)
            };
            wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException), typeof(WebDriverException));

            string lastText = string.Empty;
            try
            {
                wait.Until(_ =>
                {
                    lastText = GetMessage();
                    return string.Equals(lastText, expectedMessage, StringComparison.Ordinal);
                });
            }
            catch (WebDriverTimeoutException)
            {
                // Trả về giá trị đọc được gần nhất để Assert báo rõ sự khác biệt
            }

            return lastText;
        }

        public string WaitForNonEmptyMessage(int timeoutSeconds = 5)
        {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(timeoutSeconds))
            {
                PollingInterval = TimeSpan.FromMilliseconds(100)
            };
            wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException), typeof(WebDriverException));

            string lastText = string.Empty;
            try
            {
                wait.Until(_ =>
                {
                    lastText = GetMessage();
                    return !string.IsNullOrWhiteSpace(lastText);
                });
            }
            catch (WebDriverTimeoutException)
            {
            }

            return lastText;
        }

        public bool IsDisplayed()
        {
            try
            {
                return TxtUser.Displayed && BtnLogin.Displayed;
            }
            catch (WebDriverException)
            {
                return false;
            }
        }
    }
}
