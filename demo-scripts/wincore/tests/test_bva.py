from __future__ import annotations

import openpyxl
import pytest

from pages import CalculatorPage
from tests.conftest import BVA_EXCEL, capture_evidence_screenshot


def _normalize_cell(value) -> str:
    """Chuẩn hóa giá trị ô Excel (số nguyên/float/chuỗi) về dạng chuỗi sạch."""
    if value is None:
        return ""
    if isinstance(value, float) and value.is_integer():
        return str(int(value))
    return str(value).strip()


def load_bva_cases() -> list[tuple[str, str, str, str, str]]:
    """
    Đọc danh sách 12 ca kiểm thử biên từ data/BVA_TC.xlsx.
    Dùng wb.active để tránh lỗi lệch tên sheet.
    """
    wb = openpyxl.load_workbook(BVA_EXCEL, data_only=True)
    ws = wb.active

    cases = []
    for row in ws.iter_rows(min_row=2, values_only=True):
        if not row or row[0] is None:
            continue
        tc_id = _normalize_cell(row[0])
        a_val = _normalize_cell(row[1])
        b_val = _normalize_cell(row[2])
        expected = _normalize_cell(row[3])
        desc = _normalize_cell(row[4]) if len(row) > 4 else ""
        cases.append((tc_id, a_val, b_val, expected, desc))
    return cases


def expected_error_message(a_str: str, b_str: str) -> str:
    """Ánh xạ đúng logic kiểm tra lỗi trong CalculatorForm.cs của MiniSum_v3."""
    if not a_str or not b_str:
        return "Vui long nhap day du gia tri A va B"
    try:
        a = int(a_str)
        b = int(b_str)
    except ValueError:
        return "Gia tri khong hop le: phai la so nguyen"

    if a < -99 or a > 99:
        return "A ngoai mien [-99, 99]"
    if b < -99 or b > 99:
        return "B ngoai mien [-99, 99]"
    return ""


BVA_CASES = load_bva_cases()


@pytest.mark.parametrize(
    "tc_id, a_val, b_val, expected, desc",
    BVA_CASES,
    ids=[case[0] for case in BVA_CASES],
)
def test_bva_sum(calc_driver, request, tc_id, a_val, b_val, expected, desc):
    """Thực thi từng ca BVA trên MiniSum_v3 qua CalculatorPage POM và chụp ảnh nếu là ca ERROR."""
    calc_page = CalculatorPage(calc_driver)
    calc_page.calculate_sum(a_val, b_val)
    actual_result, actual_error = calc_page.wait_for_feedback(timeout=3.0)

    if expected.upper() in ("ERROR", "LOI"):
        capture_evidence_screenshot(
            calc_driver,
            request,
            filename_stem=f"{tc_id}_A{a_val}_B{b_val}_error",
            label=f"Minh chung loi {tc_id} (A={a_val}, B={b_val})",
        )
        assert actual_result == "", f"[{tc_id} - {desc}] Khong duoc hien ket qua khi loi"
        assert actual_error == expected_error_message(a_val, b_val), (
            f"[{tc_id} - {desc}] Thong bao loi sai: {actual_error!r}"
        )
    else:
        assert actual_error == "", (
            f"[{tc_id} - {desc}] Khong duoc hien loi khi hop le: {actual_error!r}"
        )
        assert actual_result == f"Ket qua: {a_val} + {b_val} = {expected}", (
            f"[{tc_id} - {desc}] Ket qua tinh sai: {actual_result!r}"
        )
