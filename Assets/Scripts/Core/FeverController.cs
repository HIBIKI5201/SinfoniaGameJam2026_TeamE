using System;
using SymphonyFramework.PartituraModule;
using UnityEngine;

/// <summary>
/// フィーバーシステムのゲージ・自動発動・持続時間・速度倍率・FOV 増加量を管理するクラス。
/// Partitura に LifetimeEnum.Scene で登録される。
/// </summary>
public class FeverController : MonoBehaviour, IFeverController
{
    [Header("フィーバー設定")]
    [Tooltip("フィーバーの各種パラメータを定義した ScriptableObject")]
    [SerializeField] private FeverConfig _feverConfig;

    [Header("フォールバック値（FeverConfig 未設定時の安全値）")]
    [Tooltip("DifficultyConfig が取得できない単体テスト時にフィーバーを有効にするか")]
    [SerializeField] private bool _defaultFeverEnabled = true;

    [Tooltip("FeverConfig 未設定時の発動必要配達数")]
    [Min(1)]
    [SerializeField] private int _fallbackRequiredDeliveries = 10;

    [Tooltip("FeverConfig 未設定時の失敗時ゲージ減少量")]
    [Min(0)]
    [SerializeField] private int _fallbackFailureGaugePenalty = 2;

    [Tooltip("FeverConfig 未設定時のフィーバー持続時間（秒）")]
    [Min(1f)]
    [SerializeField] private float _fallbackDuration = 10f;

    [Tooltip("FeverConfig 未設定時のフィーバー中スクロール速度倍率")]
    [Min(1f)]
    [SerializeField] private float _fallbackSpeedMultiplier = 1.5f;

    [Tooltip("FeverConfig 未設定時のフィーバー中カメラ FOV 増加量")]
    [Min(0f)]
    [SerializeField] private float _fallbackFovBonus = 12f;

    private readonly PartituraReference<IGameManager> _gameManagerRef = new();

    private bool _isFeverActive;
    private int _currentGauge;
    private float _remainingFeverTime;

    /// <summary>現在のモードでフィーバーが有効かどうか。</summary>
    public bool IsFeverEnabled
    {
        get
        {
            // 初期化順（Start 順）に依存せず DifficultyConfig の設定を反映する
            if (_gameManagerRef.TryGet(out IGameManager gameManager)
                && gameManager.CurrentDifficulty != null)
            {
                return gameManager.CurrentDifficulty.IsFeverEnabled;
            }

            return _defaultFeverEnabled;
        }
    }

    /// <summary>現在フィーバー中かどうか。</summary>
    public bool IsFeverActive => _isFeverActive;

    /// <summary>現在のフィーバーゲージ値。</summary>
    public int CurrentGauge => _currentGauge;

    /// <summary>フィーバー発動に必要なゲージ値。</summary>
    public int RequiredGauge => Mathf.Max(
        1,
        _feverConfig != null ? _feverConfig.RequiredDeliveries : _fallbackRequiredDeliveries);

    /// <summary>フィーバーゲージの割合（0.0 〜 1.0）。UI 表示用。</summary>
    public float GaugeRatio
    {
        get
        {
            // フィーバー中は残り時間の割合を返すことで、ゲージが減っていく表現にそのまま使える
            if (_isFeverActive)
            {
                float duration = FeverDuration;
                return duration > 0f ? Mathf.Clamp01(_remainingFeverTime / duration) : 0f;
            }

            return Mathf.Clamp01((float)_currentGauge / RequiredGauge);
        }
    }

    /// <summary>フィーバーの残り時間（秒）。非フィーバー時は 0。</summary>
    public float RemainingFeverTime => _remainingFeverTime;

    /// <summary>フィーバーの持続時間（秒）。UI のゲージ演出等に使用する。</summary>
    public float FeverDuration => Mathf.Max(
        0.1f,
        _feverConfig != null ? _feverConfig.Duration : _fallbackDuration);

