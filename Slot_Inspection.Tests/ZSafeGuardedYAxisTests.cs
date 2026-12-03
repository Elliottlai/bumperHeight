using Slot_Inspection.Services;
using Slot_Inspection.Tests.Fakes;
using Xunit;

namespace Slot_Inspection.Tests;

/// <summary>
/// Y 軸安全外殼（ZSafeGuardedYAxis）：Z 軸不在安全高度時，Y 軸的「移動」指令必須被擋下，
/// 但「停止」之類的指令絕對不能被擋——否則緊急時反而停不下來。
/// </summary>
public class ZSafeGuardedYAxisTests
{
    private static (ZSafeGuardedYAxis guard, FakeAxis inner) Make(Func<(bool ok, string reason)> gate)
    {
        var inner = new FakeAxis { Name = "AxisY" };
        return (new ZSafeGuardedYAxis(inner, gate), inner);
    }

    [Fact]
    public void Z不安全時_MotMoveAbs被擋且不會送到內層軸()
    {
        var (guard, inner) = Make(() => (false, "ZL 太低"));

        var ex = Assert.Throws<MachineSafetyException>(() => guard.MotMoveAbs(100));

        Assert.Contains("ZL 太低", ex.Message);   // 要讓操作員看得出為什麼被擋
        Assert.Empty(inner.MoveAbsTargets);       // 指令絕對不能漏到真正的軸
    }

    [Fact]
    public void Z不安全時_MotMoveRel被擋()
    {
        var (guard, inner) = Make(() => (false, "x"));

        Assert.Throws<MachineSafetyException>(() => guard.MotMoveRel(5));
        Assert.Empty(inner.MoveRelTargets);
    }

    [Fact]
    public void Z不安全時_MotPrevious被擋()
    {
        var (guard, inner) = Make(() => (false, "x"));

        Assert.Throws<MachineSafetyException>(() => guard.MotPrevious());
        Assert.Equal(0, inner.PreviousCalls);
    }

    [Fact]
    public void Z安全時_移動指令正常送到內層軸()
    {
        var (guard, inner) = Make(() => (true, ""));

        guard.MotMoveAbs(123.4);
        guard.MotMoveRel(-2);
        guard.MotPrevious();

        Assert.Equal([123.4], inner.MoveAbsTargets);
        Assert.Equal([-2.0], inner.MoveRelTargets);
        Assert.Equal(1, inner.PreviousCalls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 不論Z安不安全_停止指令一律放行(bool immediate)
    {
        var (guard, inner) = Make(() => (false, "Z 不安全"));

        guard.MotStop(immediate);   // 不能丟例外

        Assert.Equal([immediate], inner.StopCalls);
    }

    [Fact]
    public void Z不安全時_讀取類指令照常運作()
    {
        var (guard, inner) = Make(() => (false, "x"));
        inner.Position = 42.5;
        inner.Homed = true;

        Assert.Equal(42.5, guard.GetRealPosition());
        Assert.True(guard.GetOrg());
        Assert.True(guard.Wait());
    }

    [Fact]
    public void 每次移動都會重新檢查閘門_不會把第一次的結果記起來()
    {
        bool safe = false;
        var (guard, inner) = Make(() => (safe, "暫時不安全"));

        Assert.Throws<MachineSafetyException>(() => guard.MotMoveAbs(1));

        safe = true;                  // Z 升回安全高度
        guard.MotMoveAbs(2);

        safe = false;                 // 又降下來
        Assert.Throws<MachineSafetyException>(() => guard.MotMoveAbs(3));

        Assert.Equal([2.0], inner.MoveAbsTargets);   // 只有「安全時」那一次真的送出
    }

    [Fact]
    public void Inner屬性回傳被包住的真正軸()
    {
        var (guard, inner) = Make(() => (true, ""));
        Assert.Same(inner, guard.Inner);
    }
}
