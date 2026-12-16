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

    [Header("発射位置の参照")]
    [Tooltip("プレゼント／睡眠魔法の発射位置")]
    [SerializeField] private Transform _muzzlePoint;

    private readonly PartituraReference<IGameManager> _gameManagerRef = new PartituraReference<IGameManager>();
    private Vector3 _initialPosition;

    /// <summary>プレゼント／睡眠魔法の発射位置。</summary>
    public Transform MuzzlePoint => _muzzlePoint;

    private void Awake()
    {
        // リセット時に元の座標へ戻せるよう初期位置を記憶する
        _initialPosition = transform.position;
    }

    private void Update()
    {
        bool hasGameManager = _gameManagerRef.TryGet(out IGameManager gameManager);

        // IGameManager が存在し、かつプレイ中でない場合は前進を止める
        if (hasGameManager && !gameManager.IsPlaying)
        {
            return;
        }

        float currentSpeed = hasGameManager
            ? gameManager.CurrentScrollSpeed
            : _fallbackForwardSpeed;

        // 物理衝突でズレないよう Transform ベースで +Z 方向へ直進する
        transform.position += Vector3.forward * (currentSpeed * Time.deltaTime);
    }

    /// <summary>
    /// サンタの位置を初期位置にリセットする。
    /// </summary>
    public void ResetPosition()
    {
        transform.position = _initialPosition;
    }
}
