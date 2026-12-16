/// <summary>
/// 配達対象となる家の状態。
/// </summary>
public enum HouseState
{
    /// <summary>電気ON（悪い子・まだ起きている）。先に睡眠魔法が必要。</summary>
    Awake,

    /// <summary>電気OFF（良い子・寝ている）。指定色のプレゼントを配達可能。</summary>
    Sleeping,

    /// <summary>配達済み（これ以上反応しない）。</summary>
    Delivered,

    /// <summary>配達失敗・配達不可（やり直し不可）。</summary>
    Failed,
}
