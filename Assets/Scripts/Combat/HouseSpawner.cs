using System.Collections.Generic;
using SymphonyFramework.PartituraModule;
using UnityEngine;
using UnityEngine.Pool;
using Random = UnityEngine.Random;

/// <summary>
/// 家の生成・再利用 [1-6]。
/// サンタの前進（Z）に合わせて、横幅全体の複数列へランダムに家を並べ、
/// 通り過ぎた家は ObjectPool へ返却して再利用する。
/// 距離ベース生成なので、加速時でも家の密度が変わらない。
/// </summary>
public class HouseSpawner : MonoBehaviour
{
    [Header("参照")]
    [Tooltip("サンタ（プレイヤー）の Transform。Z の前進を監視する")]
    [SerializeField] private Transform _playerTransform;

    [Tooltip("生成する家の種類一覧（種類ごとに得点・Prefab が違う）")]
    [SerializeField] private HouseData[] _houseDataList;

    [Header("生成")]
    [Tooltip("プレイヤーの何メートル先に家を並べるか")]
    [SerializeField] private float _spawnAheadDistance = 55f;

    [Tooltip("何メートル進むごとに新しい行を生成するか")]
    [SerializeField] private float _spawnIntervalZ = 9f;

    [Tooltip("家の配置範囲（左端 X）")]
    [SerializeField] private float _spawnWidthMin = -10f;

    [Tooltip("家の配置範囲（右端 X）")]
    [SerializeField] private float _spawnWidthMax = 10f;

    [Tooltip("横幅を分ける列の数")]
    [SerializeField] private int _columnCount = 5;

    [Tooltip("1行に並べる家の数（最小）")]
    [SerializeField] private int _housesPerRowMin = 1;

    [Tooltip("1行に並べる家の数（最大）")]
    [SerializeField] private int _housesPerRowMax = 3;

    [Tooltip("列の中での位置のゆらぎ（±メートル）")]
    [SerializeField] private float _columnJitterX = 0.8f;

    [Tooltip("家の高さ（Y）")]
    [SerializeField] private float _houseY = 1f;

    [Header("回収")]
    [Tooltip("プレイヤーより何メートル後ろへ過ぎたら回収するか")]
    [SerializeField] private float _despawnBehindDistance = 20f;

    // 種類ごとのプールと、配置中の家 → その種類 の対応。
    private readonly Dictionary<HouseData, ObjectPool<HouseTarget>> _pools =
        new Dictionary<HouseData, ObjectPool<HouseTarget>>();

    private readonly Dictionary<HouseTarget, HouseData> _spawned =
        new Dictionary<HouseTarget, HouseData>();

    private readonly List<HouseTarget> _releaseBuffer = new List<HouseTarget>();
    private readonly List<int> _columnBuffer = new List<int>();

    private float _nextSpawnZ;
    private bool _warnedNoHouseData;

    /// <summary>
    /// 通常ランダム生成を行うかどうか。
    /// Tutorial / Endless では false にして専用コントローラーに委譲する。
    /// </summary>
    public bool IsSpawningEnabled { get; private set; } = true;

    /// <summary>通常ランダム生成の ON/OFF を切り替える。</summary>
    public void SetSpawningEnabled(bool enabled)
    {
        IsSpawningEnabled = enabled;
    }

    private void Start()
    {
        float playerZ = PlayerZ;
        _nextSpawnZ = playerZ + _spawnIntervalZ;

        // 開始直後から前方に家が並んでいるよう、先の分まで埋める。
        while (_nextSpawnZ <= playerZ + _spawnAheadDistance)
        {
            SpawnRow(_nextSpawnZ);
            _nextSpawnZ += _spawnIntervalZ;
        }
    }

    private void Update()
    {
        if (IsSpawningEnabled)
        {
            float playerZ = PlayerZ;
            while (_nextSpawnZ <= playerZ + _spawnAheadDistance)
            {
                SpawnRow(_nextSpawnZ);
                _nextSpawnZ += _spawnIntervalZ;
            }
        }

        ReleaseBehindHouses();
    }

    /// <summary>配置中の全ハウスをプールへ返却する。</summary>
    public void ClearAllSpawned()
    {
        _releaseBuffer.Clear();
        _releaseBuffer.AddRange(_spawned.Keys);

        foreach (HouseTarget house in _releaseBuffer)
        {
            ReleaseHouse(house);
        }

        _releaseBuffer.Clear();
    }

    private float PlayerZ => _playerTransform != null ? _playerTransform.position.z : 0f;

