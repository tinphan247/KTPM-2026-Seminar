using NUnit.Framework;
using MiniSumTests.PageObjects;

namespace MiniSumTests.Tests
{
    [TestFixture]
    public class Demo1_OpenAppTests : BaseTest
    {
        [Test]
        [Description("Demo 1: Kiểm tra khởi chạy và kết nối ứng dụng MiniSum qua WinAppDriver")]
        public void TC00_OpenApp_VerifyTitle()
        {
            // 1. Kiểm tra session WinAppDriver đã khởi tạo thành công
            Assert.That(driver, Is.Not.Null, "Không thể kết nối hoặc khởi tạo session tới WinAppDriver.");

            // 2. Kiểm tra cửa sổ đăng nhập hiển thị sẵn sàng
            var loginPage = new LoginPage(driver);
            Assert.That(loginPage.IsDisplayed(), Is.True, "Cửa sổ đăng nhập không hiển thị đầy đủ control (txtUser / btnLogin).");
        }
    }
}
