// Probe độc lập V2 — những điểm SmokeTest của Đội Code KHÔNG bao (hoặc chỉ bao qua lời
// khẳng định của chính đội code), kiểm bằng số liệu độc lập:
// (a) migration từ DB V1.2 thật (old-122.db): 11 bảng V2 mới được tạo, dữ liệu cũ nguyên vẹn;
// (b) quy tắc "Cần mua" MỚI (quyết Giám đốc 08/12) với đúng số trong lệnh giao:
//     sơn cần 10,4 / tồn 4 → thiếu 6,4; keo cần 5 / tồn 5 và dây cần 5 / tồn 6 → KHÔNG vào
//     danh sách; đề xuất Thiếu tự sinh ghi TỔNG nhu cầu theo BOM (10,4) — không ghi số còn
//     thiếu (tránh trừ tồn 2 lần); keo/dây đủ tồn thì có phiếu XK, sơn thì không;
// (c) lệch số đợt thanh toán (Order+1) — ĐÃ SỬA F2: DB lưu Order 1,2; PDF/Web/S14 hiện Đợt 1,2;
// (d) mặc định V2-12: VAT 10%, đặt cọc 50%, mã BG-/HD-000001, hạn việc +30 ngày;
// (e) hết hạn tự động; 1 báo giá tối đa 1 hợp đồng (UNIQUE); cờ Gantt 10pp;
// (f) mẫu 5 bước: 5 việc + checklist 3/3/2/3/2, hạn giữ chỗ +30 ngày (do DueDate NOT NULL);
// (g) nghiệm thu: chỉ ChoNghiemThu + chỉ Giám sát/Quản lý; ghi lại cập nhật cùng Id;
// (h) nhân bản: BOM CÓ sao y không? — Q1 (quyết Giám đốc 08/12): SAO Y CẢ BOM.
using System.Text;
using TaskTrackerPro.Core;

var failures = 0;
void Check(string name, bool ok, string extra = "")
{
    Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (extra == "" ? "" : " — " + extra));
    if (!ok) failures++;
}
void ExpectRule(string name, Action a)
{
    try { a(); Check(name + " (phải chặn)", false); }
    catch (RuleException ex) { Console.WriteLine($"PASS  {name} (đã chặn: {ex.Message})"); }
    catch (Exception ex) { Check(name + $" (sai loại lỗi: {ex.GetType().Name}: {ex.Message})", false); }
}

var today = DateOnly.FromDateTime(DateTime.UtcNow);

// ================= (a) Migration từ DB V1.2 thật =================
var migPath = Path.Combine(Path.GetTempPath(), "v2probe-mig-" + Guid.NewGuid().ToString("N")[..8] + ".db");
File.Copy("/home/hatch/workspace/task-tracker-pro-noi-that/test-team/evidence/v1.3-probe/old-122.db", migPath);
AppPaths.BaseDir = Path.GetDirectoryName(migPath)!;
using (var migDb = new AppDb(migPath))
{
    bool TableExists(string t)
    {
        using var c = migDb.Conn.CreateCommand();
        c.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=$t;";
        c.Parameters.AddWithValue("$t", t);
        return (long)c.ExecuteScalar()! > 0;
    }
    foreach (var t in new[] { "Deals", "Quotes", "QuoteGroups", "QuoteItems", "QuoteStatusHistory",
        "BomLines", "Contracts", "PaymentInstallments", "ContractAttachments", "Acceptances", "ProjectBaselines" })
        Check($"migration: bảng {t} được tạo khi mở DB 1.2.2", TableExists(t));
    var migSvc = new TaskService(migDb, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy });
    Check("migration: dữ liệu cũ nguyên vẹn — 2 người dùng", migSvc.ListUsers().Count == 2);
    Check("migration: dữ liệu cũ nguyên vẹn — 1 dự án", migSvc.ListProjects().Count == 1);
    Check("migration: dữ liệu cũ nguyên vẹn — 4 việc", migSvc.ListTasks(new TaskFilter { PageSize = 100 }).Items.Count == 4);
    Check("migration: dữ liệu cũ nguyên vẹn — 5 đề xuất/báo thiếu", CountRows(migDb, "MaterialRequests") == 5);
    Check("migration: bảng Materials/StockSlips (V1.3) cũng được tạo", TableExists("Materials") && TableExists("StockSlips"));
    int CountRows(AppDb d, string table)
    {
        using var c = d.Conn.CreateCommand();
        c.CommandText = $"SELECT COUNT(*) FROM {table};";
        return (int)(long)c.ExecuteScalar()!;
    }
}

