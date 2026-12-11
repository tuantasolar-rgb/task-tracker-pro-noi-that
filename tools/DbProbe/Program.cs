// DbProbe — chi doc so dem tu file DB TaskTrackerPro (KHONG migrate, KHONG ghi).
// Dung cho workflow CI step 16 (kiem restart tren DB da migrate, DANH-GIA-F-A2 §5.2):
// in "key=value" ra stdout; workflow doi chieu truoc/sau. Bang khong ton tai
// (vd. Reservations/Roles o DB legacy 2.1.0) thi in N/A, khong loi.
// KHONG dua vao .sln (de quality-gate format/build khong cham toi).
// Cach dung: dotnet run --project tools/DbProbe -c Release -- <duong-dan-db>
using Microsoft.Data.Sqlite;

if (args.Length != 1)
{
    Console.WriteLine("Dung: DbProbe <duong-dan-file-db>");
    return 2;
}

var path = args[0];
if (!File.Exists(path))
{
    Console.WriteLine($"DB KHONG TON TAI: {path}");
    return 2;
}

using var conn = new SqliteConnection($"Data Source={path}");
conn.Open();

long Scalar(string sql)
{
    using var cmd = conn.CreateCommand();
    cmd.CommandText = sql;
    return Convert.ToInt64(cmd.ExecuteScalar()!);
}

bool TableExists(string table)
{
    using var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $t;";
    cmd.Parameters.AddWithValue("$t", table);
    return Convert.ToInt64(cmd.ExecuteScalar()!) > 0;
}

string Count(string table) => TableExists(table) ? Scalar($"SELECT COUNT(*) FROM {table};").ToString() : "N/A";
string AvgCostM1()
{
    // Cot AvgCost chi co sau migration (DB legacy 2.1.0 khong co cot nay).
    using var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT COUNT(*) FROM pragma_table_info('Materials') WHERE name = 'AvgCost';";
    if (Convert.ToInt64(cmd.ExecuteScalar()!) == 0) return "N/A";
    return Scalar("SELECT CAST(AvgCost AS INTEGER) FROM Materials WHERE Id = 1;").ToString();
}
string ActiveBatch() => TableExists("SampleBatches") ? Scalar("SELECT COUNT(*) FROM SampleBatches WHERE Status = 0;").ToString() : "N/A";

Console.WriteLine($"db={path}");
Console.WriteLine($"user_version={Scalar("PRAGMA user_version;")}");
foreach (var t in new[] { "Users", "Projects", "Tasks", "ChecklistItems", "Materials", "StockSlips", "Deals", "Quotes", "QuoteGroups", "QuoteItems", "BomLines", "Contracts", "PaymentInstallments", "ReminderTemplates", "SampleBatches", "Reservations", "Roles", "RolePermissions" })
    Console.WriteLine($"{t}={Count(t)}");
Console.WriteLine($"SampleBatchesActive={ActiveBatch()}");
Console.WriteLine($"AvgCost_M1={AvgCostM1()}");
return 0;
