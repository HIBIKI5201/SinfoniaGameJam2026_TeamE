using DG.Tweening;
using SymphonyFramework.PartituraModule;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// マウス位置に追従し、ThrowController のホバー対象イベントを購読して
/// ホーミング可能時に色とサイズを変化させる照準（レティクル）UI。
/// 二重 Raycast は行わない。
/// </summary>
public class ReticleUI : MonoBehaviour
{
    [Header("参照（未設定なら自動取得）")]
    [SerializeField] private ThrowController _throwController;
    [SerializeField] private RectTransform _reticleRect;
    [SerializeField] private Image _reticleImage;

    [Header("カーソル設定")]
    [Tooltip("プレイ中に OS の標準マウスカーソルを隠すか")]
    [SerializeField] private bool _hideSystemCursor = false;

    [Header("見た目・DOTween 演出")]
    [SerializeField] private Color _defaultColor = Color.white;
    [SerializeField] private Color _sleepingHouseColor = new Color(0.35f, 1f, 0.45f);
    [SerializeField] private Color _awakeHouseColor = new Color(0.65f, 0.45f, 1f);
    [SerializeField] private Color _feverTargetColor = new Color(1f, 0.85f, 0.15f);

    [SerializeField] private float _defaultScale = 1f;
    [SerializeField] private float _lockOnScale = 1.28f;
    [SerializeField] private float _transitionDuration = 0.12f;

    private readonly PartituraReference<IFeverController> _feverControllerRef = new();
    private Canvas _parentCanvas;
    private IHouseTarget _currentHouse;
    private Tween _scaleTween;
    private Tween _colorTween;

    private void Awake()
    {
        if (_reticleRect == null)
        {
            _reticleRect = transform as RectTransform;
        }

        if (_reticleImage == null)
        {
            _reticleImage = GetComponent<Image>();
        }

        // レティクル画像自体がクリックを邪魔しないようにする
        if (_reticleImage != null)
        {
            _reticleImage.raycastTarget = false;
        }

        _parentCanvas = GetComponentInParent<Canvas>();
    }

    private void OnEnable()
    {
        if (_throwController == null)
        {
            _throwController = FindFirstObjectByType<ThrowController>();
        }

        if (_throwController != null)
        {
            _throwController.OnHoveredHouseChanged += HandleHoveredHouseChanged;
            HandleHoveredHouseChanged(_throwController.HoveredHouse);
        }
        else
        {
            ApplyVisualState(null, immediate: true);
        }

        if (_hideSystemCursor)
        {
            Cursor.visible = false;
        }
    }

    private void OnDisable()
    {
        if (_throwController != null)
        {
            _throwController.OnHoveredHouseChanged -= HandleHoveredHouseChanged;
        }

        if (_hideSystemCursor)
        {
            Cursor.visible = true;
        }

        KillTweens();
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || _reticleRect == null)
        {
            return;
        }

        Vector2 screenPos = mouse.position.ReadValue();
        UpdateReticlePosition(screenPos);

        // 同じ家にカーソルを乗せたまま状態が Awake -> Sleeping や Delivered に変わったときも即反映する
        if (_currentHouse != null)
        {
            ApplyVisualState(_currentHouse, immediate: false);
        }
    }

    private void HandleHoveredHouseChanged(IHouseTarget house)
    {
        _currentHouse = house;
        ApplyVisualState(house, immediate: false);
    }

    private void UpdateReticlePosition(Vector2 screenPos)
    {
        if (_parentCanvas == null || _parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            _reticleRect.position = screenPos;
            return;
        }

        RectTransform canvasRect = _parentCanvas.transform as RectTransform;
        if (canvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPos,
            _parentCanvas.worldCamera,
            out Vector2 localPoint))
        {
            _reticleRect.anchoredPosition = localPoint;
        }
    }

    private void ApplyVisualState(IHouseTarget house, bool immediate)
    {
        bool isFever = _feverControllerRef.TryGet(out IFeverController fever) && fever.IsFeverActive;
        bool isTargetable = IsHouseTargetable(house, isFever);

        Color targetColor = _defaultColor;
        float targetScale = _defaultScale;

        if (isTargetable)
        {
            targetScale = _lockOnScale;
            if (isFever)
            {
                targetColor = _feverTargetColor;
            }
            else if (house.CurrentState == HouseState.Awake)
            {
                targetColor = _awakeHouseColor;
            }
            else
            {
                targetColor = _sleepingHouseColor;
            }
        }

        if (immediate)
        {
            if (_reticleRect != null)
            {
                _reticleRect.localScale = Vector3.one * targetScale;
            }

            if (_reticleImage != null)
            {
                _reticleImage.color = targetColor;
            }

            return;
        }

        if (_reticleRect != null && !Mathf.Approximately(_reticleRect.localScale.x, targetScale))
        {
            _scaleTween?.Kill();
            _scaleTween = _reticleRect
                .DOScale(targetScale, _transitionDuration)
                .SetEase(Ease.OutBack)
                .SetLink(gameObject);
        }

        if (_reticleImage != null && _reticleImage.color != targetColor)
        {
            _colorTween?.Kill();
            _colorTween = _reticleImage
                .DOColor(targetColor, _transitionDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);
        }
    }

    private static bool IsHouseTargetable(IHouseTarget house, bool isFever)
    {
        if (house == null || house.IsPendingDelivery)
        {
            return false;
        }

        if (house.CurrentState == HouseState.Delivered || house.CurrentState == HouseState.Failed)
        {
            return false;
        }

        return isFever
            ? house.CanAcceptAction(ThrowActionType.FeverPresent)
            : house.CanAcceptAction(ThrowActionType.Present) || house.CanAcceptAction(ThrowActionType.SleepMagic);
    }

    private void KillTweens()
    {
        _scaleTween?.Kill();
        _colorTween?.Kill();
        _scaleTween = null;
        _colorTween = null;
    }
}