// ================= DB mới cho luồng V2 =================
var dir = Path.Combine(Path.GetTempPath(), "v2probe-" + Guid.NewGuid().ToString("N")[..8]);
AppPaths.BaseDir = dir;
AppPaths.Ensure();
using var db = new AppDb(AppPaths.DbPath);
var admin = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc = new TaskService(db, admin);
var tho = svc.AddUser("Thợ An", Role.Tho);
var giamSat = svc.AddUser("Giám sát Hà", Role.GiamSat);
var inv = new InventoryService(db, svc);
var bom = new BomService(db, svc, inv);
var quotes = new QuoteService(db, svc, inv, bom);
var contracts = new ContractService(db, svc, quotes);
var gantt = new GanttService(db, svc);

// Vật tư kho cho kịch bản Cần mua: sơn tồn 4, keo tồn 5, dây tồn 6.
var son = inv.AddMaterial("SON-PU", "Sơn PU", "lít", MaterialGroup.Son, 4, 0, 0);
var keo = inv.AddMaterial("KEO-502", "Keo 502", "chai", MaterialGroup.Keo, 5, 0, 0);
var day = inv.AddMaterial("DAY-25", "Dây điện 2.5", "m", MaterialGroup.DienNuoc, 6, 0, 0);
Check("kho: 3 vật tư tồn 4/5/6", inv.CurrentStock(son.Id) == 4 && inv.CurrentStock(keo.Id) == 5 && inv.CurrentStock(day.Id) == 6);

// (d) Mặc định V2-12 khi tạo báo giá.
var q = quotes.CreateQuote("Anh Tuấn", "0901234567", "123 Nguyễn Trãi", "Nhà anh Tuấn — Tủ bếp");
Check("(d) mã báo giá BG-000001, trạng thái Nháp", q.Code == "BG-000001" && q.Status == QuoteStatus.Nhap);
Check("(d) VAT mặc định 10%, hiệu lực 30 ngày, đặt cọc 50%", q.VatPercent == 10 && q.ValidDays == 30 && q.DepositPercent == 50);
Check("(d) tạo báo giá tạo luôn thương vụ ở Tư vấn", quotes.GetDeal(q.DealId)?.Stage == DealStage.TuVan);

// Nhóm + hạng mục + BOM: sơn cần 10,4 (lượng tinh 10 × hao hụt Sơn 4%), keo cần 5, dây cần 5.
var g = quotes.AddGroup(q.Id, "Tủ bếp", TemplateStep.LapDat);
var item = quotes.AddItem(q.Id, g.Id, "Tủ bếp dưới 3m", 1, "cái", 15_000_000, QuoteItemType.VatLieu);
var lineSon = bom.AddBomLine(q.Id, item.Id, son.Id, 10);          // hao hụt mặc định Sơn 4% → 10,4
var lineKeo = bom.AddBomLine(q.Id, item.Id, keo.Id, 5, 0);        // hao hụt 0% → 5
var lineDay = bom.AddBomLine(q.Id, item.Id, day.Id, 5, 0);        // hao hụt 0% → 5
Check("(b) % hao hụt mặc định Sơn = 4% (quyết 08/12)", Math.Abs(lineSon.WastePercent - 4) < 1e-9);
Check("(b) định mức sơn = 10,4 lít", Math.Abs(lineSon.NormQty - 10.4) < 1e-9);
Check("(b) định mức keo/dây = 5", Math.Abs(lineKeo.NormQty - 5) < 1e-9 && Math.Abs(lineDay.NormQty - 5) < 1e-9);
Check("(b) % hao hụt mặc định theo nhóm: Gỗ 10 / Phụ kiện 0 / Sơn 4 / Keo 5 TẠM / Điện nước 5 TẠM / Khác 0",
    BomService.DefaultWastePercent(MaterialGroup.Go) == 10 &&
    BomService.DefaultWastePercent(MaterialGroup.PhuKien) == 0 &&
    BomService.DefaultWastePercent(MaterialGroup.Son) == 4 &&
    BomService.DefaultWastePercent(MaterialGroup.Keo) == 5 &&
    BomService.DefaultWastePercent(MaterialGroup.DienNuoc) == 5 &&
    BomService.DefaultWastePercent(MaterialGroup.Khac) == 0);
