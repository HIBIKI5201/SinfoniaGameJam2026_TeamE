using System;
using System.Collections.Generic;
using SymphonyFramework.ManuscriptModule;

/// <summary>
/// Symphony Framework の Manuscript でローカル保存するモード別ランキングデータ。
/// SaveDataConfig のローダーに NewtonsoftLoaderStrategy を設定して使用する。
/// </summary>
[Serializable]
public class RankingSaveData : Content
{
    /// <summary>ゲームモードごとのランキング一覧。</summary>
    public Dictionary<GameMode, List<RankingEntry>> Rankings = new Dictionary<GameMode, List<RankingEntry>>();
}
