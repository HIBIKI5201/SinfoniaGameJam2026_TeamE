using UnityEngine;
using UnityEngine.UI;

/// <summary>チュートリアルの操作ガイド表示。未設定でも画面上部に自動生成する。</summary>
public class TutorialGuideUI : MonoBehaviour
{
    [SerializeField] private Text _guideText;
    [SerializeField] private Font _font;
    [SerializeField] private Color _textColor = Color.white;
    [SerializeField] private int _fontSize = 42;
    [SerializeField] private float _verticalPosition = 0.87f; // 0=下, 1=上
    private CanvasGroup _canvasGroup;

    private void Awake()
    {
        if (_guideText == null) CreateDefaultUi();
        _canvasGroup = GetComponent<CanvasGroup>();
        if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Show(string message)
    {
        if (_guideText != null) _guideText.text = message;
        if (_canvasGroup != null) _canvasGroup.alpha = 1f;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (_canvasGroup != null) _canvasGroup.alpha = 0f;
    }

    private void CreateDefaultUi()
    {
        var canvasObject = new GameObject("TutorialGuideCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();

        var textObject = new GameObject("GuideText");
        textObject.transform.SetParent(canvasObject.transform, false);
        var rect = textObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.1f, _verticalPosition - 0.09f);
        rect.anchorMax = new Vector2(0.9f, _verticalPosition + 0.09f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        _guideText = textObject.AddComponent<Text>();
        _guideText.font = _font != null ? _font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _guideText.fontSize = _fontSize;
        _guideText.fontStyle = FontStyle.Bold;
        _guideText.alignment = TextAnchor.MiddleCenter;
        _guideText.color = _textColor;
        var shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2f, -2f);
    }
}
