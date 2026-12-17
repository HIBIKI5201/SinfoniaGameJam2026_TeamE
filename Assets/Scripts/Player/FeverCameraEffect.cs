using DG.Tweening;
using SymphonyFramework.PartituraModule;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// フィーバー状態に応じてカメラ FOV・カメラシェイク・URP Volume・集中線演出を制御するクラス。
/// </summary>
public class FeverCameraEffect : MonoBehaviour
{
    [Header("カメラ・シェイク参照")]
    [Tooltip("FOV を変化させる CinemachineCamera")]
    [SerializeField] private CinemachineCamera _cinemachineCamera;

    [Tooltip("フィーバー突入時にカメラシェイクを発生させる ImpulseSource")]
    [SerializeField] private CinemachineImpulseSource _impulseSource;

    [Header("ポストプロセス・集中線参照（任意）")]
    [Tooltip("フィーバー中のみ有効化する URP Global Volume（weight を 0〜1 で補間）")]
    [SerializeField] private Volume _feverVolume;

    [Tooltip("集中線 UI の CanvasGroup（alpha を 0〜1 で補間）")]
    [SerializeField] private CanvasGroup _speedLinesCanvasGroup;

    [Tooltip("カメラ前方に出すスピード線 ParticleSystem（UI の代わり・併用に使用）")]
    [SerializeField] private ParticleSystem _speedLinesParticle;

    [Header("演出パラメータ")]
    [Tooltip("通常時のカメラ FOV")]
    [SerializeField] private float _normalFov = 60f;

    [Tooltip("IFeverController 未取得時（単体テスト等）に使う FOV 増加量")]
    [SerializeField] private float _fallbackFovBonus = 12f;

    [Tooltip("FOV・Volume・集中線の遷移にかかる時間（秒）")]
    [Min(0.05f)]
    [SerializeField] private float _transitionDuration = 0.35f;

    [Tooltip("FOV 変化のイージング")]
    [SerializeField] private Ease _fovEase = Ease.OutCubic;

    private IFeverController _feverController;
    private bool _isWaitingRegistration;
    private Tween _fovTween;
    private Tween _volumeTween;
    private Tween _speedLinesTween;

    private void Awake()
    {
        if (_cinemachineCamera == null)
        {
            _cinemachineCamera = GetComponent<CinemachineCamera>();
        }

        if (_impulseSource == null)
        {
            _impulseSource = GetComponent<CinemachineImpulseSource>();
        }

        ResetVisualsImmediate();
    }

    private void OnEnable()
    {
        // OnEnable の実行順に依存せず IFeverController の登録を受け取る
        if (Partitura.TryGet(out IFeverController feverController))
        {
            AttachFeverController(feverController);
        }
        else if (!_isWaitingRegistration)
        {
            _isWaitingRegistration = true;
            Partitura.WhenRegistered<IFeverController>(OnFeverControllerRegistered);
        }
    }

    private void OnDisable()
    {
        if (_feverController != null)
        {
            _feverController.OnFeverStateChanged -= HandleFeverStateChanged;
            _feverController = null;
        }

        KillTweens();
    }

    /// <summary>
    /// テスト用：Inspector 右クリックメニューからフィーバー開始演出を再生する。
    /// </summary>
    [ContextMenu("テスト：フィーバー演出 ON")]
    private void TestFeverOn()
    {
        ApplyFeverEffect(true);
    }

    /// <summary>
    /// テスト用：Inspector 右クリックメニューからフィーバー終了演出を再生する。
    /// </summary>
    [ContextMenu("テスト：フィーバー演出 OFF")]
    private void TestFeverOff()
    {
        ApplyFeverEffect(false);
    }

    private void OnFeverControllerRegistered(IFeverController feverController)
    {
        _isWaitingRegistration = false;

        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        AttachFeverController(feverController);
    }

    private void AttachFeverController(IFeverController feverController)
    {
        if (feverController == null)
        {
            return;
        }

        if (_feverController != null)
        {
            _feverController.OnFeverStateChanged -= HandleFeverStateChanged;
        }

        _feverController = feverController;
        _feverController.OnFeverStateChanged += HandleFeverStateChanged;

        // 途中有効化時にも現在のフィーバー状態を反映する
        if (_feverController.IsFeverActive)
        {
            ApplyFeverEffect(true);
        }
    }

    private void HandleFeverStateChanged(bool isFever)
    {
        ApplyFeverEffect(isFever);
    }

    /// <summary>
    /// フィーバー状態に応じたカメラ・ポストプロセス・集中線演出を実行する。
    /// </summary>
    /// <param name="isFever">フィーバー突入時 true、終了時 false。</param>
    public void ApplyFeverEffect(bool isFever)
    {
        if (_cinemachineCamera != null)
        {
            float fovBonus = isFever
                ? (_feverController != null ? _feverController.FovBonus : _fallbackFovBonus)
                : 0f;
            float targetFov = _normalFov + fovBonus;

            _fovTween?.Kill();
            _fovTween = DOTween.To(
                    () => _cinemachineCamera.Lens.FieldOfView,
                    fov => _cinemachineCamera.Lens.FieldOfView = fov,
                    targetFov,
                    _transitionDuration)
                .SetEase(_fovEase)
                .SetLink(gameObject);
        }

        if (isFever && _impulseSource != null)
        {
            _impulseSource.GenerateImpulse();
        }

        if (_feverVolume != null)
        {
            float targetWeight = isFever ? 1f : 0f;

            _volumeTween?.Kill();
            _volumeTween = DOTween.To(
                    () => _feverVolume.weight,
                    weight => _feverVolume.weight = weight,
                    targetWeight,
                    _transitionDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);
        }

        if (_speedLinesCanvasGroup != null)
        {
            float targetAlpha = isFever ? 1f : 0f;

            _speedLinesTween?.Kill();
            _speedLinesTween = _speedLinesCanvasGroup
                .DOFade(targetAlpha, _transitionDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);
        }

        if (_speedLinesParticle != null)
        {
            if (isFever)
            {
                _speedLinesParticle.Play();
            }
            else
            {
                _speedLinesParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    private void ResetVisualsImmediate()
    {
        if (_cinemachineCamera != null)
        {
            _cinemachineCamera.Lens.FieldOfView = _normalFov;
        }

        if (_feverVolume != null)
        {
            _feverVolume.weight = 0f;
        }

        if (_speedLinesCanvasGroup != null)
        {
            _speedLinesCanvasGroup.alpha = 0f;
        }

        if (_speedLinesParticle != null)
        {
            _speedLinesParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void KillTweens()
    {
        _fovTween?.Kill();
        _volumeTween?.Kill();
        _speedLinesTween?.Kill();
        _fovTween = null;
        _volumeTween = null;
        _speedLinesTween = null;
    }
}
