using SymphonyFramework.PartituraModule;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    [Header("色ごとの見た目（設定すると選択色に応じて表示を切り替える）")]
    [SerializeField] private GameObject _redVisual;
    [SerializeField] private GameObject _blueVisual;
    [SerializeField] private GameObject _greenVisual;

    private ThrowActionType _actionType;
    private PresentColor _color;
    private IHouseTarget _targetHouse;
    private Vector3 _startPosition;
    private Vector3 _groundTargetPosition;
    private float _flightTime;
    private float _arcHeight;
    private float _elapsedTime;
    private bool _isHoming;
    private bool _isInitialized;
    private bool _isFinished;

    // 家の煙突へホーミングする弾
    public void InitializeHoming(
        ThrowActionType actionType,
        PresentColor color,
        IHouseTarget targetHouse,
        float flightTime,
        float arcHeight)
    {
        _actionType = actionType;
        _color = color;
        _targetHouse = targetHouse;
        _isHoming = true;
        Begin(flightTime, arcHeight);
    }

    // 家に当たらず、道端に落ちて消える弾
    public void InitializeMiss(
        ThrowActionType actionType,
        PresentColor color,
        Vector3 groundTargetPos,
        float flightTime,
        float arcHeight)
    {
        _actionType = actionType;
        _color = color;
        _groundTargetPosition = groundTargetPos;
        _isHoming = false;
        Begin(flightTime, arcHeight);
    }

    private void Begin(float flightTime, float arcHeight)
    {
        ApplyColorVisual(_color);

        _startPosition = transform.position;
        _flightTime = Mathf.Max(flightTime, 0.01f);
        _arcHeight = arcHeight;
        _elapsedTime = 0f;
        _isInitialized = true;
        _isFinished = false;
    }

    // 選択中の色に対応するプレゼント見た目だけを表示する
    private void ApplyColorVisual(PresentColor color)
    {
        // 色ごとの見た目が未設定の弾（睡眠魔法・フィーバー弾など）は何もしない
        if (_redVisual == null && _blueVisual == null && _greenVisual == null)
        {
            return;
        }

        GameObject activeVisual;
        switch (color)
        {
            case PresentColor.Red:
                activeVisual = _redVisual;
                break;
            case PresentColor.Blue:
                activeVisual = _blueVisual;
                break;
            case PresentColor.Green:
                activeVisual = _greenVisual;
                break;
            default:
                activeVisual = _redVisual;
                break;
        }

        // 念のため対象が未設定でも消えないようフォールバックする
        if (activeVisual == null)
        {
            activeVisual = _redVisual != null ? _redVisual : (_blueVisual != null ? _blueVisual : _greenVisual);
        }

        if (_redVisual != null) _redVisual.SetActive(_redVisual == activeVisual);
        if (_blueVisual != null) _blueVisual.SetActive(_blueVisual == activeVisual);
        if (_greenVisual != null) _greenVisual.SetActive(_greenVisual == activeVisual);
    }

    private void Update()
    {
        if (!_isInitialized || _isFinished)
        {
            return;
        }

        _elapsedTime += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsedTime / _flightTime);

        Vector3 endPosition;
        if (_isHoming)
        {
            // 家が消えていたら、届けずに自分も消える
            if (_targetHouse == null || _targetHouse.ChimneyPoint == null)
            {
                FinishWithoutDelivery();
                return;
            }

            // 移動する家にも追従できるよう、毎フレーム煙突の位置を読む
            endPosition = _targetHouse.ChimneyPoint.position;
        }
        else
        {
            endPosition = _groundTargetPosition;
        }

        // 水平当社
        Vector3 position = Vector3.Lerp(_startPosition, endPosition, t);
        position.y += _arcHeight * 4f * t * (1f - t);

        Vector3 moveDirection = position - transform.position;
        transform.position = position;
        if (moveDirection.sqrMagnitude > 0.000001f)
        {
            transform.rotation = Quaternion.LookRotation(moveDirection);
        }

        if (t >= 1f)
        {
            Arrive();
        }
    }

    private void Arrive()
    {
        if (_isFinished)
        {
            return;
        }

        _isFinished = true;

        if (_isHoming)
        {
            _targetHouse?.ReceiveProjectile(_actionType, _color);
        }
        else
        {
            DeliveryFeedbackView.Instance?.PlayMiss(_groundTargetPosition);
            if (Partitura.TryGet<IAudioManager>(out var audioManager))
            {
                audioManager.PlaySe(SeType.MissDrop);
            }

            // 単体テスト時(GameManagerなし)は何もしない
            if (Partitura.TryGet<IGameManager>(out var gameManager))
            {
                gameManager.ReportMiss();
            }
        }

        Destroy(gameObject);
    }

    private void FinishWithoutDelivery()
    {
        _isFinished = true;
        Destroy(gameObject);
    }
}
