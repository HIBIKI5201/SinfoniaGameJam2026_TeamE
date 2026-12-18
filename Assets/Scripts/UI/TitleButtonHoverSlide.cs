using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// TitleSceneのボタンに付ける。
// カーソルを合わせると少し右へ動き、押すと左へ吹っ飛ぶ。
// 吹っ飛ぶ演出が終わってから、元のボタンのクリック処理を実行する。
[RequireComponent(typeof(RectTransform))]
public class TitleButtonHoverSlide : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [SerializeField] private float slideDistance = 18f;
    [SerializeField] private float slideDuration = 0.18f;
    [SerializeField] private float flyDistance = 340f;
    private const float FlyDuration = 0.3f;

    private RectTransform rectTransform;
    private Button button;
    private Selectable.Transition originalTransition;
    private Vector2 originalPosition;
    private Vector3 originalRotation;
    private Vector2 pressPosition;
    private Sequence flySequence;
    private bool hasOriginalTransform;
    private bool isFlying;
    private bool isPressed;
    private bool pointerReleased;
    private bool shouldInvokeClick;
    private bool flyFinished;
    private bool buttonLocked;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        button = GetComponent<Button>();
    }

    private void OnDisable()
    {
        flySequence?.Kill();
        rectTransform.DOKill();
        RestoreButton();

        if (hasOriginalTransform)
        {
            rectTransform.anchoredPosition = originalPosition;
            rectTransform.localEulerAngles = originalRotation;
        }

        isFlying = false;
        isPressed = false;
        pointerReleased = false;
        shouldInvokeClick = false;
        flyFinished = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isFlying)
        {
            return;
        }

        CaptureOriginalTransformIfNeeded();
        SlideTo(originalPosition.x + slideDistance);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isFlying || !hasOriginalTransform)
        {
            return;
        }

        SlideTo(originalPosition.x);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isFlying || (button != null && !button.interactable))
        {
            return;
        }

        CaptureOriginalTransformIfNeeded();

        isPressed = true;
        pointerReleased = false;
        shouldInvokeClick = false;
        flyFinished = false;
        pressPosition = eventData.position;

        LockButton();
        StartFlyLeft();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPressed)
        {
            return;
        }

        isPressed = false;
        pointerReleased = true;

        // 押した場所から大きく離して離した場合は、クリック取消として扱う。
        shouldInvokeClick = Vector2.Distance(pressPosition, eventData.position) <= 90f;

        TryFinishFly();
    }

    private void CaptureOriginalTransformIfNeeded()
    {
        if (hasOriginalTransform)
        {
            return;
        }

        originalPosition = rectTransform.anchoredPosition;
        originalRotation = rectTransform.localEulerAngles;
        hasOriginalTransform = true;
    }

    private void SlideTo(float targetX)
    {
        rectTransform.DOKill();
        rectTransform
            .DOAnchorPosX(targetX, slideDuration)
            .SetEase(Ease.OutCubic)
            .SetLink(gameObject);
    }

    private void StartFlyLeft()
    {
        isFlying = true;
        rectTransform.DOKill();
        flySequence?.Kill();

        Vector3 flyRotation = originalRotation + new Vector3(0f, 0f, -10f);

        flySequence = DOTween.Sequence()
            .Append(rectTransform
                .DOAnchorPosX(originalPosition.x - flyDistance, FlyDuration)
                .SetEase(Ease.InBack))
            .Join(rectTransform
                .DOLocalRotate(flyRotation, FlyDuration)
                .SetEase(Ease.InQuad))
            .AppendCallback(() =>
            {
                flyFinished = true;
                TryFinishFly();
            })
            .SetLink(gameObject);
    }

    private void TryFinishFly()
    {
        if (!flyFinished || !pointerReleased)
        {
            return;
        }

        bool invokeClick = shouldInvokeClick;
        pointerReleased = false;
        shouldInvokeClick = false;
        flyFinished = false;

        RestoreButton();

        if (invokeClick && button != null)
        {
            button.onClick.Invoke();
        }

        StartReturn();
    }

    private void StartReturn()
    {
        flySequence?.Kill();

        flySequence = DOTween.Sequence()
            .Append(rectTransform
                .DOAnchorPosX(originalPosition.x, 0.32f)
                .SetEase(Ease.OutBack))
            .Join(rectTransform
                .DOLocalRotate(originalRotation, 0.32f)
                .SetEase(Ease.OutQuad))
            .OnComplete(() => isFlying = false)
            .SetLink(gameObject);
    }

    private void LockButton()
    {
        if (button == null || buttonLocked)
        {
            return;
        }

        originalTransition = button.transition;
        button.transition = Selectable.Transition.None;
        button.interactable = false;
        buttonLocked = true;
    }

    private void RestoreButton()
    {
        if (button == null || !buttonLocked)
        {
            return;
        }

        button.transition = originalTransition;
        button.interactable = true;
        buttonLocked = false;
    }
}
