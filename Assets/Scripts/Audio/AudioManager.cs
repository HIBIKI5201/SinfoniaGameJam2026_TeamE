using System;
using System.Collections.Generic;
using DG.Tweening;
using SymphonyFramework.ManuscriptModule;
using SymphonyFramework.PartituraModule;
using SymphonyFramework.SonorityModule;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// BGM 4 種のクロスフェード再生、Unity 6 AudioResource / AudioRandomContainer を使った連打 SE 再生、
/// Sonority 経由の音量制御と Manuscript 保存を一括管理するクラス。
/// Partitura に LifetimeEnum.Persistent で登録され、重複生成時は自動破棄される。
/// </summary>
[DefaultExecutionOrder(-90)]
public class AudioManager : MonoBehaviour, IAudioManager
{
    [Header("BGM クリップ（4 種類）")]
    [Tooltip("タイトル画面 BGM")]
    [SerializeField] private AudioClip _titleBgm;

    [Tooltip("通常インゲーム BGM")]
    [SerializeField] private AudioClip _inGameBgm;

    [Tooltip("フィーバー中 BGM")]
    [SerializeField] private AudioClip _feverBgm;

    [Tooltip("リザルト画面 BGM")]
    [SerializeField] private AudioClip _resultBgm;

    [Header("BGM フェード設定")]
    [Tooltip("BGM 切り替え時のクロスフェード時間（秒）")]
    [Min(0f)]
    [SerializeField] private float _defaultBgmFadeDuration = 0.5f;

    [Tooltip("シーン読み込み時に自動で対応する BGM へ切り替えるか")]
    [SerializeField] private bool _autoPlaySceneBgm = true;

    [Header("SE リソース（AudioClip / AudioRandomContainer 両対応・未設定でも動作）")]
    [SerializeField] private AudioResource _throwPresentSe;
    [SerializeField] private AudioResource _throwFeverPresentSe;
    [SerializeField] private AudioResource _throwSleepMagicSe;
    [SerializeField] private AudioResource _sleepMagicHitSe;
    [SerializeField] private AudioResource _colorSwitchSe;
    [SerializeField] private AudioResource _deliverySuccessSe;
    [SerializeField] private AudioResource _deliveryFailureSe;
    [SerializeField] private AudioResource _missDropSe;
    [SerializeField] private AudioResource _feverStartSe;
    [SerializeField] private AudioResource _feverEndSe;
    [SerializeField] private AudioResource _countdownTickSe;
    [SerializeField] private AudioResource _timeUpSe;
    [SerializeField] private AudioResource _uiHoverSe;
    [SerializeField] private AudioResource _uiClickSe;
    [SerializeField] private AudioResource _resultShowSe;
    [SerializeField] private AudioResource _rankingRecordSe;

    [Header("SE プール・演出設定")]
    [Tooltip("連打 SE を途切れさせないための AudioSource 同時再生数")]
    [Range(4, 16)]
    [SerializeField] private int _seSourcePoolSize = 10;

    [Tooltip("残り時間がこの秒数以下になったときカウントダウン SE を鳴らす")]
    [Min(1)]
    [SerializeField] private int _countdownWarningSeconds = 5;

    [Header("初期音量（初回起動時）")]
    [Range(0f, 1f)]
    [SerializeField] private float _defaultMasterVolume = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float _defaultBgmVolume = 0.8f;

    [Range(0f, 1f)]
    [SerializeField] private float _defaultSeVolume = 0.8f;

    private AudioSource _bgmSourceA;
    private AudioSource _bgmSourceB;
    private AudioSource _activeBgmSource;
    private AudioSource[] _seSources;
    private int _nextSeSourceIndex;

    private readonly Dictionary<SeType, AudioResource> _seMap = new();

    private AudioSettingsSaveData _volumeSaveData;
    private float _masterVolume = 1f;
    private float _bgmVolume = 0.8f;
    private float _seVolume = 0.8f;
    private BgmType _currentBgm = BgmType.None;
    private bool _isRegisteredInstance;

    // インゲーム中の自動イベント購読参照
    private IGameManager _subscribedGameManager;
    private IFeverController _subscribedFeverController;
    private ThrowController _subscribedThrowController;

    /// <summary>現在のマスター音量（0.0 〜 1.0）。</summary>
    public float MasterVolume => _masterVolume;

    /// <summary>現在の BGM 音量（0.0 〜 1.0）。</summary>
    public float BgmVolume => _bgmVolume;

    /// <summary>現在の SE 音量（0.0 〜 1.0）。</summary>
    public float SeVolume => _seVolume;

