#!/usr/bin/env python3
"""Kiểm tra tương phản chữ >= 4,5:1 (WCAG AA) ở cả 2 theme — THIET-KE-UI-V2-15 §F.

Đọc token trực tiếp từ src/TaskTrackerPro.Wpf/Themes/{Light,Dark}Theme.xaml
(không hardcode màu trong script, để token đổi thì script vẫn kiểm đúng),
tính tỉ lệ cho mọi cặp (màu chữ, nền) mà app dùng, in bảng và thoát mã 1
nếu cặp nào dưới 4,5:1.

Chạy:  python3 tools/check_contrast.py   (từ thư mục gốc của repo)
T13 chạy lại script này ở cuối vòng V2-15.
"""

import re
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
THEMES_DIR = REPO / "code" / "src" / "TaskTrackerPro.Wpf" / "Themes"
MIN_RATIO = 4.5

# (màu chữ, nền) — nền chip mờ có alpha thì composite lên nền thẻ trước khi tính.
PAIRS = [
    ("TextMain", "CardBg"),
    ("TextSub", "CardBg"),  # F1 (việc 104): badge "N TV" kiểu Primer outline — chữ trên nền thẻ
    ("CyanText", "CardBg"),
    ("YellowText", "CardBg"),
    ("RedText", "CardBg"),
    ("GreenText", "CardBg"),
    ("TextMain", "AppBg"),
    ("TextSub", "AppBg"),
    ("CyanText", "ChipCyanBg"),
    ("YellowText", "ChipYellowBg"),
    ("RedText", "ChipRedBg"),
    ("GreenText", "ChipGreenBg"),
    ("TextSub", "KanbanColumnBg"),  # dòng gợi ý cột trống S2
    ("TextMain", "SelectedBg"),   # việc 108: tên nhóm trên hàng đang chọn
    ("TextSub", "SelectedBg"),    # việc 108: badge + "Cập nhật" trên hàng đang chọn
    ("PrimaryText", "CardBg"),       # TextButton tím trên nền thẻ
]
# Chữ trắng trên nút chính tím (#7C3AED) — không phải token, kiểm riêng.
WHITE_ON_PRIMARY = ("#FFFFFF", "Primary")


def parse_theme(path):
    text = path.read_text(encoding="utf-8")
    tokens = {}
    for key, color in re.findall(r'x:Key="([^"]+)"\s+Color="(#[0-9A-Fa-f]{6,8})"', text):
        tokens[key] = color
    return tokens


def to_rgb(hex_color):
    h = hex_color.lstrip("#")
    if len(h) == 8:  # #AARRGGBB
        a = int(h[0:2], 16) / 255
        rgb = tuple(int(h[i:i + 2], 16) for i in (2, 4, 6))
        return a, rgb
    return 1.0, tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def composite(fg_hex, bg_hex):
    """Màu có alpha (nền chip mờ) đè lên nền đục -> màu hiệu dụng."""
    a, rgb = to_rgb(fg_hex)
    _, base = to_rgb(bg_hex)
    return tuple(round(a * c + (1 - a) * b) for c, b in zip(rgb, base))


def luminance(rgb):
    def f(c):
        c = c / 255
        return c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4

    r, g, b = (f(c) for c in rgb)
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def ratio(fg_hex, bg_rgb):
    _, fg = to_rgb(fg_hex)
    l1, l2 = luminance(fg), luminance(bg_rgb)
    hi, lo = max(l1, l2), min(l1, l2)
    return (hi + 0.05) / (lo + 0.05)


def main():
    failures = 0
    for theme in ("Light", "Dark"):
        tokens = parse_theme(THEMES_DIR / f"{theme}Theme.xaml")
        missing = {k for pair in PAIRS for k in pair} - set(tokens)
        if missing:
            print(f"[{theme}] THIẾU TOKEN: {sorted(missing)}")
            return 1
        print(f"== Theme {theme} (nền thẻ {tokens['CardBg']}, nền app {tokens['AppBg']}) ==")
        for fg_key, bg_key in PAIRS:
            bg_rgb = composite(tokens[bg_key], tokens["CardBg"])
            r = ratio(tokens[fg_key], bg_rgb)
            ok = r >= MIN_RATIO
            if not ok:
                failures += 1
            print(f"  {'PASS' if ok else 'FAIL'}  {fg_key:11s} trên {bg_key:15s} {r:5.2f}:1")
        bg_rgb = to_rgb(tokens["CardBg"])[1]
        r = ratio(WHITE_ON_PRIMARY[0], to_rgb(tokens[WHITE_ON_PRIMARY[1]])[1])
        ok = r >= MIN_RATIO
        if not ok:
            failures += 1
        print(f"  {'PASS' if ok else 'FAIL'}  {'Trắng':11s} trên {'Primary (nút chính)':15s} {r:5.2f}:1")
    print()
    if failures:
        print(f"KẾT QUẢ: {failures} cặp DƯỚI 4,5:1 — xem lại token trước khi giao Kiểm thử.")
        return 1
    print("KẾT QUẢ: mọi cặp chữ/nền đều >= 4,5:1 ở cả 2 theme.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
