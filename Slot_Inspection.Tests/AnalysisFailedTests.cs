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
        => Assert.True(SlotJudge.IsNg(analysisFailed: true, noDetection: false, value: 0.0, lowerLimit: 0.0, upperLimit: 10.0));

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
