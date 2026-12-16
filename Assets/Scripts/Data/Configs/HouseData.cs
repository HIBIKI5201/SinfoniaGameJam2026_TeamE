using UnityEngine;

/// <summary>
/// 家の種類ごとのモデルとスコア設定データ。
/// </summary>
[CreateAssetMenu(fileName = "HouseData", menuName = "Game/Data/HouseData")]
public class HouseData : ScriptableObject
{
    [Header("基本情報")]
    [Tooltip("家の識別名（例：Small / Medium / Large）")]
    [SerializeField] private string _houseName = "Small";

    [Tooltip("生成する家の Prefab")]
    [SerializeField] private GameObject _prefab;

    [Header("スコア設定")]
    [Tooltip("配達成功時の加算スコア")]
    [Min(0)]
    [SerializeField] private int _deliveryScore = 100;

    [Tooltip("誤投擲（電気ON・色違い）時の減点スコア（正の数で指定）")]
    [Min(0)]
    [SerializeField] private int _failurePenalty = 50;

    /// <summary>家の識別名。</summary>
    public string HouseName => _houseName;

    /// <summary>生成する家の Prefab。</summary>
    public GameObject Prefab => _prefab;

    /// <summary>配達成功時の加算スコア。</summary>
    public int DeliveryScore => _deliveryScore;

    /// <summary>配達失敗時の減点スコア（正の値）。</summary>
    public int FailurePenalty => _failurePenalty;
}
