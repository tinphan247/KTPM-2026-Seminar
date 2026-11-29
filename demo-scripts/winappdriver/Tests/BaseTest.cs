using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;
using OpenQA.Selenium.Support.UI;

namespace MiniSumTests.Tests
{
    public class BaseTest
    {
        protected WindowsDriver<WindowsElement> driver;
        private readonly List<WindowsDriver<WindowsElement>> _previousSessions = new();
        private string _initialWindowHandle;
        protected const string WinAppDriverUrl = "http://127.0.0.1:4723";

        protected virtual string GetAppPath()
        {
            string envPath = Environment.GetEnvironmentVariable("MINISUM_EXE");
            if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(envPath))
            {
                return envPath;
            }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string solutionDir = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\..\..\"));
            string appPath = Path.Combine(solutionDir, "case-study-app", "MiniSum_v3.exe");

            if (!File.Exists(appPath))
            {
                appPath = Path.Combine(solutionDir, "case-study-app", "MiniSum", "MiniSum_v3.exe");
            }

            if (!File.Exists(appPath))
            {
                appPath = Path.Combine(solutionDir, "case-study-app", "MiniSum.exe");
            }

            return appPath;
        }

        /// <summary>
        /// Chờ bằng Explicit Wait cho tới khi cửa sổ đích (expectedTitle) xuất hiện và switch sang handle mới.
        /// Lưu ý: WinAppDriver v0.3 Beta chưa hỗ trợ endpoint GET /title (trả về Command not implemented),
        /// nên luôn kiểm tra bằng control đặc trưng theo AccessibilityId trên từng handle (txtA/btnSum hoặc txtUser/btnLogin).
        /// </summary>
        protected void WaitAndSwitchToWindow(string expectedTitle, int timeoutSeconds = 10)
        {
            var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(timeoutSeconds))
            {
                PollingInterval = TimeSpan.FromMilliseconds(200)
            };
            wait.IgnoreExceptionTypes(
                typeof(NoSuchWindowException),
                typeof(NoSuchElementException),
                typeof(StaleElementReferenceException),
                typeof(WebDriverException)
            );

            try
            {
                driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
            }
            catch { }

