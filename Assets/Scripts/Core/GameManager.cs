using System;
using System.Collections.Generic;
using SymphonyFramework.PartituraModule;
using UnityEngine;

/// <summary>
/// インゲーム中の進行（スコア・残り時間・選択色・スクロール速度・配達判定・終了処理）を管理するクラス。
/// Partitura に LifetimeEnum.Scene で登録される。
/// </summary>
[DefaultExecutionOrder(-50)]
public class GameManager : MonoBehaviour, IGameManager
{
    [Header("難易度設定")]
    [Tooltip("各ゲームモードに対応する DifficultyConfig の一覧")]
    [SerializeField] private DifficultyConfig[] _difficultyConfigs;

    [Tooltip("該当モードの設定が見つからない場合や単体テスト時に使用する予備の DifficultyConfig")]
    [SerializeField] private DifficultyConfig _fallbackDifficulty;

    [Tooltip("InGameScene を直接起動したとき（GameFlowManager 未登録時）に使うデフォルトモード")]
    [SerializeField] private GameMode _defaultDebugMode = GameMode.Easy;

    [Header("フォールバック値（DifficultyConfig 未設定時の安全値）")]
    [Tooltip("DifficultyConfig が未設定のときに使用する基本スクロール速度")]
    [Min(0f)]
    [SerializeField] private float _fallbackScrollSpeed = 10f;

    [Tooltip("DifficultyConfig が未設定のときに使用する制限時間（秒）")]
    [Min(0f)]
    [SerializeField] private float _fallbackTimeLimit = 60f;

    [Header("終了時の遷移設定")]
    [Tooltip("プレイ終了時に自動でリザルトシーンへ遷移するか")]
    [SerializeField] private bool _autoGoToResultOnFinish = true;

    [Tooltip("プレイ終了からリザルトシーンへ遷移するまでの待機時間（秒）")]
    [Min(0f)]
    [SerializeField] private float _resultTransitionDelay = 0f;

    private readonly PartituraReference<IFeverController> _feverControllerRef = new();
    private readonly PartituraReference<IGameFlowManager> _gameFlowManagerRef = new();
    private readonly Dictionary<GameMode, DifficultyConfig> _difficultyConfigMap = new();

    private GameMode _currentMode;
    private DifficultyConfig _currentDifficulty;
    private int _currentScore;
    private int _successCount;
    private int _failureCount;
    private float _remainingTime;
    private int _lastNotifiedRemainingSeconds = -1;
    private bool _hasTimeLimit;
    private PresentColor _selectedColor = PresentColor.Red;
    private int _selectedColorIndex;
    private bool _isPlaying;

    /// <summary>現在プレイ中の難易度設定。</summary>
    public DifficultyConfig CurrentDifficulty => _currentDifficulty;

    /// <summary>現在のスコア（下限 0）。</summary>
    public int CurrentScore => _currentScore;

    /// <summary>残り時間（秒）。制限時間なしのモードでは 0。</summary>
    public float RemainingTime => _remainingTime;

    /// <summary>現在選択中のプレゼント色。</summary>
    public PresentColor SelectedColor => _selectedColor;

    /// <summary>フィーバー倍率を反映した現在のスクロール速度。</summary>
    public float CurrentScrollSpeed
    {
        get
        {
            if (!_isPlaying)
            {
                return 0f;
            }

            float baseSpeed = _currentDifficulty != null
                ? _currentDifficulty.BaseScrollSpeed
                : _fallbackScrollSpeed;

            float speedMultiplier = _feverControllerRef.TryGet(out IFeverController feverController)
                ? feverController.SpeedMultiplier
                : 1f;

            return baseSpeed * speedMultiplier;
        }
    }

    /// <summary>現在インゲームプレイ中かどうか。</summary>
    public bool IsPlaying => _isPlaying;

    /// <summary>スコア変化時に発火する（現在スコア, 今回の増減量）。</summary>
    public event Action<int, int> OnScoreChanged;

    /// <summary>残り時間が更新されたときに発火する（残り秒数）。</summary>
    public event Action<float> OnRemainingTimeChanged;

    /// <summary>選択中のプレゼント色が変わったときに発火する（変更後の色）。</summary>
    public event Action<PresentColor> OnSelectedColorChanged;

    /// <summary>配達の成否が確定したときに発火する（成功なら true, スコア増減量）。</summary>
    public event Action<bool, int> OnDeliveryResult;

    /// <summary>プレイ終了時に発火する（今回のプレイ結果）。</summary>
    public event Action<GameResultData> OnGameFinished;

