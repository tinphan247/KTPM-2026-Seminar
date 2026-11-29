using NUnit.Framework;
using MiniSumTests.PageObjects;

namespace MiniSumTests.Tests
{
    [TestFixture]
    public class Demo4_EndToEndTests : BaseTest
    {
        [Test]
        [Description("Demo 4 - E2E Happy Path: Login -> Calculate (15 + 25 = 40) -> Verify -> Logout -> Verify Login")]
        public void E2E_Login_Calculate_Verify_Logout_Success()
        {
            // Bước 1: BaseTest [SetUp] đã khởi tạo WindowsDriver tới MiniSum, kiểm tra màn hình Đăng nhập sẵn sàng
            var loginPage = new LoginPage(driver);
            Assert.IsTrue(loginPage.IsDisplayed(), "Màn hình Đăng nhập (winLogin) chưa hiển thị sẵn sàng.");

            // Bước 2: Đăng nhập hợp lệ với tài khoản admin / 1234 và xác minh thông báo thành công
            loginPage.Login("admin", "1234");
            string loginMsg = loginPage.WaitForMessage("Dang nhap thanh cong");
            Assert.AreEqual("Dang nhap thanh cong", loginMsg, "Thông báo đăng nhập thành công không khớp.");

            // Bước 3: Chờ chuyển màn hình bằng Explicit Wait và switch sang cửa sổ MiniSum - Tinh tong
            WaitAndSwitchToWindow("MiniSum - Tinh tong");
            var calcPage = new CalculatorPage(driver);
            Assert.IsTrue(calcPage.IsDisplayed(), "Màn hình Tính tổng (CalculatorPage) chưa hiển thị sau khi đăng nhập.");

            // Bước 4: Thực hiện tính tổng 15 + 25 và xác minh chuỗi kết quả đầy đủ
            calcPage.CalculateSum("15", "25");
            calcPage.WaitForCalculationFeedback();
            Assert.AreEqual("Ket qua: 15 + 25 = 40", calcPage.GetFullResultText(), "Kết quả tính tổng 15 + 25 không khớp.");

            // Bước 5: Đăng xuất (click btnLogout)
            calcPage.Logout();

            // Bước 6: Chờ bằng Explicit Wait & switch window handle quay về cửa sổ MiniSum - Dang nhap
            WaitAndSwitchToWindow("MiniSum - Dang nhap");
            loginPage = new LoginPage(driver);
            Assert.IsTrue(loginPage.IsDisplayed(), "Không quay về màn hình Đăng nhập sau khi bấm DANG XUAT.");

            // Bước 7: BaseTest [TearDown] sẽ tự động đóng session và dọn sạch tiến trình MiniSum
        }
    }
}
