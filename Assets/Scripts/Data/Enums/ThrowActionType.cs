/// <summary>
/// プレイヤーが投げる弾（アクション）の種類。
/// </summary>
public enum ThrowActionType
{
    /// <summary>通常のプレゼント（左クリック）。</summary>
    Present,

    /// <summary>睡眠魔法（右クリック・電気を消す）。</summary>
    SleepMagic,

    /// <summary>フィーバー中のスペシャルプレゼント（左クリック・電気や色に関係なく配達成功）。</summary>
    FeverPresent,
}
