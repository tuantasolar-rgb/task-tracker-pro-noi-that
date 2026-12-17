// R14 — WpfSmokeTest: S16 Zalo Hub (tên nhóm chuẩn + [Đổi tên] + 5 mẫu +
// placeholder tô vàng + mẫu 5 cuối ngày + R6 17:30 + phân quyền thành viên +
// L-02: đúng 1 nút chính mỗi trạng thái S16).
// Chỉ BUILD trên VM Linux (WPF cần Windows); check chạy thật trên CI runner.
// View được dựng trực tiếp (chưa nối vào MainWindow.Show — nối thuộc về
// điều phối viên, xem bàn giao R14) rồi đặt vào ContentHost để đo/đọc UI thật.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using TaskTrackerPro.Core;
using TaskTrackerPro.Wpf;
using TaskTrackerPro.Wpf.Views;

namespace WpfSmokeTest;

internal static class R14UiChecks
{
    public static void RunR14Checks(MainWindow window, CheckRunner runner, AppDb db)
    {
        // R14d chạy TRƯỚC R14a: DB lúc này chưa có nhóm Zalo nào (trạng thái
        // "chưa có nhóm" chỉ đo được trên DB sạch; R14a seed nhóm ngay sau đó).
        runner.Check("R14d L-02 S16 dung 1 nut chinh moi trang thai: chua co nhom -> [+ Tao nhom Zalo]; da co nhom -> [Soan Bao Cao Tien Do]; mo panel -> [Luu nhom]", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            var view = UiChecks.Ui(window, () =>
            {
                var v = new ZaloView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());

            // 1. Chưa có nhóm: đúng 1 nút chính "+ Tạo nhóm Zalo".
            var primaries = VisiblePrimaryButtons(window, view);
            UiChecks.Assert(primaries.Count == 1 && primaries[0] == "+ Tạo nhóm Zalo",
                $"R14d: chưa có nhóm phải đúng 1 nút chính '+ Tạo nhóm Zalo', thực tế [{string.Join(", ", primaries)}]");
            // "Sao chép" là TextButton 32px 13px; "+ Thêm thành viên" không phải Primary.
            var (copyIsText, copyHeight, copyFontSize) = UiChecks.Ui(window, () =>
            {
                var b = WpfDriver.FindButton(view, "Sao chép")!;
                return (ReferenceEquals(b.Style, TaskCard.TryStyle("TextButton")), b.Height, b.FontSize);
            });
            UiChecks.Assert(copyIsText, "R14d: nút 'Sao chép' phải dùng TextButton");
            UiChecks.Assert(Math.Abs(copyHeight - 32) < 0.01 && Math.Abs(copyFontSize - 13) < 0.01,
                $"R14d: nút 'Sao chép' phải 32px 13px, thực tế {copyHeight}px {copyFontSize}px");
            var addMemberIsPrimary = UiChecks.Ui(window, () =>
                ReferenceEquals(WpfDriver.FindButton(view, "+ Thêm thành viên")!.Style,
                    TaskCard.TryStyle("PrimaryButton")));
            UiChecks.Assert(!addMemberIsPrimary, "R14d: nút '+ Thêm thành viên' không được dùng PrimaryButton");
            // Bổ sung (c) việc 128: "Đánh dấu đã gửi" là TextButton 13px (như "Sao chép").
            var markSentFontSize = UiChecks.Ui(window, () =>
                WpfDriver.FindButton(view, "Đánh dấu đã gửi")!.FontSize);
            UiChecks.Assert(Math.Abs(markSentFontSize - 13) < 0.01,
                $"R14d (c): nút 'Đánh dấu đã gửi' phải 13px, thực tế {markSentFontSize}px");

            // 2. Mở panel tạo nhóm: đúng 1 nút chính trong panel là "Lưu nhóm".
            WpfDriver.ClickBeginInvoke(WpfDriver.FindButton(view, "+ Tạo nhóm Zalo")!);
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindButton(view, "Lưu nhóm")?.Visibility == Visibility.Visible,
                "panel tạo nhóm mở");
            primaries = VisiblePrimaryButtons(window, view);
            UiChecks.Assert(primaries.Count == 1 && primaries[0] == "Lưu nhóm",
                $"R14d: mở panel phải đúng 1 nút chính 'Lưu nhóm', thực tế [{string.Join(", ", primaries)}]");

            // 3. Đóng panel: trở lại đúng 1 nút chính "+ Tạo nhóm Zalo".
            WpfDriver.ClickBeginInvoke(WpfDriver.FindButton(view, "+ Tạo nhóm Zalo")!);
            UiChecks.WaitFor(window, () =>
                WpfDriver.FindButton(view, "Lưu nhóm")?.Visibility == Visibility.Collapsed,
                "panel tạo nhóm đóng");
            primaries = VisiblePrimaryButtons(window, view);
            UiChecks.Assert(primaries.Count == 1 && primaries[0] == "+ Tạo nhóm Zalo",
                $"R14d: đóng panel phải trở lại 1 nút chính '+ Tạo nhóm Zalo', thực tế [{string.Join(", ", primaries)}]");

            // 4. Đã có nhóm: đúng 1 nút chính "Soạn Báo Cáo Tiến Độ".
            UiChecks.Ui(window, () => R14dSeed.InsertGroup(db));
            var view2 = UiChecks.Ui(window, () =>
            {
                var v = new ZaloView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view2.UpdateLayout());
            UiChecks.Ui(window, () =>
            {
                var list = UiChecks.Descendants<ListBox>(view2).First();
                list.SelectedIndex = 0;
            });
            primaries = VisiblePrimaryButtons(window, view2);
            UiChecks.Assert(primaries.Count == 1 && primaries[0] == "Soạn Báo Cáo Tiến Độ",
                $"R14d: đã có nhóm phải đúng 1 nút chính 'Soạn Báo Cáo Tiến Độ', thực tế [{string.Join(", ", primaries)}]");

            // 5. Bấm nút chính soạn sẵn mẫu 5 vào ô sửa tin.
            WpfDriver.ClickBeginInvoke(WpfDriver.FindButton(view2, "Soạn Báo Cáo Tiến Độ")!);
            UiChecks.WaitFor(window, () =>
                UiChecks.Descendants<TextBox>(view2).First(t => t.MinHeight >= 400).Text
                    .Contains("BÁO CÁO TIẾN ĐỘ CUỐI NGÀY", StringComparison.Ordinal),
                "bấm 'Soạn Báo Cáo Tiến Độ' soạn sẵn mẫu 5");
            // Bổ sung (b) việc 128: nút chính phải gọi ComposeEndOfDayReport —
            // mục 2 điền việc hoàn thành hôm nay, mục 3 điền việc đến hạn ngày mai
            // (Compose(template5) cũ để cả 2 mục trống "___").
            var editorText = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view2).First(t => t.MinHeight >= 400).Text);
            UiChecks.Assert(editorText.Contains("Lắp tủ bếp R14d", StringComparison.Ordinal),
                "R14d (b): nút 'Soạn Báo Cáo Tiến Độ' phải điền việc hoàn thành hôm nay (mục 2)");
            UiChecks.Assert(editorText.Contains("Lắp cửa R14d", StringComparison.Ordinal),
                "R14d (b): nút 'Soạn Báo Cáo Tiến Độ' phải điền việc đến hạn ngày mai (mục 3)");

            // 6. Dọn nhóm seed riêng để R14a seed lại trên DB sạch nhóm.
            UiChecks.Ui(window, () => R14dSeed.DeleteGroup(db));
            return true;
        });

        runner.Check("R14a S16 mo duoc: 5 mau + nut [Doi ten] cho nhom cu + vai tro khong co KTS 3D, Khach hang chi xem", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R14Seed.InsertGroupWithContract(db));
            var view = UiChecks.Ui(window, () =>
            {
                var v = new ZaloView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            // Chọn nhóm cũ (tên chưa đúng chuẩn) → nút [Đổi tên] hiện.
            UiChecks.Ui(window, () =>
            {
                var list = UiChecks.Descendants<ListBox>(view).First();
                list.SelectedIndex = 0;
            });
            var texts = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).Select(t => t.Text).ToList());
            foreach (var label in new[]
            {
                "Zalo Hub", "Nhóm Zalo", "Soạn tin", "Thành viên",
                "Nhắc lịch đo đạc & chốt 3D", "Báo xuất xưởng & giao hàng",
                "Nhắc thanh toán theo tiến độ", "Gửi tóm tắt hợp đồng", "Báo cáo tiến độ cuối ngày",
                "Placeholder {…} tự điền từ dữ liệu dự án",
            })
                UiChecks.Assert(texts.Any(t => t.Contains(label, StringComparison.Ordinal)), $"R14a: S16 thiếu '{label}'");
            var rename = WpfDriver.FindButton(view, "Đổi tên");
            UiChecks.Assert(rename is not null && rename.Visibility == Visibility.Visible,
                "R14a: nhóm cũ chưa đúng chuẩn phải hiện nút [Đổi tên]");
            // Danh sách chọn vai trò: có Quản lý, KHÔNG có Thiết kế 3D.
            var roleBox = UiChecks.Ui(window, () =>
                UiChecks.Descendants<ComboBox>(view).First(c => c.Items.Count > 0 && c.Items[0] is string s && s == "Khách hàng"));
            var roles = UiChecks.Ui(window, () => roleBox.Items.Cast<string>().ToList());
            UiChecks.Assert(roles.Contains("Quản lý"), "R14a: danh sách vai trò thiếu 'Quản lý'");
            UiChecks.Assert(!roles.Contains("Thiết kế 3D"), "R14a: danh sách vai trò vẫn có 'Thiết kế 3D'");
            // Hàng Khách hàng ghi "(chỉ xem)".
            UiChecks.Assert(texts.Any(t => t.Contains("Nguyễn Văn A — Khách hàng (chỉ xem)", StringComparison.Ordinal)),
                "R14a: thành viên Khách hàng phải ghi '(chỉ xem)'");
            return true;
        });

        runner.Check("R14b Soan mau 3: dien dung so tien dot + thieu % hoan thien thi to vang + khong con {...}", () =>
        {
            var view = CurrentView(window);
            var template3 = UiChecks.Ui(window, () =>
                WpfDriver.FindButton(view, "💰 Nhắc thanh toán theo tiến độ"));
            UiChecks.Assert(template3 is not null, "R14b: thiếu nút mẫu 3");
            UiChecks.Ui(window, () => WpfDriver.ClickBeginInvoke(template3!));
            var editor = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).First(t => t.MinHeight >= 400));
            var text = UiChecks.Ui(window, () => editor.Text);
            UiChecks.Assert(text.Contains("48.000.000 đ", StringComparison.Ordinal),
                $"R14b: mẫu 3 phải điền '48.000.000 đ', thực tế '{text}'");
            UiChecks.Assert(!text.Contains('{') && !text.Contains('}'),
                $"R14b: tin đã soạn không được còn '{{...}}', thực tế '{text}'");
            UiChecks.Assert(!text.Contains("đợt 2", StringComparison.OrdinalIgnoreCase),
                "R14b: mẫu 3 vẫn còn 'đợt 2' ghi cứng");
            // Cảnh báo vàng liệt kê placeholder thiếu (% hoàn thiện — chưa có việc nào).
            var warnings = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view)
                    .Where(t => t.Visibility == Visibility.Visible && t.Text.Contains("Chưa có dữ liệu", StringComparison.Ordinal))
                    .ToList());
            UiChecks.Assert(warnings.Count == 1 && warnings[0].Text.Contains("% hoàn thiện", StringComparison.Ordinal),
                "R14b: phải có cảnh báo vàng liệt kê '% hoàn thiện'");
            // Preview tô vàng đúng chỗ trống (Run nền vàng theo token theme).
            // STD-N13: màu vàng lấy từ token ChipYellowBg, không hard-code Yellow.
            var expectedYellow = UiChecks.Ui(window, () => TaskCard.Brush("ChipYellowBg", "#FFFBEB").Color);
            var yellowRuns = UiChecks.Ui(window, () =>
                UiChecks.Descendants<RichTextBox>(view)
                    .SelectMany(r => r.Document.Blocks.OfType<Paragraph>()
                        .SelectMany(p => p.Inlines.OfType<Run>()))
                    .Count(r => r.Background is SolidColorBrush b && b.Color == expectedYellow));
            UiChecks.Assert(yellowRuns >= 1, "R14b: preview phải có ít nhất 1 đoạn tô vàng");
            return true;
        });

        runner.Check("R14c R6 17:30: co nhac cuoi ngay hom nay thi mo S16 la soan san mau 5", () =>
        {
            UiChecks.Ui(window, () =>
            {
                new NotificationService(db).Create(NotificationKind.EndOfDayReport,
                    "Báo cáo cuối ngày — soạn mẫu 5 (17:30)", "Đã 17:30.", null,
                    AppState.Tasks!.CurrentUser.Id);
            });
            var view = UiChecks.Ui(window, () =>
            {
                var v = new ZaloView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var editor = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).First(t => t.MinHeight >= 400));
            var text = UiChecks.Ui(window, () => editor.Text);
            UiChecks.Assert(text.Contains("BÁO CÁO TIẾN ĐỘ CUỐI NGÀY", StringComparison.Ordinal),
                $"R14c: R6 phải soạn sẵn mẫu 5, thực tế '{text}'");
            UiChecks.Assert(text.Contains("5. Đánh giá tiến độ:", StringComparison.Ordinal),
                "R14c: mẫu 5 phải đủ 5 mục");
            return true;
        });

        runner.Check("R14e SPEC-N7 S16 tim chat + loc thanh vien + toggle quet theo nhom + R6 (b) soan du 5 muc qua ComposeEndOfDayReport", () =>
        {
            UiChecks.SwitchUser(window, "Quản lý", "Dashboard");
            UiChecks.Ui(window, () => R14eSeed.InsertMessagesAndTasks(db));
            // R6 (b) TRƯỚC: ctor tự gọi OpenEndOfDayReport (đã có nhắc cuối ngày hôm
            // nay từ R14c) — editor phải điền mục 2/3 từ việc thật, không để trống
            // "___" như đường Compose(template5) cũ.
            var view = UiChecks.Ui(window, () =>
            {
                var v = new ZaloView(db, () => AppState.Tasks!.CurrentUser);
                WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content = v;
                return v;
            });
            UiChecks.Ui(window, () => view.UpdateLayout());
            var editor = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).First(t => t.MinHeight >= 400));
            var text = UiChecks.Ui(window, () => editor.Text);
            UiChecks.Assert(text.Contains("Lắp tủ bếp R14e", StringComparison.Ordinal),
                "R14e (b): R6 phải điền việc hoàn thành hôm nay (mục 2) qua ComposeEndOfDayReport");
            UiChecks.Assert(text.Contains("Lắp cửa R14e", StringComparison.Ordinal),
                "R14e (b): R6 phải điền việc đến hạn ngày mai (mục 3) qua ComposeEndOfDayReport");

            // Chọn nhóm để đo tìm/lọc/toggle (chọn lại xóa editor — đo R6 xong mới chọn).
            UiChecks.Ui(window, () =>
            {
                var list = UiChecks.Descendants<ListBox>(view).First();
                list.SelectedIndex = 0;
            });
            Func<ListBox, List<string>> itemTexts = lb => lb.Items.OfType<ListBoxItem>()
                .Select(i => i.Content is TextBlock tb ? tb.Text : i.Content?.ToString() ?? "")
                .ToList();
            var messageList = UiChecks.Ui(window, () =>
                UiChecks.Descendants<ListBox>(view).First(l => (string?)l.Tag == "ZaloMessageList"));
            var memberList = UiChecks.Ui(window, () =>
                UiChecks.Descendants<ListBox>(view).First(l => (string?)l.Tag == "ZaloMemberList"));

            // 1. Toggle quét: 32px, mặc định BẬT (nhóm seed IncludeInScan = 1).
            var toggle = UiChecks.Ui(window, () => UiChecks.Descendants<ToggleButton>(view).Single());
            var (toggleHeight, toggleChecked, toggleContent) = UiChecks.Ui(window, () =>
                (toggle.Height, toggle.IsChecked, toggle.Content?.ToString() ?? ""));
            UiChecks.Assert(Math.Abs(toggleHeight - 32) < 0.01,
                $"R14e: toggle quét phải 32px, thực tế {toggleHeight}px");
            UiChecks.Assert(toggleChecked == true && toggleContent == "Đã bật quét & nhắc",
                $"R14e: nhóm mặc định bật quét phải hiện 'Đã bật quét & nhắc', thực tế '{toggleContent}'");

            // 2. Ô tìm chat: placeholder + lọc theo nội dung/tên người gửi.
            var chatSearch = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).First(t => (string?)t.Tag == "ZaloChatSearchBox"));
            UiChecks.Assert(Math.Abs(chatSearch.Height - 32) < 0.01,
                $"R14e: ô tìm chat phải 32px, thực tế {chatSearch.Height}px");
            var chatPlaceholder = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBlock>(view).First(t => t.Text == "Tìm trong đoạn chat…"));
            UiChecks.Assert(chatPlaceholder is not null, "R14e: thiếu placeholder 'Tìm trong đoạn chat…'");
            UiChecks.Ui(window, () => chatSearch.Text = "tủ bếp");
            var shown = UiChecks.Ui(window, () => itemTexts(messageList));
            UiChecks.Assert(shown.Count == 1 && shown[0].Contains("tủ bếp", StringComparison.Ordinal),
                $"R14e: tìm 'tủ bếp' phải chỉ còn 1 tin khớp, thực tế [{string.Join(" | ", shown)}]");
            UiChecks.Ui(window, () => chatSearch.Text = "zzz không khớp");
            shown = UiChecks.Ui(window, () => itemTexts(messageList));
            UiChecks.Assert(shown.Count == 1 && shown[0] == "Không tìm thấy tin nhắn nào khớp.",
                $"R14e: tìm không khớp phải hiện 'Không tìm thấy tin nhắn nào khớp.', thực tế [{string.Join(" | ", shown)}]");
            UiChecks.Ui(window, () => chatSearch.Text = "");
            shown = UiChecks.Ui(window, () => itemTexts(messageList));
            UiChecks.Assert(shown.Count == 2, $"R14e: xóa ô tìm phải hiện lại 2 tin, thực tế {shown.Count}");

            // 3. Ô lọc thành viên: placeholder + lọc theo tên.
            var memberSearch = UiChecks.Ui(window, () =>
                UiChecks.Descendants<TextBox>(view).First(t => (string?)t.Tag == "ZaloMemberSearchBox"));
            UiChecks.Assert(Math.Abs(memberSearch.Height - 32) < 0.01,
                $"R14e: ô lọc thành viên phải 32px, thực tế {memberSearch.Height}px");
            UiChecks.Assert(UiChecks.Ui(window, () =>
                    UiChecks.Descendants<TextBlock>(view).Any(t => t.Text == "Lọc thành viên theo tên…")),
                "R14e: thiếu placeholder 'Lọc thành viên theo tên…'");
            UiChecks.Ui(window, () => memberSearch.Text = "Sale");
            var members = UiChecks.Ui(window, () => itemTexts(memberList));
            UiChecks.Assert(members.Count == 1 && members[0].Contains("Anh Sale", StringComparison.Ordinal),
                $"R14e: lọc 'Sale' phải chỉ còn 1 thành viên, thực tế [{string.Join(" | ", members)}]");
            UiChecks.Ui(window, () => memberSearch.Text = "");
            members = UiChecks.Ui(window, () => itemTexts(memberList));
            UiChecks.Assert(members.Count == 2, $"R14e: xóa ô lọc phải hiện lại 2 thành viên, thực tế {members.Count}");

            // 4. Toggle tắt → nhãn đổi + DB IncludeInScan = 0; bật lại → về như cũ.
            UiChecks.Ui(window, () => toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));
            (toggleChecked, toggleContent) = UiChecks.Ui(window, () =>
                (toggle.IsChecked, toggle.Content?.ToString() ?? ""));
            UiChecks.Assert(toggleChecked == false && toggleContent == "Bật quét & nhắc",
                $"R14e: tắt quét phải hiện 'Bật quét & nhắc', thực tế '{toggleContent}'");
            UiChecks.Assert(!UiChecks.Ui(window, () => new ZaloService(db).GetGroup(1)!.IncludeInScan),
                "R14e: tắt toggle phải ghi IncludeInScan = 0 vào DB");
            UiChecks.Ui(window, () => toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));
            (toggleChecked, toggleContent) = UiChecks.Ui(window, () =>
                (toggle.IsChecked, toggle.Content?.ToString() ?? ""));
            UiChecks.Assert(toggleChecked == true && toggleContent == "Đã bật quét & nhắc",
                $"R14e: bật lại phải hiện 'Đã bật quét & nhắc', thực tế '{toggleContent}'");
            UiChecks.Assert(UiChecks.Ui(window, () => new ZaloService(db).GetGroup(1)!.IncludeInScan),
                "R14e: bật lại toggle phải ghi IncludeInScan = 1 vào DB");

            UiChecks.Ui(window, () => R14eSeed.DeleteMessagesAndTasks(db));
            return true;
        });
    }

    /// <summary>L-02: nút chính đang hiện = Button có Style PrimaryButton + Visibility Visible.</summary>
    private static List<string> VisiblePrimaryButtons(Window window, ZaloView view) =>
        UiChecks.Ui(window, () =>
            UiChecks.Descendants<Button>(view)
                .Where(b => b.Visibility == Visibility.Visible
                    && ReferenceEquals(b.Style, TaskCard.TryStyle("PrimaryButton")))
                .Select(b => b.Content?.ToString() ?? "")
                .ToList());

    /// <summary>Seed riêng cho R14d (dọn sau check): 1 dự án + 1 nhóm + 1 thành viên
    /// + 2 việc (1 hoàn thành hôm nay → mục 2 báo cáo cuối ngày; 1 đến hạn ngày
    /// mai → mục 3), mã riêng DA-R14D để không đụng seed R14a; chạy trên luồng UI
    /// (AppDb 1 connection). Ngày lấy theo DateTime.Now (giờ máy) để khớp với
    /// ngày ComposeEndOfDayReport dùng khi bấm nút.</summary>
    private static class R14dSeed
    {
        public static void InsertGroup(AppDb db)
        {
            var now = DateTime.UtcNow.ToString("o");
            var userId = AppState.Tasks!.CurrentUser.Id;
            var today = DateOnly.FromDateTime(DateTime.Now);
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer, Address, Status) " +
                "VALUES ('DA-R14D', 'Căn hộ R14d', 'Chị R14d', 'Số 2 đường Mẫu', 'Đang làm'); " +
                "INSERT INTO ZaloGroups (ProjectId, Name, CustomerName, CustomerPhone, IncludeInScan, CreatedAtUtc, CreatedById) " +
                "VALUES ((SELECT Id FROM Projects WHERE Code = 'DA-R14D'), 'Zalo — Căn hộ R14d — Chị R14d 2026', 'Chị R14d', '0900000009', 1, $now, $u); " +
                "INSERT INTO ZaloGroupMembers (GroupId, Name, Role, Phone) " +
                "VALUES ((SELECT Id FROM ZaloGroups WHERE ProjectId = (SELECT Id FROM Projects WHERE Code = 'DA-R14D')), 'Chị R14d', 0, '0900000009'); " +
                "INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, Priority, Status, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, LaborCost) " +
                "VALUES ('TT-R14D1', 'Lắp tủ bếp R14d', '', (SELECT Id FROM Projects WHERE Code = 'DA-R14D'), '', 1, $u, $u, 1, 3, $today, $now, $now, $done, 0); " +
                "INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, Priority, Status, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, LaborCost) " +
                "VALUES ('TT-R14D2', 'Lắp cửa R14d', '', (SELECT Id FROM Projects WHERE Code = 'DA-R14D'), '', 1, $u, $u, 1, 1, $tomorrow, $now, $now, NULL, 0);";
            cmd.Parameters.AddWithValue("$now", now);
            cmd.Parameters.AddWithValue("$u", userId);
            cmd.Parameters.AddWithValue("$today", today.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$tomorrow", today.AddDays(1).ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$done", today.ToDateTime(new TimeOnly(10, 0)).ToString("o"));
            cmd.ExecuteNonQuery();
        }

        public static void DeleteGroup(AppDb db)
        {
            using var cmd = db.Conn.CreateCommand();
            // Xóa việc trước (Tasks.ProjectId REFERENCES Projects(Id), FK bật).
            cmd.CommandText = "DELETE FROM Tasks WHERE ProjectId IN " +
                "(SELECT Id FROM Projects WHERE Code = 'DA-R14D'); " +
                "DELETE FROM ZaloGroupMembers WHERE GroupId IN " +
                "(SELECT Id FROM ZaloGroups WHERE ProjectId = (SELECT Id FROM Projects WHERE Code = 'DA-R14D')); " +
                "DELETE FROM ZaloGroups WHERE ProjectId = (SELECT Id FROM Projects WHERE Code = 'DA-R14D'); " +
                "DELETE FROM Projects WHERE Code = 'DA-R14D';";
            cmd.ExecuteNonQuery();
        }
    }

    /// <summary>Seed riêng cho R14e (dọn sau check): 2 tin nhắn + 2 việc cho dự án
    /// R14a (Id 1) — việc hoàn thành hôm nay → mục 2 báo cáo cuối ngày, việc đến
    /// hạn ngày mai → mục 3; tin nhắn mang dấu "R14e" để dọn đúng hàng seed.</summary>
    private static class R14eSeed
    {
        public static void InsertMessagesAndTasks(AppDb db)
        {
            var now = DateTime.UtcNow.ToString("o");
            var userId = AppState.Tasks!.CurrentUser.Id;
            var today = DateOnly.FromDateTime(DateTime.Now);
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT INTO ZaloMessages (GroupId, Sender, Text, Kind, State, CreatedAtUtc, CreatedById) " +
                "VALUES (1, 'Anh Sale', 'Lắp tủ bếp R14e xong rồi, mai nghiệm thu.', 0, 0, $now, $u); " +
                "INSERT INTO ZaloMessages (GroupId, Sender, Text, Kind, State, CreatedAtUtc, CreatedById) " +
                "VALUES (1, 'Chị Thu', 'Chuyển khoản đợt 1 R14e nhé.', 0, 0, $now, $u); " +
                "INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, Priority, Status, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, LaborCost) " +
                "VALUES ('TT-R14E1', 'Lắp tủ bếp R14e', '', 1, '', 1, $u, $u, 1, 3, $today, $now, $now, $done, 0); " +
                "INSERT INTO Tasks (Code, Title, Description, ProjectId, Location, Stage, AssignerId, AssigneeId, Priority, Status, DueDate, CreatedAtUtc, UpdatedAtUtc, CompletedAtUtc, LaborCost) " +
                "VALUES ('TT-R14E2', 'Lắp cửa R14e', '', 1, '', 1, $u, $u, 1, 1, $tomorrow, $now, $now, NULL, 0);";
            cmd.Parameters.AddWithValue("$now", now);
            cmd.Parameters.AddWithValue("$u", userId);
            cmd.Parameters.AddWithValue("$today", today.ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$tomorrow", today.AddDays(1).ToString("yyyy-MM-dd"));
            cmd.Parameters.AddWithValue("$done", today.ToDateTime(new TimeOnly(10, 0)).ToString("o"));
            cmd.ExecuteNonQuery();
        }

        public static void DeleteMessagesAndTasks(AppDb db)
        {
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "DELETE FROM ZaloMessages WHERE Text LIKE '%R14e%'; " +
                "DELETE FROM Tasks WHERE Code LIKE 'TT-R14E%';";
            cmd.ExecuteNonQuery();
        }
    }

    private static ZaloView CurrentView(MainWindow window) =>
        UiChecks.Ui(window, () =>
            (ZaloView)WpfDriver.FindNamed<ContentControl>(window, "ContentHost")!.Content!);

    /// <summary>Seed dữ liệu R14 trên DB smoke (chạy trên luồng UI — AppDb 1 connection):
    /// 1 dự án + 1 nhóm tên cũ + 2 thành viên + 1 hợp đồng 120tr + 2 đợt 40/60.</summary>
    private static class R14Seed
    {
        public static void InsertGroupWithContract(AppDb db)
        {
            var now = DateTime.UtcNow.ToString("o");
            var userId = AppState.Tasks!.CurrentUser.Id;
            using var cmd = db.Conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Projects (Code, Name, Customer, Address, Status) " +
                "VALUES ('DA-000001', 'Căn hộ Sunrise', 'Nguyễn Văn A', 'Số 1 đường Mẫu', 'Đang làm'); " +
                "INSERT INTO ZaloGroups (ProjectId, Name, CustomerName, CustomerPhone, IncludeInScan, CreatedAtUtc, CreatedById) " +
                "VALUES (1, 'Nhóm Zalo dự án A', 'Nguyễn Văn A', '0900000001', 1, $now, $u); " +
                "INSERT INTO ZaloGroupMembers (GroupId, Name, Role, Phone) VALUES (1, 'Nguyễn Văn A', 0, '0900000001'); " +
                "INSERT INTO ZaloGroupMembers (GroupId, Name, Role, Phone) VALUES (1, 'Anh Sale', 1, '0900000002'); " +
                "INSERT INTO Deals (CustomerName, ProjectName, Stage, StageChangedAtUtc, CreatedAtUtc) " +
                "VALUES ('Nguyễn Văn A', 'Căn hộ Sunrise', 2, $now, $now); " +
                "INSERT INTO Quotes (Code, DealId, CustomerName, ProjectName, QuoteDate, VatPercent, DepositPercent, Status, CreatedById, CreatedAtUtc, UpdatedAtUtc, ProjectId) " +
                "VALUES ('BG-000001', 1, 'Nguyễn Văn A', 'Căn hộ Sunrise', '2026-12-01', 10, 40, 2, $u, $now, $now, 1); " +
                "INSERT INTO Contracts (Code, QuoteId, CustomerName, ProjectName, TotalValue, Status, CreatedById, CreatedAtUtc) " +
                "VALUES ('HD-000001', 1, 'Nguyễn Văn A', 'Căn hộ Sunrise', 120000000, 1, $u, $now); " +
                "INSERT INTO PaymentInstallments (ContractId, [Order], Percent, Milestone, Amount, DueDate, Status) " +
                "VALUES (1, 1, 40, 'Tạm ứng', 48000000, '2027-01-15', 0), (1, 2, 60, 'Nghiệm thu', 72000000, '2027-02-15', 0);";
            cmd.Parameters.AddWithValue("$now", now);
            cmd.Parameters.AddWithValue("$u", userId);
            cmd.ExecuteNonQuery();
        }
    }
}
