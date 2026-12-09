# Hồ sơ giấy phép — Task Tracker Pro bản xây lại (R0, v3.0.0)

Kiểm chứng trên đĩa ngày 09/12/2026 (VM Linux, .NET SDK 8.0.428). Quy tắc R15:
không ghi tên thư viện + giấy phép khi chưa kiểm tra LICENSE/.nuspec — mọi dòng
dưới đây đều đã đối chiếu file thật (nuspec trong cache NuGet hoặc LICENSE.txt
của SDK), không đoán.

## Nền tảng (kế hoạch §1.1 A-K1 — ticket R0 kiểm)

| Thành phần | Phiên bản kiểm | Giấy phép | Nguồn kiểm |
|---|---|---|---|
| .NET 8 runtime + SDK | SDK 8.0.428 (`~/dotnet8`) | **MIT** | `~/dotnet8/LICENSE.txt` — "The MIT License (MIT)", Copyright (c) .NET Foundation and Contributors. File `ThirdPartyNotices.txt` kèm theo liệt kê các thành phần bên thứ ba (vd. ASP.NET Core Apache-2.0). Nguồn gốc: https://github.com/dotnet/runtime/blob/main/LICENSE.txt |
| C# 12 / WPF (`net8.0-windows`) | theo .NET 8 | MIT (cùng nền tảng trên) | Cùng LICENSE.txt trên |

## Thư viện dùng trong khung R0 (đã có trong .csproj khung copy từ main 2.1.0)

| Thư viện | Phiên bản | Giấy phép | Nguồn kiểm |
|---|---|---|---|
| Microsoft.Data.Sqlite | 8.0.34 | **MIT** | nuspec trong cache NuGet (`microsoft.data.sqlite.core/8.0.34`): `<license type="expression">MIT</license>`, `requireLicenseAcceptance=true`. Lưu ý: SQLite engine là public domain; `Microsoft.Data.Sqlite` (thư viện .NET) là MIT. |
| ClosedXML | 0.105.0 | **MIT** | nuspec trong cache (`closedxml/0.105.0`): `<license type="expression">MIT</license>`. Phụ thuộc chính DocumentFormat.OpenXml 3.1.1 cũng MIT (nuspec). Không dùng EPPlus (giấy phép Polyform — đã loại ở V1.3). |
| OxyPlot.Wpf | 2.2.0 | **MIT** | nuspec trong cache (`oxyplot.wpf/2.2.0`): `<license type="expression">MIT</license>`. MIT yêu cầu kèm thông báo bản quyền khi phân phối — bộ cài kèm file này (`LICENSES.md` trong payload, xem `packaging/build_package.py`). |
| xUnit + xunit.runner.visualstudio | 2.5.3 | **Apache-2.0** | nuspec trong cache (`xunit/2.5.3`): `<license type="expression">Apache-2.0</license>`. Chỉ dùng lúc test, không ship kèm app. |
| Microsoft.NET.Test.Sdk | 17.11.0 | **MIT** | nuspec trong cache (`microsoft.net.test.sdk/17.11.0`): `<license type="expression">MIT</license>`. Chỉ dùng lúc test. |
| coverlet.collector | 6.0.0 | **MIT** | nuspec trong cache (`coverlet.collector/6.0.0`): `<license type="expression">MIT</license>`. Chỉ dùng lúc test. |

## Nghĩa vụ khi phân phối

- MIT (runtime .NET, Microsoft.Data.Sqlite, ClosedXML, OxyPlot...): kèm thông báo
  bản quyền + nội dung giấy phép trong bản phân phối. Bộ cài stub + setup.bat
  chép file này (`LICENSES.md`) vào thư mục cài đặt; bản self-contained publish
  cũng mang theo runtime .NET theo giấy phép MIT.
- Apache-2.0 (xUnit): chỉ dùng lúc test, không ship kèm app nên không phát sinh
  nghĩa vụ phân phối.

## Chưa kiểm chứng (để ticket sau)

- Thư viện PDF có dấu (hướng (a)/(b) ở kế hoạch §1.2): CHƯA chọn thư viện, CHƯA
  kiểm giấy phép — ticket riêng đợt V2.1, kiểm LICENSE/.nuspec TRƯỚC khi chọn.
- Giá gói Zalo OA / ký điện tử (Q10): để vòng V2.1+, không thuộc hồ sơ này.
