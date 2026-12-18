using System;
using DG.Tweening;
using SymphonyFramework.PartituraModule;
using UnityEngine;

public class HouseTarget : MonoBehaviour, IHouseTarget
{
    [Header("家の設定")]
    [Tooltip("種類ごとの得点・減点（未設定でも仮の値で動く）")]
    [SerializeField] private HouseData _houseData;

    [Tooltip("この家が欲しいプレゼントの色")]
    [SerializeField] private PresentColor _requiredColor = PresentColor.Red;

    [Tooltip("生成直後の状態（通常は Awake＝電気ON）")]
    [SerializeField] private HouseState _initialState = HouseState.Awake;

    [Header("煙突")]
    [Tooltip("ホーミング着弾先。未設定なら自分の位置を使う")]
    [SerializeField] private Transform _chimneyPoint;

    [Header("見た目（任意・未設定でも動く）")]
    [Tooltip("弾み・揺れ演出で動かす見た目ルート。プール再利用時に初期姿勢へ戻す")]
    [SerializeField] private Transform _visualRoot;

    [Tooltip("電気ONのときに表示する窓など")]
    [SerializeField] private GameObject _lightOnObject;

    [Tooltip("電気OFFのときに表示する窓など")]
    [SerializeField] private GameObject _lightOffObject;

    [Tooltip("欲しい色を表示する部分（色が自動で塗られる）")]
    [SerializeField] private Renderer _requiredColorRenderer;

    [Tooltip("配達成功時に表示するもの")]
    [SerializeField] private GameObject _deliveredObject;

    [Tooltip("失敗時に表示するもの")]
    [SerializeField] private GameObject _failedObject;

    [Header("演出（任意・未設定でも動く）")]
    [Tooltip("配達成功時の星パーティクル")]
    [SerializeField] private ParticleSystem _successParticle;

    [Tooltip("睡眠魔法で消灯したときのパーティクル")]
    [SerializeField] private ParticleSystem _sleepParticle;

    /// <summary>現在の家の状態。</summary>
    public HouseState CurrentState { get; private set; }

    /// <summary>この家が求めているプレゼントの色。</summary>
    public PresentColor RequiredColor => _requiredColor;

    /// <summary>ホーミング着弾先の煙突位置。</summary>
    public Transform ChimneyPoint => _chimneyPoint != null ? _chimneyPoint : transform;

    /// <summary>配達確定弾が飛行中かどうか（睡眠魔法では立たない）。</summary>
    public bool IsPendingDelivery { get; private set; }

    /// <summary>状態が変わったときに発火する（変更後の状態）。演出・SE用。</summary>
    public event Action<HouseState> OnStateChanged;

    private MaterialPropertyBlock _propertyBlock;
    private Vector3 _visualInitialPosition;
    private Quaternion _visualInitialRotation;
    private Vector3 _visualInitialScale;
    private bool _visualInitialCached;

    private void Awake()
    {
        if (_visualRoot == null) _visualRoot = transform.Find("Visual");
        CacheVisualInitial();
        CurrentState = _initialState;
        IsPendingDelivery = false;
        ApplyVisuals();
    }

    /// <summary>
    /// 生成側（HouseSpawner 等）が色と初期状態を指定するための初期化。
    /// Awake より後に呼んでもよい。
    /// </summary>
    public void Initialize(PresentColor requiredColor, HouseState initialState)
    {
        _requiredColor = requiredColor;
        CurrentState = initialState;
        IsPendingDelivery = false;
        if (_visualRoot != null) _visualRoot.DOKill();
        ResetVisualTransform();
        ApplyVisuals();
    }

    /// <summary>指定した投擲アクションを受け付けられるか。</summary>
    public bool CanAcceptAction(ThrowActionType actionType)
    {
        if (CurrentState == HouseState.Delivered || CurrentState == HouseState.Failed)
        {
            return false;
        }

        if (IsPendingDelivery)
        {
            return false;
        }

        // すでに寝ている家に睡眠魔法は無意味。
        if (CurrentState == HouseState.Sleeping && actionType == ThrowActionType.SleepMagic)
        {
            return false;
        }

        return true;
    }

    /// <summary>配達確定弾の発射時に予約フラグを立てる。</summary>
    public void ReserveDelivery()
    {
        IsPendingDelivery = true;
    }

    /// <summary>弾が着弾したときの処理。</summary>
    public void ReceiveProjectile(ThrowActionType actionType, PresentColor color)
    {
        // 睡眠魔法は予約していないので、飛行中の配達確定弾の予約を消さない。
        // （右→左の連続入力で睡眠魔法が先に着弾しても、二重発射ガードを保つ）
        if (actionType != ThrowActionType.SleepMagic)
        {
            IsPendingDelivery = false;
        }

        if (CurrentState == HouseState.Delivered || CurrentState == HouseState.Failed)
        {
            return;
        }

        // フィーバー中は電気・色に関係なく即成功。
        if (actionType == ThrowActionType.FeverPresent)
        {
            DeliverSuccess(isFever: true);
            return;
        }

        if (CurrentState == HouseState.Awake)
        {
            if (actionType == ThrowActionType.SleepMagic)
            {
                SetState(HouseState.Sleeping);
                PlayParticle(_sleepParticle);
                DeliveryFeedbackView.Instance?.PlaySleep(ChimneyPoint.position);
                if (Partitura.TryGet<IAudioManager>(out var audioManager))
                {
                    audioManager.PlaySe(SeType.SleepMagicHit);
                }
            }
            else
            {
                // 電気ONの家にプレゼントは失敗確定。
                DeliverFailure();
            }

            return;
        }

        if (CurrentState == HouseState.Sleeping)
        {
            if (actionType == ThrowActionType.SleepMagic)
            {
                return;
            }

            if (color == _requiredColor)
            {
                DeliverSuccess();
            }
            else
            {
                DeliverFailure();
            }
        }
    }

