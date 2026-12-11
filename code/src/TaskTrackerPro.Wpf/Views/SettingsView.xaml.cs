// S6 — Cài đặt & Sao lưu (bản xây lại v3.0.0, ticket R2): Chung / Giao diện / Thông tin
// công ty / Tài chính (ngưỡng biên + lịch thanh toán + mẫu HĐ) / Người dùng & quyền
// (vai trò từ bảng Roles) / Nhà cung cấp / Dữ liệu mẫu / Sao lưu.
// Nhóm Tài chính + Nhà cung cấp + vai trò VIẾT LẠI, không copy code cũ (R2).
// Sao lưu/khôi phục thật + tạo/xóa đợt dữ liệu mẫu thuộc ticket sau (R5 / ticket mẫu) —
// ở đây chỉ hiện thông tin + nhắc 7 ngày theo AppSettings, không làm giả chức năng.
// VÒNG SỬA F-A2 (11/12/2026, đợt 1): nhóm nhạy cảm (Thông tin công ty, Tài chính,
// Người dùng & quyền, Nhà cung cấp) chỉ hiện với người có key settings.manage —
// đọc live CurrentUser mỗi lần gọi, KHÔNG snapshot lúc dựng (MainWindow cache view này,
// UserPicker đổi người trong lúc app chạy). Mọi ghi Settings + gọi service nhạy cảm
// đều qua guard tầng service (SettingsService / RequirePermission) — UI chỉ là lớp phụ.

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskTrackerPro.Core;

namespace TaskTrackerPro.Wpf.Views;

public partial class SettingsView : UserControl
{
    private readonly AppDb _db;
    private readonly SettingsService _settingsSvc;

    /// <summary>Vòng sửa F-A2 — provider người dùng hiện tại, ĐỌC LIVE mỗi lần gọi
    /// (MainWindow truyền () =&gt; _tasks.CurrentUser). KHÔNG snapshot lúc dựng:
    /// MainWindow cache view này (_settingsView ??= ...) và UserPicker đổi người trong
    /// lúc app chạy — snapshot sẽ cũ sau khi đổi người. Null = chưa nối (mặc định:
    /// không có quyền quản trị, nhóm nhạy cảm ẩn).</summary>
    public Func<User>? CurrentUser { get; set; }

    /// <summary>Người dùng hiện tại để truyền làm actor cho service (đọc live mỗi lần gọi).
    /// Chưa nối provider thì chặn luôn — không đoán actor.</summary>
    private User Actor() => CurrentUser?.Invoke()
        ?? throw new RuleException("Không xác định được người dùng hiện tại.");

    /// <summary>Có key settings.manage không — đọc live quyền của người hiện tại mỗi lần gọi.</summary>
    private bool CanManageSettings() => CurrentUser is not null
        && Authorization.HasPermission(_db, CurrentUser(), PermissionKeys.SettingsManage);

    /// <summary>R3 — Web thợ do khung app truyền vào (MainWindow); dòng "Web thợ (LAN)"
    /// đọc <see cref="WebApi.IsRunning"/> thật. Null = chưa có Web (hiện "dừng").</summary>
    public WebApi? Web { get; set; }

    /// <summary>Lịch thanh toán đang sửa trong bộ nhớ (chưa lưu) — đồng bộ từ ô nhập mỗi
    /// lần gõ; [Lưu lịch thanh toán] mới ghi JSON vào Settings.</summary>
    private List<PaymentInstallmentDraft> _scheduleDrafts = new();
    /// <summary>Control lịch thanh toán — tạo mới mỗi lần Refresh() (WPF không cho gắn lại
    /// 1 element đã có parent cũ vào panel mới).</summary>
    private StackPanel _scheduleRows = new();
    private TextBlock _scheduleError = new();
    private Button _saveScheduleButton = new();
    private string? _scheduleParseError;

    /// <summary>R3 sẽ nối màn này vào khung app (truyền AppDb đã mở). Không có ctor không
    /// tham số — màn này không tự mở DB.</summary>
    public SettingsView(AppDb db)
    {
        _db = db;
        _settingsSvc = new SettingsService(db);
        InitializeComponent();
        Refresh();
    }

