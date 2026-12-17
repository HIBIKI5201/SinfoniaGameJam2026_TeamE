using System;
using SymphonyFramework.ManuscriptModule;

/// <summary>
/// Symphony Framework の Manuscript でローカル保存する音量設定データ。
/// </summary>
[Serializable]
public class AudioSettingsSaveData : Content
{
    /// <summary>マスター音量（0.0 〜 1.0）。</summary>
    public float MasterVolume = 1f;

    /// <summary>BGM 音量（0.0 〜 1.0）。</summary>
    public float BgmVolume = 0.8f;

    /// <summary>SE 音量（0.0 〜 1.0）。</summary>
    public float SeVolume = 0.8f;
}
