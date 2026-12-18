using DG.Tweening;
using SymphonyFramework.PartituraModule;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// インゲーム中の HUD（残り時間・スコア・選択中プレゼント色・フィーバーゲージ）を表示する UI クラス。
/// Partitura 経由で IGameManager / IFeverController のイベントを購読し、DOTween で演出する。
/// </summary>
public class InGameHUD : MonoBehaviour
{
    [Header("基本表示")]
    [Tooltip("残り時間表示テキスト")]
    [SerializeField] private TMP_Text _timeText;

    [Tooltip("現在スコア表示テキスト")]
    [SerializeField] private TMP_Text _scoreText;

    [Tooltip("現在のモード名表示テキスト（任意）")]
    [SerializeField] private TMP_Text _modeText;

    [Header("残り時間の警告設定")]
    [Tooltip("残り時間がこの秒数以下になると警告色に変える")]
    [Min(1)]
    [SerializeField] private int _warningSeconds = 5;

    [SerializeField] private Color _normalTimeColor = Color.white;
    [SerializeField] private Color _warningTimeColor = new Color(1f, 0.3f, 0.3f);

    [Header("選択中プレゼントの色 UI")]
    [Tooltip("現在選択中のプレゼント色を表示するアイコン Image（任意）")]
    [SerializeField] private Image _selectedColorImage;

    [Tooltip("現在選択中の色名や FEVER を表示するテキスト（任意）")]
    [SerializeField] private TMP_Text _selectedColorText;

    [Tooltip("色パレットを並べて表示したい場合のスロット Image 配列（任意・最大3〜6個）")]
    [SerializeField] private Image[] _colorSlotImages;

    [SerializeField] private float _selectedSlotScale = 1.25f;
    [SerializeField] private float _unselectedSlotScale = 0.85f;
    [SerializeField] private float _unselectedSlotAlpha = 0.45f;

    [Header("フィーバーゲージ UI（Image / Slider どちらか片方でも両方でも動作）")]
    [Tooltip("フィーバー無効モード時に非表示にするルートオブジェクト（任意）")]
    [SerializeField] private GameObject _feverRootObject;

    [Tooltip("Image Type = Filled のゲージ画像（任意）")]
    [SerializeField] private Image _feverGaugeFillImage;

    [Tooltip("Slider 形式のゲージ（任意・Min=0, Max=1）")]
    [SerializeField] private Slider _feverGaugeSlider;

    [Tooltip("ゲージ数値や FEVER 表示用テキスト（任意）")]
    [SerializeField] private TMP_Text _feverStatusText;

    [Tooltip("フィーバー中のみ表示するロゴ／バッジ（任意）")]
    [SerializeField] private GameObject _feverActiveBadge;

    [SerializeField] private Color _normalGaugeColor = new Color(1f, 0.78f, 0.15f);
    [SerializeField] private Color _feverGaugeColor = new Color(1f, 0.35f, 0.85f);

    private IGameManager _gameManager;
    private IFeverController _feverController;
    private bool _isWaitingGameManager;
    private bool _isWaitingFeverController;

    private Tween _feverGaugeTween;
    private Tween _scorePunchTween;
    private Tween _timePunchTween;
    private Tween _colorPunchTween;

    private void OnEnable()
    {
        if (Partitura.TryGet(out IGameManager gameManager))
        {
            AttachGameManager(gameManager);
        }
        else if (!_isWaitingGameManager)
        {
            _isWaitingGameManager = true;
            Partitura.WhenRegistered<IGameManager>(OnGameManagerRegistered);
        }

        if (Partitura.TryGet(out IFeverController feverController))
        {
            AttachFeverController(feverController);
        }
        else if (!_isWaitingFeverController)
        {
            _isWaitingFeverController = true;
            Partitura.WhenRegistered<IFeverController>(OnFeverControllerRegistered);
        }
    }

    private void Start()
    {
        // GameManager.Start() 完了後の最新状態で初期表示を同期する
        RefreshAllViews();
    }

