using UnityEngine;

/// <summary>
/// サンタを斜め上から追従するカメラを制御するコンポーネント。
/// </summary>
public class FollowCameraController : MonoBehaviour
{
    [Header("追従ターゲット")]
    [Tooltip("追従対象のサンタ Transform")]
    [SerializeField] private Transform _target;

    [Header("カメラ位置・角度設定")]
    [Tooltip("ターゲットの Z 座標に対するカメラのオフセット（X・Y は固定基準値）")]
    [SerializeField] private Vector3 _offset = new Vector3(0f, 12f, -10f);

    [Tooltip("見下ろし角度（X軸回転）")]
    [SerializeField] private float _pitchAngle = 30f;

    [Header("カメラ参照（[2-3] の FOV 演出用）")]
    [SerializeField] private Camera _targetCamera;

    /// <summary>制御対象のカメラ。</summary>
    public Camera TargetCamera => _targetCamera;

    private void Awake()
    {
        if (_targetCamera == null)
        {
            _targetCamera = GetComponent<Camera>();
        }
    }

    private void Start()
    {
        UpdateCameraTransform();
    }

    private void LateUpdate()
    {
        UpdateCameraTransform();
    }

    /// <summary>
    /// 追従ターゲットを設定する。
    /// </summary>
    /// <param name="target">追従対象の Transform。</param>
    public void SetTarget(Transform target)
    {
        _target = target;
        UpdateCameraTransform();
    }

    /// <summary>
    /// カメラの位置と角度を最新のターゲット位置に合わせて更新する。
    /// </summary>
    private void UpdateCameraTransform()
    {
        if (_target != null)
        {
            // サンタの Z 移動のみに追従し、横位置・高さは _offset を基準に固定する
            transform.position = new Vector3(
                _offset.x,
                _offset.y,
                _target.position.z + _offset.z);
        }

        transform.rotation = Quaternion.Euler(_pitchAngle, 0f, 0f);
    }
}
