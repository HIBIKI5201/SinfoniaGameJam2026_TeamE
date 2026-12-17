using System;
using System.Text;
using SymphonyFramework.Debugger;
using SymphonyFramework.PartituraModule;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Symphony Framework の Debug HUD へインゲームの進行状態を表示し、
/// 難易度切替やフィーバー確認を素早く行うための開発・バランス調整用クラス。
/// </summary>
public class CoreDebugHUD : MonoBehaviour
{
    [Header("Debug HUD 表示設定")]
    [Tooltip("プレイ開始時に Symphony Debug HUD を自動で開くか（Shift+D+P でも切替可能）")]
    [SerializeField] private bool _showOnStart = true;

    [Header("デバッグショートカット（Editor / Development Build のみ有効）")]
    [Tooltip("F1〜F4: 難易度切替リスタート / F5: フィーバー+1 / F6: リザルト遷移テストを有効にするか")]
    [SerializeField] private bool _enableDebugShortcuts = true;

    private readonly PartituraReference<IGameManager> _gameManagerRef = new();
    private readonly PartituraReference<IFeverController> _feverControllerRef = new();
    private readonly PartituraReference<IGameFlowManager> _gameFlowManagerRef = new();
    private readonly StringBuilder _textBuilder = new(256);

    private Func<string> _hudTextProvider;
    private bool _isRegisteredToHud;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private InputAction _easyAction;
    private InputAction _normalAction;
    private InputAction _hardAction;
    private InputAction _tutorialAction;
    private InputAction _addFeverAction;
    private InputAction _finishGameAction;
#endif

    private void Awake()
    {
        _hudTextProvider = BuildDebugText;
    }

    private void OnEnable()
    {
        RegisterHudText();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (_enableDebugShortcuts)
        {
            SetupDebugShortcuts();
        }
#endif
    }

    private void Start()
    {
        if (_showOnStart)
        {
            TryShowHud();
        }
    }

    private void OnDisable()
    {
        UnregisterHudText();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DisposeDebugShortcuts();
#endif
    }

