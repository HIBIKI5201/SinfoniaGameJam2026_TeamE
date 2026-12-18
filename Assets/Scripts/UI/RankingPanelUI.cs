using System.Collections.Generic;
using System.Text;
using SymphonyFramework.PartituraModule;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトル画面・リザルト画面の両方で使える、モード別 Top 5 ランキング表示パネル UI。
/// 1つのテキストにまとめて表示する方式と、5行分のテキスト配列に分ける方式の両方に対応する。
/// </summary>
public class RankingPanelUI : MonoBehaviour
{
    [Header("初期表示モード")]
    [SerializeField] private GameMode _initialMode = GameMode.Easy;

    [Header("モード切替タブボタン（任意）")]
    [SerializeField] private Button _easyTabButton;
    [SerializeField] private Button _normalTabButton;
    [SerializeField] private Button _hardTabButton;

    [Header("表示テキスト（まとめ方式・個別行方式どちらか片方で OK）")]
    [Tooltip("現在表示中のモード見出し（任意）")]
    [SerializeField] private TMP_Text _modeTitleText;

    [Tooltip("1位〜5位をまとめて表示するテキスト（簡単方式）")]
    [SerializeField] private TMP_Text _rankingListText;

    [Tooltip("1位〜5位を1行ずつ表示したい場合のテキスト配列（個別行方式）")]
    [SerializeField] private TMP_Text[] _rankRowTexts;

    private readonly PartituraReference<IAudioManager> _audioManagerRef = new();
    private readonly StringBuilder _stringBuilder = new(256);

    private IRankingManager _rankingManager;
    private bool _isWaitingRegistration;
    private GameMode _currentMode = GameMode.Easy;
    private bool _hasExplicitMode;

    private void Awake()
    {
        if (!_hasExplicitMode)
        {
            _currentMode = _initialMode;
        }
    }

    private void OnEnable()
    {
        BindButton(_easyTabButton, OnClickEasyTab);
        BindButton(_normalTabButton, OnClickNormalTab);
        BindButton(_hardTabButton, OnClickHardTab);

        if (Partitura.TryGet(out IRankingManager rankingManager))
        {
            AttachRankingManager(rankingManager);
        }
        else if (!_isWaitingRegistration)
        {
            _isWaitingRegistration = true;
            Partitura.WhenRegistered<IRankingManager>(OnRankingManagerRegistered);
        }

        Refresh();
    }

    private void OnDisable()
    {
        UnbindButton(_easyTabButton, OnClickEasyTab);
        UnbindButton(_normalTabButton, OnClickNormalTab);
        UnbindButton(_hardTabButton, OnClickHardTab);

        if (_rankingManager != null)
        {
            _rankingManager.OnRankingUpdated -= HandleRankingUpdated;
            _rankingManager = null;
        }
    }

    /// <summary>指定したモードのランキング表示へ切り替える。</summary>
    /// <param name="mode">表示するゲームモード。</param>
    public void ShowMode(GameMode mode)
    {
        // Tutorial はランキング対象外なので Easy を表示する
        _currentMode = mode == GameMode.Tutorial ? GameMode.Easy : mode;
        _hasExplicitMode = true;
        Refresh();
    }

    /// <summary>現在のモードのランキング表示を最新データで更新する。</summary>
    public void Refresh()
    {
        if (_modeTitleText != null)
        {
            _modeTitleText.text = $"{_currentMode} ランキング";
        }

        int maxCount = _rankingManager != null ? _rankingManager.MaxEntriesPerMode : 5;
        IReadOnlyList<RankingEntry> entries = _rankingManager != null
            ? _rankingManager.GetRanking(_currentMode)
            : null;

        if (_rankingListText != null)
        {
            _stringBuilder.Clear();
            for (int i = 0; i < maxCount; i++)
            {
                if (i > 0)
                {
                    _stringBuilder.AppendLine();
                }

                _stringBuilder.Append(FormatRow(i + 1, entries != null && i < entries.Count ? entries[i] : null));
            }

            _rankingListText.text = _stringBuilder.ToString();
        }

        if (_rankRowTexts != null && _rankRowTexts.Length > 0)
        {
            for (int i = 0; i < _rankRowTexts.Length; i++)
            {
                if (_rankRowTexts[i] == null)
                {
                    continue;
                }

                RankingEntry entry = entries != null && i < entries.Count ? entries[i] : null;
                _rankRowTexts[i].text = FormatRow(i + 1, entry);
            }
        }
    }

    private void OnClickEasyTab()
    {
        PlayClickSe();
        ShowMode(GameMode.Easy);
    }

    private void OnClickNormalTab()
    {
        PlayClickSe();
        ShowMode(GameMode.Normal);
    }

    private void OnClickHardTab()
    {
        PlayClickSe();
        ShowMode(GameMode.Hard);
    }

    private void OnRankingManagerRegistered(IRankingManager rankingManager)
    {
        _isWaitingRegistration = false;
        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        AttachRankingManager(rankingManager);
    }

    private void AttachRankingManager(IRankingManager rankingManager)
    {
        if (rankingManager == null)
        {
            return;
        }

        if (_rankingManager != null)
        {
            _rankingManager.OnRankingUpdated -= HandleRankingUpdated;
        }

        _rankingManager = rankingManager;
        _rankingManager.OnRankingUpdated += HandleRankingUpdated;
        Refresh();
    }

    private void HandleRankingUpdated(GameMode updatedMode)
    {
        if (updatedMode == _currentMode)
        {
            Refresh();
        }
    }

    private void PlayClickSe()
    {
        if (_audioManagerRef.TryGet(out IAudioManager audioManager))
        {
            audioManager.PlaySe(SeType.UiClick);
        }
    }

    private static string FormatRow(int rank, RankingEntry entry)
    {
        if (entry == null)
        {
            return $"{rank}位   ---";
        }

        return $"{rank}位   {entry.PlayerName}   {entry.Score:N0} pt";
    }

    private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
        {
            button.onClick.AddListener(action);
        }
    }

    private static void UnbindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
        {
            button.onClick.RemoveListener(action);
        }
    }
}
