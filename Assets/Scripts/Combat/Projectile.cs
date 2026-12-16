using SymphonyFramework.PartituraModule;
using UnityEngine;

// [1-4] 煙突ホーミング弾&外れ落下弾
// 配置: Assets/Scripts/Combat/Projectile.cs (namespaceなし)
// プレハブ: Assets/Prefabs/Projectiles/PresentProjectile.prefab
//           Assets/Prefabs/Projectiles/SleepMagicProjectile.prefab
//           Assets/Prefabs/Projectiles/FeverPresentProjectile.prefab
public class Projectile : MonoBehaviour
{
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
        _startPosition = transform.position;
        _flightTime = Mathf.Max(flightTime, 0.01f);
        _arcHeight = arcHeight;
        _elapsedTime = 0f;
        _isInitialized = true;
        _isFinished = false;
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

        // 軽い放物線: 直線補間 + 山なりの高さ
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