    private void SpawnRow(float z)
    {
        if (_houseDataList == null || _houseDataList.Length == 0)
        {
            if (!_warnedNoHouseData)
            {
                _warnedNoHouseData = true;
                Debug.LogWarning("[HouseSpawner] House Data List が未設定のため家を生成できません。");
            }

            return;
        }

        // 列をシャッフルして、先頭から必要な数だけ使う（重なり防止）。
        _columnBuffer.Clear();
        for (int i = 0; i < _columnCount; i++)
        {
            _columnBuffer.Add(i);
        }

        for (int i = _columnBuffer.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (_columnBuffer[i], _columnBuffer[j]) = (_columnBuffer[j], _columnBuffer[i]);
        }

        int count = Mathf.Clamp(
            Random.Range(_housesPerRowMin, _housesPerRowMax + 1),
            0,
            _columnCount);

        float columnWidth = (_spawnWidthMax - _spawnWidthMin) / Mathf.Max(1, _columnCount);

        for (int i = 0; i < count; i++)
        {
            int column = _columnBuffer[i];
            float centerX = _spawnWidthMin + columnWidth * (column + 0.5f);
            float x = centerX + Random.Range(-_columnJitterX, _columnJitterX);
            SpawnHouse(new Vector3(x, _houseY, z));
        }
    }

    private void SpawnHouse(Vector3 position)
    {
        HouseData data = _houseDataList[Random.Range(0, _houseDataList.Length)];
        if (data == null || data.Prefab == null)
        {
            return;
        }

        HouseTarget house = GetPool(data).Get();
        if (house == null)
        {
            return;
        }

        house.transform.SetPositionAndRotation(position, Quaternion.identity);
        house.Initialize(DrawColor(), DrawInitialState());
        _spawned[house] = data;
    }

    private PresentColor DrawColor()
    {
        // GameManager がいない作業シーンでも試せるよう、赤を既定にする。
        if (Partitura.TryGet<IGameManager>(out var gameManager) &&
            gameManager.CurrentDifficulty != null &&
            gameManager.CurrentDifficulty.AvailableColors != null &&
            gameManager.CurrentDifficulty.AvailableColors.Length > 0)
        {
            PresentColor[] colors = gameManager.CurrentDifficulty.AvailableColors;
            return colors[Random.Range(0, colors.Length)];
        }

        return PresentColor.Red;
    }

    private HouseState DrawInitialState()
    {
        float awakeRate = 0.3f;
        if (Partitura.TryGet<IGameManager>(out var gameManager) &&
            gameManager.CurrentDifficulty != null)
        {
            awakeRate = gameManager.CurrentDifficulty.AwakeHouseRate;
        }

        return Random.value < awakeRate ? HouseState.Awake : HouseState.Sleeping;
    }

    private void ReleaseBehindHouses()
    {
        float limitZ = PlayerZ - _despawnBehindDistance;

        _releaseBuffer.Clear();
        foreach (KeyValuePair<HouseTarget, HouseData> pair in _spawned)
        {
            if (pair.Key.transform.position.z < limitZ)
            {
                _releaseBuffer.Add(pair.Key);
            }
        }

        foreach (HouseTarget house in _releaseBuffer)
        {
            ReleaseHouse(house);
        }

        _releaseBuffer.Clear();
    }

    private void ReleaseHouse(HouseTarget house)
    {
        if (!_spawned.TryGetValue(house, out HouseData data))
        {
            return;
        }

        _spawned.Remove(house);
        GetPool(data).Release(house);
    }

    private ObjectPool<HouseTarget> GetPool(HouseData data)
    {
        if (_pools.TryGetValue(data, out ObjectPool<HouseTarget> pool))
        {
            return pool;
        }

        pool = new ObjectPool<HouseTarget>(
            createFunc: () =>
            {
                GameObject obj = Instantiate(data.Prefab, transform);
                HouseTarget house = obj.GetComponent<HouseTarget>();
                if (house == null)
                {
                    Debug.LogWarning($"[HouseSpawner] {data.HouseName} の Prefab に HouseTarget がありません。");
                    Destroy(obj);
                    return null;
                }

                return house;
            },
            actionOnGet: house =>
            {
                house.transform.localScale = data.Prefab.transform.localScale;
                house.gameObject.SetActive(true);
            },
            actionOnRelease: house =>
            {
                // TODO: DOTween 参照が解決したら、ここで DOKill() して演出を止める。
                house.gameObject.SetActive(false);
            },
            actionOnDestroy: house =>
            {
                if (house != null)
                {
                    Destroy(house.gameObject);
                }
            },
            collectionCheck: false,
            defaultCapacity: 10,
            maxSize: 50);

        _pools[data] = pool;
        return pool;
    }
}