var needs = bom.NeedsSummary(q.Id);
var needSon = needs.FirstOrDefault(n => n.Material.Id == son.Id);
Check("(b) nhu cầu mua: sơn thiếu 6,4 (cần 10,4 − tồn 4)",
    needSon.Material is not null && Math.Abs(needSon.Shortfall - 6.4) < 1e-9 && Math.Abs(needSon.TotalRequired - 10.4) < 1e-9);
Check("(b) nhu cầu mua: keo đủ (5/5), dây đủ (5/6) → shortfall 0",
    needs.First(n => n.Material.Id == keo.Id).Shortfall == 0 &&
    needs.First(n => n.Material.Id == day.Id).Shortfall == 0);

// Xem trước tạo dự án: 1 việc + 2 phiếu (keo, dây) + 1 vật tư cần mua (sơn).
var preview = quotes.PreviewProjectCreation(q.Id);
Check("(b) xem trước: 1 việc + 2 phiếu xuất + 1 vật tư cần mua",
    preview.TaskCount == 1 && preview.SlipCount == 2 && preview.NeedCount == 1,
    $"thực tế {preview.TaskCount} việc + {preview.SlipCount} phiếu + {preview.NeedCount} cần mua");

quotes.SendQuote(q.Id);
quotes.MarkApproved(q.Id);
var result = quotes.CreateProjectFromQuote(q.Id);
Check("(b) tạo dự án: 1 việc + 2 phiếu + 1 cần mua", result.TaskCount == 1 && result.SlipCount == 2 && result.NeedCount == 1);
var task = svc.ListTasks(new TaskFilter { ProjectId = result.Project.Id, PageSize = 10 }).Items[0];
Check("(d) 1 nhóm = 1 việc, tiêu đề = tên nhóm, hạn xong = hôm nay + 30 ngày",
    task.Title == "Tủ bếp" && task.DueDate == today.AddDays(30));
Check("(b) tồn sau tạo dự án: sơn 4 (không xuất), keo 0, dây 1",
    Math.Abs(inv.CurrentStock(son.Id) - 4) < 1e-9 &&
    Math.Abs(inv.CurrentStock(keo.Id) - 0) < 1e-9 &&
    Math.Abs(inv.CurrentStock(day.Id) - 1) < 1e-9);
var needsToBuy = inv.GetNeedsToBuy();
Check("(b) Cần mua CHỈ có sơn, số còn thiếu 6,4 (keo 5/5 + dây 5/6 bị loại)",
    needsToBuy.Count == 1 && needsToBuy[0].Name == "Sơn PU" &&
    Math.Abs(needsToBuy[0].TotalQuantity - 6.4) < 1e-9,
    $"thực tế {needsToBuy.Count} dòng: " + string.Join(", ", needsToBuy.Select(n => $"{n.Name} thiếu {n.TotalQuantity}")));
double ReqQty(long taskId, string name)
{
    using var c = db.Conn.CreateCommand();
    c.CommandText = "SELECT Quantity FROM MaterialRequests WHERE TaskId=$t AND Name=$n AND Status=3 ORDER BY Id DESC LIMIT 1;";
    c.Parameters.AddWithValue("$t", taskId);
    c.Parameters.AddWithValue("$n", name);
    var v = c.ExecuteScalar();
    return v is null ? -1 : Convert.ToDouble(v);
}
Check("(b) đề xuất Thiếu tự sinh cho sơn ghi TỔNG nhu cầu 10,4 (không ghi 6,4 — tránh trừ tồn 2 lần)",
    Math.Abs(ReqQty(task.Id, "Sơn PU") - 10.4) < 1e-9, $"thực tế ghi {ReqQty(task.Id, "Sơn PU")}");
