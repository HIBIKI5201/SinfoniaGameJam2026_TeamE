using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// モード別ローカルランキング（Top 5・名前登録・永続保存）を管理する窓口。
/// Partitura に LifetimeEnum.Persistent で登録される。
/// </summary>
public interface IRankingManager
{
    /// <summary>ローカル保存データの初回読み込みが完了しているか。</summary>
    bool IsLoaded { get; }

    /// <summary>1 モードあたりに保存する最大順位件数（既定 5）。</summary>
    int MaxEntriesPerMode { get; }

    /// <summary>登録できるプレイヤー名の最大文字数（既定 10）。</summary>
    int MaxPlayerNameLength { get; }

    /// <summary>名前が未入力のときに使うデフォルト名（既定 "SANTA"）。</summary>
    string DefaultPlayerName { get; }

    /// <summary>ランキングが読み込み・更新されたときに発火する（対象モード）。</summary>
    event Action<GameMode> OnRankingUpdated;

    /// <summary>指定モードのランキング一覧を順位順で取得する。</summary>
    /// <param name="mode">取得対象のゲームモード。</param>
    /// <returns>スコア降順のランキング一覧（最大 MaxEntriesPerMode 件）。</returns>
    IReadOnlyList<RankingEntry> GetRanking(GameMode mode);

    /// <summary>指定スコアが対象モードの Top 5 圏内に入るかどうかを判定する。</summary>
    /// <param name="mode">判定対象のゲームモード。</param>
    /// <param name="score">今回のスコア。</param>
    /// <returns>圏内なら true、圏外なら false。</returns>
    bool IsRankIn(GameMode mode, int score);

    /// <summary>指定スコアを登録した場合の想定順位（1〜MaxEntriesPerMode）を返す。圏外は -1。</summary>
    /// <param name="mode">判定対象のゲームモード。</param>
    /// <param name="score">今回のスコア。</param>
    /// <returns>想定順位（1 始まり）。圏外なら -1。</returns>
    int GetExpectedRank(GameMode mode, int score);

    /// <summary>
    /// 指定モードのランキングにスコアを登録し、Manuscript でローカル保存する。
    /// </summary>
    /// <param name="mode">登録対象のゲームモード。</param>
    /// <param name="playerName">プレイヤー名（空欄時は DefaultPlayerName を使用）。</param>
    /// <param name="score">登録するスコア。</param>
    /// <returns>確定した順位（1 始まり）。圏外や登録対象外の場合は -1。</returns>
    Awaitable<int> RegisterScoreAsync(GameMode mode, string playerName, int score);
}
