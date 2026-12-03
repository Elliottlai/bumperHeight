using Machine.Core.Enums;
using Machine.Core.Interfaces;

namespace Slot_Inspection.Tests.Fakes;

/// <summary>
/// 測試用的「假軸」：不接任何硬體，只負責
///   1. 讓測試設定「現在位置 / 是否已復歸 / 有沒有警報」，
///   2. 記錄「被呼叫過什麼指令」，讓測試能檢查「有沒有（不該動時）動」。
/// 類比：汽車碰撞測試的假人——不是真乘客，但能在不傷人的情況下反覆驗證安全機制。
/// </summary>
public class FakeAxis : IAxis
{
    // ── 測試可設定的狀態 ──
    public double Position { get; set; }
    public bool Homed { get; set; }
    public bool AlarmOn { get; set; }

    /// <summary>設成 true，GetOrg()/GetRealPosition() 會丟例外（模擬 Modbus 讀取失敗）。</summary>
    public bool ThrowOnRead { get; set; }

    // ── 被呼叫紀錄 ──
    public List<double> MoveAbsTargets { get; } = [];
    public List<double> MoveRelTargets { get; } = [];
    public List<bool> StopCalls { get; } = [];       // 每次 MotStop 的 isImmediate
    public int HomeCalls { get; private set; }
    public int PreviousCalls { get; private set; }

    public int StopCount => StopCalls.Count;

    // ── IAxis：移動 / 停止 / 復歸 ──
    public virtual void MotStop(bool isImmediate = false) => StopCalls.Add(isImmediate);
    public virtual bool MotMoveAbs(double Pos) { MoveAbsTargets.Add(Pos); return true; }
    public virtual bool MotMoveRel(double Pos) { MoveRelTargets.Add(Pos); return true; }
    public virtual void MotPrevious() => PreviousCalls++;
    public virtual bool Wait() => true;
    public virtual bool Home() { HomeCalls++; return true; }

    // ── IAxis：讀取 ──
    public virtual double GetRealPosition()
        => ThrowOnRead ? throw new InvalidOperationException("模擬讀取失敗") : Position;
    public virtual double GetLogicPosition() => Position;
    public virtual bool GetOrg()
        => ThrowOnRead ? throw new InvalidOperationException("模擬讀取失敗") : Homed;
    public virtual bool GetAlarm() => AlarmOn;
    public double GetTargetPosition() => MoveAbsTargets.Count > 0 ? MoveAbsTargets[^1] : Position;
    public bool GetSVON() => true;
    public bool GetINP() => true;
    public bool GetRDY() => true;
    public bool GetEmergency() => false;
    public bool GetPLimit() => false;
    public bool GetNLimit() => false;
    public bool GetTrigger() => false;
    public bool GetIOStatus(int ID) => false;

    // ── IAxis：設定類（測試不關心，空實作）──
    public void SetSVON(bool OnorOff) { }
    public void SetDO(int ID, bool OnorOff) { }
    public void SetMaxVel(double Value) { }
    public void SetStrVel(double Value) { }
    public void SetAccTime(double Value) { }
    public void SetDecTime(double Value) { }
    public void SetCurve(CurveType Curve) { }
    public void SetTrigger(double Position, int CompareMethods) { }
    public void ResetError() { }
    public void SetPosition(double Pos) => Position = Pos;

    // ── IAxisArgs / IComponent：單純存取的屬性 ──
    public AxisCardType Type => default;
    public int AxisID { get; set; }
    public int HomeMode { get; set; }
    public double HomeSpeed { get; set; }
    public double HomeStartSpeed { get; set; }
    public double HomeAcc { get; set; }
    public double HomeDec { get; set; }
    public double HomeBuffer { get; set; }
    public double OperationSpeed { get; set; }
    public double OperationStartSpeed { get; set; }
    public double OperationAcc { get; set; }
    public double OperationDec { get; set; }
    public double Scale { get; set; }
    public double Tolerance { get; set; }
    public CurveType Curve { get; set; }
    public double SoftwareNLimit { get; set; }
    public double SoftwarePLimit { get; set; }
    public string UID { get; set; } = "";
    public string Name { get; set; } = "FakeAxis";
}
