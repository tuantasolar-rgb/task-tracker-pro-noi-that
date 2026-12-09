// R4 — Bộ đếm check cho WpfSmokeTest (Windows thật / CI Windows).
// Mỗi Check in START trước khi chạy (bài học việc 92 run #35: khi treo không để
// lại lỗi, log vẫn cho biết check nào đang chạy dở). Check FAIL gọn (catch +
// đếm), không ném — Main quyết exit code từ tổng PASS/FAIL ở cuối.
namespace WpfSmokeTest;

public sealed class CheckRunner
{
    public int Passed { get; private set; }

    public int Failed { get; private set; }

    public void Check(string name, Func<bool> body)
    {
        Console.WriteLine("START: " + name);
        try
        {
            if (body())
            {
                Console.WriteLine("PASS: " + name);
                Passed++;
            }
            else
            {
                Console.WriteLine("FAIL: " + name + " (tra ve false)");
                Failed++;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("FAIL: " + name + " (" + ex.GetType().Name + ": " + ex.Message + ")");
            Failed++;
        }
    }

    public void Summary()
    {
        Console.WriteLine($"WpfSmokeTest: {Passed} pass, {Failed} fail");
    }
}