    private void Awake()
    {
        BuildDifficultyConfigMap();
    }

    private void OnEnable()
    {
        Partitura.Register<IGameManager>(this, LifetimeEnum.Scene);
    }

    private void OnDisable()
    {
        Partitura.Unregister<IGameManager>(this);
    }

    private void Start()
    {
        InitializeGame();
    }

    private void Update()
    {
        if (!_isPlaying || !_hasTimeLimit)
        {
            return;
        }

        _remainingTime = Mathf.Max(0f, _remainingTime - Time.deltaTime);

        // 表示秒数が変化したときだけ通知し、UIの毎フレーム更新やSE重複を防ぐ
        int displaySeconds = Mathf.CeilToInt(_remainingTime);
        if (displaySeconds != _lastNotifiedRemainingSeconds)
        {
            _lastNotifiedRemainingSeconds = displaySeconds;
            OnRemainingTimeChanged?.Invoke(displaySeconds);
        }

        if (_remainingTime <= 0f)
        {
            FinishGame(isCleared: true);
        }
    }

    /// <summary>
    /// 選択中のプレゼント色を循環切り替えする。
    /// 有効色が 1 色以下の場合やフィーバー中は無効。
    /// </summary>
    /// <param name="direction">正の値で次へ、負の値で前へ切り替える。</param>
    public void CycleSelectedColor(int direction)
    {
        if (!_isPlaying || direction == 0)
        {
            return;
        }

        // フィーバー中は全統合スペシャルプレゼントのため色切り替えを無効にする
        if (_feverControllerRef.TryGet(out IFeverController feverController) && feverController.IsFeverActive)
        {
            return;
        }

        PresentColor[] availableColors = _currentDifficulty != null
            ? _currentDifficulty.AvailableColors
            : null;

        // 有効色が 1 色以下の場合は切り替えを行わずイベントも発火しない（SE も鳴らない）
        if (availableColors == null || availableColors.Length <= 1)
        {
            return;
        }

        int step = direction > 0 ? 1 : -1;
        _selectedColorIndex = (_selectedColorIndex + step + availableColors.Length) % availableColors.Length;
        _selectedColor = availableColors[_selectedColorIndex];

        OnSelectedColorChanged?.Invoke(_selectedColor);
    }

    /// <summary>配達成功を報告する（家側から呼び出す）。</summary>
    /// <param name="score">加算するスコア（正の値）。</param>
    public void ReportDeliverySuccess(int score)
    {
        if (!_isPlaying)
        {
            return;
        }

        int addScore = Mathf.Max(0, score);
        _currentScore += addScore;
        _successCount++;

        OnScoreChanged?.Invoke(_currentScore, addScore);
        OnDeliveryResult?.Invoke(true, addScore);

        if (_feverControllerRef.TryGet(out IFeverController feverController))
        {
            feverController.NotifyDeliverySuccess();
        }
    }

    /// <summary>配達失敗を報告する（家側から呼び出す）。</summary>
    /// <param name="penalty">減算するスコア（正の値）。</param>
    public void ReportDeliveryFailure(int penalty)
    {
        if (!_isPlaying)
        {
            return;
        }

        int penaltyValue = Mathf.Max(0, penalty);
        int previousScore = _currentScore;
        _currentScore = Mathf.Max(0, _currentScore - penaltyValue);
        int actualDelta = _currentScore - previousScore;
        _failureCount++;

        OnScoreChanged?.Invoke(_currentScore, actualDelta);
        OnDeliveryResult?.Invoke(false, actualDelta);

        if (_feverControllerRef.TryGet(out IFeverController feverController))
        {
            feverController.NotifyDeliveryFailure();
        }

        // エンドレスモードなど 1 ミス即終了のルールならここでゲームオーバーにする
        if (_currentDifficulty != null && _currentDifficulty.IsMissInstantGameOver)
        {
            FinishGame(isCleared: false);
        }
    }

    /// <summary>空振りや取り逃がし等のミスを報告する（エンドレスモードの即終了判定等に使用）。</summary>
    public void ReportMiss()
    {
        if (!_isPlaying)
        {
            return;
        }

        // 通常モードでは空振り・取り逃がしに対するペナルティはなし
        if (_currentDifficulty != null && _currentDifficulty.IsMissInstantGameOver)
        {
            _failureCount++;
            FinishGame(isCleared: false);
        }
    }

    /// <summary>
    /// チュートリアル完了など、外部からプレイを正常終了させるときに呼び出す。
    /// </summary>
    public void CompleteGame()
    {
        FinishGame(isCleared: true);
    }