    private void OnDisable()
    {
        if (_gameManager != null)
        {
            _gameManager.OnScoreChanged -= HandleScoreChanged;
            _gameManager.OnRemainingTimeChanged -= HandleRemainingTimeChanged;
            _gameManager.OnSelectedColorChanged -= HandleSelectedColorChanged;
            _gameManager = null;
        }

        if (_feverController != null)
        {
            _feverController.OnFeverGaugeChanged -= HandleFeverGaugeChanged;
            _feverController.OnFeverStateChanged -= HandleFeverStateChanged;
            _feverController = null;
        }

        KillTweens();
    }

    private void OnGameManagerRegistered(IGameManager gameManager)
    {
        _isWaitingGameManager = false;
        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        AttachGameManager(gameManager);
    }

    private void OnFeverControllerRegistered(IFeverController feverController)
    {
        _isWaitingFeverController = false;
        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        AttachFeverController(feverController);
    }

    private void AttachGameManager(IGameManager gameManager)
    {
        if (gameManager == null)
        {
            return;
        }

        if (_gameManager != null)
        {
            _gameManager.OnScoreChanged -= HandleScoreChanged;
            _gameManager.OnRemainingTimeChanged -= HandleRemainingTimeChanged;
            _gameManager.OnSelectedColorChanged -= HandleSelectedColorChanged;
        }

        _gameManager = gameManager;
        _gameManager.OnScoreChanged += HandleScoreChanged;
        _gameManager.OnRemainingTimeChanged += HandleRemainingTimeChanged;
        _gameManager.OnSelectedColorChanged += HandleSelectedColorChanged;

        RefreshAllViews();
    }

    private void AttachFeverController(IFeverController feverController)
    {
        if (feverController == null)
        {
            return;
        }

        if (_feverController != null)
        {
            _feverController.OnFeverGaugeChanged -= HandleFeverGaugeChanged;
            _feverController.OnFeverStateChanged -= HandleFeverStateChanged;
        }

        _feverController = feverController;
        _feverController.OnFeverGaugeChanged += HandleFeverGaugeChanged;
        _feverController.OnFeverStateChanged += HandleFeverStateChanged;

        RefreshFeverViewImmediate();
    }

    private void RefreshAllViews()
    {
        if (_gameManager != null)
        {
            if (_modeText != null && _gameManager.CurrentDifficulty != null)
            {
                _modeText.text = _gameManager.CurrentDifficulty.DisplayName;
            }

            UpdateScoreView(_gameManager.CurrentScore, 0);
            UpdateTimeView(Mathf.CeilToInt(_gameManager.RemainingTime), animateWarning: false);
            UpdateColorView(_gameManager.SelectedColor, animate: false);
        }

        RefreshFeverViewImmediate();
    }

    private void HandleScoreChanged(int currentScore, int delta)
    {
        UpdateScoreView(currentScore, delta);
    }

    private void HandleRemainingTimeChanged(float remainingSeconds)
    {
        UpdateTimeView(Mathf.RoundToInt(remainingSeconds), animateWarning: true);
    }

    private void HandleSelectedColorChanged(PresentColor selectedColor)
    {
        UpdateColorView(selectedColor, animate: true);
    }

    private void HandleFeverGaugeChanged(int currentGauge, int requiredGauge)
    {
        if (_feverController != null && _feverController.IsFeverActive)
        {
            return;
        }

        float ratio = requiredGauge > 0 ? Mathf.Clamp01((float)currentGauge / requiredGauge) : 0f;
        AnimateGaugeValue(ratio, 0.2f, Ease.OutQuad);
        UpdateFeverStatusText(currentGauge, requiredGauge, isFever: false);
    }

