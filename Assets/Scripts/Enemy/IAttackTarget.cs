using UnityEngine;

/// <summary>
/// <para>敵が追跡し、攻撃できる対象を表します。</para>
/// </summary>
public interface IAttackTarget : IDamageable
{
    /// <summary>
    /// <para>対象のワールド座標を取得します。</para>
    /// </summary>
    Vector3 Position { get; }
}
