using System;
using System.Collections.Generic;
using System.Linq;
using SymphonyFramework.ManuscriptModule;
using SymphonyFramework.PartituraModule;
using UnityEngine;

/// <summary>
/// モード別ローカルランキング（Top 5・名前入力・Manuscript 永続保存）を管理するクラス。
/// Partitura に LifetimeEnum.Persistent で登録され、重複生成時は自動破棄される。
/// </summary>
[DefaultExecutionOrder(-90)]
public class RankingManager : MonoBehaviour, IRankingManager
{
    [Header("ランキング設定")]
    [Tooltip("1 モードあたりに保持する最大順位件数")]
    [Min(1)]
    [SerializeField] private int _maxEntriesPerMode = 5;

    [Tooltip("プレイヤー名の最大文字数")]
    [Min(1)]
    [SerializeField] private int _maxPlayerNameLength = 10;

    [Tooltip("名前が空欄のときに自動補完するデフォルト名")]
    [SerializeField] private string _defaultPlayerName = "SANTA";

    [Tooltip("0 点でもランキング枠が空いていれば登録を許可するか")]
    [SerializeField] private bool _allowZeroScore = false;

    private static readonly IReadOnlyList<RankingEntry> EmptyList = Array.Empty<RankingEntry>();

    private RankingSaveData _saveData;
    private bool _isLoaded;
    private bool _isSaving;

    /// <summary>ローカル保存データの初回読み込みが完了しているか。</summary>
    public bool IsLoaded => _isLoaded;

    /// <summary>1 モードあたりに保存する最大順位件数。</summary>
    public int MaxEntriesPerMode => _maxEntriesPerMode;

    /// <summary>登録できるプレイヤー名の最大文字数。</summary>
    public int MaxPlayerNameLength => _maxPlayerNameLength;

    /// <summary>名前が未入力のときに使うデフォルト名。</summary>
    public string DefaultPlayerName => string.IsNullOrWhiteSpace(_defaultPlayerName)
        ? "SANTA"
        : _defaultPlayerName.Trim();

    /// <summary>ランキングが読み込み・更新されたときに発火する（対象モード）。</summary>
    public event Action<GameMode> OnRankingUpdated;

    private void Awake()
    {
        if (!Partitura.RegisterWithAutoDispose<IRankingManager>(this, LifetimeEnum.Persistent))
        {
            return;
        }

        _saveData = new RankingSaveData();
    }

    private void Start()
    {
        _ = LoadRankingAsync();
    }

    private void OnDestroy()
    {
        Partitura.Unregister<IRankingManager>(this);
    }

    /// <summary>指定モードのランキング一覧を順位順で取得する。</summary>
    /// <param name="mode">取得対象のゲームモード。</param>
    /// <returns>スコア降順のランキング一覧。</returns>
    public IReadOnlyList<RankingEntry> GetRanking(GameMode mode)
    {
        if (_saveData == null || _saveData.Rankings == null)
        {
            return EmptyList;
        }

        if (!_saveData.Rankings.TryGetValue(mode, out List<RankingEntry> list) || list == null)
        {
            return EmptyList;
        }

        return list;
    }

    /// <summary>指定スコアが対象モードの Top 5 圏内に入るかどうかを判定する。</summary>
    /// <param name="mode">判定対象のゲームモード。</param>
    /// <param name="score">今回のスコア。</param>
    /// <returns>圏内なら true、圏外なら false。</returns>
    public bool IsRankIn(GameMode mode, int score)
    {
        return GetExpectedRank(mode, score) > 0;
    }

    /// <summary>指定スコアを登録した場合の想定順位（1〜MaxEntriesPerMode）を返す。圏外は -1。</summary>
    /// <param name="mode">判定対象のゲームモード。</param>
    /// <param name="score">今回のスコア。</param>
    /// <returns>想定順位（1 始まり）。圏外なら -1。</returns>
    public int GetExpectedRank(GameMode mode, int score)
    {
        if (!IsRankingSupportedMode(mode))
        {
            return -1;
        }

        if (score < 0 || (!_allowZeroScore && score == 0))
        {
            return -1;
        }

        IReadOnlyList<RankingEntry> current = GetRanking(mode);

        // 既存リストはスコア降順なので、自分より低い記録が見つかった位置がそのまま順位になる
        for (int i = 0; i < current.Count; i++)
        {
            if (score > current[i].Score)
            {
                return i + 1;
            }
        }

        if (current.Count < _maxEntriesPerMode)
        {
            return current.Count + 1;
        }

        return -1;
    }

