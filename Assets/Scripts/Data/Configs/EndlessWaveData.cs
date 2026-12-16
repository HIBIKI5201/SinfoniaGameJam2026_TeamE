using System;
using UnityEngine;

/// <summary>
/// エンドレスモード（Phase 3）の 1 ウェーブ分の固定配置データ。
/// </summary>
[CreateAssetMenu(fileName = "EndlessWaveData", menuName = "Game/Data/EndlessWaveData")]
public class EndlessWaveData : ScriptableObject
{
    /// <summary>
    /// ウェーブ内に出現する 1 軒分の設定。
    /// </summary>
    [Serializable]
    public struct HouseEntry
    {
        [Tooltip("配置する家のデータ")]
        [SerializeField] private HouseData _houseData;

        [Tooltip("この家が求めるプレゼントの色")]
        [SerializeField] private PresentColor _requiredColor;

        [Tooltip("初期状態が電気ON（悪い子）かどうか")]
        [SerializeField] private bool _startsAwake;

        [Tooltip("横方向の配置位置（-1: 左端 〜 0: 中央 〜 1: 右端）")]
        [Range(-1f, 1f)]
        [SerializeField] private float _normalizedHorizontalPosition;

        /// <summary>配置する家のデータ。</summary>
        public HouseData HouseData => _houseData;

        /// <summary>求めるプレゼントの色。</summary>
        public PresentColor RequiredColor => _requiredColor;

        /// <summary>初期状態が電気 ON（悪い子）かどうか。</summary>
        public bool StartsAwake => _startsAwake;

        /// <summary>横方向の正規化配置位置（-1 〜 1）。</summary>
        public float NormalizedHorizontalPosition => _normalizedHorizontalPosition;
    }

    [Header("ウェーブ情報")]
    [Tooltip("ウェーブ番号（1から開始）")]
    [Min(1)]
    [SerializeField] private int _waveNumber = 1;

    [Tooltip("このウェーブのスクロール速度")]
    [Min(1f)]
    [SerializeField] private float _scrollSpeed = 12f;

    [Header("配置する家リスト")]
    [Tooltip("このウェーブで順番に出現させる家の固定リスト")]
    [SerializeField] private HouseEntry[] _houses;

    /// <summary>ウェーブ番号。</summary>
    public int WaveNumber => _waveNumber;

    /// <summary>このウェーブのスクロール速度。</summary>
    public float ScrollSpeed => _scrollSpeed;

    /// <summary>出現させる家の固定リスト。</summary>
    public HouseEntry[] Houses => _houses;
}