    private void DeliverSuccess(bool isFever = false)
    {
        SetState(HouseState.Delivered);
        PlayParticle(_successParticle);
        if (_visualRoot != null)
        {
            // 大喜び：ジャンプ＋1回転＋ぷるぷる。
            _visualRoot.DOKill();
            var seq = DOTween.Sequence().SetLink(gameObject);
            seq.Append(_visualRoot.DOLocalJump(_visualRoot.localPosition, 0.7f, 1, 0.55f));
            seq.Join(_visualRoot.DOLocalRotate(new Vector3(0f, 360f, 0f), 0.55f, RotateMode.LocalAxisAdd).SetEase(Ease.OutCubic));
            seq.Append(_visualRoot.DOPunchScale(Vector3.one * 0.35f, 0.4f, 8, 0.7f));
            seq.OnComplete(ResetVisualTransform);
        }

        int score = _houseData != null ? _houseData.DeliveryScore : 100;
        if (Partitura.TryGet<IGameManager>(out var gameManager))
        {
            gameManager.ReportDeliverySuccess(score);
        }
        DeliveryFeedbackView.Instance?.PlaySuccess(ChimneyPoint.position, score, isFever);
    }

    private void DeliverFailure()
    {
        SetState(HouseState.Failed);
        if (_visualRoot != null)
        {
            // 大失敗：激しく震えて、ぺしゃんこになって、傾いて止まる。
            _visualRoot.DOKill();
            var seq = DOTween.Sequence().SetLink(gameObject);
            seq.Append(_visualRoot.DOShakeRotation(0.5f, new Vector3(0f, 0f, 25f), 20, 90f));
            seq.Join(_visualRoot.DOPunchScale(new Vector3(0.3f, -0.35f, 0.3f), 0.5f, 10, 0.8f));
            seq.Append(_visualRoot.DOLocalRotate(new Vector3(0f, 0f, 65f), 0.35f).SetEase(Ease.OutBounce));
            seq.Join(_visualRoot.DOLocalMoveY(_visualInitialPosition.y - 0.25f, 0.35f));
        }

        int penalty = _houseData != null ? _houseData.FailurePenalty : 50;
        if (Partitura.TryGet<IGameManager>(out var gameManager))
        {
            gameManager.ReportDeliveryFailure(penalty);
        }
        DeliveryFeedbackView.Instance?.PlayFail(ChimneyPoint.position, penalty);
    }

    private void SetState(HouseState state)
    {
        CurrentState = state;
        ApplyVisuals();
        OnStateChanged?.Invoke(state);
    }

    private void ApplyVisuals()
    {
        bool lightOn = CurrentState == HouseState.Awake;

        if (_lightOnObject != null)
        {
            _lightOnObject.SetActive(lightOn);
        }

        if (_lightOffObject != null)
        {
            _lightOffObject.SetActive(!lightOn);
        }

        if (_deliveredObject != null)
        {
            _deliveredObject.SetActive(CurrentState == HouseState.Delivered);
        }

        if (_failedObject != null)
        {
            _failedObject.SetActive(CurrentState == HouseState.Failed);
        }

        if (_requiredColorRenderer != null)
        {
            // renderer.material は複製が増えるため使わない。
            // MaterialPropertyBlock で、この家だけ色を変える。
            _propertyBlock ??= new MaterialPropertyBlock();
            _requiredColorRenderer.GetPropertyBlock(_propertyBlock);
            Color markerColor = ToUnityColor(_requiredColor);
            _propertyBlock.SetColor("_BaseColor", markerColor);
            _propertyBlock.SetColor("_Color", markerColor);
            // マテリアル側で Emission を有効にしておくと、色マーカーが強く光って判別しやすくなる。
            _propertyBlock.SetColor("_EmissionColor", markerColor * 2.5f);
            _requiredColorRenderer.SetPropertyBlock(_propertyBlock);
        }
    }

    private void CacheVisualInitial()
    {
        if (_visualRoot == null || _visualInitialCached)
        {
            return;
        }

        _visualInitialPosition = _visualRoot.localPosition;
        _visualInitialRotation = _visualRoot.localRotation;
        _visualInitialScale = _visualRoot.localScale;
        _visualInitialCached = true;
    }

    private void ResetVisualTransform()
    {
        CacheVisualInitial();
        if (_visualRoot == null)
        {
            return;
        }

        _visualRoot.localPosition = _visualInitialPosition;
        _visualRoot.localRotation = _visualInitialRotation;
        _visualRoot.localScale = _visualInitialScale;
    }

    private static void PlayParticle(ParticleSystem particle)
    {
        if (particle != null)
        {
            particle.Play();
        }
    }

    private static Color ToUnityColor(PresentColor color)
    {
        switch (color)
        {
            case PresentColor.Red: return Color.red;
            case PresentColor.Blue: return Color.blue;
            case PresentColor.Green: return Color.green;
            case PresentColor.Yellow: return Color.yellow;
            case PresentColor.Purple: return new Color(0.6f, 0.2f, 0.9f);
            case PresentColor.White: return Color.white;
            default: return Color.white;
        }
    }
}
