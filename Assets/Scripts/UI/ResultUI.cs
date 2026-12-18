using System;
using DG.Tweening;
using SymphonyFramework.PartituraModule;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// リザルト画面（最終スコア・配達結果・Top 5 ランクイン時の名前入力・ランキング表示・遷移ボタン）を制御する UI クラス。
/// </summary>
public class ResultUI : MonoBehaviour
{
    [Header("結果表示テキスト")]
    [SerializeField] private TMP_Text _modeText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _successCountText;
    [SerializeField] private TMP_Text _failureCountText;

    [Header("Top 5 ランクイン名前入力パネル（任意）")]
    [Tooltip("Top 5 圏内のときだけ表示する名前入力用ルート")]
    [SerializeField] private GameObject _nameInputPanel;
    [SerializeField] private TMP_Text _rankInMessageText;
    [SerializeField] private TMP_InputField _nameInputField;
    [SerializeField] private Button _registerScoreButton;

    [Header("ランキング表示（任意）")]
    [SerializeField] private RankingPanelUI _rankingPanelUI;

    [Header("遷移ボタン")]
    [SerializeField] private Button _retryButton;
    [SerializeField] private Button _titleButton;

    [Header("スコア演出")]
    [Min(0f)]
    [SerializeField] private float _scoreCountUpDuration = 0.8f;

    private readonly PartituraReference<IGameFlowManager> _gameFlowManagerRef = new();
    private readonly PartituraReference<IRankingManager> _rankingManagerRef = new();
    private readonly PartituraReference<IAudioManager> _audioManagerRef = new();

    private GameResultData _currentResult;
    private bool _hasRegisteredScore;
    private bool _isRegistering;
    private Tween _scoreCountTween;

    private void OnEnable()
    {
        BindButton(_registerScoreButton, OnClickRegisterScore);
        BindButton(_retryButton, OnClickRetry);
        BindButton(_titleButton, OnClickTitle);
    }

    private void Start()
    {
        InitializeResultView();
        _ = CheckRankInWhenLoadedAsync();
    }

    private void OnDisable()
    {
        UnbindButton(_registerScoreButton, OnClickRegisterScore);
        UnbindButton(_retryButton, OnClickRetry);
        UnbindButton(_titleButton, OnClickTitle);

        _scoreCountTween?.Kill();
        _scoreCountTween = null;
    }

    /// <summary>入力されたプレイヤー名でスコアをランキングへ登録する。</summary>
    public void OnClickRegisterScore()
    {
        if (_hasRegisteredScore || _isRegistering || _currentResult == null)
        {
            return;
        }

        _ = RegisterScoreAsync();
    }

    /// <summary>同じモードでゲームをリトライする。</summary>
    public void OnClickRetry()
    {
        if (!_gameFlowManagerRef.TryGet(out IGameFlowManager flowManager) || flowManager.IsTransitioning)
        {
            return;
        }

        PlaySe(SeType.UiClick);
        flowManager.RetryGame();
    }

    /// <summary>タイトル画面へ戻る。</summary>
    public void OnClickTitle()
    {
        if (!_gameFlowManagerRef.TryGet(out IGameFlowManager flowManager) || flowManager.IsTransitioning)
        {
            return;
        }

        PlaySe(SeType.UiClick);
        flowManager.GoToTitle();
    }

    private void InitializeResultView()
    {
        if (_nameInputPanel != null)
        {
            _nameInputPanel.SetActive(false);
        }

        if (_gameFlowManagerRef.TryGet(out IGameFlowManager flowManager) && flowManager.LastResult != null)
        {
            _currentResult = flowManager.LastResult;
        }
        else
        {
            // ResultScene を直接再生してレイアウト確認する際の仮データ
            _currentResult = new GameResultData(GameMode.Easy, 0, 0, 0, isCleared: true);
        }

        if (_modeText != null)
        {
            _modeText.text = $"{_currentResult.Mode}";
        }

        if (_successCountText != null)
        {
            _successCountText.text = $"配達成功: {_currentResult.SuccessCount} 件";
        }

        if (_failureCountText != null)
        {
            _failureCountText.text = $"失敗: {_currentResult.FailureCount} 件";
        }

        AnimateFinalScore(_currentResult.FinalScore);

        if (_rankingPanelUI != null)
        {
            _rankingPanelUI.ShowMode(_currentResult.Mode);
        }
    }

