using System.Drawing;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Slot_Inspection.Models;
using Xunit;

namespace Slot_Inspection.Tests;

/// <summary>
/// 「回報套用到 Slot」的接線測試。重點是原本出過問題的情境：
/// 演算法沒框到磨面 → 面積 0 → 被「Value == 0 就略過」擋掉 → 編號區塊一直是綠色。
/// </summary>
public class SlotReportApplierTests
{
    private const double Lo = 0.3, Hi = 0.7;

    private static ImageSource NewImage() => BitmapSource.Create(1, 1, 96, 96, PixelFormats.Gray8, null, new byte[1], 1);

    private static SlotInspectionProgress Report(double value, bool noDetection = false, ImageSource? image = null, double mean = 0, double dist = 0,
        params Rectangle[] boxes) => new()
    {
        Value = value, NoDetection = noDetection, Image = image, MeanIntensity = mean, DistanceToRoiCenter = dist,
        DefectBoundingBoxes = boxes,
    };

    // ───── 空跑（DryRun）流程：最容易出事的那條 ─────

    [Fact]
    public void 空跑_沒框到_面積0_必須更新並變NG_這是原本的漏洞()
    {
        var slot = new SlotItem { IsNg = false, Value = 0 };
        SlotReportApplier.ApplyDryRun(slot, Report(0.0, noDetection: true, image: NewImage()), Lo, Hi);
        Assert.True(slot.NoDetection);
        Assert.True(slot.IsNg);
    }

    [Fact]
    public void 空跑_沒框到_下限是0_也是NG()
    {
        var slot = new SlotItem();
        SlotReportApplier.ApplyDryRun(slot, Report(0.0, noDetection: true), 0.0, 10.0);
        Assert.True(slot.IsNg);
    }

    [Fact]
    public void 空跑_只回報圖片_不能洗掉上一次的量測結果()
    {
        var slot = new SlotItem { Value = 0.5, IsNg = false, MeanIntensity = 99, NoDetection = false };
        var img = NewImage();
        SlotReportApplier.ApplyDryRun(slot, Report(0.0, noDetection: false, image: img), Lo, Hi);
        Assert.Same(img, slot.ImageSource);   // 圖有更新
        Assert.Equal(0.5, slot.Value);        // 數值、判定沒被洗掉
        Assert.False(slot.IsNg);
        Assert.Equal(99, slot.MeanIntensity);
    }

    [Fact]
    public void 空跑_有框到_數值超出範圍_是NG()
    {
        var slot = new SlotItem();
        SlotReportApplier.ApplyDryRun(slot, Report(0.9, image: NewImage()), Lo, Hi);
        Assert.False(slot.NoDetection);
        Assert.True(slot.IsNg);
    }

    [Fact]
    public void 空跑_有框到_數值在範圍內_是OK()
    {
        var slot = new SlotItem();
        SlotReportApplier.ApplyDryRun(slot, Report(0.5, image: NewImage()), Lo, Hi);
        Assert.False(slot.IsNg);
        Assert.Equal(0.5, slot.Value);
    }

    [Fact]
    public void 空跑_上一次沒框到_這次有框到_紅色要恢復成綠色()
    {
        var slot = new SlotItem();
        SlotReportApplier.ApplyDryRun(slot, Report(0.0, noDetection: true), Lo, Hi);
        Assert.True(slot.IsNg);
        SlotReportApplier.ApplyDryRun(slot, Report(0.5), Lo, Hi);
        Assert.False(slot.NoDetection);
        Assert.False(slot.IsNg);
    }

    [Fact]
    public void 空跑_沒有圖片的回報_不會把已顯示的圖片清掉()
    {
        var img = NewImage();
        var slot = new SlotItem { ImageSource = img };
        SlotReportApplier.ApplyDryRun(slot, Report(0.5, image: null), Lo, Hi);
        Assert.Same(img, slot.ImageSource);
    }

    [Fact]
    public void 空跑_缺陷框與其他量測值會一起更新()
    {
        var slot = new SlotItem();
        SlotReportApplier.ApplyDryRun(slot, Report(0.5, mean: 12.5, dist: 3.5, boxes: new Rectangle(1, 2, 3, 4)), Lo, Hi);
        Assert.Equal(12.5, slot.MeanIntensity);
        Assert.Equal(3.5, slot.DistanceToRoiCenter);
        var box = Assert.Single(slot.DefectBoxes);
        Assert.Equal(new System.Windows.Rect(1, 2, 3, 4), box);
    }

    // ───── S03 完整回報流程 ─────

    [Fact]
    public void 完整回報_沒框到_是NG_且圖片照單全收()
    {
        var img = NewImage();
        var slot = new SlotItem();
        SlotReportApplier.ApplyFull(slot, Report(0.0, noDetection: true, image: img), Lo, Hi);
        Assert.True(slot.IsNg);
        Assert.True(slot.NoDetection);
        Assert.Same(img, slot.ImageSource);
    }

    [Fact]
    public void 完整回報_有框到且在範圍內_是OK()
    {
        var slot = new SlotItem { IsNg = true, NoDetection = true };
        SlotReportApplier.ApplyFull(slot, Report(0.5, image: NewImage()), Lo, Hi);
        Assert.False(slot.IsNg);
        Assert.False(slot.NoDetection);
    }

    // ───── HasResult ─────

    [Theory]
    [InlineData(0.0, false, false)]   // 只有圖片
    [InlineData(0.5, false, true)]    // 有量測值
    [InlineData(0.0, true, true)]     // 沒框到：面積 0 也是有效結果
    public void HasResult_判斷(double value, bool noDetection, bool expected)
        => Assert.Equal(expected, SlotReportApplier.HasResult(Report(value, noDetection)));
}
