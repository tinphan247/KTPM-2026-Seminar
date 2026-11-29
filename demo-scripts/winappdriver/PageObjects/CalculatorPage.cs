using System;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium.Windows;
using OpenQA.Selenium.Support.UI;

namespace MiniSumTests.PageObjects
{
    public class CalculatorPage
    {
        private readonly WindowsDriver<WindowsElement> _driver;

        public CalculatorPage(WindowsDriver<WindowsElement> driver)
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
                try
                {
                    return _driver.FindElementByName(fallbackName);
                }
                catch (WebDriverException)
                {
                    return _driver.FindElementByXPath($"//*[@AutomationId='{accessibilityId}' or @Name='{fallbackName}']");
                }
            }
        }

        // 1. Ô nhập Số A
        public WindowsElement TxtA => FindByIdOrName("txtA", "So A:");

        // 2. Ô nhập Số B
        public WindowsElement TxtB => FindByIdOrName("txtB", "So B:");

        // 3. Nút Tính tổng (v1/v3 là btnSum, v2 là btnCalculate)
        public WindowsElement BtnSum
        {
            get
            {
                try
                {
                    return _driver.FindElementByAccessibilityId("btnSum");
                }
                catch (WebDriverException)
                {
                    try
                    {
                        return _driver.FindElementByAccessibilityId("btnCalculate");
                    }
                    catch (WebDriverException)
                    {
                        return _driver.FindElementByName("TINH TONG");
                    }
                }
            }
        }

        // 4. Nhãn Kết quả
        public WindowsElement LblResult
        {
            get
            {
                try
                {
                    return _driver.FindElementByAccessibilityId("lblResult");
                }
                catch (WebDriverException)
                {
                    return _driver.FindElementByXPath("//Text[contains(@Name, 'Ket qua:')]");
                }
            }
        }

        // 5. Nhãn Lỗi (có trên MiniSum_v3)
        public WindowsElement LblError => _driver.FindElementByAccessibilityId("lblError");

        // 6. Nút Đăng xuất
        public WindowsElement BtnLogout => FindByIdOrName("btnLogout", "DANG XUAT");

        private static void ClearAndType(WindowsElement element, string text)
        {
            element.Click();
            element.Clear();
            if (!string.IsNullOrEmpty(text))
            {
                element.SendKeys(text);
            }
        }

        /// <summary>
        /// Kiểm tra màn hình Tính tổng đã hiển thị sẵn sàng chưa
        /// </summary>
        public bool IsDisplayed()
        {
            try
            {
                return TxtA.Displayed && BtnSum.Displayed;
            }
            catch (WebDriverException)
            {
                return false;
            }
        }

        /// <summary>
        /// Thực hiện nhập hai số A, B và bấm nút TÍNH TỔNG
        /// </summary>
        public void CalculateSum(string a, string b)
        {
            ClearAndType(TxtA, a);
            ClearAndType(TxtB, b);
            BtnSum.Click();
        }

        /// <summary>
        /// Bấm nút ĐĂNG XUẤT để quay lại màn hình Đăng nhập
        /// </summary>
        public void Logout()
        {
            BtnLogout.Click();
        }

        /// <summary>
        /// Lấy toàn bộ chuỗi kết quả (Ví dụ: "Ket qua: 15 + 25 = 40")
        /// </summary>
        public string GetFullResultText()
        {
            try
            {
                return (LblResult.Text ?? string.Empty).Trim();
            }
            catch (WebDriverException)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Chờ đến khi nhãn kết quả hoặc nhãn lỗi xuất hiện nội dung
        /// </summary>
        public void WaitForCalculationFeedback(int timeoutSeconds = 5)
        {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(timeoutSeconds))
            {
                PollingInterval = TimeSpan.FromMilliseconds(100)
            };
            wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException), typeof(WebDriverException));

            try
            {
                wait.Until(_ =>
                    !string.IsNullOrWhiteSpace(GetFullResultText()) ||
                    !string.IsNullOrWhiteSpace(GetErrorText())
                );
            }
            catch (WebDriverTimeoutException)
            {
            }
        }

        /// <summary>
        /// Lấy nội dung thông báo lỗi từ lblError (MiniSum_v3)
        /// </summary>
        public string GetErrorText()
        {
            try
            {
                return (LblError.Text ?? string.Empty).Trim();
            }
            catch (WebDriverException)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Bóc tách lấy riêng giá trị số cuối cùng sau dấu '=' (Ví dụ: "40") để so sánh với file Excel BVA
        /// </summary>
        public string GetCalculatedValueOnly()
        {
            string fullText = GetFullResultText();
            if (fullText.Contains("="))
            {
                string[] parts = fullText.Split('=');
                return parts[1].Trim();
            }
            return fullText.Trim();
        }

        /// <summary>
        /// Trả về "LOI" nếu có thông báo lỗi trên lblError (hoặc Nhap sai dinh dang), ngược lại trả về giá trị số sau dấu '='
        /// </summary>
        public string GetResult()
        {
            string errorText = GetErrorText();
            if (!string.IsNullOrWhiteSpace(errorText))
            {
                return "LOI";
            }

            string fullText = GetFullResultText();
            if (fullText.Contains("Nhap sai dinh dang", StringComparison.OrdinalIgnoreCase))
            {
                return "LOI";
            }

            return GetCalculatedValueOnly();
        }
    }
}
