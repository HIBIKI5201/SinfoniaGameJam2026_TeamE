using System;
using SymphonyFramework.AttaccaModule;
using SymphonyFramework.PartituraModule;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// シーンを跨いでゲーム全体の流れ（選択モード・結果保持・シーン遷移）を管理するクラス。
/// Partitura に LifetimeEnum.Persistent で登録され、重複生成時は自動で破棄される。
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameFlowManager : MonoBehaviour, IGameFlowManager
{
    [Header("初期設定")]
    [Tooltip("起動直後や未選択時に使用するデフォルトのゲームモード")]
    [SerializeField] private GameMode _defaultMode = GameMode.Easy;

    [Header("シーン名設定")]
    [Tooltip("チュートリアルモードで遷移するシーン名（Build Profiles に登録が必要）")]
    [SerializeField] private string _tutorialSceneName = "TutorialScene";

    private GameMode _selectedMode;
    private GameResultData _lastResult;
    private bool _isTransitioning;

    /// <summary>現在選択されているゲームモード。</summary>
    public GameMode SelectedMode => _selectedMode;

    /// <summary>直前のプレイ結果（未プレイ時は null）。</summary>
    public GameResultData LastResult => _lastResult;

    /// <summary>現在シーン遷移中かどうか（二重遷移防止用）。</summary>
    public bool IsTransitioning => _isTransitioning;

    private void Awake()
    {
        // 既に登録済みの GameFlowManager が存在する場合は、このオブジェクトを自動破棄する
        if (!Partitura.RegisterWithAutoDispose<IGameFlowManager>(this, LifetimeEnum.Persistent))
        {
            return;
        }

        _selectedMode = _defaultMode;
        _lastResult = null;
        _isTransitioning = false;
    }

    private void OnDestroy()
    {
        // 自身が現在登録されているインスタンスの場合のみ登録解除する
        Partitura.Unregister<IGameFlowManager>(this);
    }

    /// <summary>タイトルシーンへ遷移する。</summary>
    public void GoToTitle()
    {
        if (_isTransitioning)
        {
            return;
        }

        _ = LoadSceneAsync(nameof(SceneListEnum.TitleScene));
    }

    /// <summary>指定したモードでインゲーム（またはチュートリアル）シーンを開始する。</summary>
    /// <param name="mode">プレイするゲームモード。</param>
    public void StartGame(GameMode mode)
    {
        if (_isTransitioning)
        {
            return;
        }

        _selectedMode = mode;
        _ = LoadSceneAsync(GetPlaySceneName(_selectedMode));
    }

    /// <summary>直前と同じモードでインゲームシーンをやり直す。</summary>
    public void RetryGame()
    {
        if (_isTransitioning)
        {
            return;
        }

        _ = LoadSceneAsync(GetPlaySceneName(_selectedMode));
    }

    /// <summary>モードに応じたプレイシーン名を返す。</summary>
    private string GetPlaySceneName(GameMode mode)
    {
        if (mode == GameMode.Tutorial && !string.IsNullOrWhiteSpace(_tutorialSceneName))
        {
            return _tutorialSceneName;
        }

        return nameof(SceneListEnum.InGameScene);
    }

    /// <summary>プレイ結果を保存してリザルトシーンへ遷移する。</summary>
    /// <param name="result">今回のプレイ結果。</param>
    public void GoToResult(GameResultData result)
    {
        if (_isTransitioning)
        {
            return;
        }

        _lastResult = result;
        _ = LoadSceneAsync(nameof(SceneListEnum.ResultScene));
    }

    /// <summary>
    /// Attacca を使用して指定シーンへ非同期遷移する。
    /// 同一シーンの再読み込みが必要な場合は SceneManager でリロードする。
    /// </summary>
    /// <param name="sceneName">遷移先のシーン名。</param>
    private async Awaitable LoadSceneAsync(string sceneName)
    {
        _isTransitioning = true;

        try
        {
            // Attacca は既にロード済みのシーンを再ロードしないため、同一シーンのリトライ時は標準ロードを行う
            if (SceneManager.GetActiveScene().name == sceneName && Attacca.IsLoaded(sceneName))
            {
                AsyncOperation reloadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                if (reloadOperation != null)
                {
                    await reloadOperation;
                }
            }
            else
            {
                bool loaded = await Attacca.LoadAsync(
                    sceneName,
                    mode: LoadSceneMode.Single,
                    token: destroyCancellationToken);
                if (!loaded)
                {
                    Debug.LogError($"[{nameof(GameFlowManager)}] シーンのロードに失敗しました: {sceneName}", this);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 再生終了やオブジェクト破棄によるキャンセルは正常系として無視する
        }
        catch (Exception exception)
        {
            Debug.LogError($"[{nameof(GameFlowManager)}] シーン遷移中にエラーが発生しました: {exception.Message}", this);
        }
        finally
        {
            _isTransitioning = false;
        }
    }
}
