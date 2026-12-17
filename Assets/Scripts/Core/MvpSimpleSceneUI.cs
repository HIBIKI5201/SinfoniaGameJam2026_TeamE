using SymphonyFramework.PartituraModule;
using UnityEngine;

/// <summary>
/// UI 担当の本番 UI が統合される前に、Title → InGame → Result の通しプレイと
/// 初回ビルド確認を行うための仮 UI コンポーネント。
/// 本番 UI 導入後はこのコンポーネント（またはアタッチ先のオブジェクト）を削除して差し替える。
/// </summary>
public class MvpSimpleSceneUI : MonoBehaviour
{
    /// <summary>この仮 UI が表示する画面の種類。</summary>
    public enum ScreenKind
    {
        /// <summary>タイトル画面（チーム名・モード選択ボタン）。</summary>
        Title,

        /// <summary>インゲーム HUD（残り時間・スコア・選択色・フィーバーゲージ）。</summary>
        InGameHud,

        /// <summary>リザルト画面（結果表示・リトライ・タイトル戻りボタン）。</summary>
        Result,
    }

    /// <summary>仮 HUD を配置する画面の隅。</summary>
    public enum HudAnchor
    {
        /// <summary>右上（左上の Symphony Debug HUD と重ならない既定位置）。</summary>
        TopRight,

        /// <summary>右下。</summary>
        BottomRight,

        /// <summary>左下。</summary>
        BottomLeft,

        /// <summary>左上。</summary>
        TopLeft,
    }

    [Header("表示する画面の種類")]
    [Tooltip("配置するシーンに合わせて Title / InGameHud / Result を選択する")]
    [SerializeField] private ScreenKind _screenKind = ScreenKind.Title;

    [Header("インゲーム仮 HUD の位置（InGameHud 選択時のみ使用）")]
    [Tooltip("Symphony Debug HUD（左上）と重ならないよう既定は右上")]
    [SerializeField] private HudAnchor _hudAnchor = HudAnchor.TopRight;

    [Header("タイトル表示設定（Title 選択時のみ使用）")]
    [Tooltip("仮タイトル表示名")]
    [SerializeField] private string _gameTitle = "クリスマスの一夜（仮）";

    [Tooltip("タイトル画面に必須表示するチーム名")]
    [SerializeField] private string _teamName = "TeamE";

    private readonly PartituraReference<IGameFlowManager> _gameFlowManagerRef = new();
    private readonly PartituraReference<IGameManager> _gameManagerRef = new();
    private readonly PartituraReference<IFeverController> _feverControllerRef = new();

    private GUIStyle _titleStyle;
    private GUIStyle _headerStyle;
    private GUIStyle _bodyStyle;
    private GUIStyle _buttonStyle;

    private void OnGUI()
    {
        EnsureStyles();

        switch (_screenKind)
        {
            case ScreenKind.Title:
                DrawTitleUi();
                break;

            case ScreenKind.InGameHud:
                DrawInGameHud();
                break;

            case ScreenKind.Result:
                DrawResultUi();
                break;
        }
    }

    private void EnsureStyles()
    {
        if (_titleStyle != null)
        {
            return;
        }

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 36,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
        };
        _titleStyle.normal.textColor = Color.white;

