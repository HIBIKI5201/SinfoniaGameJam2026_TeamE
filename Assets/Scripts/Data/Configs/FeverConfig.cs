using UnityEngine;

/// <summary>
/// フィーバーシステムの調整用パラメータデータ。
/// </summary>
[CreateAssetMenu(fileName = "FeverConfig", menuName = "Game/Data/FeverConfig")]
public class FeverConfig : ScriptableObject
{
    [Header("ゲージ設定")]
    [Tooltip("フィーバー発動に必要な配達成功数")]
    [Min(1)]
    [SerializeField] private int _requiredDeliveries = 10;

    [Tooltip("誤投擲（失敗）時に減少するゲージ量")]
    [Min(0)]
    [SerializeField] private int _failureGaugePenalty = 2;

    [Header("フィーバー中の挙動")]
    [Tooltip("フィーバーの持続時間（秒）")]
    [Min(1f)]
    [SerializeField] private float _duration = 10f;

    [Tooltip("フィーバー中のスクロール速度倍率")]
    [Min(1f)]
    [SerializeField] private float _speedMultiplier = 1.5f;

    [Tooltip("フィーバー中に加算するカメラの FOV（視野角）")]
    [Min(0f)]
    [SerializeField] private float _fovBonus = 12f;

    /// <summary>発動に必要な配達成功数。</summary>
    public int RequiredDeliveries => _requiredDeliveries;

    /// <summary>失敗時のゲージ減少量。</summary>
    public int FailureGaugePenalty => _failureGaugePenalty;

    /// <summary>フィーバーの持続時間（秒）。</summary>
    public float Duration => _duration;

    /// <summary>フィーバー時のスクロール速度倍率。</summary>
    public float SpeedMultiplier => _speedMultiplier;

    /// <summary>フィーバー時のカメラ FOV 増加量。</summary>
    public float FovBonus => _fovBonus;
}