    public void Refresh()
    {
        var settings = _db.LoadSettings();
        _scheduleDrafts = PaymentScheduleSettings.Parse(_db.GetSetting(PaymentScheduleSettings.SettingsKey, ""));
        _scheduleParseError = null;
        Body.Children.Clear();
        Body.Children.Add(Card(BuildGeneralGroup(settings)));
        Body.Children.Add(Card(BuildInterfaceGroup()));
        // Vòng sửa F-A2: nhóm nhạy cảm chỉ hiện với người có settings.manage (đọc live).
        // Không có quyền thì chỉ hiện dòng ghi chú — không hiện ô nhập / nút sửa.
        if (CanManageSettings())
        {
            Body.Children.Add(Card(BuildCompanyGroup(settings)));
            Body.Children.Add(Card(BuildFinanceGroup(settings)));
            Body.Children.Add(Card(BuildUsersGroup()));
            Body.Children.Add(Card(BuildSuppliersGroup()));
        }
        else
        {
            Body.Children.Add(Card(BuildRestrictedNote()));
        }

        Body.Children.Add(Card(BuildSampleGroup()));
        Body.Children.Add(Card(BuildBackupGroup(settings)));
    }

    /// <summary>Vòng sửa F-A2: dòng ghi chú thay cho 4 nhóm nhạy cảm khi người hiện tại
    /// không có key settings.manage.</summary>
    private StackPanel BuildRestrictedNote()
    {
        var g = new StackPanel();
        g.Children.Add(GroupTitle("Cài đặt quản trị"));
        g.Children.Add(Info("Các nhóm Thông tin công ty, Tài chính, Người dùng & quyền, Nhà cung cấp chỉ Quản lý mới xem/sửa được."));
        return g;
    }

    // ---------- 1. Chung (giữ nguyên ý V2-15; dòng Web thợ giữ nguyên chữ) ----------

    private StackPanel BuildGeneralGroup(AppSettings s)
    {
        var g = new StackPanel();
        g.Children.Add(GroupTitle("Chung"));
        g.Children.Add(Info($"Thư mục dữ liệu: {AppPaths.BaseDir}"));
        g.Children.Add(Info($"Thư mục lưu ảnh (file ngoài DB): {s.PhotoFolder}"));
        g.Children.Add(Info("Ngôn ngữ giao diện: tiếng Việt (mặc định, V1 chỉ tiếng Việt)."));
        g.Children.Add(Info($"Ảnh nén tối đa: {s.MaxPhotoBytes / 1024} KB/ảnh (đã chốt ~500KB–1MB). Cảnh báo tổng ảnh/dự án khi vượt {s.ProjectPhotoWarnBytes / 1024 / 1024} MB."));
        g.Children.Add(Info($"Nhắc sao lưu khi chưa sao lưu {s.BackupWarnDays} ngày. Lần sao lưu cuối: " +
            (s.LastBackupAtUtc is null ? "chưa sao lưu lần nào" : s.LastBackupAtUtc.Value.ToString("dd/MM/yyyy HH:mm") + " UTC")));
        // Dòng Web thợ giữ nguyên chữ spec V2-15 §B2 — trạng thái đọc WebApi.IsRunning
        // thật (R3 nối ở MainWindow; F5 việc 104). Chưa có Web thì hiện "dừng".
        g.Children.Add(new TextBlock
        {
            Text = "Web thợ (LAN): http://localhost:8080 — " + (Web?.IsRunning == true ? "đang chạy" : "dừng"),
            FontSize = 13,
            Foreground = SubBrush(),
            Margin = new Thickness(0, 0, 0, 4),
            TextWrapping = TextWrapping.Wrap,
        });
        return g;
    }

    // ---------- 2. Giao diện (theme Sáng/Tối, mặc định Sáng) ----------

