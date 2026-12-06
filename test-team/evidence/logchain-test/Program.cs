// Kiểm chứng logic FormatExceptionChain — phương thức được TRÍCH NGUYÊN VĂN từ App.xaml.cs
// (file FormatExceptionChain.extracted.cs, không gõ lại), chỉ khác tên class bọc ngoài.
using System.Reflection;

int pass = 0, fail = 0;
void Check(string name, bool ok, string detail = "")
{
    Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (detail == "" ? "" : " — " + detail));
    if (ok) pass++; else fail++;
}

// T1: chuỗi 3 cấp mô phỏng crash thật (StartupUri tạo MainWindow):
// TargetInvocationException -> InvalidOperationException -> ArgumentNullException, mỗi cấp có stack thật.
Exception BuildChain()
{
    try
    {
        try
        {
            try { throw new ArgumentNullException("dbPath", "Đường dẫn DB null."); }
            catch (ArgumentNullException inner) { throw new InvalidOperationException("Không tạo được MainWindow: khởi tạo DB thất bại.", inner); }
        }
        catch (InvalidOperationException mid) { throw new TargetInvocationException("Exception has been thrown by the target of an invocation.", mid); }
    }
    catch (TargetInvocationException outer) { return outer; }
    throw new Exception("không tới được đây");
}
var chain = BuildChain();
var text = ChainFormatter.FormatExceptionChain(chain);
Check("T1 chuỗi 3 cấp: đủ tên type đầy đủ 3 cấp",
    text.Contains("System.Reflection.TargetInvocationException") &&
    text.Contains("System.InvalidOperationException") &&
    text.Contains("System.ArgumentNullException"));
Check("T1b chuỗi 3 cấp: đủ message 3 cấp (kể cả message lớp ngoài vô nghĩa)",
    text.Contains("Exception has been thrown by the target of an invocation") &&
    text.Contains("Không tạo được MainWindow") && text.Contains("Đường dẫn DB null"));
Check("T1c chuỗi 3 cấp: đủ stack trace 3 cấp (mỗi cấp có dòng stack riêng)",
    text.Contains("[Lỗi cấp 0]") && text.Contains("[Lỗi cấp 1]") && text.Contains("[Lỗi cấp 2]") &&
    text.Contains("BuildChain"));
Check("T1d chuỗi 3 cấp: KHÔNG có dòng cắt (chuỗi ngắn không bị cắt)",
    !text.Contains("cắt ở cấp 10"));

// T2: chuỗi 12 cấp — phải cắt ở cấp 10, không ghi cấp 11.
Exception Deep(int n)
{
    if (n == 0) return new Exception("lỗi gốc cấp sâu nhất");
    try { throw Deep(n - 1); } catch (Exception inner) { return new InvalidOperationException($"lỗi cấp {n}", inner); }
}
var deep = Deep(11); // 12 cấp: 0..11
var deepText = ChainFormatter.FormatExceptionChain(deep);
Check("T2 chuỗi 12 cấp: ghi tới cấp 10 + dòng cắt",
    deepText.Contains("[Lỗi cấp 10]") && deepText.Contains("[...] chuỗi lỗi quá dài, cắt ở cấp 10."));
Check("T2b chuỗi 12 cấp: KHÔNG ghi cấp 11",
    !deepText.Contains("[Lỗi cấp 11]"));

// T3: 1 ngoại lệ chưa từng throw (không có stack) — không crash, vẫn ghi cấp 0.
var single = new InvalidOperationException("lỗi đơn, chưa throw");
var singleText = ChainFormatter.FormatExceptionChain(single);
Check("T3 ngoại lệ không stack: ghi cấp 0, không ném lỗi",
    singleText.Contains("[Lỗi cấp 0] System.InvalidOperationException: lỗi đơn, chưa throw"));

// T4: null — trả "" không ném lỗi.
string nullText = "";
bool nullOk = true;
try { nullText = ChainFormatter.FormatExceptionChain(null!); } catch { nullOk = false; }
Check("T4 đầu vào null: trả chuỗi rỗng, không ném lỗi", nullOk && nullText == "");

// T5: phương thức trích ra là đúng code trong App.xaml.cs (đối chiếu text).
var appCs = File.ReadAllText("/home/hatch/workspace/task-tracker-pro-noi-that/code/src/TaskTrackerPro.Wpf/App.xaml.cs");
var extracted = File.ReadAllText("/home/hatch/workspace/task-tracker-pro-noi-that/test-team/evidence/logchain-test/FormatExceptionChain.extracted.cs");
var methodStart = extracted.IndexOf("    public static string FormatExceptionChain");
var methodText = extracted[methodStart..].TrimEnd().TrimEnd('}').TrimEnd() + "\n    }";
Check("T5 phương thức test là nguyên văn từ App.xaml.cs (không gõ lại)",
    appCs.Contains(methodText.Trim()) || appCs.Contains(extracted[methodStart..^3].Trim()));

Console.WriteLine($"\nLOGCHAIN TEST: {pass} PASS, {fail} FAIL");
Console.WriteLine("--- Mẫu output T1 (chuỗi 3 cấp) ---");
Console.WriteLine(text);
return fail == 0 ? 0 : 1;
