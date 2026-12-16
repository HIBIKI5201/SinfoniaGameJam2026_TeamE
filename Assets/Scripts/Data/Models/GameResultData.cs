/// <summary>
/// InGameScene から ResultScene へ受け渡す 1 プレイ分の結果データ。
/// </summary>
public class GameResultData
{
    /// <summary>プレイしたゲームモード。</summary>
    public GameMode Mode { get; }

    /// <summary>最終スコア。</summary>
    public int FinalScore { get; }

    /// <summary>配達に成功した軒数。</summary>
    public int SuccessCount { get; }

    /// <summary>配達に失敗した回数。</summary>
    public int FailureCount { get; }

    /// <summary>正常に完走・クリアしたかどうか（エンドレスのミス終了時は false）。</summary>
    public bool IsCleared { get; }

    /// <summary>
    /// 結果データを作成する。
    /// </summary>
    /// <param name="mode">プレイしたゲームモード。</param>
    /// <param name="finalScore">最終スコア。</param>
    /// <param name="successCount">配達成功数。</param>
    /// <param name="failureCount">配達失敗数。</param>
    /// <param name="isCleared">完走・クリアしたか。</param>
    public GameResultData(
        GameMode mode,
        int finalScore,
        int successCount,
        int failureCount,
        bool isCleared = true)
    {
        Mode = mode;
        FinalScore = finalScore;
        SuccessCount = successCount;
        FailureCount = failureCount;
        IsCleared = isCleared;
    }
}