Check("(b) không có đề xuất Thiếu cho keo/dây (đủ tồn nên đã xuất kho)", ReqQty(task.Id, "Keo 502") == -1 && ReqQty(task.Id, "Dây điện 2.5") == -1);
ExpectRule("(b) tạo dự án lần 2 từ cùng báo giá", () => quotes.CreateProjectFromQuote(q.Id));

// ================= (c) Lệch số đợt thanh toán =================
var contract = contracts.CreateContract(q.Id);
Check("(d) mã hợp đồng HD-000001, giá trị = tổng cộng báo giá",
    contract.Code == "HD-000001" && contract.TotalValue == quotes.ComputeTotals(q.Id).GrandTotal);
var insts = contracts.ListInstallments(contract.Id);
Check("(c) DB lưu Order đợt = 1 và 2 (1-based)", insts.Count == 2 && insts[0].Order == 1 && insts[1].Order == 2,
    $"thực tế Order = {string.Join(",", insts.Select(i => i.Order))}");
Check("(c) đợt 1 = đặt cọc 50%, đợt 2 = 50% còn lại, hạn đợt 2 = hôm nay + 30",
    insts[0].Amount * 2 == contract.TotalValue && insts[1].Amount == contract.TotalValue - insts[0].Amount &&
    insts[1].DueDate == today.AddDays(30));
var pdfBytes = ContractPdfWriter.Build(contract, q, insts, svc.Settings, DateTime.Now);
var pdfText = Encoding.ASCII.GetString(pdfBytes);
// Hợp đồng chỉ có 2 đợt (Order 1,2 trong DB) — sau sửa F2, PDF phải hiện "Dot 1:" và
// "Dot 2:", KHÔNG còn "Dot 3:" (báo cáo gốc chứng minh lỗi bằng chính chuỗi "Dot 3:").
Check("(c/F2) PDF hợp đồng: có 'Dot 1:' và 'Dot 2:', KHÔNG có 'Dot 3:'",
    pdfText.Contains("Dot 1:") && pdfText.Contains("Dot 2:") && !pdfText.Contains("Dot 3:"),
    "PDF là bằng chứng đã sửa đúng số đợt");
ExpectRule("(e) 1 báo giá tối đa 1 hợp đồng (tạo lần 2)", () => contracts.CreateContract(q.Id));

// ================= (e) Hết hạn + Gantt =================
var q2 = quotes.CreateQuote("Chị Lan", "", "", "Tủ áo phòng ngủ");
quotes.AddGroup(q2.Id, "Tủ áo", TemplateStep.SanXuat);
var item2 = quotes.ListItems(q2.Id).Count == 0
    ? quotes.AddItem(q2.Id, quotes.ListGroups(q2.Id)[0].Id, "Tủ áo 2m", 1, "cái", 8_000_000, QuoteItemType.VatLieu)
    : quotes.ListItems(q2.Id)[0];
quotes.SendQuote(q2.Id);
using (var upd = db.Conn.CreateCommand())
{
    upd.CommandText = "UPDATE Quotes SET QuoteDate=$d WHERE Id=$id;";
    upd.Parameters.AddWithValue("$d", today.AddDays(-31).ToString("yyyy-MM-dd"));
    upd.Parameters.AddWithValue("$id", q2.Id);
    upd.ExecuteNonQuery();
}
var q2Read = quotes.GetQuote(q2.Id);
Check("(e) báo giá Đã gửi quá 30 ngày hiệu lực → tự chuyển Hết hạn khi đọc", q2Read?.Status == QuoteStatus.HetHan);
Check("(e) cờ Gantt 10pp: 50 < 70−10 → Trễ; 80 > 60+10 → Vượt; 55 vs 60 → Đúng tiến độ",
    GanttService.FlagOf(50, 70) == GanttFlag.Late &&
    GanttService.FlagOf(80, 60) == GanttFlag.Ahead &&
    GanttService.FlagOf(55, 60) == GanttFlag.OnTrack);
