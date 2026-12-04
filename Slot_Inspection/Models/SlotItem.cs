using System.Windows;
using System.Windows.Media;
using Slot_Inspection.ViewModels;

namespace Slot_Inspection.Models;

public sealed class SlotItem : ObservableObject
{
    private string _name = string.Empty;
    private double _value;
    private bool _isNg;
    private bool _noDetection;
    private bool _analysisFailed;
    private bool _notPolished;
    private double _meanIntensity;
    private double _distanceToRoiCenter;
    private IReadOnlyList<Rect> _defectBoxes = [];
    private ImageSource? _imageSource;

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public double Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }

    public bool IsNg
    {
        get => _isNg;
        set => SetProperty(ref _isNg, value);
    }

    /// <summary>演算法沒框到磨面（畫面上沒有綠色輪廓）。獨立保存，才不會在調整上下限重新評估時被洗掉。</summary>
    public bool NoDetection
    {
        get => _noDetection;
        set => SetProperty(ref _noDetection, value);
    }

    /// <summary>演算法分析失敗（沒量到）。跟 <see cref="NoDetection"/> 一樣要獨立保存。</summary>
    public bool AnalysisFailed
    {
        get => _analysisFailed;
        set => SetProperty(ref _analysisFailed, value);
    }

    /// <summary>演算法判定沒磨。一樣獨立保存。</summary>
    public bool NotPolished
    {
        get => _notPolished;
        set => SetProperty(ref _notPolished, value);
    }

    public double MeanIntensity
    {
        get => _meanIntensity;
        set => SetProperty(ref _meanIntensity, value);
    }

    public double DistanceToRoiCenter
    {
        get => _distanceToRoiCenter;
        set => SetProperty(ref _distanceToRoiCenter, value);
    }

    public IReadOnlyList<Rect> DefectBoxes
    {
        get => _defectBoxes;
        set => SetProperty(ref _defectBoxes, value);
    }

    public ImageSource? ImageSource
    {
        get => _imageSource;
        set => SetProperty(ref _imageSource, value);
    }
}
