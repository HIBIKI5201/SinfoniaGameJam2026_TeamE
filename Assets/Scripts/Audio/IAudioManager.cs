using System;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// BGM 再生・フェード切替、SE 再生（AudioResource / AudioRandomContainer 対応）、
/// および Sonority 連動の音量管理を行う窓口。
/// Partitura に LifetimeEnum.Persistent で登録される。
/// </summary>
public interface IAudioManager
{
    /// <summary>現在のマスター音量（0.0 〜 1.0）。</summary>
    float MasterVolume { get; }

    /// <summary>現在の BGM 音量（0.0 〜 1.0）。</summary>
    float BgmVolume { get; }

    /// <summary>現在の SE 音量（0.0 〜 1.0）。</summary>
    float SeVolume { get; }

    /// <summary>現在再生中の BGM 種別。</summary>
    BgmType CurrentBgm { get; }

    /// <summary>音量が変更または読み込み反映されたときに発火する（Master, BGM, SE）。</summary>
    event Action<float, float, float> OnVolumeChanged;

    /// <summary>指定した BGM をクロスフェードで再生する。</summary>
    /// <param name="bgmType">再生する BGM の種類。</param>
    /// <param name="fadeDuration">フェード時間（秒）。負値なら既定値を使用。</param>
    void PlayBgm(BgmType bgmType, float fadeDuration = -1f);

    /// <summary>再生中の BGM をフェードアウトして停止する。</summary>
    /// <param name="fadeDuration">フェード時間（秒）。負値なら既定値を使用。</param>
    void StopBgm(float fadeDuration = -1f);

    /// <summary>登録済みの SE を再生する（未設定のスロットは安全に無視する）。</summary>
    /// <param name="seType">再生する SE の種類。</param>
    /// <param name="volumeScale">再生時の音量倍率（0.0 〜 1.0）。</param>
    void PlaySe(SeType seType, float volumeScale = 1f);

    /// <summary>
    /// Unity 6 の AudioResource（AudioClip または AudioRandomContainer）を直接再生する。
    /// </summary>
    /// <param name="resource">再生する AudioResource。</param>
    /// <param name="volumeScale">再生時の音量倍率（0.0 〜 1.0）。</param>
    void PlaySeResource(AudioResource resource, float volumeScale = 1f);

    /// <summary>マスター音量を設定して Sonority へ反映する。</summary>
    /// <param name="volume">音量割合（0.0 〜 1.0）。</param>
    void SetMasterVolume(float volume);

    /// <summary>BGM 音量を設定して Sonority へ反映する。</summary>
    /// <param name="volume">音量割合（0.0 〜 1.0）。</param>
    void SetBgmVolume(float volume);

    /// <summary>SE 音量を設定して Sonority へ反映する。</summary>
    /// <param name="volume">音量割合（0.0 〜 1.0）。</param>
    void SetSeVolume(float volume);

    /// <summary>現在の音量設定を Manuscript でローカル保存する。</summary>
    Awaitable SaveVolumeSettingsAsync();
}