        _headerStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
        };
        _headerStyle.normal.textColor = Color.white;

        _bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            richText = true,
        };
        _bodyStyle.normal.textColor = Color.white;

        _buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
        };
    }

    private void DrawTitleUi()
    {
        float panelWidth = 460f;
        float panelHeight = 430f;
        Rect panelRect = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight);

        GUI.Box(panelRect, string.Empty);

        GUILayout.BeginArea(new Rect(panelRect.x + 24f, panelRect.y + 20f, panelWidth - 48f, panelHeight - 40f));
        GUILayout.Label(_gameTitle, _titleStyle, GUILayout.Height(56f));
        GUILayout.Label($"制作：{_teamName}（MVP 仮タイトル）", _headerStyle, GUILayout.Height(36f));
        GUILayout.Space(16f);

        bool hasFlowManager = _gameFlowManagerRef.TryGet(out IGameFlowManager flowManager);
        if (!hasFlowManager)
        {
            GUILayout.Label("<color=#FF6666>GameFlowManager がシーンに配置されていません。</color>", _bodyStyle);
        }

        GUI.enabled = hasFlowManager && !flowManager.IsTransitioning;

        if (GUILayout.Button("Easy（1色・60秒）", _buttonStyle, GUILayout.Height(48f)))
        {
            flowManager.StartGame(GameMode.Easy);
        }

        GUILayout.Space(8f);
        if (GUILayout.Button("Normal（2色・60秒）", _buttonStyle, GUILayout.Height(48f)))
        {
            flowManager.StartGame(GameMode.Normal);
        }

        GUILayout.Space(8f);
        if (GUILayout.Button("Hard（3色・60秒）", _buttonStyle, GUILayout.Height(48f)))
        {
            flowManager.StartGame(GameMode.Hard);
        }

        GUILayout.Space(8f);
        if (GUILayout.Button("Tutorial（制限時間なし）", _buttonStyle, GUILayout.Height(48f)))
        {
            flowManager.StartGame(GameMode.Tutorial);
        }

        GUI.enabled = true;
        GUILayout.EndArea();
    }

    private void DrawInGameHud()
    {
        float panelWidth = 370f;
        float panelHeight = 195f;
        float margin = 16f;

        float x = (_hudAnchor == HudAnchor.TopRight || _hudAnchor == HudAnchor.BottomRight)
            ? Screen.width - panelWidth - margin
            : margin;
        float y = (_hudAnchor == HudAnchor.BottomLeft || _hudAnchor == HudAnchor.BottomRight)
            ? Screen.height - panelHeight - margin
            : margin;

        Rect panelRect = new Rect(x, y, panelWidth, panelHeight);
        GUI.Box(panelRect, string.Empty);

        GUILayout.BeginArea(new Rect(panelRect.x + 14f, panelRect.y + 10f, panelRect.width - 28f, panelRect.height - 20f));

        if (_gameManagerRef.TryGet(out IGameManager gameManager))
        {
            string modeName = gameManager.CurrentDifficulty != null
                ? gameManager.CurrentDifficulty.DisplayName
                : "Default";

            string timeText = gameManager.CurrentDifficulty != null && gameManager.CurrentDifficulty.TimeLimit <= 0f
                ? "無制限"
                : $"{Mathf.CeilToInt(gameManager.RemainingTime)} 秒";

            GUILayout.Label($"モード: <b>{modeName}</b>   残り時間: <b>{timeText}</b>", _bodyStyle);
            GUILayout.Label($"スコア: <b>{gameManager.CurrentScore}</b>", _bodyStyle);

            bool isFever = _feverControllerRef.TryGet(out IFeverController feverController)
                && feverController.IsFeverActive;

            if (isFever)
            {
                GUILayout.Label("プレゼント: <color=#FFD700><b>★ FEVER SPECIAL ★</b></color>", _bodyStyle);
            }
            else
            {
                string colorHex = GetColorHex(gameManager.SelectedColor);
                GUILayout.Label(
                    $"選択中の色: <color={colorHex}><b>■ {gameManager.SelectedColor}</b></color>",
                    _bodyStyle);
            }

            if (feverController != null)
            {
                if (!feverController.IsFeverEnabled)
                {
                    GUILayout.Label("フィーバー: なし", _bodyStyle);
                }
                else if (feverController.IsFeverActive)
                {
                    GUILayout.Label(
                        $"<color=#FFD700><b>FEVER 発動中！ 残り {feverController.RemainingFeverTime:0.0} 秒</b></color>",
                        _bodyStyle);
                }
                else
                {
                    GUILayout.Label(
                        $"フィーバーゲージ: {feverController.CurrentGauge} / {feverController.RequiredGauge}",
                        _bodyStyle);
                }
            }

            GUILayout.Space(6f);
            GUILayout.Label("操作: 左=プレゼント / 右=睡眠魔法 / ホイール=色切替", _bodyStyle);
        }
        else
        {
            GUILayout.Label("<color=#FF6666>GameManager が見つかりません</color>", _bodyStyle);
        }

        GUILayout.EndArea();
    }

    private void DrawResultUi()
    {
        float panelWidth = 460f;
        float panelHeight = 360f;
        Rect panelRect = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight);

        GUI.Box(panelRect, string.Empty);

        GUILayout.BeginArea(new Rect(panelRect.x + 24f, panelRect.y + 20f, panelWidth - 48f, panelHeight - 40f));
        GUILayout.Label("リザルト（MVP 仮画面）", _titleStyle, GUILayout.Height(52f));
        GUILayout.Space(8f);

        bool hasFlowManager = _gameFlowManagerRef.TryGet(out IGameFlowManager flowManager);
        if (hasFlowManager && flowManager.LastResult != null)
        {
            GameResultData result = flowManager.LastResult;
            GUILayout.Label($"モード: <b>{result.Mode}</b>", _bodyStyle);
            GUILayout.Label($"最終スコア: <b>{result.FinalScore}</b>", _bodyStyle);
            GUILayout.Label($"配達成功: <b>{result.SuccessCount}</b> 件 / 失敗: <b>{result.FailureCount}</b> 件", _bodyStyle);
        }
        else
        {
            GUILayout.Label("結果データがありません（TitleScene から開始してください）。", _bodyStyle);
        }

        GUILayout.Space(20f);
        GUI.enabled = hasFlowManager && !flowManager.IsTransitioning;

        if (GUILayout.Button("リトライ（同じモードでもう一度）", _buttonStyle, GUILayout.Height(48f)))
        {
            flowManager.RetryGame();
        }

        GUILayout.Space(10f);
        if (GUILayout.Button("タイトルへ戻る", _buttonStyle, GUILayout.Height(48f)))
        {
            flowManager.GoToTitle();
        }

        GUI.enabled = true;
        GUILayout.EndArea();
    }

    private static string GetColorHex(PresentColor color)
    {
        switch (color)
        {
            case PresentColor.Red: return "#FF5555";
            case PresentColor.Blue: return "#55AAFF";
            case PresentColor.Green: return "#55EE66";
            case PresentColor.Yellow: return "#FFEE44";
            case PresentColor.Purple: return "#CC77FF";
            case PresentColor.White: return "#FFFFFF";
            default: return "#FFFFFF";
        }
    }
}