    private void HandleFeverStateChanged(bool isFever)
    {
        if (_feverActiveBadge != null)
        {
            _feverActiveBadge.SetActive(isFever);
        }

        if (_feverGaugeFillImage != null)
        {
            _feverGaugeFillImage.color = isFever ? _feverGaugeColor : _normalGaugeColor;
        }

        if (isFever)
        {
            // 仕様通り、フィーバー中は Update ポーリングせず DOTween で満タンから 0 へ補間する
            SetGaugeValueImmediate(1f);
            float duration = _feverController != null ? _feverController.FeverDuration : 10f;
            AnimateGaugeValue(0f, duration, Ease.Linear);
            UpdateFeverStatusText(0, 0, isFever: true);
        }
        else
        {
            int current = _feverController != null ? _feverController.CurrentGauge : 0;
            int required = _feverController != null ? _feverController.RequiredGauge : 10;
            SetGaugeValueImmediate(0f);
            UpdateFeverStatusText(current, required, isFever: false);
        }

        if (_gameManager != null)
        {
            UpdateColorView(_gameManager.SelectedColor, animate: true);
        }
    }

    private void RefreshFeverViewImmediate()
    {
        bool isFeverEnabled = _feverController == null || _feverController.IsFeverEnabled;
        if (_feverRootObject != null)
        {
            _feverRootObject.SetActive(isFeverEnabled);
        }

        if (!isFeverEnabled || _feverController == null)
        {
            return;
        }

        bool isFever = _feverController.IsFeverActive;
        if (_feverActiveBadge != null)
        {
            _feverActiveBadge.SetActive(isFever);
        }

        if (_feverGaugeFillImage != null)
        {
            _feverGaugeFillImage.color = isFever ? _feverGaugeColor : _normalGaugeColor;
        }

        SetGaugeValueImmediate(_feverController.GaugeRatio);
        UpdateFeverStatusText(_feverController.CurrentGauge, _feverController.RequiredGauge, isFever);
    }

    private void UpdateScoreView(int score, int delta)
    {
        if (_scoreText == null)
        {
            return;
        }

        _scoreText.text = $"{score:N0}";

        if (delta != 0)
        {
            _scorePunchTween?.Kill();
            _scoreText.transform.localScale = Vector3.one;
            float punchPower = delta > 0 ? 0.2f : 0.12f;
            _scorePunchTween = _scoreText.transform
                .DOPunchScale(Vector3.one * punchPower, 0.22f, 6, 0.6f)
                .SetLink(gameObject);
        }
    }

    private void UpdateTimeView(int seconds, bool animateWarning)
    {
        if (_timeText == null)
        {
            return;
        }

        bool hasLimit = _gameManager == null
            || _gameManager.CurrentDifficulty == null
            || _gameManager.CurrentDifficulty.TimeLimit > 0f;

        if (!hasLimit)
        {
            _timeText.text = "∞";
            _timeText.color = _normalTimeColor;
            return;
        }

        _timeText.text = $"{Mathf.Max(0, seconds)}";
        bool isWarning = seconds > 0 && seconds <= _warningSeconds;
        _timeText.color = isWarning ? _warningTimeColor : _normalTimeColor;

        if (isWarning && animateWarning)
        {
            _timePunchTween?.Kill();
            _timeText.transform.localScale = Vector3.one;
            _timePunchTween = _timeText.transform
                .DOPunchScale(Vector3.one * 0.25f, 0.25f, 4, 0.5f)
                .SetLink(gameObject);
        }
    }

    private void UpdateColorView(PresentColor selectedColor, bool animate)
    {
        bool isFever = _feverController != null && _feverController.IsFeverActive;

        if (_selectedColorImage != null)
        {
            _selectedColorImage.color = isFever
                ? new Color(1f, 0.85f, 0.15f)
                : ToUnityColor(selectedColor);

            if (animate)
            {
                _colorPunchTween?.Kill();
                _selectedColorImage.transform.localScale = Vector3.one;
                _colorPunchTween = _selectedColorImage.transform
                    .DOPunchScale(Vector3.one * 0.25f, 0.18f, 6, 0.5f)
                    .SetLink(gameObject);
            }
        }

        if (_selectedColorText != null)
        {
            _selectedColorText.text = isFever ? "FEVER!" : GetColorLabel(selectedColor);
        }

        UpdateColorSlots(selectedColor, isFever);
    }

