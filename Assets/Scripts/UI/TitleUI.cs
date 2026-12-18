using SymphonyFramework.PartituraModule;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトル画面のモード選択ボタン・ランキング表示・音量設定パネルを制御する UI クラス。
/// 使用したい Button やパネルだけを Inspector に割り当てれば動作する（未設定項目は安全に無視）。
/// </summary>
public class TitleUI : MonoBehaviour
{
    [Header("タイトル・チーム名（任意・Canvas 上の固定テキストでも可）")]
    [Tooltip("ゲームタイトル表示テキスト（空文字なら上書きしない）")]
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private string _gameTitle = "";

    [Tooltip("チーム名表示テキスト（規約必須・空文字なら上書きしない）")]
    [SerializeField] private TMP_Text _teamNameText;
    [SerializeField] private string _teamName = "TeamE";

    [Header("モード選択ボタン")]
    [SerializeField] private Button _tutorialButton;
    [SerializeField] private Button _easyButton;
    [SerializeField] private Button _normalButton;
    [SerializeField] private Button _hardButton;

    [Header("ランキングパネル（任意）")]
    [SerializeField] private Button _openRankingButton;
    [SerializeField] private Button _closeRankingButton;
    [SerializeField] private GameObject _rankingPanelObject;
    [SerializeField] private RankingPanelUI _rankingPanelUI;

    [Header("音量設定パネル（任意）")]
    [SerializeField] private Button _openAudioSettingButton;
    [SerializeField] private Button _closeAudioSettingButton;
    [SerializeField] private GameObject _audioSettingPanelObject;
    [SerializeField] private AudioSettingUI _audioSettingUI;

    [Header("その他ボタン（任意）")]
    [SerializeField] private Button _quitButton;

    [Header("初期状態")]
    [Tooltip("起動時にランキング・音量設定パネルを自動で非表示にするか")]
    [SerializeField] private bool _hideSubPanelsOnStart = true;

    private readonly PartituraReference<IGameFlowManager> _gameFlowManagerRef = new();
    private readonly PartituraReference<IAudioManager> _audioManagerRef = new();

    private void Awake()
    {
        ApplyHeaderTexts();

        if (_hideSubPanelsOnStart)
        {
            SetPanelActive(_rankingPanelObject, false);
            SetPanelActive(_audioSettingPanelObject, false);
        }
    }

    private void OnEnable()
    {
        BindButton(_tutorialButton, OnClickTutorial);
        BindButton(_easyButton, OnClickEasy);
        BindButton(_normalButton, OnClickNormal);
        BindButton(_hardButton, OnClickHard);
        BindButton(_openRankingButton, OnClickOpenRanking);
        BindButton(_closeRankingButton, OnClickCloseRanking);
        BindButton(_openAudioSettingButton, OnClickOpenAudioSetting);
        BindButton(_closeAudioSettingButton, OnClickCloseAudioSetting);
        BindButton(_quitButton, OnClickQuit);
    }

    private void OnDisable()
    {
        UnbindButton(_tutorialButton, OnClickTutorial);
        UnbindButton(_easyButton, OnClickEasy);
        UnbindButton(_normalButton, OnClickNormal);
        UnbindButton(_hardButton, OnClickHard);
        UnbindButton(_openRankingButton, OnClickOpenRanking);
        UnbindButton(_closeRankingButton, OnClickCloseRanking);
        UnbindButton(_openAudioSettingButton, OnClickOpenAudioSetting);
        UnbindButton(_closeAudioSettingButton, OnClickCloseAudioSetting);
        UnbindButton(_quitButton, OnClickQuit);
    }

    /// <summary>Tutorial モードを開始する。</summary>
    public void OnClickTutorial() => StartMode(GameMode.Tutorial);

    /// <summary>Easy モードを開始する。</summary>
    public void OnClickEasy() => StartMode(GameMode.Easy);

    /// <summary>Normal モードを開始する。</summary>
    public void OnClickNormal() => StartMode(GameMode.Normal);

    /// <summary>Hard モードを開始する。</summary>
    public void OnClickHard() => StartMode(GameMode.Hard);

    /// <summary>ランキングパネルを開く。</summary>
    public void OnClickOpenRanking()
    {
        PlayClickSe();
        SetPanelActive(_audioSettingPanelObject, false);
        SetPanelActive(_rankingPanelObject, true);

        if (_rankingPanelUI != null)
        {
            _rankingPanelUI.Refresh();
        }
    }

    /// <summary>ランキングパネルを閉じる。</summary>
    public void OnClickCloseRanking()
    {
        PlayClickSe();
        SetPanelActive(_rankingPanelObject, false);
    }

    /// <summary>音量設定パネルを開く。</summary>
    public void OnClickOpenAudioSetting()
    {
        PlayClickSe();
        SetPanelActive(_rankingPanelObject, false);
        SetPanelActive(_audioSettingPanelObject, true);
    }

    /// <summary>音量設定パネルを閉じて設定を保存する。</summary>
    public void OnClickCloseAudioSetting()
    {
        PlayClickSe();
        if (_audioSettingUI != null)
        {
            _audioSettingUI.SaveSettings();
        }

        SetPanelActive(_audioSettingPanelObject, false);
    }

    /// <summary>アプリケーションを終了する。</summary>
    public void OnClickQuit()
    {
        PlayClickSe();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void StartMode(GameMode mode)
    {
        if (!_gameFlowManagerRef.TryGet(out IGameFlowManager flowManager))
        {
            Debug.LogWarning($"[{nameof(TitleUI)}] GameFlowManager がシーンに配置されていません。", this);
            return;
        }

        if (flowManager.IsTransitioning)
        {
            return;
        }

        PlayClickSe();
        flowManager.StartGame(mode);
    }

    private void ApplyHeaderTexts()
    {
        if (_titleText != null && !string.IsNullOrEmpty(_gameTitle))
        {
            _titleText.text = _gameTitle;
        }

        if (_teamNameText != null && !string.IsNullOrEmpty(_teamName))
        {
            _teamNameText.text = _teamName;
        }
    }

    private void PlayClickSe()
    {
        if (_audioManagerRef.TryGet(out IAudioManager audioManager))
        {
            audioManager.PlaySe(SeType.UiClick);
        }
    }

    private static void SetPanelActive(GameObject panel, bool active)
    {
        if (panel != null)
        {
            panel.SetActive(active);
        }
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
