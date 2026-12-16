using System;
using SymphonyFramework.PartituraModule;
using UnityEngine;
using UnityEngine.InputSystem;

// [1-4] マウス照準(Raycast)・煙突ホーミング投擲&ホイール色切替
// 配置: Assets/Scripts/Combat/ThrowController.cs (namespaceなし)
//
// 操作: 左クリック=プレゼント / 右クリック=眠りの魔法 / ホイール=色変更
// (企画書3ページ目で確認済み。初期メモの左右とは逆なので注意)
//
// 前提としている既存API(実物と名前が違う場合はここを直す):
//   Partitura.TryGet<IGameManager>(out var gm) / Partitura.TryGet<IFeverController>(out var fc)
//   IGameManager: bool IsPlaying / PresentColor SelectedColor /
//                 void CycleSelectedColor(int direction) / void ReportMiss()
//   IFeverController: bool IsFeverActive
//   IHouseTarget: bool CanAcceptAction(ThrowActionType) / void ReserveDelivery() /
//                 Transform ChimneyPoint / void ReceiveProjectile(ThrowActionType, PresentColor)
public class ThrowController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Camera _targetCamera;      // 空ならCamera.mainを使う
    [SerializeField] private Transform _throwOrigin;    // 空ならこのオブジェクトの位置から投げる

    [Header("弾プレハブ(Projectileが付いていること)")]
    [SerializeField] private Projectile _presentPrefab;       // PresentProjectile.prefab
    [SerializeField] private Projectile _sleepMagicPrefab;    // SleepMagicProjectile.prefab
    [SerializeField] private Projectile _feverPresentPrefab;  // FeverPresentProjectile.prefab

    [Header("レイヤー(空なら Target / Ground を名前で探す)")]
    [SerializeField] private LayerMask _targetLayerMask;
    [SerializeField] private LayerMask _groundLayerMask;

    [Header("投擲パラメータ")]
    [SerializeField] private float _maxRayDistance = 100f;
    [SerializeField] private float _defaultAimDistance = 30f;
    [SerializeField] private float _presentFlightTime = 0.25f;
    [SerializeField] private float _sleepMagicFlightTime = 0.12f; // プレゼントより短く(右→左連続入力対策)
    [SerializeField] private float _presentArcHeight = 1.5f;
    [SerializeField] private float _sleepMagicArcHeight = 1.0f;

    [Header("ホイール")]
    [SerializeField] private float _wheelCooldown = 0.08f; // 2色飛び防止(0.05〜0.1秒)

    [Header("単体テスト用(GameManagerがいないときだけ使う)")]
    [SerializeField] private PresentColor _testSelectedColor;

    // 投擲SE用。サウンド担当はこれを購読する
    public event Action<ThrowActionType> OnThrow;

    // 色切替SE用。Easy・フィーバー中は発火しない
    public event Action OnColorChanged;

    private IGameManager _gameManager;
    private IFeverController _feverController;
    private float _nextWheelTime;

    private bool IsFeverActive =>
        _feverController != null && _feverController.IsFeverActive;

    private PresentColor SelectedColor =>
        _gameManager != null ? _gameManager.SelectedColor : _testSelectedColor;

    private void Awake()
    {
        if (_targetCamera == null)
        {
            _targetCamera = Camera.main;
        }

        if (_throwOrigin == null)
        {
            _throwOrigin = transform;
        }

        if (_targetLayerMask.value == 0)
        {
            _targetLayerMask = LayerMask.GetMask("Target");
        }

        if (_groundLayerMask.value == 0)
        {
            _groundLayerMask = LayerMask.GetMask("Ground");
        }

        TryResolveManagers();
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        // 登録タイミングが遅い場合に備えて、取れるまで毎フレーム試す
        if (_gameManager == null || _feverController == null)
        {
            TryResolveManagers();
        }

        // プレイ中以外は入力を無視。ただしGameManagerがいない単体テスト時は試せる
        if (_gameManager != null && !_gameManager.IsPlaying)
        {
            return;
        }

        HandleWheel(mouse);

        // 長押し連射はしない。押した瞬間だけ
        if (mouse.leftButton.wasPressedThisFrame)
        {
            ThrowActionType actionType = IsFeverActive
                ? ThrowActionType.FeverPresent
                : ThrowActionType.Present;
            TryThrow(mouse, actionType);
        }

        if (mouse.rightButton.wasPressedThisFrame && !IsFeverActive)
        {
            TryThrow(mouse, ThrowActionType.SleepMagic);
        }
    }

    private void TryResolveManagers()
    {
        if (_gameManager == null)
        {
            Partitura.TryGet<IGameManager>(out _gameManager);
        }

        if (_feverController == null)
        {
            Partitura.TryGet<IFeverController>(out _feverController);
        }
    }

    private void HandleWheel(Mouse mouse)
    {
        // フィーバー中はホイールを無視し、切替SEも鳴らさない
        if (IsFeverActive)
        {
            return;
        }

        // TODO: Easy(有効色1色)のときもここでreturnする。
        //       有効色数や難易度をIGameManagerから取る方法が分かり次第、条件を追加すること。

        if (Time.time < _nextWheelTime)
        {
            return;
        }

        float scrollY = mouse.scroll.ReadValue().y;
        if (scrollY == 0f)
        {
            return;
        }

        // 値そのものではなく符号だけを渡す
        int direction = scrollY > 0f ? 1 : -1;
        _nextWheelTime = Time.time + _wheelCooldown;

        if (_gameManager != null)
        {
            _gameManager.CycleSelectedColor(direction);
        }
        else
        {
            // 単体テスト用: enumの並び順で色を回す
            int colorCount = Enum.GetValues(typeof(PresentColor)).Length;
            int next = ((int)_testSelectedColor + direction + colorCount) % colorCount;
            _testSelectedColor = (PresentColor)next;
        }

        OnColorChanged?.Invoke();
    }

    private void TryThrow(Mouse mouse, ThrowActionType actionType)
    {
        if (_targetCamera == null)
        {
            Debug.LogWarning("[ThrowController] カメラが設定されていません。");
            return;
        }

        Projectile prefab = GetPrefab(actionType);
        if (prefab == null)
        {
            Debug.LogWarning($"[ThrowController] {actionType} の弾プレハブが設定されていません。");
            return;
        }

        Ray ray = _targetCamera.ScreenPointToRay(mouse.position.ReadValue());

        // まずTargetレイヤーの家を狙う
        if (Physics.Raycast(ray, out RaycastHit targetHit, _maxRayDistance, _targetLayerMask))
        {
            IHouseTarget house = targetHit.collider.GetComponentInParent<IHouseTarget>();
            if (house != null)
            {
                // Delivered / Failed / 予約済みの家では何も起きない
                if (!house.CanAcceptAction(actionType))
                {
                    return;
                }

                if (house.ChimneyPoint == null)
                {
                    Debug.LogWarning("[ThrowController] 家のChimneyPointが設定されていません。");
                    return;
                }

                // 配達確定弾だけ予約する(睡眠魔法は予約しない。
                // 直後のプレゼントを受け付けられるようにするため)
                if (actionType == ThrowActionType.Present ||
                    actionType == ThrowActionType.FeverPresent)
                {
                    house.ReserveDelivery();
                }

                Projectile homing = Instantiate(prefab, _throwOrigin.position, Quaternion.identity);
                homing.InitializeHoming(
                    actionType,
                    SelectedColor,
                    house,
                    GetFlightTime(actionType),
                    GetArcHeight(actionType));
                OnThrow?.Invoke(actionType);
                return;
            }
        }

        // 家に当たらなかったら空振り。地面か、なければ一定距離先へ落とす
        Vector3 groundTargetPos = Physics.Raycast(ray, out RaycastHit groundHit, _maxRayDistance, _groundLayerMask)
            ? groundHit.point
            : ray.GetPoint(_defaultAimDistance);

        Projectile miss = Instantiate(prefab, _throwOrigin.position, Quaternion.identity);
        miss.InitializeMiss(
            actionType,
            SelectedColor,
            groundTargetPos,
            GetFlightTime(actionType),
            GetArcHeight(actionType));
        OnThrow?.Invoke(actionType);
    }

    private Projectile GetPrefab(ThrowActionType actionType)
    {
        switch (actionType)
        {
            case ThrowActionType.Present:
                return _presentPrefab;
            case ThrowActionType.SleepMagic:
                return _sleepMagicPrefab;
            case ThrowActionType.FeverPresent:
                return _feverPresentPrefab;
            default:
                return null;
        }
    }

    private float GetFlightTime(ThrowActionType actionType)
    {
        // 睡眠魔法を速くすることで、右→左の素早い連続入力でも
        // 先に消灯してからプレゼントが届く
        return actionType == ThrowActionType.SleepMagic
            ? _sleepMagicFlightTime
            : _presentFlightTime;
    }

    private float GetArcHeight(ThrowActionType actionType)
    {
        return actionType == ThrowActionType.SleepMagic
            ? _sleepMagicArcHeight
            : _presentArcHeight;
    }
}
