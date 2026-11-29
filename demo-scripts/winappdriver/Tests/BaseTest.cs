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
        /// Chờ bằng Explicit Wait cho tới khi cửa sổ có tiêu đề expectedTitle xuất hiện và switch sang handle đó.
        /// Không sử dụng Thread.Sleep cứng.
        /// </summary>
        protected void WaitAndSwitchToWindow(string expectedTitle, int timeoutSeconds = 10)
        {
            var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(timeoutSeconds))
            {
                PollingInterval = TimeSpan.FromMilliseconds(200)
            };
            wait.IgnoreExceptionTypes(
                typeof(NoSuchWindowException),
                typeof(StaleElementReferenceException),
                typeof(WebDriverException)
            );

            var lastSeenTitles = new List<string>();
            bool switched = wait.Until(d =>
            {
                lastSeenTitles.Clear();
                var handles = d.WindowHandles;
                if (handles == null || handles.Count == 0)
                {
                    return false;
                }

                foreach (string handle in handles)
                {
                    try
                    {
                        d.SwitchTo().Window(handle);
                        string title = d.Title ?? string.Empty;
                        lastSeenTitles.Add(title);

                        if (string.Equals(title.Trim(), expectedTitle, StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                    catch (WebDriverException)
                    {
                        // Bỏ qua handle cửa sổ đang ở trạng thái Hide() hoặc vừa đóng
                    }
                }

                return false;
            });

            if (!switched)
            {
                throw new WebDriverTimeoutException(
                    $"Không tìm thấy cửa sổ '{expectedTitle}' sau {timeoutSeconds}s. Các cửa sổ thấy được: [{string.Join(", ", lastSeenTitles)}]"
                );
            }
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
                try
                {
                    driver.CloseApp();
                }
                catch { }

                try
                {
                    driver.Quit();
                    driver.Dispose();
                }
                catch { }

                driver = null;
            }

            KillLingeringMiniSumProcesses();
        }
    }
}