    /// <summary>
    /// モードと難易度設定を読み込み、インゲームの状態を初期化して開始する。
    /// </summary>
    private void InitializeGame()
    {
        // GameFlowManager が未登録（InGameScene 直接起動時）はデフォルトモードで開始する
        _currentMode = _gameFlowManagerRef.TryGet(out IGameFlowManager flowManager)
            ? flowManager.SelectedMode
            : _defaultDebugMode;

        _currentDifficulty = FindDifficultyConfig(_currentMode);
        if (_currentDifficulty == null)
        {
            Debug.LogWarning(
                $"[{nameof(GameManager)}] モード {_currentMode} の DifficultyConfig が未設定のためフォールバック値で動作します。",
                this);
        }

        _currentScore = 0;
        _successCount = 0;
        _failureCount = 0;

        float timeLimit = _currentDifficulty != null
            ? _currentDifficulty.TimeLimit
            : _fallbackTimeLimit;
        _hasTimeLimit = timeLimit > 0f;
        _remainingTime = _hasTimeLimit ? timeLimit : 0f;
        _lastNotifiedRemainingSeconds = Mathf.CeilToInt(_remainingTime);

        _selectedColorIndex = 0;
        if (_currentDifficulty != null
            && _currentDifficulty.AvailableColors != null
            && _currentDifficulty.AvailableColors.Length > 0)
        {
            _selectedColor = _currentDifficulty.AvailableColors[0];
        }
        else
        {
            _selectedColor = PresentColor.Red;
        }

        _isPlaying = true;

        // UI 等が初期表示を同期できるよう開始時の状態を通知する
        OnScoreChanged?.Invoke(_currentScore, 0);
        OnRemainingTimeChanged?.Invoke(_lastNotifiedRemainingSeconds);
        OnSelectedColorChanged?.Invoke(_selectedColor);
    }

    /// <summary>
    /// Inspector に設定された DifficultyConfig 配列から検索用 Dictionary を構築する。
    /// </summary>
    private void BuildDifficultyConfigMap()
    {
        _difficultyConfigMap.Clear();

        if (_difficultyConfigs == null)
        {
            return;
        }

        foreach (DifficultyConfig config in _difficultyConfigs)
        {
            if (config != null)
            {
                _difficultyConfigMap[config.GameMode] = config;
            }
        }
    }

    /// <summary>
    /// 指定したゲームモードに対応する DifficultyConfig を取得する。
    /// 見つからない場合はフォールバック設定を返す。
    /// </summary>
    /// <param name="mode">検索するゲームモード。</param>
    /// <returns>一致した DifficultyConfig（見つからない場合は _fallbackDifficulty）。</returns>
    private DifficultyConfig FindDifficultyConfig(GameMode mode)
    {
        return _difficultyConfigMap.TryGetValue(mode, out DifficultyConfig config)
            ? config
            : _fallbackDifficulty;
    }

    /// <summary>
    /// プレイを終了し、結果通知とリザルトシーンへの遷移を行う。
    /// </summary>
    /// <param name="isCleared">完走・クリアしたかどうか。</param>
    private void FinishGame(bool isCleared)
    {
        if (!_isPlaying)
        {
            return;
        }

        _isPlaying = false;

        GameResultData result = new GameResultData(
            _currentMode,
            _currentScore,
            _successCount,
            _failureCount,
            isCleared);

        OnGameFinished?.Invoke(result);

        if (!_autoGoToResultOnFinish)
        {
            return;
        }

        if (_resultTransitionDelay > 0f)
        {
            _ = TransitionToResultAfterDelayAsync(result);
        }
        else
        {
            TransitionToResult(result);
        }
    }

    /// <summary>
    /// Unity 6 標準 Awaitable を使って指定秒数待機してからリザルトシーンへ遷移する。
    /// </summary>
    /// <param name="result">リザルトシーンへ渡すプレイ結果。</param>
    private async Awaitable TransitionToResultAfterDelayAsync(GameResultData result)
    {
        try
        {
            await Awaitable.WaitForSecondsAsync(_resultTransitionDelay, destroyCancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (!isActiveAndEnabled)
        {
            return;
        }

        TransitionToResult(result);
    }

    /// <summary>
    /// GameFlowManager を通じてリザルトシーンへ遷移する。
    /// </summary>
    /// <param name="result">リザルトシーンへ渡すプレイ結果。</param>
    private void TransitionToResult(GameResultData result)
    {
        if (_gameFlowManagerRef.TryGet(out IGameFlowManager flowManager))
        {
            flowManager.GoToResult(result);
        }
    }
}
