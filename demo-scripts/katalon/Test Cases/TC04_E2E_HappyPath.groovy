/**
 * TC04_E2E_HappyPath.groovy
 * Mục đích: Demo luồng End-to-End Happy Path: Login -> Calculator -> Nhập A, B -> Verify -> Logout
 * Ứng dụng: MiniSum_v3.exe (Login Window <-> Calculator Window)
 * Tác giả: Kan — Tool A: Katalon Studio (M2)
 */

import static com.kms.katalon.core.testobject.ObjectRepository.findWindowsObject
import com.kms.katalon.core.configuration.RunConfiguration
import com.kms.katalon.core.util.KeywordUtil
import com.kms.katalon.core.windows.keyword.WindowsBuiltinKeywords as Windows

// Tự động xác định đường dẫn MiniSum_v3.exe từ repo được clone từ GitHub
String projectDir = RunConfiguration.getProjectDir()
String appPath = ''
for (String candidate : [
    projectDir + '/../../case-study-app/MiniSum_v3.exe',
    projectDir + '/../case-study-app/MiniSum_v3.exe',
    projectDir + '/case-study-app/MiniSum_v3.exe',
    'case-study-app/MiniSum_v3.exe'
]) {
    if (new File(candidate).exists()) {
        appPath = new File(candidate).getCanonicalPath()
        break
    }
}
if (!appPath || !new File(appPath).exists()) {
    appPath = projectDir + '/case-study-app/MiniSum_v3.exe'
}

// ==========================================
// BƯỚC 1: KHỞI ĐỘNG ỨNG DỤNG & ĐĂNG NHẬP
// ==========================================
Windows.startApplicationWithTitle(appPath, 'MiniSum - Dang nhap')
Windows.switchToWindowTitle('MiniSum - Dang nhap')

Windows.setText(findWindowsObject('Object Repository/MiniSum/Login/txtUser'), 'admin')
Windows.sendKeys(findWindowsObject('Object Repository/MiniSum/Login/txtPass'), '1234')
Windows.click(findWindowsObject('Object Repository/MiniSum/Login/btnSubmit'))

// Checkpoint #1: Xác minh thông báo đăng nhập thành công
String successMsg = Windows.getAttribute(findWindowsObject('Object Repository/MiniSum/Login/lblMessage'), 'Name') ?: Windows.getText(findWindowsObject('Object Repository/MiniSum/Login/lblMessage'))
assert successMsg == 'Dang nhap thanh cong' : "Kỳ vọng 'Dang nhap thanh cong', nhưng nhận được '${successMsg}'"
KeywordUtil.logInfo("Bước 1 PASS: Đăng nhập thành công (${successMsg})")

// ==========================================
// BƯỚC 2: CHUYỂN SANG MÀN HÌNH CALCULATOR
// ==========================================
// Chờ LoginWindow đóng sau 1s theo thiết kế MiniSum để MainWindowTitle cập nhật sang 'MiniSum - Tinh tong'
Windows.delay(2)
Windows.switchToWindowTitle('MiniSum - Tinh tong')
Windows.verifyElementPresent(findWindowsObject('Object Repository/MiniSum/Calculator/txtA'), 10)
KeywordUtil.logInfo('Bước 2 PASS: Đã chuyển sang cửa sổ Calculator')

// ==========================================
// BƯỚC 3: NHẬP A, B & TÍNH TỔNG
// ==========================================
String a = '15'
String b = '25'
String expectedResult = 'Ket qua: 15 + 25 = 40'

Windows.setText(findWindowsObject('Object Repository/MiniSum/Calculator/txtA'), a)
Windows.setText(findWindowsObject('Object Repository/MiniSum/Calculator/txtB'), b)
Windows.click(findWindowsObject('Object Repository/MiniSum/Calculator/btnSum'))

// ==========================================
// BƯỚC 4: VERIFY KẾT QUẢ TÍNH TỔNG
// ==========================================
String actualResult = Windows.getAttribute(findWindowsObject('Object Repository/MiniSum/Calculator/lblResult'), 'Name') ?: Windows.getText(findWindowsObject('Object Repository/MiniSum/Calculator/lblResult'))
assert actualResult == expectedResult : "Kỳ vọng '${expectedResult}', nhưng nhận được '${actualResult}'"
KeywordUtil.logInfo("Bước 4 PASS: Verify kết quả đúng (${actualResult})")

// ==========================================
// BƯỚC 5: ĐĂNG XUẤT & VERIFY QUAY VỀ LOGIN
// ==========================================
Windows.click(findWindowsObject('Object Repository/MiniSum/Calculator/btnLogout'))
Windows.delay(1)
Windows.switchToWindowTitle('MiniSum - Dang nhap')
Windows.verifyElementPresent(findWindowsObject('Object Repository/MiniSum/Login/btnSubmit'), 10)
KeywordUtil.logInfo('Bước 5 PASS: Đăng xuất thành công, đã quay về màn hình Đăng nhập')

// ==========================================
// BƯỚC 6: ĐÓNG ỨNG DỤNG
// ==========================================
Windows.closeApplication()
KeywordUtil.logInfo('TC04 E2E HAPPY PATH PASSED!')