            try
            {
                wait.Until(d =>
                {
                    var candidateHandles = new List<string>();
                    try
                    {
                        var handles = d.WindowHandles;
                        if (handles != null)
                        {
                            candidateHandles.AddRange(handles);
                        }
                    }
                    catch { }

                    // Khi CalculatorForm gọi Close() sau Logout, WinAppDriver v0.3 có thể báo lỗi ở get_WindowHandles()
                    // vì cửa sổ hiện tại vừa bị đóng. LoginForm chỉ Hide() rồi Show() lại nên vẫn giữ nguyên _initialWindowHandle.
                    if (!string.IsNullOrEmpty(_initialWindowHandle) && !candidateHandles.Contains(_initialWindowHandle))
                    {
                        candidateHandles.Add(_initialWindowHandle);
                    }

                    foreach (string h in candidateHandles)
                    {
                        try
                        {
                            d.SwitchTo().Window(h);

                            // 1. Thử đọc Title (nếu bản WinAppDriver hỗ trợ)
                            try
                            {
                                string title = (d.Title ?? string.Empty).Trim();
                                if (string.Equals(title, expectedTitle, StringComparison.OrdinalIgnoreCase))
                                {
                                    return true;
                                }
                            }
                            catch { }

                            // 2. Xác minh trực tiếp bằng AccessibilityId đặc trưng của màn hình đích
                            if (IsTargetScreenReady(driver, expectedTitle))
                            {
                                return true;
                            }
                        }
                        catch { }
                    }

                    // 3. Fallback cho WinAppDriver v0.3 Beta sau khi form cũ gọi Close() (session cũ trả về 500):
                    // Mở Desktop Root session (app = "Root") và kiểm tra cửa sổ + control đặc trưng đang hiển thị.
                    WindowsDriver<WindowsElement> rootDriver = null;
                    try
                    {
                        var rootOptions = new AppiumOptions();
                        rootOptions.AddAdditionalCapability("app", "Root");
                        rootOptions.AddAdditionalCapability("deviceName", "WindowsPC");
                        rootOptions.AddAdditionalCapability("platformName", "Windows");

                        rootDriver = new WindowsDriver<WindowsElement>(new Uri(WinAppDriverUrl), rootOptions);
                        rootDriver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;

                        var targetWin = rootDriver.FindElementByName(expectedTitle);
                        if (targetWin != null && targetWin.Displayed && IsTargetScreenReady(rootDriver, expectedTitle))
                        {
                            rootDriver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(3);
                            _previousSessions.Add(driver);
                            driver = rootDriver;
                            rootDriver = null;
                            return true;
                        }
                    }
                    catch { }
                    finally
                    {
                        if (rootDriver != null)
                        {
                            try { rootDriver.Quit(); rootDriver.Dispose(); } catch { }
                        }
                    }

                    return false;
                });
            }
            finally
            {
                try
                {
                    driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(3);
                }
                catch { }
            }
        }

        private static bool IsTargetScreenReady(WindowsDriver<WindowsElement> targetDriver, string expectedTitle)
        {
            try
            {
                if (expectedTitle.Contains("Tinh tong", StringComparison.OrdinalIgnoreCase))
                {
                    var txtA = targetDriver.FindElementByAccessibilityId("txtA");
                    return txtA != null && txtA.Displayed;
                }
                if (expectedTitle.Contains("Dang nhap", StringComparison.OrdinalIgnoreCase))
                {
                    var txtUser = targetDriver.FindElementByAccessibilityId("txtUser");
                    return txtUser != null && txtUser.Displayed;
                }
                if (expectedTitle.Contains("Lich su", StringComparison.OrdinalIgnoreCase))
                {
                    var lstHistory = targetDriver.FindElementByAccessibilityId("lstHistory");
                    return lstHistory != null && lstHistory.Displayed;
                }
            }
            catch { }

            return false;
        }

        private static void KillLingeringMiniSumProcesses()
        {
            string[] processNames = { "MiniSum_v3", "MiniSum_v2", "MiniSum" };
            foreach (string procName in processNames)
            {
                try
                {
                    foreach (var p in System.Diagnostics.Process.GetProcessesByName(procName))
                    {
                        try { p.Kill(); } catch { }
                    }
                }
                catch { }
            }
        }

        [SetUp]
        public virtual void SetUp()
        {
            KillLingeringMiniSumProcesses();

            var options = new AppiumOptions();
            string appPath = GetAppPath();

            if (!File.Exists(appPath))
            {
                Assert.Fail($"Không tìm thấy file ứng dụng AUT tại: {appPath}");
            }

            options.AddAdditionalCapability("app", appPath);
            options.AddAdditionalCapability("appWorkingDir", Path.GetDirectoryName(appPath));
            options.AddAdditionalCapability("deviceName", "WindowsPC");
            options.AddAdditionalCapability("platformName", "Windows");

            driver = new WindowsDriver<WindowsElement>(new Uri(WinAppDriverUrl), options);
            driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(3);
            try { _initialWindowHandle = driver.CurrentWindowHandle; } catch { _initialWindowHandle = null; }
        }

        [TearDown]
        public virtual void TearDown()
        {
            if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed && driver != null)
            {
                try
                {
                    string testName = TestContext.CurrentContext.Test.Name;
                    foreach (char c in Path.GetInvalidFileNameChars())
                    {
                        testName = testName.Replace(c, '_');
                    }

                    string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string screenshotDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Screenshots");
                    Directory.CreateDirectory(screenshotDir);

                    string filePath = Path.Combine(screenshotDir, $"{testName}_FAIL_{timestamp}.png");
                    Screenshot screenshot = driver.GetScreenshot();
                    screenshot.SaveAsFile(filePath, ScreenshotImageFormat.Png);

                    TestContext.AddTestAttachment(filePath, "Minh chứng lỗi lúc kiểm thử thất bại");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Không thể chụp ảnh lỗi: {ex.Message}");
                }
            }

            if (driver != null)
            {
                try { driver.CloseApp(); } catch { }
                try { driver.Quit(); driver.Dispose(); } catch { }
                driver = null;
            }

            foreach (var oldSession in _previousSessions)
            {
                try { oldSession.Quit(); oldSession.Dispose(); } catch { }
            }
            _previousSessions.Clear();

            KillLingeringMiniSumProcesses();
        }
    }
}
