using System.Windows;

namespace Slot_Inspection.Models;

/// <summary>
/// 把流程回報（<see cref="SlotInspectionProgress"/>）套用到畫面上的 Slot（<see cref="SlotItem"/>）。
/// 從 MainViewModel 抽出來，是為了能用單元測試釘住「哪些回報會更新 Slot、哪些會被略過」——
/// 這裡曾經出過問題：沒框到磨面時面積是 0，被「Value == 0 就略過」擋掉，編號區塊就一直是綠色。
/// 純資料搬運，不碰 UI 執行緒；呼叫端要確保在 UI 執行緒上呼叫。
/// </summary>
internal static class SlotReportApplier
{
    /// <summary>這筆回報是不是「有量測結果」（而不是只回報圖片）。面積 0 但沒框到磨面或分析失敗，也算有結果（NG）。</summary>
    public static bool HasResult(SlotInspectionProgress report)
        => report.Value != 0 || report.NoDetection || report.AnalysisFailed || report.NotPolished;

    /// <summary>完整回報（S03 檢測流程）：每一筆都是完整結果，全部欄位照單全收。</summary>
    public static void ApplyFull(SlotItem slot, SlotInspectionProgress report, double lowerLimit, double upperLimit)
    {
        ApplyResult(slot, report, lowerLimit, upperLimit);
        slot.ImageSource = report.Image;
    }

    /// <summary>
    /// 空跑回報（DryRun）：圖片有就更新；量測結果只有在「有結果」時才更新，
    /// 避免「只回報圖片」的回報把前一次的數值洗成 0。
    /// </summary>
    public static void ApplyDryRun(SlotItem slot, SlotInspectionProgress report, double lowerLimit, double upperLimit)
    {
        if (report.Image != null)
            slot.ImageSource = report.Image;
        if (HasResult(report))
            ApplyResult(slot, report, lowerLimit, upperLimit);
    }

    private static void ApplyResult(SlotItem slot, SlotInspectionProgress report, double lowerLimit, double upperLimit)
    {
        slot.Value = report.Value;
        slot.NoDetection = report.NoDetection;
        slot.AnalysisFailed = report.AnalysisFailed;
        slot.NotPolished = report.NotPolished;
        slot.IsNg = SlotJudge.IsNg(report.AnalysisFailed, report.NoDetection, report.NotPolished, report.Value, lowerLimit, upperLimit);
        slot.MeanIntensity = report.MeanIntensity;
        slot.DistanceToRoiCenter = report.DistanceToRoiCenter;
        slot.DefectBoxes = report.DefectBoundingBoxes.Select(r => new Rect(r.X, r.Y, r.Width, r.Height)).ToList();
    }
}
