using System;
using System.Threading;
using SymphonyFramework.PartituraModule;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// [2-7] ステップ制チュートリアル。GameMode.Tutorial のときだけ動く。
/// 配置場所: Assets/Scripts/Combat/TutorialController.cs
/// </summary>
public class TutorialController : MonoBehaviour
{
    [SerializeField] private HouseSpawner _houseSpawner;
    [SerializeField] private Transform _playerTransform;
    [SerializeField] private HouseData _houseData;
    [SerializeField] private TutorialGuideUI _guideUi;
    [SerializeField] private float _spawnAheadDistance = 28f;
    [SerializeField] private float _houseY = 1f;

    private async void Start()
    {
        bool isTutorialScene = gameObject.scene.name == "TutorialScene";
        if (!isTutorialScene && (!Partitura.TryGet<IGameFlowManager>(out var flow) || flow.SelectedMode != GameMode.Tutorial))
        {
            enabled = false;
            return;
        }

        if (_houseSpawner == null) _houseSpawner = FindFirstObjectByType<HouseSpawner>();
        if (_houseSpawner != null)
        {
            _houseSpawner.SetSpawningEnabled(false);
            _houseSpawner.ClearAllSpawned();
        }
        if (_playerTransform == null && Camera.main != null) _playerTransform = Camera.main.transform;
        // チュートリアル中はサンタを止めて、ゆっくり操作できるようにする
        if (_playerTransform != null)
            foreach (var behaviour in _playerTransform.GetComponents<MonoBehaviour>())
                if (behaviour.GetType().Name.Contains("Santa")) behaviour.enabled = false;
        if (_guideUi == null) _guideUi = GetComponent<TutorialGuideUI>();
        if (_guideUi == null) _guideUi = gameObject.AddComponent<TutorialGuideUI>();

        try { await RunTutorialAsync(destroyCancellationToken); }
        catch (OperationCanceledException) { }
    }

    private async Awaitable RunTutorialAsync(CancellationToken ct)
    {
        await RunStepAsync("Step 1\n" +
            "暗い家を左クリックで配達しよう！", PresentColor.Red, HouseState.Sleeping, ct);
        await RunStepAsync("Step 2\n" +
            "明るい家は右クリックで眠らせてから\n左クリックで配達！", PresentColor.Red, HouseState.Awake, ct);
        await RunStepAsync("Step 3\n" +
            "ホイールで色を合わせて配達！", PresentColor.Blue, HouseState.Sleeping, ct);
        await RunFeverStepAsync(ct);

        _guideUi.Show("🎉 おめでとう！チュートリアルクリア！！ 🎉");
        await Awaitable.WaitForSecondsAsync(2f, ct);
        await WaitUntilAsync(() => Mouse.current == null || !Mouse.current.leftButton.isPressed, ct, 3600f);
        _guideUi.Show("🎉 おめでとう！チュートリアルクリア！！" +
            "" +
            "" +
            "" +
            "" +
            " 🎉\nクリックでタイトルに戻る");
        await WaitUntilAsync(() => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame, ct, 3600f);
        if (Partitura.TryGet<IGameFlowManager>(out var flow)) flow.GoToTitle();
    }

    private async Awaitable RunStepAsync(string message, PresentColor color, HouseState state, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            _guideUi.Show(message);
            var house = SpawnHouse(color, state, 0f);
            if (house == null) return;
            await WaitUntilAsync(() => house == null || house.CurrentState == HouseState.Delivered
                || house.CurrentState == HouseState.Failed || IsBehindPlayer(house.transform), ct);
            bool cleared = house != null && house.CurrentState == HouseState.Delivered;
            if (house != null) Destroy(house.gameObject);
            if (cleared) return;
            _guideUi.Show("もう一回やってみよう！");
            await Awaitable.WaitForSecondsAsync(1f, ct);
        }
    }

    private async Awaitable RunFeverStepAsync(CancellationToken ct)
    {
        _guideUi.Show("Step 4\nフィーバー！左クリック連打で配ろう！");
        if (Partitura.TryGet<IFeverController>(out var fever))
        {
            for (int i = 0; i < 30 && !fever.IsFeverActive; i++) fever.NotifyDeliverySuccess();
        }
        int delivered = 0;
        for (int i = 0; i < 6; i++)
        {
            var house = SpawnHouse(PresentColor.Red, i % 2 == 0 ? HouseState.Sleeping : HouseState.Awake, (i % 3 - 1) * 5f);
            if (house == null) break;
            house.OnStateChanged += s => { if (s == HouseState.Delivered) delivered++; };
            await Awaitable.WaitForSecondsAsync(1.2f, ct);
        }
        await WaitUntilAsync(() => delivered >= 2, ct, 12f);
    }

    private HouseTarget SpawnHouse(PresentColor color, HouseState state, float x)
    {
        if (_houseData == null || _houseData.Prefab == null) return null;
        float z = (_playerTransform != null ? _playerTransform.position.z : 0f) + _spawnAheadDistance;
        var obj = Instantiate(_houseData.Prefab, new Vector3(x, _houseY, z), Quaternion.identity);
        var house = obj.GetComponent<HouseTarget>();
        if (house != null) house.Initialize(color, state);
        return house;
    }

    private bool IsBehindPlayer(Transform target)
    {
        return _playerTransform != null && target.position.z < _playerTransform.position.z - 5f;
    }

    private static async Awaitable WaitUntilAsync(Func<bool> condition, CancellationToken ct, float timeout = 60f)
    {
        float elapsed = 0f;
        while (!condition() && elapsed < timeout)
        {
            await Awaitable.NextFrameAsync(ct);
            elapsed += Time.deltaTime;
        }
    }
}