    /// <summary>現在再生中の BGM 種別。</summary>
    public BgmType CurrentBgm => _currentBgm;

    /// <summary>音量が変更または読み込み反映されたときに発火する（Master, BGM, SE）。</summary>
    public event Action<float, float, float> OnVolumeChanged;

    private void Awake()
    {
        if (!Partitura.RegisterWithAutoDispose<IAudioManager>(this, LifetimeEnum.Persistent))
        {
            return;
        }

        _isRegisteredInstance = true;
        _masterVolume = Mathf.Clamp01(_defaultMasterVolume);
        _bgmVolume = Mathf.Clamp01(_defaultBgmVolume);
        _seVolume = Mathf.Clamp01(_defaultSeVolume);

        BuildSeMap();
        CreateAudioSources();
        ApplyVolumesToSonority();
    }

    private void OnEnable()
    {
        if (!_isRegisteredInstance)
        {
            return;
        }

        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        if (!_isRegisteredInstance)
        {
            return;
        }

        _ = LoadVolumeSettingsAsync();

        // 起動直後のシーンに対応する BGM とインゲーム連携を適用する
        HandleSceneContext(SceneManager.GetActiveScene().name);
    }

    private void OnDisable()
    {
        if (!_isRegisteredInstance)
        {
            return;
        }

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnsubscribeInGameEvents();
    }

    private void OnDestroy()
    {
        if (!_isRegisteredInstance)
        {
            return;
        }

        KillBgmTweens();
        UnsubscribeInGameEvents();
        Partitura.Unregister<IAudioManager>(this);
    }

