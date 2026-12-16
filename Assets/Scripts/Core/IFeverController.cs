using System;

/// <summary>
/// フィーバーシステムのゲージ・発動状態・速度倍率・FOV 増加量を管理する窓口。
/// Partitura に LifetimeEnum.Scene で登録される。
/// </summary>
public interface IFeverController
{
    /// <summary>現在のモードでフィーバーが有効かどうか。</summary>
    bool IsFeverEnabled { get; }

    /// <summary>現在フィーバー中かどうか。</summary>
    bool IsFeverActive { get; }

    /// <summary>現在のフィーバーゲージ値。</summary>
    int CurrentGauge { get; }

    /// <summary>フィーバー発動に必要なゲージ値。</summary>
    int RequiredGauge { get; }

    /// <summary>フィーバーゲージの割合（0.0 〜 1.0）。UI 表示用。</summary>
    float GaugeRatio { get; }

    /// <summary>フィーバーの残り時間（秒）。非フィーバー時は 0。</summary>
    float RemainingFeverTime { get; }

    /// <summary>フィーバーの持続時間（秒）。UI のゲージ演出等に使用する。</summary>
    float FeverDuration { get; }

    /// <summary>現在のスクロール速度倍率（通常時は 1.0）。</summary>
    float SpeedMultiplier { get; }

    /// <summary>現在のカメラ FOV 増加量（通常時は 0.0）。</summary>
    float FovBonus { get; }

    /// <summary>フィーバーゲージが変化したときに発火する（現在ゲージ, 必要ゲージ）。</summary>
    event Action<int, int> OnFeverGaugeChanged;

    /// <summary>フィーバーの開始・終了時に発火する（開始時 true, 終了時 false）。</summary>
    event Action<bool> OnFeverStateChanged;

    /// <summary>配達成功を通知してゲージを加算する（フィーバー中は加算されない）。</summary>
    void NotifyDeliverySuccess();

    /// <summary>配達失敗を通知してゲージを減算する（下限 0）。</summary>
    void NotifyDeliveryFailure();
}
