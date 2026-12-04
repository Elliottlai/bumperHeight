namespace Slot_Inspection.Models;

/// <summary>
/// 單一 Slot 的 NG 判定規則（純計算，獨立出來方便單元測試）。
///
/// NG 有四種來源，任一成立就是 NG：
///   1. 演算法分析失敗（AnalysisFailed，例如模型載入失敗）—— 根本沒量到，不能當成合格。
///   2. 演算法沒框到磨面（NoDetection）—— 畫面上沒有綠色輪廓。
///   3. 演算法判定沒磨（NotPolished）—— 磨面可能有框到、面積也在範圍內，仍是 NG。
///   4. 數值不在上下限內。
/// 前兩種的面積固定是 0，如果只看數值，下限剛好是 0 時會被誤判為 OK，所以必須獨立判斷。
/// </summary>
internal static class SlotJudge
{
    public static bool IsNg(bool analysisFailed, bool noDetection, bool notPolished, double value, double lowerLimit, double upperLimit)
        => analysisFailed || noDetection || notPolished || !(lowerLimit <= value && value <= upperLimit);

    /// <summary>
    /// 這一側有沒有取到「這次」的影像。相機沒拍到時 Buffer 位址仍然有效、裡面是上一張，
    /// 所以除了看 Buffer，還要看收到的影像張數；張數為 null 代表無法得知（未啟用影像事件），只看 Buffer。
    /// </summary>
    public static bool HasImage(bool hasBuffer, int? framesSinceStart)
        => hasBuffer && framesSinceStart != 0;

    /// <summary>
    /// 是不是「真的框到磨面」。演算法在完全沒偵測到時，也會回傳一筆 ClassName="Polishing" 的佔位結果
    /// （信心 0、面積 0、沒有輪廓，Notes="No Polishing region detected"），所以不能只看類別名稱。
    /// </summary>
    public static bool IsRealPolishing(string className, float confidence, double area)
        => className == "Polishing" && confidence > 0 && area > 0;

    /// <summary>
    /// 演算法是不是判定「沒磨」（AI 欄位為 "NG-IsNotPolished"）。
    /// 演算法另一種 "NG-OutSpec"（面積超出它自己的規格）刻意不採用：合格與否的面積範圍以本程式的上下限為準。
    /// </summary>
    public static bool IsNotPolished(string? aiJudgement)
        => aiJudgement != null && aiJudgement.Contains("IsNotPolished", StringComparison.OrdinalIgnoreCase);
}