    /// <summary>
    /// Symphony Debug HUD に表示する文字列を組み立てる。
    /// </summary>
    private string BuildDebugText()
    {
        _textBuilder.Clear();
        _textBuilder.AppendLine("=== Core Debug HUD ===");

        if (_gameManagerRef.TryGet(out IGameManager gameManager))
        {
            DifficultyConfig difficulty = gameManager.CurrentDifficulty;
            string modeName = difficulty != null ? difficulty.DisplayName : "Fallback";
            string playingState = gameManager.IsPlaying ? "Playing" : "Stopped";

            _textBuilder.AppendLine($"Mode : {modeName} ({playingState})");
            _textBuilder.AppendLine($"Score: {gameManager.CurrentScore}");

            if (difficulty != null && difficulty.TimeLimit <= 0f)
            {
                _textBuilder.AppendLine("Time : No Limit");
            }
            else
            {
                _textBuilder.AppendLine($"Time : {gameManager.RemainingTime:0.0}s");
            }

            _textBuilder.AppendLine($"Speed: {gameManager.CurrentScrollSpeed:0.0}");
            _textBuilder.Append("Color: ").Append(gameManager.SelectedColor);

            if (difficulty != null && difficulty.AvailableColors != null && difficulty.AvailableColors.Length > 0)
            {
                _textBuilder.Append(" [");
                for (int i = 0; i < difficulty.AvailableColors.Length; i++)
                {
                    if (i > 0)
                    {
                        _textBuilder.Append(", ");
                    }

                    _textBuilder.Append(difficulty.AvailableColors[i]);
                }

                _textBuilder.Append(']');
            }

            _textBuilder.AppendLine();
        }
        else
        {
            _textBuilder.AppendLine("GameManager: 未登録");
        }

        if (_feverControllerRef.TryGet(out IFeverController feverController))
        {
            if (!feverController.IsFeverEnabled)
            {
                _textBuilder.AppendLine("Fever: Disabled");
            }
            else if (feverController.IsFeverActive)
            {
                _textBuilder.AppendLine(
                    $"Fever: ACTIVE ({feverController.RemainingFeverTime:0.0}s / x{feverController.SpeedMultiplier:0.00})");
            }
            else
            {
                _textBuilder.AppendLine(
                    $"Fever: {feverController.CurrentGauge} / {feverController.RequiredGauge}");
            }
        }
        else
        {
            _textBuilder.AppendLine("FeverController: 未登録");
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (_enableDebugShortcuts)
        {
            _textBuilder.AppendLine("[F1]Easy [F2]Normal [F3]Hard [F4]Tutorial");
            _textBuilder.AppendLine("[F5]Fever+1 [F6]Finish -> Result");
        }
#endif

        return _textBuilder.ToString();
    }

    private void RegisterHudText()
    {
        if (_isRegisteredToHud || _hudTextProvider == null)
        {
            return;
        }

        try
        {
            HUD.AddText(_hudTextProvider);
            _isRegisteredToHud = true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[{nameof(CoreDebugHUD)}] Debug HUD への登録をスキップしました: {exception.Message}", this);
        }
    }

    private void UnregisterHudText()
    {
        if (!_isRegisteredToHud || _hudTextProvider == null)
        {
            return;
        }

        try
        {
            HUD.RemoveText(_hudTextProvider);
        }
        catch (Exception)
        {
            // シーン終了やシャットダウン時の解除例外は無視する
        }
        finally
        {
            _isRegisteredToHud = false;
        }
    }

    private void TryShowHud()
    {
        try
        {
            HUD.Show();
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[{nameof(CoreDebugHUD)}] Debug HUD の表示をスキップしました: {exception.Message}", this);
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void SetupDebugShortcuts()
    {
        _easyAction = CreateKeyAction("DebugStartEasy", "<Keyboard>/f1", OnStartEasyPerformed);
        _normalAction = CreateKeyAction("DebugStartNormal", "<Keyboard>/f2", OnStartNormalPerformed);
        _hardAction = CreateKeyAction("DebugStartHard", "<Keyboard>/f3", OnStartHardPerformed);
        _tutorialAction = CreateKeyAction("DebugStartTutorial", "<Keyboard>/f4", OnStartTutorialPerformed);
        _addFeverAction = CreateKeyAction("DebugAddFever", "<Keyboard>/f5", OnAddFeverPerformed);
        _finishGameAction = CreateKeyAction("DebugFinishGame", "<Keyboard>/f6", OnFinishGamePerformed);
    }

    private void DisposeDebugShortcuts()
    {
        DisposeKeyAction(ref _easyAction, OnStartEasyPerformed);
        DisposeKeyAction(ref _normalAction, OnStartNormalPerformed);
        DisposeKeyAction(ref _hardAction, OnStartHardPerformed);
        DisposeKeyAction(ref _tutorialAction, OnStartTutorialPerformed);
        DisposeKeyAction(ref _addFeverAction, OnAddFeverPerformed);
        DisposeKeyAction(ref _finishGameAction, OnFinishGamePerformed);
    }

    private static InputAction CreateKeyAction(
        string name,
        string binding,
        Action<InputAction.CallbackContext> callback)
    {
        InputAction action = new InputAction(name, InputActionType.Button, binding);
        action.performed += callback;
        action.Enable();
        return action;
    }

    private static void DisposeKeyAction(
        ref InputAction action,
        Action<InputAction.CallbackContext> callback)
    {
        if (action == null)
        {
            return;
        }

        action.performed -= callback;
        action.Disable();
        action.Dispose();
        action = null;
    }

    private void OnStartEasyPerformed(InputAction.CallbackContext _) => RestartWithMode(GameMode.Easy);
    private void OnStartNormalPerformed(InputAction.CallbackContext _) => RestartWithMode(GameMode.Normal);
    private void OnStartHardPerformed(InputAction.CallbackContext _) => RestartWithMode(GameMode.Hard);
    private void OnStartTutorialPerformed(InputAction.CallbackContext _) => RestartWithMode(GameMode.Tutorial);

    private void OnAddFeverPerformed(InputAction.CallbackContext _)
    {
        if (_feverControllerRef.TryGet(out IFeverController feverController))
        {
            feverController.NotifyDeliverySuccess();
        }
    }

    private void OnFinishGamePerformed(InputAction.CallbackContext _)
    {
        if (_gameManagerRef.TryGet(out IGameManager gameManager) && gameManager is GameManager concreteManager)
        {
            concreteManager.CompleteGame();
        }
    }

    private void RestartWithMode(GameMode mode)
    {
        if (_gameFlowManagerRef.TryGet(out IGameFlowManager flowManager))
        {
            flowManager.StartGame(mode);
        }
        else
        {
            Debug.LogWarning($"[{nameof(CoreDebugHUD)}] GameFlowManager が未登録のためモード切替できません。", this);
        }
    }
#endif
}
