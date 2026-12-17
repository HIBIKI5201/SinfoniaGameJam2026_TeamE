using SymphonyFramework.PartituraModule;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトル画面等の BGM / SE（任意で Master）音量スライダーを IAudioManager へ接続する UI コンポーネント。
/// スライダーを Inspector に設定するだけで、初期値反映・リアルタイム変更・保存まで自動連動する。
/// </summary>
public class AudioSettingUI : MonoBehaviour
{
    [Header("音量スライダー（任意・未設定の項目は無視）")]
    [Tooltip("マスター音量用 Slider（0.0 〜 1.0）")]
    [SerializeField] private Slider _masterSlider;

    [Tooltip("BGM 音量用 Slider（0.0 〜 1.0）")]
    [SerializeField] private Slider _bgmSlider;

    [Tooltip("SE 音量用 Slider（0.0 〜 1.0）")]
    [SerializeField] private Slider _seSlider;

    [Header("確認用 SE 設定")]
    [Tooltip("SE スライダーを動かしたときに試聴 SE（UiClick）を鳴らす間隔（秒）")]
    [Min(0.05f)]
    [SerializeField] private float _sePreviewInterval = 0.2f;

    private IAudioManager _audioManager;
    private bool _isWaitingRegistration;
    private bool _isSyncingSliders;
    private bool _hasUnsavedChanges;
    private float _nextSePreviewTime;

    private void OnEnable()
    {
        BindSliderListeners();

        if (Partitura.TryGet(out IAudioManager audioManager))
        {
            AttachAudioManager(audioManager);
        }
        else if (!_isWaitingRegistration)
        {
            _isWaitingRegistration = true;
            Partitura.WhenRegistered<IAudioManager>(OnAudioManagerRegistered);
        }
    }

    private void OnDisable()
    {
        UnbindSliderListeners();

        if (_hasUnsavedChanges && _audioManager != null)
        {
            _hasUnsavedChanges = false;
            _ = _audioManager.SaveVolumeSettingsAsync();
        }

        if (_audioManager != null)
        {
            _audioManager.OnVolumeChanged -= HandleVolumeChanged;
            _audioManager = null;
        }
    }

    /// <summary>
    /// 保存ボタンや閉じるボタンの OnClick から明示的に保存したい場合に呼び出す。
    /// </summary>
    public void SaveSettings()
    {
        if (_audioManager == null)
        {
            return;
        }

        _hasUnsavedChanges = false;
        _ = _audioManager.SaveVolumeSettingsAsync();
    }

    private void OnAudioManagerRegistered(IAudioManager audioManager)
    {
        _isWaitingRegistration = false;

        if (this == null || !isActiveAndEnabled)
        {
            return;
        }

        AttachAudioManager(audioManager);
    }

    private void AttachAudioManager(IAudioManager audioManager)
    {
        if (audioManager == null)
        {
            return;
        }

        if (_audioManager != null)
        {
            _audioManager.OnVolumeChanged -= HandleVolumeChanged;
        }

        _audioManager = audioManager;
        _audioManager.OnVolumeChanged += HandleVolumeChanged;

        SyncSliders(_audioManager.MasterVolume, _audioManager.BgmVolume, _audioManager.SeVolume);
    }

    private void BindSliderListeners()
    {
        if (_masterSlider != null)
        {
            _masterSlider.onValueChanged.AddListener(HandleMasterSliderChanged);
        }

        if (_bgmSlider != null)
        {
            _bgmSlider.onValueChanged.AddListener(HandleBgmSliderChanged);
        }

        if (_seSlider != null)
        {
            _seSlider.onValueChanged.AddListener(HandleSeSliderChanged);
        }
    }

    private void UnbindSliderListeners()
    {
        if (_masterSlider != null)
        {
            _masterSlider.onValueChanged.RemoveListener(HandleMasterSliderChanged);
        }

        if (_bgmSlider != null)
        {
            _bgmSlider.onValueChanged.RemoveListener(HandleBgmSliderChanged);
        }

        if (_seSlider != null)
        {
            _seSlider.onValueChanged.RemoveListener(HandleSeSliderChanged);
        }
    }

    private void HandleVolumeChanged(float master, float bgm, float se)
    {
        SyncSliders(master, bgm, se);
    }

    private void SyncSliders(float master, float bgm, float se)
    {
        _isSyncingSliders = true;

        if (_masterSlider != null)
        {
            _masterSlider.SetValueWithoutNotify(master);
        }

        if (_bgmSlider != null)
        {
            _bgmSlider.SetValueWithoutNotify(bgm);
        }

        if (_seSlider != null)
        {
            _seSlider.SetValueWithoutNotify(se);
        }

        _isSyncingSliders = false;
    }

    private void HandleMasterSliderChanged(float value)
    {
        if (_isSyncingSliders || _audioManager == null)
        {
            return;
        }

        _audioManager.SetMasterVolume(value);
        _hasUnsavedChanges = true;
    }

    private void HandleBgmSliderChanged(float value)
    {
        if (_isSyncingSliders || _audioManager == null)
        {
            return;
        }

        _audioManager.SetBgmVolume(value);
        _hasUnsavedChanges = true;
    }

    private void HandleSeSliderChanged(float value)
    {
        if (_isSyncingSliders || _audioManager == null)
        {
            return;
        }

        _audioManager.SetSeVolume(value);
        _hasUnsavedChanges = true;

        if (Time.unscaledTime >= _nextSePreviewTime)
        {
            _nextSePreviewTime = Time.unscaledTime + _sePreviewInterval;
            _audioManager.PlaySe(SeType.UiClick);
        }
    }
}
