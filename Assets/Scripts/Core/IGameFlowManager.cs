/// <summary>
/// シーンを跨いでゲーム全体の流れ（選択モード・結果保持・シーン遷移）を管理する窓口。
/// Partitura に LifetimeEnum.Persistent で登録される。
/// </summary>
public interface IGameFlowManager
{
    /// <summary>現在選択されているゲームモード。</summary>
    GameMode SelectedMode { get; }

    /// <summary>直前のプレイ結果（未プレイ時は null）。</summary>
    GameResultData LastResult { get; }

    /// <summary>現在シーン遷移中かどうか（二重遷移防止用）。</summary>
    bool IsTransitioning { get; }

    /// <summary>タイトルシーンへ遷移する。</summary>
    void GoToTitle();

    /// <summary>指定したモードでインゲームシーンを開始する。</summary>
    /// <param name="mode">プレイするゲームモード。</param>
    void StartGame(GameMode mode);

    /// <summary>直前と同じモードでインゲームシーンをやり直す。</summary>
    void RetryGame();

    /// <summary>プレイ結果を保存してリザルトシーンへ遷移する。</summary>
    /// <param name="result">今回のプレイ結果。</param>
    void GoToResult(GameResultData result);
}
