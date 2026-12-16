using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ステージチャンクを前方へ再利用ワープさせて無限ループを実現する管理クラス。
/// </summary>
public class StageLoopManager : MonoBehaviour
{
    [Header("参照設定")]
    [Tooltip("進行位置の基準となるプレイヤー（サンタ）の Transform")]
    [SerializeField] private Transform _playerTransform;

    [Tooltip("ループさせるステージチャンクの Prefab（Z長さは _chunkLength と一致させる）")]
    [SerializeField] private GameObject _chunkPrefab;

    [Header("ループ設定")]
    [Tooltip("同時に並べて再利用するチャンク数")]
    [SerializeField] private int _chunkCount = 6;

    [Tooltip("1チャンクの Z 方向の長さ（StageChunk.prefab と厳密に一致させる）")]
    [SerializeField] private float _chunkLength = 30f;

    [Tooltip("チャンクの前端がプレイヤーよりどれだけ後ろに出たら前へワープさせるか")]
    [SerializeField] private float _recycleBehindOffset = 15f;

    private readonly List<Transform> _spawnedChunks = new List<Transform>();
    private readonly Queue<Transform> _chunkQueue = new Queue<Transform>();
    private Transform _lastChunk;

    private void Start()
    {
        InitializeChunks();
    }

    private void Update()
    {
        if (_playerTransform == null || _chunkQueue.Count == 0)
        {
            return;
        }

        float recycleThresholdZ = _playerTransform.position.z - _recycleBehindOffset;
        float halfLength = _chunkLength * 0.5f;

        // 高速移動時にも取りこぼさないよう while で先頭チャンクを順送りする
        while (_chunkQueue.Count > 0)
        {
            Transform oldestChunk = _chunkQueue.Peek();
            float oldestFrontEdgeZ = oldestChunk.position.z + halfLength;

            if (oldestFrontEdgeZ >= recycleThresholdZ)
            {
                break;
            }

            _chunkQueue.Dequeue();

            Vector3 newPosition = oldestChunk.position;
            newPosition.z = _lastChunk.position.z + _chunkLength;
            oldestChunk.position = newPosition;

            _chunkQueue.Enqueue(oldestChunk);
            _lastChunk = oldestChunk;
        }
    }

    /// <summary>
    /// すべてのチャンクを初期位置（Z = 0, 30, 60, ...）へ再配置する。
    /// </summary>
    public void ResetChunks()
    {
        _chunkQueue.Clear();

        for (int i = 0; i < _spawnedChunks.Count; i++)
        {
            Transform chunk = _spawnedChunks[i];
            chunk.position = new Vector3(0f, 0f, i * _chunkLength);
            _chunkQueue.Enqueue(chunk);
            _lastChunk = chunk;
        }
    }

    /// <summary>
    /// 初期チャンクを指定個数だけ生成して並べる。
    /// </summary>
    private void InitializeChunks()
    {
        if (_chunkPrefab == null || _chunkCount <= 0)
        {
            return;
        }

        _spawnedChunks.Clear();
        _chunkQueue.Clear();

        for (int i = 0; i < _chunkCount; i++)
        {
            Vector3 spawnPos = new Vector3(0f, 0f, i * _chunkLength);
            GameObject chunkObj = Instantiate(_chunkPrefab, spawnPos, Quaternion.identity, transform);
            chunkObj.name = $"{_chunkPrefab.name}_{i}";

            Transform chunkTransform = chunkObj.transform;
            _spawnedChunks.Add(chunkTransform);
            _chunkQueue.Enqueue(chunkTransform);
            _lastChunk = chunkTransform;
        }
    }
}
