using DG.Tweening;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering;

public class DeliveryFeedbackView : MonoBehaviour
{
    public static DeliveryFeedbackView Instance { get; private set; }

    [Header("VFX Prefab（Assets/Prefabs/VFX/）")]
    [SerializeField] private GameObject _starDeliveryVfxPrefab;
    [SerializeField] private GameObject _sleepMagicVfxPrefab;
    [SerializeField] private GameObject _failVfxPrefab;
    [SerializeField] private GameObject _missDropVfxPrefab;

    [Header("ScorePopup（Assets/Prefabs/UI/ScorePopup.prefab）")]
    [SerializeField] private ScorePopup _scorePopupPrefab;

    [Header("失敗フラッシュ（赤いVignetteのGlobal Volume、初期weight=0）")]
    [SerializeField] private Volume _failVolume;

    private UnityEngine.Pool.ObjectPool<ScorePopup> _popupPool;
    private Tween _failFlashTween;

    /// <summary>
    /// シーンに置き忘れても動くよう、無ければ自動で作る。
    /// 本番シーン（InGameScene等）を触らなくてよい。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (Instance != null) return;
        var obj = new GameObject("DeliveryFeedback");
        DontDestroyOnLoad(obj);
        obj.AddComponent<DeliveryFeedbackView>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        {
            // Prefab未作成でも、空オブジェクト＋ScorePopupで自動生成する
            _popupPool = new UnityEngine.Pool.ObjectPool<ScorePopup>(
                createFunc: CreatePopup,
                actionOnGet: popup => popup.gameObject.SetActive(true),
                actionOnRelease: popup => popup.gameObject.SetActive(false),
                actionOnDestroy: popup => Destroy(popup.gameObject),
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 32);
        }

        if (_failVolume != null) _failVolume.weight = 0f;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        _failFlashTween?.Kill();
    }

    /// <summary>配達成功: 星パーティクル＋加点ポップアップ。フィーバー中は少し派手に。</summary>
    public void PlaySuccess(Vector3 position, int score, bool isFever = false)
    {
        SpawnVfx(_starDeliveryVfxPrefab, position, isFever ? 1.6f : 1f,
            new Color(2.5f, 2f, 0.5f), 300, 5.5f, 0.55f, true);
        ShowPopup(position, $"+{score}", new Color(1f, 0.85f, 0.2f));
    }

    /// <summary>睡眠魔法の着弾。</summary>
    public void PlaySleep(Vector3 position)
    {
        SpawnVfx(_sleepMagicVfxPrefab, position, 1f,
            new Color(0.6f, 0.7f, 1f), 18, 1.2f, -0.1f);
    }

    /// <summary>失敗: FailVFX＋赤字ポップアップ＋画面端の赤フラッシュ。</summary>
    public void PlayFail(Vector3 position, int penalty)
    {
        SpawnVfx(_failVfxPrefab, position, 1f,
            new Color(2.5f, 0.3f, 0.3f), 260, 2f, 0.35f);
        ShowPopup(position, $"-{penalty}", new Color(1f, 0.25f, 0.25f));
        PlayFailFlash();
    }

    /// <summary>空振り: 落下地点の雪煙＋MISS!ポップアップ。</summary>
    public void PlayMiss(Vector3 position)
    {
        SpawnVfx(_missDropVfxPrefab, position, 1f,
            new Color(0.9f, 0.95f, 1f), 16, 1.8f, 0.4f);
        ShowPopup(position, "MISS!", new Color(0.85f, 0.9f, 1f));
    }

    private ScorePopup CreatePopup()
    {
        if (_scorePopupPrefab != null) return Instantiate(_scorePopupPrefab, transform);
        var popupObject = new GameObject("ScorePopup");
        popupObject.transform.SetParent(transform, false);
        return popupObject.AddComponent<ScorePopup>();
    }

    private void SpawnVfx(GameObject prefab, Vector3 position, float scale,
        Color fallbackColor, int fallbackCount, float fallbackSpeed, float fallbackGravity, bool upward = false)
    {
        if (prefab == null)
        {
            // Prefab未作成でも色付きパーティクルを自動生成する（後でPrefabを入れればそちらが優先）
            CreateFallbackVfx(position, scale, fallbackColor, fallbackCount, fallbackSpeed, fallbackGravity, upward);
            return;
        }
        var instance = Instantiate(prefab, position, Quaternion.identity);
        instance.transform.localScale *= scale;
        var particles = instance.GetComponentsInChildren<ParticleSystem>(true);
        foreach (var particle in particles)
        {
            particle.Play();
        }
    }

    private void CreateFallbackVfx(Vector3 position, float scale, Color color,
        int count, float speed, float gravity, bool upward = false)
    {
        var vfxObject = new GameObject("FeedbackVfx");
        vfxObject.transform.position = position;
        vfxObject.transform.localScale = Vector3.one * scale;

        var particles = vfxObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.duration = 0.6f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
        main.startSpeed = speed;
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = particles.shape;
        if (upward)
        {
            // 正解は最初に上へ舞い上がってから雪みたいに降る。
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.5f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
        }
        else
        {
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.8f;
        }

        var colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = gradient;

        var renderer = vfxObject.GetComponent<ParticleSystemRenderer>();
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                     ?? Shader.Find("Particles/Standard Unlit")
                     ?? Shader.Find("Sprites/Default");
        if (shader != null) renderer.material = new Material(shader);

        particles.Play();

        // 家全体が一瞬光るライトも足す。
        var flash = vfxObject.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(Mathf.Min(color.r, 1f), Mathf.Min(color.g, 1f), Mathf.Min(color.b, 1f));
        flash.intensity = 60f;
        flash.range = 12f;
        DOTween.To(() => flash.intensity, v => flash.intensity = v, 0f, 0.6f).SetLink(vfxObject);

        Destroy(vfxObject, 1.5f);
    }

    private void ShowPopup(Vector3 position, string message, Color color)
    {
        if (_popupPool == null) return;
        var popup = _popupPool.Get();
        popup.transform.position = position + Vector3.up * 1.2f;
        popup.Play(message, color, p => _popupPool.Release(p));
    }

    private void PlayFailFlash()
    {
        if (_failVolume == null) return;
        _failFlashTween?.Kill();
        _failVolume.weight = 0f;
        _failFlashTween = DOTween.Sequence()
            .Append(DOTween.To(() => _failVolume.weight, w => _failVolume.weight = w, 1f, 0.08f))
            .Append(DOTween.To(() => _failVolume.weight, w => _failVolume.weight = w, 0f, 0.35f))
            .SetLink(gameObject);
    }
}
