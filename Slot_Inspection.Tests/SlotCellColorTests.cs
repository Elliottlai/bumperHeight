using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using Slot_Inspection.Models;
using Xunit;

namespace Slot_Inspection.Tests;

/// <summary>
/// Slot 編號格的畫面顏色。直接讀 MainWindow.xaml 裡實際使用的 SlotNameCellStyle（不抄一份），
/// 套到 Border 上，再用跟實際流程相同的方式更新 SlotItem，檢查底色。
/// 驗不到版面遮擋、機台螢幕實際觀感，那些要現場看。
/// </summary>
public class SlotCellColorTests
{
    private static readonly Color Green = Color.FromRgb(0x00, 0xB0, 0x50);
    private static readonly Color Red = Color.FromRgb(0xE6, 0x00, 0x00);
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";
    private const double Lo = 0.3, Hi = 0.7;

    private static XDocument LoadMainWindow([CallerFilePath] string thisFile = "")
        => XDocument.Load(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "Slot_Inspection", "MainWindow.xaml"));

    /// <summary>WPF 元件只能在 STA 執行緒建立，xUnit 預設不是。</summary>
    private static void RunOnSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() => { try { action(); } catch (Exception ex) { error = ex; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new Xunit.Sdk.XunitException(error.ToString());
    }

    private static Style LoadCellStyle()
    {
        var style = new XElement(LoadMainWindow().Descendants(Xaml + "Style")
            .Single(e => (string?)e.Attribute(X + "Key") == "SlotNameCellStyle"));
        var dictionary = new XElement(Xaml + "ResourceDictionary", new XAttribute(XNamespace.Xmlns + "x", X), style);
        return (Style)((ResourceDictionary)XamlReader.Parse(dictionary.ToString()))["SlotNameCellStyle"];
    }

    private static Color ColorOf(Border cell) => ((SolidColorBrush)cell.Background).Color;

    private static void AssertColor(Color expected, Action<SlotItem> arrange) => RunOnSta(() =>
    {
        var slot = new SlotItem();
        var cell = new Border { Style = LoadCellStyle(), DataContext = slot };
        arrange(slot);
        // WPF 的資料繫結是排進佇列稍後才處理的，要先讓佇列跑完再讀顏色（實際程式有訊息迴圈會自動處理）
        cell.Dispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
        Assert.Equal(expected, ColorOf(cell));
    });

    private static void Apply(SlotItem slot, SlotInspectionProgress report)
        => SlotReportApplier.ApplyDryRun(slot, report, Lo, Hi);

    [Fact]
    public void 尚未檢測_綠色() => AssertColor(Green, _ => { });

    [Fact]
    public void 有框到且數值在範圍內_綠色()
        => AssertColor(Green, s => Apply(s, new() { Value = 0.5 }));

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.9)]
    public void 數值超出上下限_紅色(double value)
        => AssertColor(Red, s => Apply(s, new() { Value = value }));

    [Fact]
    public void 沒框到磨面_紅色()
        => AssertColor(Red, s => Apply(s, new() { NoDetection = true }));

    [Fact]
    public void 分析失敗或沒取到影像_紅色()
        => AssertColor(Red, s => Apply(s, new() { AnalysisFailed = true }));

    [Fact]
    public void 沒磨_面積在範圍內仍是紅色()
        => AssertColor(Red, s => Apply(s, new() { Value = 0.5, NotPolished = true }));

    [Fact]
    public void 紅色之後下一次合格_恢復綠色() => AssertColor(Green, s =>
    {
        Apply(s, new() { AnalysisFailed = true });
        Apply(s, new() { Value = 0.5 });
    });

    [Fact]
    public void 使用這個樣式的格子_沒有另外寫死底色()
    {
        // 直接寫在元件上的 Background 優先權比樣式高，會讓紅色永遠出不來
        var cells = LoadMainWindow().Descendants(Xaml + "Border")
            .Where(e => ((string?)e.Attribute("Style"))?.Contains("SlotNameCellStyle") == true)
            .ToList();
        Assert.NotEmpty(cells);
        Assert.All(cells, c => Assert.Null(c.Attribute("Background")));
    }
}