    private async Awaitable CheckRankInWhenLoadedAsync()
    {
        if (_currentResult == null || _nameInputPanel == null)
        {
            return;
        }

        // RankingManager の初回ロード完了を待ってからランクイン判定を行う
        float waitElapsed = 0f;
        const float maxWaitSeconds = 3f;

        try
        {
            while (waitElapsed < maxWaitSeconds)
            {
                if (_rankingManagerRef.TryGet(out IRankingManager rankingManager) && rankingManager.IsLoaded)
                {
                    SetupRankInUi(rankingManager);
                    return;
                }

                await Awaitable.NextFrameAsync(destroyCancellationToken);
                waitElapsed += Time.unscaledDeltaTime;
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (_rankingManagerRef.TryGet(out IRankingManager fallbackRankingManager))
        {
            SetupRankInUi(fallbackRankingManager);
        }
    }

    private void SetupRankInUi(IRankingManager rankingManager)
    {
        if (this == null || !isActiveAndEnabled || _currentResult == null)
        {
            return;
        }

        int expectedRank = rankingManager.GetExpectedRank(_currentResult.Mode, _currentResult.FinalScore);
        bool isRankIn = expectedRank > 0;

        if (_nameInputPanel != null)
        {
            _nameInputPanel.SetActive(isRankIn);
        }

        if (!isRankIn)
        {
            return;
        }

        if (_rankInMessageText != null)
        {
            _rankInMessageText.text = $"第 {expectedRank} 位 ランクイン！ 名前を入力してください";
        }

        if (_nameInputField != null)
        {
            _nameInputField.characterLimit = rankingManager.MaxPlayerNameLength;
            _nameInputField.text = string.Empty;
        }

        if (_registerScoreButton != null)
        {
            _registerScoreButton.interactable = true;
        }
    }

    private async Awaitable RegisterScoreAsync()
    {
        if (!_rankingManagerRef.TryGet(out IRankingManager rankingManager))
        {
            return;
        }

        _isRegistering = true;
        if (_registerScoreButton != null)
        {
            _registerScoreButton.interactable = false;
        }

        try
        {
            string inputName = _nameInputField != null ? _nameInputField.text : string.Empty;
            int confirmedRank = await rankingManager.RegisterScoreAsync(
                _currentResult.Mode,
                inputName,
                _currentResult.FinalScore);

            if (confirmedRank > 0)
            {
                _hasRegisteredScore = true;
                PlaySe(SeType.RankingRecord);

                if (_nameInputPanel != null)
                {
                    _nameInputPanel.SetActive(false);
                }

                if (_rankingPanelUI != null)
                {
                    _rankingPanelUI.ShowMode(_currentResult.Mode);
                }
            }
            else if (_registerScoreButton != null)
            {
                _registerScoreButton.interactable = true;
            }
        }
        catch (OperationCanceledException)
        {
            // シーン遷移時のキャンセルは無視する
        }
        finally
        {
            _isRegistering = false;
        }
    }

    private void AnimateFinalScore(int finalScore)
    {
        if (_scoreText == null)
        {
            return;
        }

        _scoreCountTween?.Kill();

        if (_scoreCountUpDuration <= 0.01f || finalScore <= 0)
        {
            _scoreText.text = $"{finalScore:N0}";
            return;
        }

        int displayValue = 0;
        _scoreText.text = "0";
        _scoreCountTween = DOTween.To(
                () => displayValue,
                value =>
                {
                    displayValue = value;
                    _scoreText.text = $"{displayValue:N0}";
                },
                finalScore,
                _scoreCountUpDuration)
            .SetEase(Ease.OutCubic)
            .SetLink(gameObject);
    }

    private void PlaySe(SeType seType)
    {
        if (_audioManagerRef.TryGet(out IAudioManager audioManager))
        {
            audioManager.PlaySe(seType);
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