    private void UpdateColorSlots(PresentColor selectedColor, bool isFever)
    {
        if (_colorSlotImages == null || _colorSlotImages.Length == 0)
        {
            return;
        }

        PresentColor[] availableColors = _gameManager != null && _gameManager.CurrentDifficulty != null
            ? _gameManager.CurrentDifficulty.AvailableColors
            : null;

        int colorCount = availableColors != null ? availableColors.Length : 0;

        for (int i = 0; i < _colorSlotImages.Length; i++)
        {
            Image slot = _colorSlotImages[i];
            if (slot == null)
            {
                continue;
            }

            bool isVisible = i < colorCount;
            slot.gameObject.SetActive(isVisible);
            if (!isVisible)
            {
                continue;
            }

            PresentColor slotColor = availableColors[i];
            bool isSelected = isFever || slotColor == selectedColor;

            Color c = isFever ? new Color(1f, 0.85f, 0.15f) : ToUnityColor(slotColor);
            c.a = isSelected ? 1f : _unselectedSlotAlpha;
            slot.color = c;

            float targetScale = isSelected ? _selectedSlotScale : _unselectedSlotScale;
            slot.transform.DOKill();
            slot.transform.DOScale(targetScale, 0.15f).SetEase(Ease.OutBack).SetLink(gameObject);
        }
    }

    private void UpdateFeverStatusText(int currentGauge, int requiredGauge, bool isFever)
    {
        if (_feverStatusText == null)
        {
            return;
        }

        _feverStatusText.text = isFever
            ? "FEVER!!"
            : $"FEVER {currentGauge} / {requiredGauge}";
    }

    private void AnimateGaugeValue(float targetValue, float duration, Ease ease)
    {
        _feverGaugeTween?.Kill();
        float current = GetCurrentGaugeValue();

        _feverGaugeTween = DOTween.To(
                () => current,
                value =>
                {
                    current = value;
                    SetGaugeValueImmediate(value);
                },
                Mathf.Clamp01(targetValue),
                duration)
            .SetEase(ease)
            .SetLink(gameObject);
    }

    private float GetCurrentGaugeValue()
    {
        if (_feverGaugeFillImage != null)
        {
            return _feverGaugeFillImage.fillAmount;
        }

        if (_feverGaugeSlider != null)
        {
            return _feverGaugeSlider.value;
        }

        return 0f;
    }

    private void SetGaugeValueImmediate(float value)
    {
        float clamped = Mathf.Clamp01(value);

        if (_feverGaugeFillImage != null)
        {
            _feverGaugeFillImage.fillAmount = clamped;
        }

        if (_feverGaugeSlider != null)
        {
            _feverGaugeSlider.SetValueWithoutNotify(clamped);
        }
    }

    private void KillTweens()
    {
        _feverGaugeTween?.Kill();
        _scorePunchTween?.Kill();
        _timePunchTween?.Kill();
        _colorPunchTween?.Kill();
        _feverGaugeTween = null;
        _scorePunchTween = null;
        _timePunchTween = null;
        _colorPunchTween = null;
    }

    private static Color ToUnityColor(PresentColor color)
    {
        switch (color)
        {
            case PresentColor.Red: return new Color(0.95f, 0.25f, 0.25f);
            case PresentColor.Blue: return new Color(0.25f, 0.55f, 1f);
            case PresentColor.Green: return new Color(0.25f, 0.85f, 0.35f);
            case PresentColor.Yellow: return new Color(1f, 0.88f, 0.2f);
            case PresentColor.Purple: return new Color(0.7f, 0.35f, 0.95f);
            case PresentColor.White: return Color.white;
            default: return Color.white;
        }
    }

    private static string GetColorLabel(PresentColor color)
    {
        switch (color)
        {
            case PresentColor.Red: return "あか";
            case PresentColor.Blue: return "あお";
            case PresentColor.Green: return "みどり";
            case PresentColor.Yellow: return "きいろ";
            case PresentColor.Purple: return "むらさき";
            case PresentColor.White: return "しろ";
            default: return color.ToString();
        }
    }
}
