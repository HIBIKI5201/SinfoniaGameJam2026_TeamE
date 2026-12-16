using System;

/// <summary>
/// インゲーム中の進行（スコア・残り時間・選択色・スクロール速度・配達判定）を管理する窓口。
/// Partitura に LifetimeEnum.Scene で登録される。
/// </summary>
public interface IGameManager
{
    /// <summary>現在プレイ中の難易度設定。</summary>
    DifficultyConfig CurrentDifficulty { get; }

    /// <summary>現在のスコア（下限 0）。</summary>
    int CurrentScore { get; }

    /// <summary>残り時間（秒）。制限時間なしのモードでは 0。</summary>
    float RemainingTime { get; }

    /// <summary>現在選択中のプレゼント色。</summary>
    PresentColor SelectedColor { get; }

    /// <summary>フィーバー倍率を反映した現在のスクロール速度。</summary>
    float CurrentScrollSpeed { get; }

    /// <summary>現在インゲームプレイ中かどうか。</summary>
    bool IsPlaying { get; }

    /// <summary>スコア変化時に発火する（現在スコア, 今回の増減量）。</summary>
    event Action<int, int> OnScoreChanged;

    /// <summary>残り時間が更新されたときに発火する（残り秒数）。</summary>
    event Action<float> OnRemainingTimeChanged;

    /// <summary>選択中のプレゼント色が変わったときに発火する（変更後の色）。</summary>
    event Action<PresentColor> OnSelectedColorChanged;

    /// <summary>配達の成否が確定したときに発火する（成功なら true, スコア増減量）。</summary>
    event Action<bool, int> OnDeliveryResult;

    /// <summary>プレイ終了時に発火する（今回のプレイ結果）。</summary>
    event Action<GameResultData> OnGameFinished;

    /// <summary>
    /// 選択中のプレゼント色を循環切り替えする。
    /// 有効色が 1 色以下の場合やフィーバー中は無効。
    /// </summary>
    /// <param name="direction">正の値で次へ、負の値で前へ切り替える。</param>
    void CycleSelectedColor(int direction);

    /// <summary>配達成功を報告する（家側から呼び出す）。</summary>
    /// <param name="score">加算するスコア（正の値）。</param>
    void ReportDeliverySuccess(int score);

    /// <summary>配達失敗を報告する（家側から呼び出す）。</summary>
    /// <param name="penalty">減算するスコア（正の値）。</param>
    void ReportDeliveryFailure(int penalty);

    /// <summary>空振りや取り逃がし等のミスを報告する（エンドレスモードの即終了判定等に使用）。</summary>
    void ReportMiss();
}
