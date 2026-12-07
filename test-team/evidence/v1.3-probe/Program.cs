// Probe độc lập V1.3 — những điểm SmokeTest của Đội Code KHÔNG bao:
// (a) migration từ DB V1.2 thật (không có bảng Materials/StockSlips) — mở bằng code mới,
//     bảng mới phải được tạo, dữ liệu cũ nguyên vẹn;
// (b) GetNeedsToBuy gom nhiều việc (+N việc nữa) + loại vật tư còn tồn;
// (c) FormatQty bỏ số 0 thừa; (d) mã NK/XK độc lập nhau;
// (e) CheckStockByName với tên chưa có trong danh mục.
using TaskTrackerPro.Core;

var failures = 0;
void Check(string name, bool ok)
{
    Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name);
    if (!ok) failures++;
}

var dbPath = Path.Combine(Path.GetTempPath(), "v13probe-" + Guid.NewGuid().ToString("N")[..8] + ".db");
// Chạy trên BẢN SAO của DB cũ — probe ghi dữ liệu (vật tư/phiếu) nên chạy lại vẫn sạch.
File.Copy("/home/hatch/workspace/task-tracker-pro-noi-that/test-team/evidence/v1.3-probe/old-122.db", dbPath);
AppPaths.BaseDir = Path.GetDirectoryName(dbPath)!;

// (a) Mở DB V1.2 bằng code V1.3 — không được ném lỗi.
using var db = new AppDb(dbPath);
bool TableExists(string t)
{
    using var c = db.Conn.CreateCommand();
    c.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=$t;";
    c.Parameters.AddWithValue("$t", t);
    return (long)c.ExecuteScalar()! > 0;
}
Check("migration: bảng Materials được tạo khi mở DB 1.2.2", TableExists("Materials"));
Check("migration: bảng StockSlips được tạo khi mở DB 1.2.2", TableExists("StockSlips"));
bool IndexExists(string t)
{
    using var c = db.Conn.CreateCommand();
    c.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='index' AND name=$t;";
    c.Parameters.AddWithValue("$t", t);
    return (long)c.ExecuteScalar()! > 0;
}
Check("migration: index IX_StockSlips_Material có", IndexExists("IX_StockSlips_Material"));

var admin = new TaskService(db, new User { Id = 1, Name = "Quản lý", Role = Role.QuanLy }).ListUsers()[0];
var svc = new TaskService(db, admin);
var inv = new InventoryService(db, svc);

Check("migration: dữ liệu cũ nguyên vẹn — 2 người dùng", svc.ListUsers().Count == 2);
Check("migration: dữ liệu cũ nguyên vẹn — 1 dự án", svc.ListProjects().Count == 1);
var tasks = svc.ListTasks(new TaskFilter { PageSize = 100 }).Items;
Check("migration: dữ liệu cũ nguyên vẹn — 4 việc", tasks.Count == 4);
int ReqCount()
{
    using var c = db.Conn.CreateCommand();
    c.CommandText = "SELECT COUNT(*) FROM MaterialRequests;";
    return (int)(long)c.ExecuteScalar()!;
}
Check("migration: dữ liệu cũ nguyên vẹn — 5 đề xuất/báo thiếu", ReqCount() == 5);
bool HasColumn(string table, string col)
{
    using var c = db.Conn.CreateCommand();
    c.CommandText = $"PRAGMA table_info({table});";
    using var r = c.ExecuteReader();
    while (r.Read()) if (r.GetString(1) == col) return true;
    return false;
}
Check("migration: cột SampleBatchId được thêm vào Tasks (vòng migrate V1.1 vẫn chạy)", HasColumn("Tasks", "SampleBatchId"));

// (c) FormatQty — bỏ số 0 thừa, tối đa 2 thập phân. Dấu thập phân theo culture của máy
// (máy Trần vi-VN → "20,5"; VM này en-US → "20.5") nên probe chỉ kiểm tính chất,
// không hardcode dấu phẩy — thiết kế chỉ yêu cầu tối đa 2 thập phân + bỏ số 0 thừa.
string Sep(double q) => InventoryService.FormatQty(q).Contains(',') ? "," : ".";
var sep = Sep(20.5);
Check("FormatQty: 20,5 → \"20,5\" (vi-VN) hoặc \"20.5\" (en-US) — đúng dấu của máy",
    InventoryService.FormatQty(20.5) == "20" + sep + "5");
Check("FormatQty: 20,50 → bằng 20,5 (bỏ số 0 thừa)",
    InventoryService.FormatQty(20.50) == InventoryService.FormatQty(20.5));
Check("FormatQty: 2 → \"2\"", InventoryService.FormatQty(2) == "2");
Check("FormatQty: 0,25 → 2 chữ số thập phân",
    InventoryService.FormatQty(0.25) == "0" + sep + "25");
Check("FormatQty: 100 → \"100\"", InventoryService.FormatQty(100) == "100");

// (d) Mã NK/XK độc lập nhau.
Check("mã phiếu: lần đầu NK-000001 / XK-000001", inv.NextSlipCode(SlipType.Nhap) == "NK-000001" && inv.NextSlipCode(SlipType.Xuat) == "XK-000001");

