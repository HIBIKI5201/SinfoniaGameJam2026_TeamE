/// <summary>
/// 再生する SE の種類。
/// </summary>
public enum SeType
{
    /// <summary>通常プレゼントの投擲音。</summary>
    ThrowPresent = 0,

    /// <summary>フィーバー中スペシャルプレゼントの投擲音。</summary>
    ThrowFeverPresent = 1,

    /// <summary>睡眠魔法の投擲・詠唱音。</summary>
    ThrowSleepMagic = 2,

    /// <summary>睡眠魔法の着弾・消灯音。</summary>
    SleepMagicHit = 3,

    /// <summary>プレゼント色切り替え音（ホイール）。</summary>
    ColorSwitch = 4,

    /// <summary>配達成功チャイム。</summary>
    DeliverySuccess = 5,

    /// <summary>配達失敗ブザー。</summary>
    DeliveryFailure = 6,

    /// <summary>空振り（道端落下）音。</summary>
    MissDrop = 7,

    /// <summary>フィーバー突入ジングル。</summary>
    FeverStart = 8,

    /// <summary>フィーバー終了音。</summary>
    FeverEnd = 9,

    /// <summary>残り時間カウントダウン音。</summary>
    CountdownTick = 10,

    /// <summary>タイムアップ音。</summary>
    TimeUp = 11,

    /// <summary>UI カーソル移動音。</summary>
    UiHover = 12,

    /// <summary>UI 決定音。</summary>
    UiClick = 13,

    /// <summary>リザルト表示音。</summary>
    ResultShow = 14,

    /// <summary>ランキング更新音。</summary>
    RankingRecord = 15,
}
