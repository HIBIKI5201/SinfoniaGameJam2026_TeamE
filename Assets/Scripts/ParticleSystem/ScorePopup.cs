using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class ScorePopup : MonoBehaviour
{
    [SerializeField] private Text _text;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private float _riseDistance = 1.2f;
    [SerializeField] private float _duration = 0.9f;

    private Sequence _sequence;

    private void Awake()
    {
        if (_text == null) _text = GetComponentInChildren<Text>(true);
        if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
        // Prefab未作成でも動くように、Textが無ければ見た目を自動で作る
        if (_text == null) BuildDefaultVisual();
    }

    private void BuildDefaultVisual()
    {
        var canvasObject = new GameObject("PopupCanvas");
        canvasObject.transform.SetParent(transform, false);
        canvasObject.transform.localScale = Vector3.one * 0.01f;
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(300f, 100f);

        var textObject = new GameObject("PopupText");
        textObject.transform.SetParent(canvasObject.transform, false);
        var textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        _text = textObject.AddComponent<Text>();
        _text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _text.fontSize = 48;
        _text.fontStyle = FontStyle.Bold;
        _text.alignment = TextAnchor.MiddleCenter;
        _text.horizontalOverflow = HorizontalWrapMode.Overflow;
        _text.verticalOverflow = VerticalWrapMode.Overflow;

        if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    /// <summary>ポップアップを再生する。完了後に releaseCallback でプールへ返る。</summary>
    public void Play(string message, Color color, Action<ScorePopup> releaseCallback)
    {
        KillSequence();

        if (_text != null)
        {
            _text.text = message;
            _text.color = color;
        }
        if (_canvasGroup != null) _canvasGroup.alpha = 1f;

        // カメラの方を向く（ワールド空間のCanvas用）
        var cam = Camera.main;
        if (cam != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }

        var startScale = transform.localScale;
        _sequence = DOTween.Sequence();
        _sequence.Join(transform.DOMoveY(transform.position.y + _riseDistance, _duration).SetEase(Ease.OutCubic));
        _sequence.Join(transform.DOPunchScale(startScale * 0.35f, 0.3f, 6, 0.6f));
        if (_canvasGroup != null)
        {
            _sequence.Join(_canvasGroup.DOFade(0f, _duration * 0.6f).SetDelay(_duration * 0.4f));
        }
        _sequence.SetLink(gameObject);
        _sequence.OnComplete(() =>
        {
            transform.localScale = startScale;
            releaseCallback?.Invoke(this);
        });
    }

    private void OnDisable()
    {
        KillSequence();
    }

    private void KillSequence()
    {
        if (_sequence != null && _sequence.IsActive())
        {
            _sequence.Kill();
        }
        _sequence = null;
        transform.DOKill();
    }
}

