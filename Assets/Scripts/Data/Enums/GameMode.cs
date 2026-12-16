/// <summary>
/// ゲームのプレイモード（難易度）。
/// </summary>
public enum GameMode
{
    /// <summary>チュートリアルモード（専用ステップ制）。</summary>
    Tutorial,

    /// <summary>イージーモード（1色・約60秒）。</summary>
    Easy,

    /// <summary>ノーマルモード（2色・約60秒）。</summary>
    Normal,

    /// <summary>ハードモード（3色・約60秒）。</summary>
    Hard,

    /// <summary>エンドレスモード（固定ウェーブ・1ミス即終了）。</summary>
    Endless,
}
