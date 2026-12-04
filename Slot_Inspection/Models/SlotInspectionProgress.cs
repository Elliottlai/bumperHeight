using System.Windows.Media;

namespace Slot_Inspection.Models;

/// <summary>
/// S03 inspection loop progress report per Slot.
/// </summary>
public sealed class SlotInspectionProgress
{
    public enum TargetCollection { AreaA_Row1, AreaA_Row2, AreaB_Row1, AreaB_Row2 }

    public TargetCollection Target { get; init; }
    public int SlotIndex { get; init; }
    public double Value { get; init; }
    public bool IsNg { get; init; }

    /// <summary>演算法沒框到磨面（沒有綠色輪廓）。UI 用它把 Slot 編號區塊顯示成紅色。</summary>
    public bool NoDetection { get; init; }

    /// <summary>演算法分析失敗（例如模型載入失敗）。UI 同樣顯示紅色。</summary>
    public bool AnalysisFailed { get; init; }

    /// <summary>演算法判定沒磨。UI 同樣顯示紅色。</summary>
    public bool NotPolished { get; init; }
    public double MeanIntensity { get; init; }
    public double DistanceToRoiCenter { get; init; }
    public IReadOnlyList<System.Drawing.Rectangle> DefectBoundingBoxes { get; init; } = [];
    public string StatusText { get; init; } = "";

    /// <summary>Captured image for UI display (nullable)</summary>
    public ImageSource? Image { get; init; }
}
