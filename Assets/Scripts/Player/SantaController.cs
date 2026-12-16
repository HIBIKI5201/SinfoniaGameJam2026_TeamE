using SymphonyFramework.PartituraModule;
using UnityEngine;

/// <summary>
/// サンタ（ソリ）の自動直進移動と発射位置・位置リセットを管理するコンポーネント。
/// </summary>
public class SantaController : MonoBehaviour
{
    [Header("移動設定")]
    [Tooltip("IGameManager が未登録の単体テストシーンで使うフォールバック速度")]
    [SerializeField] private float _fallbackForwardSpeed = 12f;

    [Header("見た目・発射位置の参照")]
    [Tooltip("ソリ本体の見た目ルート（上下の浮遊揺れに使用）")]
    [SerializeField] private Transform _visualRoot;

    [Tooltip("プレゼント／睡眠魔法の発射位置")]
    [SerializeField] private Transform _muzzlePoint;

    [Header("浮遊揺れ演出（任意）")]
    [SerializeField] private bool _enableFloatSway = true;
    [SerializeField] private float _floatAmplitude = 0.15f;
    [SerializeField] private float _floatFrequency = 2.5f;

    private IGameManager _gameManager;
    private Vector3 _initialPosition;
    private Vector3 _visualInitialLocalPosition;
    private float _floatElapsedTime;

    /// <summary>プレゼント／睡眠魔法の発射位置。</summary>
    public Transform MuzzlePoint => _muzzlePoint;

    private void Awake()
    {
        // リセット時に元の座標へ戻せるよう初期位置を記憶する
        _initialPosition = transform.position;

        if (_visualRoot != null)
        {
            _visualInitialLocalPosition = _visualRoot.localPosition;
        }
    }

    private void Start()
    {
        // 本番では IGameManager を取得し、単体テスト時は null のままフォールバック速度で動かす
        Partitura.TryGet<IGameManager>(out _gameManager);
    }

    private void Update()
    {
        // IGameManager が存在し、かつプレイ中でない場合は前進を止める
        if (_gameManager != null && !_gameManager.IsPlaying)
        {
            return;
        }

        float currentSpeed = _gameManager != null
            ? _gameManager.CurrentScrollSpeed
            : _fallbackForwardSpeed;

        // 物理衝突でズレないよう Transform ベースで +Z 方向へ直進する
        transform.position += Vector3.forward * (currentSpeed * Time.deltaTime);

        UpdateVisualFloatSway();
    }

    /// <summary>
    /// サンタの位置と見た目の揺れ状態を初期位置にリセットする。
    /// </summary>
    public void ResetPosition()
    {
        transform.position = _initialPosition;
        _floatElapsedTime = 0f;

        if (_visualRoot != null)
        {
            _visualRoot.localPosition = _visualInitialLocalPosition;
        }
    }

    /// <summary>
    /// ソリ本体の見た目を上下に軽く揺らす。
    /// </summary>
    private void UpdateVisualFloatSway()
    {
        if (!_enableFloatSway || _visualRoot == null)
        {
            return;
        }

        _floatElapsedTime += Time.deltaTime;
        float offsetY = Mathf.Sin(_floatElapsedTime * _floatFrequency) * _floatAmplitude;

        Vector3 localPos = _visualInitialLocalPosition;
        localPos.y += offsetY;
        _visualRoot.localPosition = localPos;
    }
}