    /// <summary>
    /// 指定モードのランキングにスコアを登録し、Manuscript でローカル保存する。
    /// </summary>
    /// <param name="mode">登録対象のゲームモード。</param>
    /// <param name="playerName">プレイヤー名（空欄時は DefaultPlayerName を使用）。</param>
    /// <param name="score">登録するスコア。</param>
    /// <returns>確定した順位（1 始まり）。圏外や登録対象外の場合は -1。</returns>
    public async Awaitable<int> RegisterScoreAsync(GameMode mode, string playerName, int score)
    {
        if (_isSaving)
        {
            return -1;
        }

        // 未読み込みなら先にロードを完了させて既存データの上書きを防ぐ
        if (!_isLoaded)
        {
            await LoadRankingAsync();
        }

        if (!IsRankIn(mode, score))
        {
            return -1;
        }

        _isSaving = true;

        try
        {
            EnsureSaveDataReady();

            if (!_saveData.Rankings.TryGetValue(mode, out List<RankingEntry> entries) || entries == null)
            {
                entries = new List<RankingEntry>();
                _saveData.Rankings[mode] = entries;
            }

            string normalizedName = NormalizePlayerName(playerName);
            RankingEntry newEntry = new RankingEntry(
                normalizedName,
                score,
                DateTime.Now.ToString("O"));

            entries.Add(newEntry);

            // LINQ でスコア降順ソートして上位 MaxEntriesPerMode 件のみ残す
            List<RankingEntry> sortedTop = entries
                .OrderByDescending(entry => entry.Score)
                .ThenBy(entry => entry.RecordedAt, StringComparer.Ordinal)
                .Take(_maxEntriesPerMode)
                .ToList();

            _saveData.Rankings[mode] = sortedTop;

            int rankIndex = sortedTop.IndexOf(newEntry);
            int confirmedRank = rankIndex >= 0 ? rankIndex + 1 : -1;

            await SaveRankingInternalAsync();
            OnRankingUpdated?.Invoke(mode);

            return confirmedRank;
        }
        finally
        {
            _isSaving = false;
        }
    }

    /// <summary>
    /// テスト・デバッグ用：指定モードのランキングをすべて消去して保存する。
    /// </summary>
    /// <param name="mode">消去対象のゲームモード。</param>
    public async Awaitable ClearModeRankingAsync(GameMode mode)
    {
        if (!_isLoaded)
        {
            await LoadRankingAsync();
        }

        EnsureSaveDataReady();
        _saveData.Rankings[mode] = new List<RankingEntry>();

        await SaveRankingInternalAsync();
        OnRankingUpdated?.Invoke(mode);
    }

    private async Awaitable LoadRankingAsync()
    {
        try
        {
            RankingSaveData loaded = await Manuscript.LoadAsync<RankingSaveData>(destroyCancellationToken);
            _saveData = loaded ?? new RankingSaveData();
            EnsureSaveDataReady();
            NormalizeAllRankings();
            _isLoaded = true;

            foreach (GameMode mode in _saveData.Rankings.Keys)
            {
                OnRankingUpdated?.Invoke(mode);
            }
        }
        catch (OperationCanceledException)
        {
            // 破棄時のキャンセルは無視する
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[{nameof(RankingManager)}] ランキングの読み込みに失敗したため初期データを使用します: {exception.Message}", this);
            _saveData = new RankingSaveData();
            _isLoaded = true;
        }
    }

    private async Awaitable SaveRankingInternalAsync()
    {
        try
        {
            await Manuscript.SaveAsync<RankingSaveData>(destroyCancellationToken);
        }
        catch (OperationCanceledException)
        {
            // 破棄時のキャンセルは無視する
        }
        catch (Exception exception)
        {
            Debug.LogError($"[{nameof(RankingManager)}] ランキングの保存に失敗しました: {exception.Message}", this);
        }
    }

    private void EnsureSaveDataReady()
    {
        if (_saveData == null)
        {
            _saveData = new RankingSaveData();
        }

        if (_saveData.Rankings == null)
        {
            _saveData.Rankings = new Dictionary<GameMode, List<RankingEntry>>();
        }
    }

    private void NormalizeAllRankings()
    {
        List<GameMode> keys = _saveData.Rankings.Keys.ToList();
        foreach (GameMode mode in keys)
        {
            List<RankingEntry> list = _saveData.Rankings[mode];
            if (list == null)
            {
                _saveData.Rankings[mode] = new List<RankingEntry>();
                continue;
            }

            _saveData.Rankings[mode] = list
                .Where(entry => entry != null)
                .OrderByDescending(entry => entry.Score)
                .ThenBy(entry => entry.RecordedAt, StringComparer.Ordinal)
                .Take(_maxEntriesPerMode)
                .ToList();
        }
    }

    private string NormalizePlayerName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return DefaultPlayerName;
        }

        string trimmed = rawName.Trim();
        if (trimmed.Length > _maxPlayerNameLength)
        {
            return trimmed.Substring(0, _maxPlayerNameLength);
        }

        return trimmed;
    }

    private static bool IsRankingSupportedMode(GameMode mode)
    {
        // チュートリアルはランキング集計対象外
        return mode != GameMode.Tutorial;
    }
}