Check("(e) % kế hoạch: trước ngày bắt đầu 0%, giữa kỳ 50%, sau ngày kết thúc 100%",
    GanttService.PlannedPercent(today.AddDays(10), today.AddDays(20), today) == 0 &&
    GanttService.PlannedPercent(today.AddDays(-5), today.AddDays(5), today) == 50 &&
    GanttService.PlannedPercent(today.AddDays(-20), today.AddDays(-10), today) == 100);

// ================= (f) Mẫu 5 bước =================
var tplProject = svc.CreateProjectFromTemplate("Nhà mẫu 5 bước", "Chị Mai", "456 Lê Lợi", null, null, "Quản lý");
var tplTasks = svc.ListTasks(new TaskFilter { ProjectId = tplProject.Id, PageSize = 10 }).Items;
Check("(f) mẫu 5 bước tạo đúng 5 việc theo thứ tự Đo đạc→Sản xuất→Vận chuyển→Lắp đặt→Nghiệm thu",
    tplTasks.Count == 5 &&
    tplTasks[0].Title == "Đo đạc" && tplTasks[1].Title == "Sản xuất" && tplTasks[2].Title == "Vận chuyển" &&
    tplTasks[3].Title == "Lắp đặt" && tplTasks[4].Title == "Nghiệm thu");
Check("(f) checklist mặc định 3/3/2/3/2",
    svc.ListChecklist(tplTasks[0].Id).Count == 3 && svc.ListChecklist(tplTasks[1].Id).Count == 3 &&
    svc.ListChecklist(tplTasks[2].Id).Count == 2 && svc.ListChecklist(tplTasks[3].Id).Count == 3 &&
    svc.ListChecklist(tplTasks[4].Id).Count == 2);
Check("(f) mẫu 5 bước: hạn giữ chỗ hôm nay + 30 ngày (DueDate NOT NULL nên không thể để trống)",
    tplTasks.All(t => t.DueDate == today.AddDays(30)));

