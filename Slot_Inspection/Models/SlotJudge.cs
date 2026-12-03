namespace Slot_Inspection.Models;

/// <summary>
/// 單一 Slot 的 NG 判定規則（純計算，獨立出來方便單元測試）。
///
/// NG 有兩種來源，任一成立就是 NG：
///   1. 演算法沒框到磨面（NoDetection）—— 畫面上沒有綠色輪廓，這時面積固定是 0，
///      如果只看數值，下限剛好是 0 時 0 會落在範圍內被誤判為 OK，所以必須獨立判斷。
///   2. 數值不在上下限內。
/// </summary>
internal static class SlotJudge
{
    public static bool IsNg(bool noDetection, double value, double lowerLimit, double upperLimit)
        => noDetection || !(lowerLimit <= value && value <= upperLimit);
}
