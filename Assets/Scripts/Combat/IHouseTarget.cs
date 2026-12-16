using UnityEngine;

/// <summary>
/// プレゼント・睡眠魔法の配達対象となる家の共通インターフェース。
/// 投擲・ステージ・チュートリアル側から参照する。
/// </summary>
public interface IHouseTarget
{
    /// <summary>現在の家の状態。</summary>
    HouseState CurrentState { get; }

    /// <summary>この家が求めているプレゼントの色。</summary>
    PresentColor RequiredColor { get; }

    /// <summary>プレゼントや睡眠魔法がホーミングして着弾する煙突位置。</summary>
    Transform ChimneyPoint { get; }

    /// <summary>すでに配達確定弾がこの家へ向かっているかどうか（二重発射ガード用）。</summary>
    bool IsPendingDelivery { get; }

    /// <summary>指定した投擲アクションをこの家へ撃つ意味があるか（二重発射ガード等を含む）。</summary>
    /// <param name="actionType">投げようとしているアクション種別。</param>
    /// <returns>ホーミング対象として有効なら true。</returns>
    bool CanAcceptAction(ThrowActionType actionType);

    /// <summary>配達確定弾の発射時に予約フラグを立てる。</summary>
    void ReserveDelivery();

    /// <summary>投げられた弾が着弾したときの処理を行う。</summary>
    /// <param name="actionType">着弾したアクション種別。</param>
    /// <param name="color">投げられたプレゼントの色（睡眠魔法・フィーバー時は参照しない）。</param>
    void ReceiveProjectile(ThrowActionType actionType, PresentColor color);
}
