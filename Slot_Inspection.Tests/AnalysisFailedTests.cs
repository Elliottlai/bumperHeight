using Slot_Inspection.Models;
using Xunit;

namespace Slot_Inspection.Tests;

/// <summary>
/// 分析失敗（例如模型載入失敗）要判 NG。實機出過的狀況：50 張全部分析失敗，
/// 面積 0 的回報被略過，Slot 維持綠色、整輪還顯示 PASS。
/// </summary>
public class AnalysisFailedTests
{
    private static SlotInspectionProgress Failed() => new() { Value = 0, AnalysisFailed = true };

    [Fact]
    public void 分析失敗_就算下限是0_也是NG()
        => Assert.True(SlotJudge.IsNg(analysisFailed: true, noDetection: false, notPolished: false, value: 0.0, lowerLimit: 0.0, upperLimit: 10.0));

    [Fact]
    public void 空跑_分析失敗且沒有圖片_仍要變NG()
    {
        var slot = new SlotItem();
        SlotReportApplier.ApplyDryRun(slot, Failed(), 0.0, 10.0);
        Assert.True(slot.AnalysisFailed);
        Assert.True(slot.IsNg);
    }

    [Fact]
    public void 完整回報_分析失敗_是NG()
    {
        var slot = new SlotItem();
        SlotReportApplier.ApplyFull(slot, Failed(), 0.0, 10.0);
        Assert.True(slot.IsNg);
    }

    [Fact]
    public void 上一次分析失敗_這次成功_恢復OK()
    {
        var slot = new SlotItem();
        SlotReportApplier.ApplyDryRun(slot, Failed(), 0.3, 0.7);
        SlotReportApplier.ApplyDryRun(slot, new SlotInspectionProgress { Value = 0.5 }, 0.3, 0.7);
        Assert.False(slot.AnalysisFailed);
        Assert.False(slot.IsNg);
    }
}

/// <summary>相機沒取到影像時 Buffer 裡是上一張，不能當成有影像。</summary>
public class HasImageTests
{
    [Fact]
    public void Buffer有效但沒收到影像_算沒取到()
        => Assert.False(SlotJudge.HasImage(hasBuffer: true, framesSinceStart: 0));

    [Fact]
    public void 沒有Buffer_算沒取到()
        => Assert.False(SlotJudge.HasImage(false, 1));

    [Theory]
    [InlineData(1)]
    [InlineData(null)]   // 未啟用影像事件，只能看 Buffer
    public void 有Buffer且有影像或無法得知_算有取到(int? frames)
        => Assert.True(SlotJudge.HasImage(true, frames));
}

/// <summary>
/// 演算法沒偵測到時回傳的「佔位結果」。數值取自實際呼叫演算法 DLL（全黑影像）的輸出，
/// 之前誤以為沒偵測到會回傳空清單，導致「沒框到磨面 → 紅燈」從未生效。
/// </summary>
public class PlaceholderResultTests
{
    [Fact]
    public void 佔位結果_類別是Polishing但信心與面積都是0_不算框到()
        => Assert.False(SlotJudge.IsRealPolishing("Polishing", confidence: 0f, area: 0.0));

    [Fact]
    public void 真的偵測到磨面_算框到()
        => Assert.True(SlotJudge.IsRealPolishing("Polishing", 0.92f, 0.85));

    [Fact]
    public void 其他類別_不算磨面()
        => Assert.False(SlotJudge.IsRealPolishing("BumperFlatDefect", 0.92f, 0.85));
}

/// <summary>磨面有框到、面積也在範圍內，但演算法判定沒磨 → NG。</summary>
public class NotPolishedTests
{
    [Theory]
    [InlineData("NG-IsNotPolished", true)]
    [InlineData("NG-OutSpec", false)]   // 演算法自己的面積規格不採用
    [InlineData("NG", false)]
    [InlineData("OK", false)]
    [InlineData(null, false)]
    public void 只有IsNotPolished算沒磨(string? ai, bool expected)
        => Assert.Equal(expected, SlotJudge.IsNotPolished(ai));

    [Fact]
    public void 面積在範圍內但沒磨_是NG_且調整上下限不會洗掉()
    {
        var slot = new SlotItem();
        SlotReportApplier.ApplyDryRun(slot, new() { Value = 0.5, NotPolished = true }, 0.3, 0.7);
        Assert.True(slot.IsNg);
        Assert.True(SlotJudge.IsNg(slot.AnalysisFailed, slot.NoDetection, slot.NotPolished, slot.Value, 0.0, 10.0));
    }
}