    /// <summary>指定した BGM をクロスフェードで再生する。</summary>
    /// <param name="bgmType">再生する BGM の種類。</param>
    /// <param name="fadeDuration">フェード時間（秒）。負値なら既定値を使用。</param>
    public void PlayBgm(BgmType bgmType, float fadeDuration = -1f)
    {
        if (bgmType == BgmType.None)
        {
            StopBgm(fadeDuration);
            return;
        }

        AudioClip targetClip = GetBgmClip(bgmType);
        if (targetClip == null)
        {
            return;
        }

        // すでに同じ BGM が再生中なら重複再生しない
        if (_currentBgm == bgmType
            && _activeBgmSource != null
            && _activeBgmSource.isPlaying
            && _activeBgmSource.clip == targetClip)
        {
            return;
        }

        float duration = fadeDuration >= 0f ? fadeDuration : _defaultBgmFadeDuration;
        AudioSource outgoing = _activeBgmSource;
        AudioSource incoming = outgoing == _bgmSourceA ? _bgmSourceB : _bgmSourceA;

        if (incoming == null)
        {
            return;
        }

        KillBgmTweens();

        _currentBgm = bgmType;
        _activeBgmSource = incoming;

        incoming.clip = targetClip;
        incoming.loop = true;

        if (duration <= 0.001f)
        {
            if (outgoing != null)
            {
                outgoing.Stop();
                outgoing.volume = 0f;
            }

            incoming.volume = 1f;
            incoming.Play();
            return;
        }

        incoming.volume = 0f;
        incoming.Play();
        incoming.DOFade(1f, duration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);

        if (outgoing != null && outgoing.isPlaying)
        {
            outgoing.DOFade(0f, duration)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    if (outgoing != null && outgoing != _activeBgmSource)
                    {
                        outgoing.Stop();
                    }
                });
        }
    }

    /// <summary>再生中の BGM をフェードアウトして停止する。</summary>
    /// <param name="fadeDuration">フェード時間（秒）。負値なら既定値を使用。</param>
    public void StopBgm(float fadeDuration = -1f)
    {
        float duration = fadeDuration >= 0f ? fadeDuration : _defaultBgmFadeDuration;
        _currentBgm = BgmType.None;
        KillBgmTweens();

        FadeOutAndStopSource(_bgmSourceA, duration);
        FadeOutAndStopSource(_bgmSourceB, duration);
    }

    /// <summary>登録済みの SE を再生する（未設定のスロットは安全に無視する）。</summary>
    /// <param name="seType">再生する SE の種類。</param>
    /// <param name="volumeScale">再生時の音量倍率（0.0 〜 1.0）。</param>
    public void PlaySe(SeType seType, float volumeScale = 1f)
    {
        if (!_seMap.TryGetValue(seType, out AudioResource resource) || resource == null)
        {
            return;
        }

        PlaySeResource(resource, volumeScale);
    }

    /// <summary>
    /// Unity 6 の AudioResource（AudioClip または AudioRandomContainer）を直接再生する。
    /// </summary>
    /// <param name="resource">再生する AudioResource。</param>
    /// <param name="volumeScale">再生時の音量倍率（0.0 〜 1.0）。</param>
    public void PlaySeResource(AudioResource resource, float volumeScale = 1f)
    {
        if (resource == null || _seSources == null || _seSources.Length == 0)
        {
            return;
        }

        // 空いている AudioSource を優先し、全部再生中ならリング順で再利用する
        AudioSource source = GetAvailableSeSource();
        source.Stop();
        source.resource = resource;
        source.volume = Mathf.Clamp01(volumeScale);
        source.Play();
    }

    /// <summary>マスター音量を設定して Sonority へ反映する。</summary>
    /// <param name="volume">音量割合（0.0 〜 1.0）。</param>
    public void SetMasterVolume(float volume)
    {
        _masterVolume = Mathf.Clamp01(volume);
        ApplySingleVolumeToSonority(nameof(AudioGroupTypeEnum.Master), _masterVolume);
        NotifyVolumeChanged();
    }

    /// <summary>BGM 音量を設定して Sonority へ反映する。</summary>
    /// <param name="volume">音量割合（0.0 〜 1.0）。</param>
    public void SetBgmVolume(float volume)
    {
        _bgmVolume = Mathf.Clamp01(volume);
        ApplySingleVolumeToSonority(nameof(AudioGroupTypeEnum.BGM), _bgmVolume);
        NotifyVolumeChanged();
    }

    /// <summary>SE 音量を設定して Sonority へ反映する。</summary>
    /// <param name="volume">音量割合（0.0 〜 1.0）。</param>
    public void SetSeVolume(float volume)
    {
        _seVolume = Mathf.Clamp01(volume);
        ApplySingleVolumeToSonority(nameof(AudioGroupTypeEnum.SE), _seVolume);
        NotifyVolumeChanged();
    }

    /// <summary>現在の音量設定を Manuscript でローカル保存する。</summary>
    public async Awaitable SaveVolumeSettingsAsync()
    {
        try
        {
            if (_volumeSaveData == null)
            {
                _volumeSaveData = await Manuscript.LoadAsync<AudioSettingsSaveData>(destroyCancellationToken);
            }

            if (_volumeSaveData == null)
            {
                return;
            }

            _volumeSaveData.MasterVolume = _masterVolume;
            _volumeSaveData.BgmVolume = _bgmVolume;
            _volumeSaveData.SeVolume = _seVolume;

            await Manuscript.SaveAsync<AudioSettingsSaveData>(destroyCancellationToken);
        }
        catch (OperationCanceledException)
        {
            // 破棄時のキャンセルは無視する
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[{nameof(AudioManager)}] 音量設定の保存に失敗しました: {exception.Message}", this);
        }
    }

    private void CreateAudioSources()
    {
        AudioMixerGroup bgmGroup = TryGetMixerGroup(nameof(AudioGroupTypeEnum.BGM));
        AudioMixerGroup seGroup = TryGetMixerGroup(nameof(AudioGroupTypeEnum.SE));

        _bgmSourceA = CreateChildAudioSource("BgmSource_A", bgmGroup, loop: true);
        _bgmSourceB = CreateChildAudioSource("BgmSource_B", bgmGroup, loop: true);
        _activeBgmSource = _bgmSourceA;

        int poolSize = Mathf.Max(1, _seSourcePoolSize);
        _seSources = new AudioSource[poolSize];
        for (int i = 0; i < poolSize; i++)
        {
            _seSources[i] = CreateChildAudioSource($"SeSource_{i}", seGroup, loop: false);
        }
    }

    private AudioSource CreateChildAudioSource(string childName, AudioMixerGroup mixerGroup, bool loop)
    {
        GameObject child = new GameObject(childName);
        child.transform.SetParent(transform, false);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = mixerGroup;
        return source;
    }

    private AudioMixerGroup TryGetMixerGroup(string groupName)
    {
        try
        {
            if (Sonority.TryGetSource(groupName, out AudioSource sonoritySource) && sonoritySource != null)
            {
                return sonoritySource.outputAudioMixerGroup;
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                $"[{nameof(AudioManager)}] Sonority グループ '{groupName}' の取得に失敗しました: {exception.Message}",
                this);
        }

        return null;
    }

    private AudioSource GetAvailableSeSource()
    {
        for (int i = 0; i < _seSources.Length; i++)
        {
            int index = (_nextSeSourceIndex + i) % _seSources.Length;
            if (!_seSources[index].isPlaying)
            {
                _nextSeSourceIndex = (index + 1) % _seSources.Length;
                return _seSources[index];
            }
        }

        AudioSource recycled = _seSources[_nextSeSourceIndex];
        _nextSeSourceIndex = (_nextSeSourceIndex + 1) % _seSources.Length;
        return recycled;
    }

    private void BuildSeMap()
    {
        _seMap.Clear();
        _seMap[SeType.ThrowPresent] = _throwPresentSe;
        _seMap[SeType.ThrowFeverPresent] = _throwFeverPresentSe;
        _seMap[SeType.ThrowSleepMagic] = _throwSleepMagicSe;
        _seMap[SeType.SleepMagicHit] = _sleepMagicHitSe;
        _seMap[SeType.ColorSwitch] = _colorSwitchSe;
        _seMap[SeType.DeliverySuccess] = _deliverySuccessSe;
        _seMap[SeType.DeliveryFailure] = _deliveryFailureSe;
        _seMap[SeType.MissDrop] = _missDropSe;
        _seMap[SeType.FeverStart] = _feverStartSe;
        _seMap[SeType.FeverEnd] = _feverEndSe;
        _seMap[SeType.CountdownTick] = _countdownTickSe;
        _seMap[SeType.TimeUp] = _timeUpSe;
        _seMap[SeType.UiHover] = _uiHoverSe;
        _seMap[SeType.UiClick] = _uiClickSe;
        _seMap[SeType.ResultShow] = _resultShowSe;
        _seMap[SeType.RankingRecord] = _rankingRecordSe;
    }

    private AudioClip GetBgmClip(BgmType bgmType)
    {
        switch (bgmType)
        {
            case BgmType.Title: return _titleBgm;
            case BgmType.InGame: return _inGameBgm;
            case BgmType.Fever: return _feverBgm;
            case BgmType.Result: return _resultBgm;
            default: return null;
        }
    }

    private async Awaitable LoadVolumeSettingsAsync()
    {
        try
        {
            _volumeSaveData = await Manuscript.LoadAsync<AudioSettingsSaveData>(destroyCancellationToken);
            if (_volumeSaveData != null)
            {
                // 初回（未保存状態）は SaveDate が null のため、Inspector の初期音量を反映する
                if (string.IsNullOrEmpty(_volumeSaveData.SaveDate))
                {
                    _volumeSaveData.MasterVolume = _masterVolume;
                    _volumeSaveData.BgmVolume = _bgmVolume;
                    _volumeSaveData.SeVolume = _seVolume;
                }
                else
                {
                    _masterVolume = Mathf.Clamp01(_volumeSaveData.MasterVolume);
                    _bgmVolume = Mathf.Clamp01(_volumeSaveData.BgmVolume);
                    _seVolume = Mathf.Clamp01(_volumeSaveData.SeVolume);
                }

                ApplyVolumesToSonority();
                NotifyVolumeChanged();
            }
        }
        catch (OperationCanceledException)
        {
            // 破棄時のキャンセルは無視する
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[{nameof(AudioManager)}] 音量設定の読み込みに失敗しました: {exception.Message}", this);
        }
    }

    private void ApplyVolumesToSonority()
    {
        ApplySingleVolumeToSonority(nameof(AudioGroupTypeEnum.Master), _masterVolume);
        ApplySingleVolumeToSonority(nameof(AudioGroupTypeEnum.BGM), _bgmVolume);
        ApplySingleVolumeToSonority(nameof(AudioGroupTypeEnum.SE), _seVolume);
    }

    private void ApplySingleVolumeToSonority(string groupName, float volume)
    {
        try
        {
            Sonority.SetVolume(groupName, Mathf.Clamp01(volume));
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                $"[{nameof(AudioManager)}] Sonority 音量設定 '{groupName}' の反映をスキップしました: {exception.Message}",
                this);
        }
    }

    private void NotifyVolumeChanged()
    {
        OnVolumeChanged?.Invoke(_masterVolume, _bgmVolume, _seVolume);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HandleSceneContext(scene.name);
    }

    private void HandleSceneContext(string sceneName)
    {
        UnsubscribeInGameEvents();

        if (sceneName == nameof(SceneListEnum.TitleScene))
        {
            if (_autoPlaySceneBgm)
            {
                PlayBgm(BgmType.Title);
            }
        }
        else if (IsPlayableScene(sceneName))
        {
            if (_autoPlaySceneBgm)
            {
                PlayBgm(BgmType.InGame);
            }

            _ = BindInGameEventsNextFrameAsync();
        }
        else if (sceneName == nameof(SceneListEnum.ResultScene))
        {
            if (_autoPlaySceneBgm)
            {
                PlayBgm(BgmType.Result);
            }

            PlaySe(SeType.ResultShow);
        }
    }

    private static bool IsPlayableScene(string sceneName)
    {
        return sceneName == nameof(SceneListEnum.InGameScene)
            || sceneName == "TutorialScene";
    }

    private async Awaitable BindInGameEventsNextFrameAsync()
    {
        try
        {
            // シーン内の全 Awake / OnEnable / Start が完了してから購読する
            await Awaitable.NextFrameAsync(destroyCancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        if (!IsPlayableScene(SceneManager.GetActiveScene().name))
        {
            return;
        }

        SubscribeInGameEvents();
    }

    private void SubscribeInGameEvents()
    {
        UnsubscribeInGameEvents();

        if (Partitura.TryGet(out IGameManager gameManager))
        {
            _subscribedGameManager = gameManager;
            _subscribedGameManager.OnDeliveryResult += HandleDeliveryResult;
            _subscribedGameManager.OnSelectedColorChanged += HandleSelectedColorChanged;
            _subscribedGameManager.OnRemainingTimeChanged += HandleRemainingTimeChanged;
        }

        if (Partitura.TryGet(out IFeverController feverController))
        {
            _subscribedFeverController = feverController;
            _subscribedFeverController.OnFeverStateChanged += HandleFeverStateChanged;
        }

        _subscribedThrowController = FindFirstObjectByType<ThrowController>();
        if (_subscribedThrowController != null)
        {
            _subscribedThrowController.OnThrow += HandleThrow;
        }
    }

    private void UnsubscribeInGameEvents()
    {
        if (_subscribedGameManager != null)
        {
            _subscribedGameManager.OnDeliveryResult -= HandleDeliveryResult;
            _subscribedGameManager.OnSelectedColorChanged -= HandleSelectedColorChanged;
            _subscribedGameManager.OnRemainingTimeChanged -= HandleRemainingTimeChanged;
            _subscribedGameManager = null;
        }

        if (_subscribedFeverController != null)
        {
            _subscribedFeverController.OnFeverStateChanged -= HandleFeverStateChanged;
            _subscribedFeverController = null;
        }

        if (_subscribedThrowController != null)
        {
            _subscribedThrowController.OnThrow -= HandleThrow;
            _subscribedThrowController = null;
        }
    }

    private void HandleDeliveryResult(bool isSuccess, int _)
    {
        PlaySe(isSuccess ? SeType.DeliverySuccess : SeType.DeliveryFailure);
    }

    private void HandleSelectedColorChanged(PresentColor _)
    {
        if (_subscribedGameManager != null && !_subscribedGameManager.IsPlaying)
        {
            return;
        }

        PlaySe(SeType.ColorSwitch);
    }

    private void HandleRemainingTimeChanged(float remainingSeconds)
    {
        int seconds = Mathf.RoundToInt(remainingSeconds);
        if (seconds <= 0)
        {
            PlaySe(SeType.TimeUp);
        }
        else if (seconds <= _countdownWarningSeconds)
        {
            PlaySe(SeType.CountdownTick);
        }
    }

    private void HandleFeverStateChanged(bool isFever)
    {
        if (isFever)
        {
            PlaySe(SeType.FeverStart);
            if (_autoPlaySceneBgm)
            {
                PlayBgm(BgmType.Fever);
            }
        }
        else
        {
            PlaySe(SeType.FeverEnd);
            if (_autoPlaySceneBgm
                && _subscribedGameManager != null
                && _subscribedGameManager.IsPlaying)
            {
                PlayBgm(BgmType.InGame);
            }
        }
    }

    private void HandleThrow(ThrowActionType actionType)
    {
        switch (actionType)
        {
            case ThrowActionType.Present:
                PlaySe(SeType.ThrowPresent);
                break;

            case ThrowActionType.FeverPresent:
                PlaySe(SeType.ThrowFeverPresent);
                break;

            case ThrowActionType.SleepMagic:
                PlaySe(SeType.ThrowSleepMagic);
                break;
        }
    }

    private void FadeOutAndStopSource(AudioSource source, float duration)
    {
        if (source == null || !source.isPlaying)
        {
            return;
        }

        if (duration <= 0.001f)
        {
            source.Stop();
            source.volume = 0f;
            return;
        }

        source.DOFade(0f, duration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                if (source != null)
                {
                    source.Stop();
                }
            });
    }

    private void KillBgmTweens()
    {
        if (_bgmSourceA != null)
        {
            _bgmSourceA.DOKill();
        }

        if (_bgmSourceB != null)
        {
            _bgmSourceB.DOKill();
        }
    }
}