    /// <summary>現在のスクロール速度倍率（通常時は 1.0）。</summary>
    public float SpeedMultiplier
    {
        get
        {
            if (!_isFeverActive)
            {
                return 1f;
            }

            return _feverConfig != null ? _feverConfig.SpeedMultiplier : _fallbackSpeedMultiplier;
        }
    }

    /// <summary>現在のカメラ FOV 増加量（通常時は 0.0）。</summary>
    public float FovBonus
    {
        get
        {
            if (!_isFeverActive)
            {
                return 0f;
            }

            return _feverConfig != null ? _feverConfig.FovBonus : _fallbackFovBonus;
        }
    }

    /// <summary>フィーバーゲージが変化したときに発火する（現在ゲージ, 必要ゲージ）。</summary>
    public event Action<int, int> OnFeverGaugeChanged;

    /// <summary>フィーバーの開始・終了時に発火する（開始時 true, 終了時 false）。</summary>
    public event Action<bool> OnFeverStateChanged;

    private int FailureGaugePenalty => Mathf.Max(
        0,
        _feverConfig != null ? _feverConfig.FailureGaugePenalty : _fallbackFailureGaugePenalty);

    private void OnEnable()
    {
        Partitura.Register<IFeverController>(this, LifetimeEnum.Scene);
    }

    private void OnDisable()
    {
        Partitura.Unregister<IFeverController>(this);
    }

    private void Start()
    {
        _isFeverActive = false;
        _currentGauge = 0;
        _remainingFeverTime = 0f;

        if (_feverConfig == null)
        {
            Debug.LogWarning(
                $"[{nameof(FeverController)}] FeverConfig が未設定のためフォールバック値で動作します。",
                this);
        }

        OnFeverGaugeChanged?.Invoke(_currentGauge, RequiredGauge);
    }

    private void Update()
    {
        if (!_isFeverActive)
        {
            return;
        }

        // インゲームが終了したらフィーバーも終了して演出・速度倍率を元に戻す
        if (_gameManagerRef.TryGet(out IGameManager gameManager) && !gameManager.IsPlaying)
        {
            EndFever();
            return;
        }

        _remainingFeverTime = Mathf.Max(0f, _remainingFeverTime - Time.deltaTime);

        if (_remainingFeverTime <= 0f)
        {
            EndFever();
        }
    }

    /// <summary>配達成功を通知してゲージを加算する（フィーバー中は加算されない）。</summary>
    public void NotifyDeliverySuccess()
    {
        // フィーバー無効モードやフィーバー発動中はゲージを加算しない
        if (!IsFeverEnabled || _isFeverActive)
        {
            return;
        }

        int required = RequiredGauge;
        _currentGauge = Mathf.Min(required, _currentGauge + 1);
        OnFeverGaugeChanged?.Invoke(_currentGauge, required);

        if (_currentGauge >= required)
        {
            StartFever();
        }
    }

    /// <summary>配達失敗を通知してゲージを減算する（下限 0）。</summary>
    public void NotifyDeliveryFailure()
    {
        if (!IsFeverEnabled || _isFeverActive)
        {
            return;
        }

        int previousGauge = _currentGauge;
        _currentGauge = Mathf.Max(0, _currentGauge - FailureGaugePenalty);

        if (_currentGauge != previousGauge)
        {
            OnFeverGaugeChanged?.Invoke(_currentGauge, RequiredGauge);
        }
    }

    /// <summary>フィーバー状態を開始する。</summary>
    private void StartFever()
    {
        if (_isFeverActive)
        {
            return;
        }

        _isFeverActive = true;
        _remainingFeverTime = FeverDuration;
        OnFeverStateChanged?.Invoke(true);
    }

    /// <summary>フィーバー状態を終了し、ゲージを 0 から再スタートする。</summary>
    private void EndFever()
    {
        if (!_isFeverActive)
        {
            return;
        }

        _isFeverActive = false;
        _remainingFeverTime = 0f;
        _currentGauge = 0;

        OnFeverGaugeChanged?.Invoke(_currentGauge, RequiredGauge);
        OnFeverStateChanged?.Invoke(false);
    }
}