// (b) Cần mua trước khi có danh mục: Bản lề (4 việc, tổng 10) + Gạch (1 việc, tổng 5).
var needs0 = inv.GetNeedsToBuy();
var banLe0 = needs0.FirstOrDefault(n => n.Name == "Bản lề giảm chấn");
var gach0 = needs0.FirstOrDefault(n => n.Name == "Gạch men 60×60");
Check("Cần mua: Bản lề gom 4 việc → hiện 3 việc + 1 việc nữa, tổng 10 cái",
    banLe0 is not null && banLe0.TotalQuantity == 10 && banLe0.Tasks.Count == 3 && banLe0.MoreTaskCount == 1 && banLe0.MaterialId is null);
Check("Cần mua: Gạch men 1 việc, tổng 5 m², không việc nữa",
    gach0 is not null && gach0.TotalQuantity == 5 && gach0.Tasks.Count == 1 && gach0.MoreTaskCount == 0);
Check("Cần mua: đúng 2 vật tư (tên chưa có trong danh mục vẫn tính tồn = 0)", needs0.Count == 2);

// Thêm danh mục: Bản lề tồn đầu 0 → vẫn Cần mua; Gạch tồn đầu 100 → ra khỏi Cần mua.
var banLe = inv.AddMaterial("BAN-LE", "Bản lề giảm chấn", "cái", MaterialGroup.PhuKien, 0, 5, 2);
var gach = inv.AddMaterial("GACH-6060", "Gạch men 60×60", "m²", MaterialGroup.Khac, 100, 20, 5);
var needs1 = inv.GetNeedsToBuy();
Check("Cần mua: Bản lề tồn 0 vẫn ở lại; Gạch tồn 100 đã ra khỏi danh sách",
    needs1.Count == 1 && needs1[0].Name == "Bản lề giảm chấn" && needs1[0].MaterialId == banLe.Id);

// (d tiếp) Sau 1 phiếu NK, NK tăng, XK không đổi.
var nk1 = inv.CreateSlip(SlipType.Nhap, banLe.Id, 5, DateOnly.FromDateTime(DateTime.Today), supplier: "NCC", note: "Mua bản lề");
Check("mã phiếu: sau NK-000001 thì NK-000002, XK vẫn XK-000001",
    nk1.Code == "NK-000001" && inv.NextSlipCode(SlipType.Nhap) == "NK-000002" && inv.NextSlipCode(SlipType.Xuat) == "XK-000001");
Check("tồn sau nhập: Bản lề 0 → 5", inv.CurrentStock(banLe.Id) == 5);
Check("tồn sau phiếu NK-000001 = 5 (đối chiếu hộp chi tiết phiếu)", inv.StockAfterSlip(nk1) == 5);

// Nhập 5 bản lề → tồn > 0 → Bản lề ra khỏi Cần mua.
var needs2 = inv.GetNeedsToBuy();
Check("Cần mua: sau khi nhập đủ, danh sách trống", needs2.Count == 0);

// Xuất 2 bản lề cho việc 1 → tồn 3; xuất đúng tồn còn lại (3) được; xuất 1 nữa bị chặn.
var xk1 = inv.CreateSlip(SlipType.Xuat, banLe.Id, 2, DateOnly.FromDateTime(DateTime.Today), tasks[0].Id, admin.Id);
Check("phiếu xuất XK-000001, tồn 5 → 3", xk1.Code == "XK-000001" && inv.CurrentStock(banLe.Id) == 3);
var xk2 = inv.CreateSlip(SlipType.Xuat, banLe.Id, 3, DateOnly.FromDateTime(DateTime.Today), tasks[0].Id, admin.Id);
Check("xuất đúng bằng tồn (3) được phép, tồn → 0", xk2.Code == "XK-000002" && inv.CurrentStock(banLe.Id) == 0);
try
{
    inv.CreateSlip(SlipType.Xuat, banLe.Id, 1, DateOnly.FromDateTime(DateTime.Today), tasks[0].Id, admin.Id);
    Check("xuất khi tồn = 0 thì bị chặn đúng câu chữ", false);
}
catch (RuleException ex)
{
    Check("xuất khi tồn = 0 thì bị chặn đúng câu chữ", ex.Message == "Tồn chỉ còn 0 cái, không xuất được 1.");
}

// (e) CheckStockByName.
var (found, stock, unit) = inv.CheckStockByName("Vật tư lạ chưa có");
Check("kiểm tra tồn theo tên lạ → found=false, tồn 0", !found && stock == 0 && unit == "");
var (found2, stock2, unit2) = inv.CheckStockByName("Bản lề giảm chấn");
Check("kiểm tra tồn theo tên đúng như đã lưu — tồn 0", found2 && stock2 == 0 && unit2 == "cái");
// Chữ hoa không dấu (ASCII) vẫn tìm được — LOWER() của SQLite chỉ gấp ASCII.
// Chữ hoa có dấu tiếng Việt (VD "GIẢM") thì SQLite LOWER() không gấp được —
// hành vi có sẵn của mọi ô tìm trong app (V1 cũng dùng LIKE NOCASE), luồng thật
// S3 → S8 luôn truyền đúng tên đã lưu nên không ảnh hưởng. Ghi nhận O-3, không FAIL.
var keoAscii = inv.AddMaterial("KEO-502", "Keo 502", "lọ", MaterialGroup.Keo, 0, 0, 0);
var (found3, _, _) = inv.CheckStockByName("KEO 502");
Check("kiểm tra tồn theo tên — chữ hoa ASCII không phân biệt", found3);

Console.WriteLine(failures == 0 ? "\nV1.3 PROBE: TẤT CẢ PASS" : $"\nV1.3 PROBE: {failures} FAIL");
return failures == 0 ? 0 : 1;