    private StackPanel BuildInterfaceGroup()
    {
        var g = new StackPanel();
        g.Children.Add(GroupTitle("Giao diện"));
        var themeNow = ThemeSettings.GetTheme(_db);
        var lightRadio = new RadioButton { Content = "Sáng", FontSize = 14, GroupName = "Theme", Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
        var darkRadio = new RadioButton { Content = "Tối", FontSize = 14, GroupName = "Theme", VerticalAlignment = VerticalAlignment.Center };
        lightRadio.IsChecked = themeNow == ThemeSettings.Light;
        darkRadio.IsChecked = themeNow == ThemeSettings.Dark;
        lightRadio.Checked += (_, _) => Run(() => ThemeSettings.SetTheme(_db, ThemeSettings.Light));
        darkRadio.Checked += (_, _) => Run(() => ThemeSettings.SetTheme(_db, ThemeSettings.Dark));
        var themeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        themeRow.Children.Add(lightRadio);
        themeRow.Children.Add(darkRadio);
        g.Children.Add(themeRow);
        g.Children.Add(Info("Đổi theme áp dụng khi khởi động lại app."));
        return g;
    }

    // ---------- 3. Thông tin công ty ----------

    private StackPanel BuildCompanyGroup(AppSettings s)
    {
        var g = new StackPanel();
        g.Children.Add(GroupTitle("Thông tin công ty"));
        g.Children.Add(Info("In ở đầu báo giá/hợp đồng khi xuất PDF/Excel. Để trống thì PDF hiện câu “Chưa nhập thông tin công ty — vào Cài đặt”."));
        var nameBox = new TextBox { Text = s.CompanyName, Margin = new Thickness(0, 8, 0, 4) };
        var addressBox = new TextBox { Text = s.CompanyAddress, Margin = new Thickness(0, 0, 0, 4) };
        var contactBox = new TextBox { Text = s.CompanyContact, Margin = new Thickness(0, 0, 0, 8) };
        g.Children.Add(new TextBlock { Text = "Tên công ty:", FontSize = 14, Foreground = SubBrush() });
        g.Children.Add(nameBox);
        g.Children.Add(new TextBlock { Text = "Địa chỉ:", FontSize = 14, Foreground = SubBrush() });
        g.Children.Add(addressBox);
        g.Children.Add(new TextBlock { Text = "Liên hệ (điện thoại/email):", FontSize = 14, Foreground = SubBrush() });
        g.Children.Add(contactBox);
        g.Children.Add(ActionButton("Lưu thông tin công ty", () => Run(() =>
        {
            var settings = _db.LoadSettings();
            settings.CompanyName = nameBox.Text.Trim();
            settings.CompanyAddress = addressBox.Text.Trim();
            settings.CompanyContact = contactBox.Text.Trim();
            _settingsSvc.SaveSettings(Actor(), settings);
            MessageBox.Show("Đã lưu thông tin công ty.", "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        })));
        return g;
    }

    // ---------- 4. Tài chính (MỚI — R2) ----------

    private StackPanel BuildFinanceGroup(AppSettings s)
    {
        var g = new StackPanel();
        g.Children.Add(GroupTitle("Tài chính"));

        // 4a. Ngưỡng biên lợi nhuận — tham số S6, không hard-code ở code tính toán (R17 đọc).
        g.Children.Add(new TextBlock { Text = "Ngưỡng biên lợi nhuận", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
        g.Children.Add(Info("Biên lợi nhuận dưới ngưỡng vàng thì cờ vàng, dưới ngưỡng đỏ thì cờ đỏ (xem ở S17). Ngưỡng là tham số — Admin sửa được."));
        var warnRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        var warnBox = new TextBox { Text = s.MarginWarnPercent.ToString(), Width = 80, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        warnRow.Children.Add(new TextBlock { Text = "Ngưỡng vàng:", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        warnRow.Children.Add(warnBox);
        warnRow.Children.Add(new TextBlock { Text = "%", FontSize = 14, Foreground = SubBrush(), VerticalAlignment = VerticalAlignment.Center });
        g.Children.Add(warnRow);
        var redRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        var redBox = new TextBox { Text = s.MarginRedPercent.ToString(), Width = 80, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        redRow.Children.Add(new TextBlock { Text = "Ngưỡng đỏ:", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        redRow.Children.Add(redBox);
        redRow.Children.Add(new TextBlock { Text = "%", FontSize = 14, Foreground = SubBrush(), VerticalAlignment = VerticalAlignment.Center });
        g.Children.Add(redRow);
        // Q4: mức đỏ TẠM — nhãn 13px chữ vàng ngay dưới ô đỏ, chỉ biến mất khi Chủ tịch chốt cứng.
        g.Children.Add(new TextBlock
        {
            Text = "TẠM — chờ đối chiếu số liệu thật của xưởng",
            FontSize = 13,
            Foreground = (SolidColorBrush)FindResource("S6WarnText"),
            Margin = new Thickness(0, 2, 0, 8),
        });
        g.Children.Add(ActionButton("Lưu ngưỡng biên", () => Run(() =>
        {
            if (!int.TryParse(warnBox.Text.Trim(), out var warn) || !int.TryParse(redBox.Text.Trim(), out var red))
            {
                throw new RuleException("Ngưỡng biên phải là số nguyên.");
            }

            var error = AppSettings.ValidateMarginThresholds(warn, red);
            if (error is not null) throw new RuleException(error);
            var settings = _db.LoadSettings();
            settings.MarginWarnPercent = warn;
            settings.MarginRedPercent = red;
            _settingsSvc.SaveSettings(Actor(), settings);
            MessageBox.Show($"Đã lưu ngưỡng biên: vàng {warn}%, đỏ {red}%.", "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        })));

        // 4b. Lịch thanh toán mặc định — sửa từng đợt, tổng phải 100%.
        g.Children.Add(new TextBlock { Text = "Lịch thanh toán mặc định", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 16, 0, 4) });
        g.Children.Add(Info("Dùng làm lịch mặc định khi soạn báo giá (S12) và hợp đồng (S14). Đợt cuối luôn gắn mốc “Nghiệm thu” — không xóa được, chỉ sửa %."));
        _scheduleRows = new StackPanel();
        _scheduleError = new TextBlock();
        _saveScheduleButton = new Button();
        RenderScheduleRows();
        g.Children.Add(_scheduleRows);
        _scheduleError.FontSize = 13;
        _scheduleError.Margin = new Thickness(0, 4, 0, 0);
        _scheduleError.TextWrapping = TextWrapping.Wrap;
        g.Children.Add(_scheduleError);
        var scheduleButtons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        scheduleButtons.Children.Add(ActionButton("[+ Thêm đợt]", () =>
        {
            _scheduleDrafts.Add(new PaymentInstallmentDraft(0, ""));
            RenderScheduleRows();
            ValidateScheduleLive();
        }));
        _saveScheduleButton.Content = "Lưu lịch thanh toán";
        _saveScheduleButton.Style = (Style)FindResource("S6DefaultButton");
        _saveScheduleButton.Margin = new Thickness(8, 0, 0, 0);
        _saveScheduleButton.Click += (_, _) => Run(() =>
        {
            var error = _scheduleParseError ?? PaymentScheduleSettings.Validate(_scheduleDrafts);
            if (error is not null) throw new RuleException(error);
            _settingsSvc.SetSetting(Actor(), PaymentScheduleSettings.SettingsKey, PaymentScheduleSettings.ToJson(_scheduleDrafts));
            MessageBox.Show("Đã lưu lịch thanh toán mặc định.", "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        });
        scheduleButtons.Children.Add(_saveScheduleButton);
        g.Children.Add(scheduleButtons);
        ValidateScheduleLive();

        // 4c. Mẫu hợp đồng A4 — soạn mẫu + xem trước (dữ liệu mẫu Q6) + khôi phục mẫu chuẩn.
        g.Children.Add(new TextBlock { Text = "Mẫu hợp đồng A4", FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 16, 0, 4) });
        g.Children.Add(Info("Placeholder dùng được: {Tên khách hàng}, {Tổng giá trị}, {Tổng bằng chữ}, {Lịch thanh toán}, {Ngày ký}…"));
        var templateSvc = new ContractTemplateService(_db);
        var def = templateSvc.GetDefault();
        var templateBox = new TextBox
        {
            Text = def?.BodyText ?? "",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Height = 300,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Margin = new Thickness(0, 4, 0, 8),
            FontSize = 14,
        };
        g.Children.Add(templateBox);
        var templateButtons = new StackPanel { Orientation = Orientation.Horizontal };
        templateButtons.Children.Add(ActionButton("Lưu mẫu hợp đồng", () => Run(() =>
        {
            if (def is null) throw new RuleException("Chưa có mẫu hợp đồng mặc định.");
            templateSvc.Update(Actor(), def.Id, def.Name, templateBox.Text);
            MessageBox.Show("Đã lưu mẫu hợp đồng.", "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        })));
        var previewBtn = ActionButton("[Xem trước]", () => Run(() =>
        {
            var schedule = PaymentScheduleSettings.Parse(_db.GetSetting(PaymentScheduleSettings.SettingsKey, ""));
            var rendered = ContractTemplatePreview.Render(templateBox.Text, ContractTemplatePreview.SampleWithSchedule(schedule));
            new ContractPreviewWindow(rendered) { Owner = Window.GetWindow(this) }.ShowDialog();
        }));
        previewBtn.Margin = new Thickness(8, 0, 0, 0);
        templateButtons.Children.Add(previewBtn);
        var restoreBtn = ActionButton("[Khôi phục mẫu chuẩn]", () => Run(() =>
        {
            if (def is null) throw new RuleException("Chưa có mẫu hợp đồng mặc định.");
            if (MessageBox.Show("Ghi đè mẫu hiện tại bằng mẫu hợp đồng chuẩn? Nội dung đã sửa sẽ mất.",
                    "Khôi phục mẫu chuẩn", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            templateSvc.Update(Actor(), def.Id, ContractTemplateDefaults.StandardName, ContractTemplateDefaults.Standard);
            MessageBox.Show("Đã khôi phục mẫu hợp đồng chuẩn.", "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        }));
        restoreBtn.Margin = new Thickness(8, 0, 0, 0);
        templateButtons.Children.Add(restoreBtn);
        g.Children.Add(templateButtons);
        return g;
    }

    /// <summary>Vẽ lại các dòng đợt thanh toán từ _scheduleDrafts. Đợt cuối: mốc cố định
    /// "Nghiệm thu" (chỉ TextBlock, không ô nhập) + không có nút [Xóa].</summary>
    private void RenderScheduleRows()
    {
        _scheduleRows.Children.Clear();
        for (var i = 0; i < _scheduleDrafts.Count; i++)
        {
            var index = i;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(new TextBlock { Text = $"Đợt {index + 1}:", FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            var percentBox = new TextBox
            {
                Text = _scheduleDrafts[index].Percent.ToString("0.##", CultureInfo.InvariantCulture),
                Width = 70,
                Margin = new Thickness(0, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            percentBox.TextChanged += (_, _) =>
            {
                if (TryParsePercent(percentBox.Text, out var p))
                {
                    _scheduleDrafts[index] = _scheduleDrafts[index] with { Percent = p };
                    _scheduleParseError = null;
                }
                else
                {
                    _scheduleParseError = $"Đợt {index + 1}: % phải là số.";
                }

                ValidateScheduleLive();
            };
            row.Children.Add(percentBox);
            row.Children.Add(new TextBlock { Text = "%", FontSize = 14, Foreground = SubBrush(), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
            if (index == _scheduleDrafts.Count - 1)
            {
                row.Children.Add(new TextBlock { Text = PaymentScheduleSettings.FinalMilestone, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
            }
            else
            {
                var milestoneBox = new TextBox { Text = _scheduleDrafts[index].Milestone, Width = 220, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
                milestoneBox.TextChanged += (_, _) =>
                {
                    _scheduleDrafts[index] = _scheduleDrafts[index] with { Milestone = milestoneBox.Text };
                    ValidateScheduleLive();
                };
                row.Children.Add(milestoneBox);
                var deleteBtn = ActionButton("[Xóa]", () =>
                {
                    PaymentScheduleSettings.RemoveAt(_scheduleDrafts, index);
                    RenderScheduleRows();
                    ValidateScheduleLive();
                });
                row.Children.Add(deleteBtn);
            }

            _scheduleRows.Children.Add(row);
        }
    }

    /// <summary>Tổng sai thì lỗi đỏ + nút Lưu mờ; đúng thì hiện tổng, nút Lưu sáng.</summary>
    private void ValidateScheduleLive()
    {
        var error = _scheduleParseError ?? PaymentScheduleSettings.Validate(_scheduleDrafts);
        if (error is not null)
        {
            _scheduleError.Text = error;
            _scheduleError.Foreground = (SolidColorBrush)FindResource("S6Danger");
            _saveScheduleButton.IsEnabled = false;
        }
        else
        {
            _scheduleError.Text = $"Tổng: {PaymentScheduleSettings.Sum(_scheduleDrafts):0.##}% — hợp lệ.";
            _scheduleError.Foreground = SubBrush();
            _saveScheduleButton.IsEnabled = true;
        }
    }

    private static bool TryParsePercent(string text, out double value)
    {
        text = (text ?? "").Trim();
        return double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value)
            || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    // ---------- 5. Người dùng & quyền (MỞ RỘNG — R2: vai trò từ bảng Roles) ----------

    private StackPanel BuildUsersGroup()
    {
        var g = new StackPanel();
        g.Children.Add(GroupTitle("Người dùng & quyền"));
        g.Children.Add(Info("Quyền tối thiểu: ai cũng xem được việc của mình; chỉ người giao / quản lý mới giao/sửa việc của người khác; người nhận tự bắt đầu/hoàn thành việc của mình; chỉ Giám sát/Quản lý được nghiệm thu."));
        var roleSvc = new RoleService(_db);
        foreach (var role in roleSvc.ListRoles())
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(new TextBlock
            {
                Text = $"• {role.Name} — {role.UserCount} người dùng",
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Width = 380,
                TextWrapping = TextWrapping.Wrap,
            });
            row.Children.Add(ActionButton("[Sửa tên]", () => Run(() =>
            {
                var owner = Window.GetWindow(this);
                var newName = PromptDialog.Show(owner!, "Sửa tên vai trò", "Tên vai trò:", role.Name);
                if (newName is null) return;
                roleSvc.RenameRole(Actor(), role.Id, newName);
                Refresh();
            })));
            if (!role.IsBuiltIn)
            {
                var deleteBtn = ActionButton("[Xóa]", () => Run(() =>
                {
                    roleSvc.DeleteRole(Actor(), role.Id);
                    MessageBox.Show($"Đã xóa vai trò “{role.Name}”.", "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
                    Refresh();
                }));
                deleteBtn.Style = (Style)FindResource("S6DangerTextButton");
                deleteBtn.Margin = new Thickness(8, 0, 0, 0);
                row.Children.Add(deleteBtn);
            }

            g.Children.Add(row);
        }

        var addRoleBtn = ActionButton("[+ Thêm vai trò]", () => Run(() =>
        {
            var owner = Window.GetWindow(this);
            var result = AddRoleDialog.Show(owner!);
            if (result is null) return;
            roleSvc.AddRole(Actor(), result.Value.Name, result.Value.Keys);
            Refresh();
        }));
        addRoleBtn.Margin = new Thickness(0, 8, 0, 0);
        g.Children.Add(addRoleBtn);

        var userSvc = new UserService(_db);
        foreach (var u in userSvc.List())
        {
            g.Children.Add(Info($"• {u.Name} — {u.RoleName} — {(u.IsActive ? "đang hoạt động" : "đã khóa")}"));
        }

        // Hàng "Thêm người": dropdown vai trò đọc từ Roles, chọn mặc định theo tên "Thợ".
        var addRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        var nameBox = new TextBox { Width = 240, Margin = new Thickness(0, 0, 12, 0) };
        var roleBox = new ComboBox { Width = 140, Margin = new Thickness(0, 0, 12, 0) };
        foreach (var r in roleSvc.ListRoles())
        {
            roleBox.Items.Add(new ComboBoxItem { Content = r.Name, Tag = r.Id });
        }

        roleBox.SelectedItem = roleBox.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => string.Equals((string)i.Content, "Thợ", StringComparison.Ordinal))
            ?? roleBox.Items[0];
        addRow.Children.Add(nameBox);
        addRow.Children.Add(roleBox);
        addRow.Children.Add(ActionButton("Thêm người", () => Run(() =>
        {
            var roleId = (long)((ComboBoxItem)roleBox.SelectedItem!).Tag!;
            userSvc.Add(Actor(), nameBox.Text, roleId);
            Refresh();
        })));
        g.Children.Add(addRow);
        return g;
    }

    // ---------- 6. Nhà cung cấp (MỚI — R2) ----------

    private StackPanel BuildSuppliersGroup()
    {
        var g = new StackPanel();
        g.Children.Add(GroupTitle("Nhà cung cấp"));
        g.Children.Add(Info("Dùng làm dropdown ở phiếu nhập (S10) và khối đặt hàng (S8). Tên bắt buộc, không trùng."));
        var svc = new SupplierService(_db);
        foreach (var s in svc.List())
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            var text = $"• {s.Name}";
            if (!string.IsNullOrWhiteSpace(s.Phone)) text += $" — {s.Phone}";
            if (!string.IsNullOrWhiteSpace(s.Note)) text += $" — {s.Note}";
            row.Children.Add(new TextBlock { Text = text, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Width = 380, TextWrapping = TextWrapping.Wrap });
            row.Children.Add(ActionButton("[Sửa]", () => Run(() =>
            {
                var owner = Window.GetWindow(this);
                var result = SupplierDialog.Show(owner!, "Sửa nhà cung cấp", s.Name, s.Phone, s.Note);
                if (result is null) return;
                svc.Update(Actor(), s.Id, result.Value.Name, result.Value.Phone, result.Value.Note);
                Refresh();
            })));
            var deleteBtn = ActionButton("[Xóa]", () => Run(() =>
            {
                svc.Delete(Actor(), s.Id);
                MessageBox.Show($"Đã xóa nhà cung cấp “{s.Name}”.", "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
                Refresh();
            }));
            deleteBtn.Style = (Style)FindResource("S6DangerTextButton");
            deleteBtn.Margin = new Thickness(8, 0, 0, 0);
            row.Children.Add(deleteBtn);
            g.Children.Add(row);
        }

        var addBtn = ActionButton("[+ Thêm]", () => Run(() =>
        {
            var owner = Window.GetWindow(this);
            var result = SupplierDialog.Show(owner!, "Thêm nhà cung cấp", "", "", "");
            if (result is null) return;
            svc.Add(Actor(), result.Value.Name, result.Value.Phone, result.Value.Note);
            Refresh();
        }));
        addBtn.Margin = new Thickness(0, 8, 0, 0);
        g.Children.Add(addBtn);
        return g;
    }

    // ---------- 7. Dữ liệu mẫu (giữ nguyên ý V2-15; mẫu mới V2.1 — Q6) ----------

    private StackPanel BuildSampleGroup()
    {
        var g = new StackPanel();
        g.Children.Add(GroupTitle("Dữ liệu mẫu"));
        g.Children.Add(Info("Dữ liệu mẫu V2.1 (mẫu mới — Q6): khách hàng “Nguyễn Văn Mẫu”, tổng 120.000.000đ, lịch 40/40/20 — dùng cho [Xem trước] mẫu hợp đồng ở nhóm Tài chính."));
        // Chưa có SampleService ở bản xây lại: tạo/xóa đợt dữ liệu mẫu thuộc ticket sau.
        g.Children.Add(Info("Chức năng tạo/xóa đợt dữ liệu mẫu thuộc ticket sau (chưa có bộ sinh dữ liệu mẫu ở bản xây lại)."));
        return g;
    }

    // ---------- 8. Sao lưu / Khôi phục (giữ nguyên ý V2-15; sao lưu thật thuộc R5) ----------

    private StackPanel BuildBackupGroup(AppSettings s)
    {
        var g = new StackPanel();
        g.Children.Add(GroupTitle("Sao lưu / Khôi phục"));
        g.Children.Add(Info($"Sao lưu copy file DB + ghi rõ ngày giờ. Nhắc sao lưu khi chưa sao lưu {s.BackupWarnDays} ngày. Khôi phục sẽ GHI ĐÈ dữ liệu hiện tại — hỏi xác nhận trước."));
        g.Children.Add(ActionButton("Khôi phục từ file sao lưu", () => Run(() =>
        {
            MessageBox.Show("Khôi phục từ file sao lưu thuộc ticket sau (R5) — bản xây lại chưa có chức năng sao lưu/khôi phục.",
                "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
        })));
        return g;
    }

    // ---------- Helper UI cục bộ (style trong SettingsView.xaml) ----------

    private SolidColorBrush SubBrush() => (SolidColorBrush)FindResource("S6TextSub");

    private Border Card(StackPanel inner) => new()
    {
        Background = (SolidColorBrush)FindResource("S6CardBg"),
        BorderBrush = (SolidColorBrush)FindResource("S6CardBorder"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(16),
        Margin = new Thickness(0, 0, 0, 16),
        Child = inner,
    };

    private static TextBlock GroupTitle(string t) => new() { Text = t, FontSize = 16, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) };

    private TextBlock Info(string t) => new() { Text = t, FontSize = 14, Margin = new Thickness(0, 0, 0, 4), TextWrapping = TextWrapping.Wrap, Foreground = SubBrush() };

    private Button ActionButton(string text, Action action)
    {
        var b = new Button { Content = text, Style = (Style)FindResource("S6DefaultButton") };
        b.Click += (_, _) => Run(action);
        return b;
    }

    private static void Run(Action action)
    {
        try
        {
            action();
        }
        catch (RuleException ex)
        {
            MessageBox.Show(ex.Message, "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Lỗi: " + ex.Message, "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Backup_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Sao lưu ngay thuộc ticket sau (R5) — bản xây lại chưa có chức năng sao lưu.",
            "Cài đặt", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
