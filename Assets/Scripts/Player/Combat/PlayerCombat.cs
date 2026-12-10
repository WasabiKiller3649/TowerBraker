using System;
using System.Collections.Generic;
using SimpleMan.VisualRaycast;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの攻撃判定を発生させ、当たった対象へダメージを与えます。</para>
/// </summary>
public sealed class PlayerCombat
{
    private readonly Component _user;
    private readonly IAttackDamageProvider _attackDamageProvider;

    /// <summary>
    /// <para>攻撃の使用者と攻撃力の提供元を指定して初期化します。</para>
    /// </summary>
    /// <param name="user">攻撃の使用者。自身への判定を除外するために使います。</param>
    /// <param name="attackDamageProvider">攻撃力の提供元。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerCombat(Component user, IAttackDamageProvider attackDamageProvider)
    {
        if (user == null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        if (attackDamageProvider == null)
        {
            throw new ArgumentNullException(nameof(attackDamageProvider));
        }

        _user = user;
        _attackDamageProvider = attackDamageProvider;
    }

    /// <summary>
    /// <para>球状の攻撃判定を発生させ、当たった対象へダメージを与えます。</para>
    /// </summary>
    /// <param name="castOrigin">判定の開始位置。</param>
    /// <param name="castDirection">判定の方向。</param>
    /// <param name="castRadius">判定の半径。</param>
    /// <param name="castDistance">判定の距離。</param>
    /// <returns>1体以上に当たった場合はHit、当たらなかった場合はNone。</returns>
    public AttackHitResult Attack(Vector3 castOrigin, Vector3 castDirection, float castRadius, float castDistance)
    {
        // 同じ対象に複数のColliderがあっても、1回の攻撃で複数回ダメージを与えない。
        HashSet<IDamageable> targets = new HashSet<IDamageable>();

        CastResult castResult = _user.SphereCast(true, castOrigin, castDirection, castRadius, castDistance);
        foreach (RaycastHit raycastHit in castResult.Hits)
        {
            if (raycastHit.collider.TryGetComponent(out IDamageable damageable))
            {
                targets.Add(damageable);
            }
        }

        foreach (IDamageable target in targets)
        {
            target.TakeDamage(_attackDamageProvider.AttackDamage, castOrigin);
        }

        return targets.Count > 0 ? AttackHitResult.Hit : AttackHitResult.None;
    }
}