// ================= (g) Nghiệm thu =================
var photos = new PhotoService(svc);
var pngPath = Path.Combine(dir, "sau.png");
File.WriteAllBytes(pngPath, Convert.FromBase64String(
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
photos.Store(task.Id, pngPath, PhotoKind.Sau, "ảnh Sau");
svc.StartTask(task.Id);
svc.SubmitForApproval(task.Id);
Check("(g) việc đã Chờ nghiệm thu sau khi gửi (có ảnh Sau)", svc.GetTask(task.Id)!.Status == WorkTaskStatus.ChoNghiemThu);
var acc = svc.RecordAcceptance(task.Id, "Anh Tuấn", "0901234567");
Check("(g) ghi nhận khách xác nhận: đúng tên/SĐT, 1 việc 1 biên bản",
    acc.CustomerName == "Anh Tuấn" && acc.CustomerPhone == "0901234567");
var acc2 = svc.RecordAcceptance(task.Id, "Anh Tuấn", "0911111111");
Check("(g) ghi lại cập nhật cùng Id (SĐT mới)", acc2.Id == acc.Id && acc2.CustomerPhone == "0911111111");
var svcTho = new TaskService(db, tho);
ExpectRule("(g) thợ không được ghi nhận khách xác nhận", () => svcTho.RecordAcceptance(task.Id, "Anh Tuấn", "0901234567"));
var svcGs = new TaskService(db, giamSat);
Check("(g) Giám sát được ghi nhận khách xác nhận (quyết của đội code — thiết kế chỉ nói 'quản lý bấm')",
    svcGs.RecordAcceptance(task.Id, "Anh Tuấn", "0901234567").Id == acc.Id);
var accPdf = AcceptancePdfWriter.Build(svc.GetProject(task.ProjectId)!, task, svc.ListChecklist(task.Id),
    svc.ListPhotos(task.Id), svc.GetAcceptance(task.Id)!, "Quản lý", DateTime.Now);
var accPdfText = Encoding.ASCII.GetString(accPdf);
Check("(g) biên bản PDF liệt kê ảnh theo tên/loại/giờ (quyết Giám đốc 08/12: PDF không nhúng được ảnh)",
    accPdfText.Contains("Anh Sau") && accPdfText.Contains("Anh Tuan"),
    "PDF chứa 'Anh Sau' + tên khách đã bỏ dấu");

// ================= (h) Nhân bản: BOM sao y cả (Q1) =================
var copy = quotes.DuplicateQuote(q.Id);
Check("(h/Q1) nhân bản: mã mới BG-000003, Nháp, cùng thương vụ",
    copy.Code == "BG-000003" && copy.Status == QuoteStatus.Nhap && copy.DealId == q.DealId);
Check("(h/Q1) nhân bản: sao y nhóm + hạng mục", quotes.ListGroups(copy.Id).Count == 1 && quotes.ListItems(copy.Id).Count == 1);
var copyBom = bom.ListBomLines(copy.Id);
var copyItemId = quotes.ListItems(copy.Id)[0].Id;
Check("(h/Q1) nhân bản: SAO Y CẢ BOM — đủ 3 dòng, ánh xạ đúng hạng mục mới, giữ nguyên số lượng/% hao hụt/đơn vị/đơn giá/vật tư",
    copyBom.Count == 3 && copyBom.All(l => l.QuoteItemId == copyItemId) &&
    copyBom.Any(l => l.MaterialId == son.Id && Math.Abs(l.NetQty - 10) < 1e-9 && Math.Abs(l.WastePercent - 4) < 1e-9) &&
    copyBom.Any(l => l.MaterialId == keo.Id && Math.Abs(l.NetQty - 5) < 1e-9 && Math.Abs(l.WastePercent - 0) < 1e-9) &&
    copyBom.Any(l => l.MaterialId == day.Id && Math.Abs(l.NetQty - 5) < 1e-9 && Math.Abs(l.WastePercent - 0) < 1e-9),
    $"thực tế {copyBom.Count} dòng BOM");
var copyLine0 = copyBom[0];
bom.UpdateBomLine(copyLine0.Id, copyLine0.NetQty, 12, copyLine0.Unit, copyLine0.UnitPrice);
Check("(h/Q1) nhân bản: BOM sao y sửa được từng dòng vì bản nhân bản là Nháp",
    bom.ListBomLines(copy.Id).First(l => l.Id == copyLine0.Id).WastePercent == 12);

// ================= (i) F1 — lịch sử đổi trạng thái (dữ liệu S12 vẽ) =================
var qHist = quotes.CreateQuote("Chị Hoa", "0909999999", "Hà Nội", "Nhà chị Hoa");
var gHist = quotes.AddGroup(qHist.Id, "Lắp đặt", TemplateStep.LapDat);
quotes.AddItem(qHist.Id, gHist.Id, "Tủ bếp", 1, "cái", 5_000_000, QuoteItemType.VatLieu);
Check("(i/F1) báo giá mới chưa có lần đổi trạng thái nào", quotes.ListHistory(qHist.Id).Count == 0);
quotes.SendQuote(qHist.Id);
quotes.RecallQuote(qHist.Id, "Khách xin sửa lại hạng mục");
quotes.SendQuote(qHist.Id);
quotes.MarkApproved(qHist.Id);
var hist = quotes.ListHistory(qHist.Id);
Check("(i/F1) lịch sử: gửi → thu hồi → gửi lại → duyệt = đủ 4 lần, kèm người đổi + giờ + lý do thu hồi",
    hist.Count == 4 &&
    hist[0].FromStatus == QuoteStatus.Nhap && hist[0].ToStatus == QuoteStatus.DaGui &&
    hist[1].FromStatus == QuoteStatus.DaGui && hist[1].ToStatus == QuoteStatus.Nhap &&
    hist[1].Reason.Contains("Khách xin sửa lại hạng mục") &&
    hist[2].FromStatus == QuoteStatus.Nhap && hist[2].ToStatus == QuoteStatus.DaGui &&
    hist[3].FromStatus == QuoteStatus.DaGui && hist[3].ToStatus == QuoteStatus.Duyet &&
    hist.All(h => h.ChangedById == admin.Id && h.ChangedAtUtc <= DateTime.UtcNow));

Console.WriteLine();
Console.WriteLine(failures == 0 ? "V2 PROBE: TẤT CẢ PASS" : $"V2 PROBE: {failures} FAIL");
return failures == 0 ? 0 : 1;
