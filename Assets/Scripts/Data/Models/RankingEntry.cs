using System;

/// <summary>
/// ランキングの 1 件分の記録データ。
/// </summary>
[Serializable]
public class RankingEntry
{
    /// <summary>登録されたプレイヤー名。</summary>
    public string PlayerName;

    /// <summary>記録されたスコア。</summary>
    public int Score;

    /// <summary>記録日時（ISO 8601 文字列）。</summary>
    public string RecordedAt;

    /// <summary>シリアライズ用の既定コンストラクタ。</summary>
    public RankingEntry()
    {
    }

    /// <summary>
    /// ランキング記録を作成する。
    /// </summary>
    /// <param name="playerName">プレイヤー名。</param>
    /// <param name="score">スコア。</param>
    /// <param name="recordedAt">記録日時文字列。</param>
    public RankingEntry(string playerName, int score, string recordedAt)
    {
        PlayerName = playerName;
        Score = score;
        RecordedAt = recordedAt;
    }
}
