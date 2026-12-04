using Slot_Inspection.Models;
using Xunit;

namespace Slot_Inspection.Tests;

/// <summary>Slot 的 NG 判定：沒框到磨面（無綠色輪廓）要判 NG，不能被「數值 0 剛好在範圍內」蒙混過去。</summary>
public class SlotJudgeTests
{
    [Fact]
    public void 沒框到_就算數值在範圍內也是NG()
        => Assert.True(SlotJudge.IsNg(false, noDetection: true, notPolished: false, value: 0.5, lowerLimit: 0.3, upperLimit: 0.7));

    [Fact]
    public void 沒框到_面積0_下限也是0_仍是NG_這是原本的漏洞()
        => Assert.True(SlotJudge.IsNg(false, true, false, 0.0, 0.0, 10.0));

    [Fact]
    public void 有框到_數值在範圍內_是OK()
        => Assert.False(SlotJudge.IsNg(false, false, false, 0.5, 0.3, 0.7));

    [Theory]
    [InlineData(0.29)]
    [InlineData(0.71)]
    public void 有框到_數值超出範圍_是NG(double v)
        => Assert.True(SlotJudge.IsNg(false, false, false, v, 0.3, 0.7));

    [Theory]
    [InlineData(0.3)]
    [InlineData(0.7)]
    public void 有框到_剛好等於上下限_是OK(double v)
        => Assert.False(SlotJudge.IsNg(false, false, false, v, 0.3, 0.7));

    [Fact]
    public void 調整上下限重新評估時_沒框到的旗標不會被洗掉()
    {
        var slot = new SlotItem { Value = 0.0, NoDetection = true };
        // 模擬 EvaluateAllSlots：上下限改成怎樣都一樣
        foreach (var (lo, hi) in new[] { (0.0, 10.0), (-5.0, 5.0), (0.3, 0.7) })
        {
            slot.IsNg = SlotJudge.IsNg(slot.AnalysisFailed, slot.NoDetection, slot.NotPolished, slot.Value, lo, hi);
            Assert.True(slot.IsNg);
        }
    }
}
